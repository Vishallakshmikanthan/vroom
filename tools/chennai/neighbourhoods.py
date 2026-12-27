"""Combine satellite detections with Vroom's surveyed map and route reserves."""
from collections import defaultdict
import csv
import json
import math
from pathlib import Path
import struct

import mapbox_earcut as ear
import numpy as np
import shapely as s
from shapely import affinity
from heights import Grid, records, root


def protected_sites(places):
    bases = json.loads(Path('.local/bases.json').read_text())
    for i,p in enumerate(places):
        name = p['model']
        if not name:
            continue
        if name == 'Kilambakkam':
            shape = s.union_all([s.MultiPoint(part).convex_hull for part in bases[name]])
        elif name in bases:
            shape = s.MultiPoint(bases[name]).convex_hull
        else:
            w,d = {'Central':(123,36),'Ripon':(90,51),'Light':(21,22),
                   'Schmidt':(14,8),'Santhome':(32,69)}[name]
            shape = s.box(-w/2,-d/2,w/2,d/2)
        yield affinity.translate(affinity.rotate(shape,-p['yaw'],origin=(0,0)),p['x'],p['z']).buffer(5)
        a = math.radians(p['yaw'])
        distance,side = ([(83,36),(68,28),(18,6),(77,-18),(85,22),(53,5)][i]
                         if i<6 else (p['distance'],p['side']))
        eye = (p['x']-math.sin(a)*distance-math.cos(a)*side,
               p['z']-math.cos(a)*distance+math.sin(a)*side)
        yield s.LineString([(p['x'],p['z']),eye]).buffer(13)


def barriers(guide):
    obstacles = list(protected_sites(guide['places']))
    green, filler, ids, trunks, lines = [],[],[],[],[]
    skip = set(guide['replaced'])
    with (root/'Grounds.bin').open('rb') as f:
        def count():
            return struct.unpack('<i',f.read(4))[0]
        skip.update(np.fromfile(f,'<i4',count()))
        f.read(5*count())
        for x,z,yaw in np.fromfile(f,'<f4',3*count()).reshape(-1,3):
            obstacles.append(affinity.rotate(s.box(x-5,z-1.6,x+5,z+1.6),-float(yaw)))
        trunks.extend(np.fromfile(f,'<f4',3*count()).reshape(-1,3)[:,:2].tolist())
    for rec,k,h,pts in records():
        if rec in skip:
            continue
        if k == 4:
            filler.append(s.Polygon(pts))
            ids.append(rec)
        elif k == 7:
            green.append(s.Polygon(pts))
        elif k < 10:
            obstacles.append(s.Polygon(pts))
        elif k>=30:
            trunks.append(pts[0].tolist())
        else:
            radius = 3.4 if k==15 else 2.75 if k==14 else h*.5
            for (x,z),(u,v) in zip(pts.tolist(),pts[1:].tolist()):
                dist = math.hypot(u-x,v-z)
                if dist<.04:
                    continue
                pad = min(.4*h,.32*dist) if k<14 else .32
                dx,dz = (u-x)/dist,(v-z)/dist
                lines.append((x-dx*pad,z-dz*pad,u+dx*pad,v+dz*pad,radius))
    a = np.array(lines)
    direction = a[:,2:4]-a[:,:2]
    direction /= np.linalg.norm(direction,axis=1)[:,None]
    r = direction[:,::-1]*[1,-1]*a[:,4:5]
    roads = s.polygons(np.stack([a[:,:2]+r,a[:,2:4]+r,a[:,2:4]-r,a[:,:2]-r],axis=1))
    obstacles.extend(roads)
    obstacles.extend(s.points(trunks))
    return s.STRtree(obstacles),s.STRtree(green),np.asarray(filler),np.asarray(ids)


def clear(index, features, gap):
    ok = np.ones(len(features),bool)
    ok[index.query(features,predicate='dwithin',distance=gap)[0]] = False
    return ok


def candidates(grid, obstacles, parks):
    def local(ll):
        return (ll-[80.2,13])*[108484,110631]
    result,heights = [],[]
    with open('.local/footprints/chennai.csv') as f:
        reader = csv.DictReader(f)
        from itertools import islice
        while rows := list(islice(reader,50000)):
            geom = s.transform(s.from_wkt([r['geometry'] for r in rows]),local)
            geom = geom[s.is_valid(geom) & (s.area(geom)<18000)]
            geom = geom[clear(parks,geom,1)]
            # Where a detection only touches a boundary, keep the inset roof
            # if it still retains most of its area and clears every reserve.
            free = clear(obstacles,geom,.85)
            close = geom[~free]
            inset = s.buffer(close,-.96,join_style='mitre')
            ok = (s.get_type_id(inset)==3) & (s.area(inset)>.64*s.area(close))
            inset = inset[ok]
            geom = np.concatenate([geom[free],inset[clear(obstacles,inset,.57)]])
            h,p = grid.sample(geom)
            ok = (p>=50) & (h>=30) & (h<=1200)
            result.extend(geom[ok])
            heights.extend(h[ok])
    print('Unobstructed high-confidence detections',len(result))
    # Leave room for parapets and trim between neighbouring houses.
    geom = s.simplify(s.buffer(result,-.65,join_style='mitre'),.16)
    geom = s.set_precision(geom,.02)
    ok = ((s.get_type_id(geom)==3) & (s.get_num_interior_rings(geom)==0)
          & (s.area(geom)>18) & (s.get_num_coordinates(geom)<=64))
    geom,h = s.orient_polygons(geom[ok]),np.asarray(heights)[ok]
    # Prefer the larger of two conflicting detections.
    order = np.argsort(-s.area(geom),kind='stable')
    geom,h = geom[order],h[order]
    i,j = s.STRtree(geom).query(geom,predicate='dwithin',distance=.65)
    keep = np.ones(len(geom),bool)
    keep[j[i<j]] = False
    return geom[keep],h[keep]


def canopy(obstacles, buildings):
    # Sample the WorldCover tree class with a minimum spacing across tiles.
    classes = np.load('.local/landcover.npy')
    rng = np.random.default_rng(1337)
    y,x = np.where(classes[::2,::2]==10)
    x = (80.025-80.2+(2*x+.5)/12000)*108484 + rng.uniform(-3,3,len(x))
    z = (13.235-13-(2*y+.5)/12000)*110631 + rng.uniform(-3,3,len(y))
    mask = (x>-18550)&(x<16272)&(z>-16040)&(z<25555)
    pts = s.points(x[mask],z[mask])
    pts = pts[clear(buildings,pts,4.5)]
    pts = pts[clear(obstacles,pts,4.5)]
    return s.get_coordinates(pts)


def compile_layer():
    guide = json.loads((root/'Places.json').read_text(encoding='utf8'))
    grid = Grid()
    obstacles,parks,filler,ids = barriers(guide)
    print('Protected map features',len(obstacles.geometries))
    geom,heights = candidates(grid,obstacles,parks)
    h,p = grid.sample(filler)
    # Remove speculative shop rows on open ground and where real roofs replace them.
    keep = (p>=35) & (h>=20) & clear(s.STRtree(geom),filler,1.2)
    drop = ids[~keep]
    print('Additional buildings',len(geom),'removed speculative blocks',len(drop))
    buildings = s.STRtree(np.concatenate([geom,filler[keep]]))
    trees = canopy(obstacles,buildings)
    print('Canopy points',len(trees))
    tiles = defaultdict(lambda:[[],[]])
    for (x,z),poly,h in zip(s.get_coordinates(s.centroid(geom)),geom,heights):
        pts = s.get_coordinates(poly)[:-1].astype('<f4')
        indices = ear.triangulate_float32(pts,np.array([len(pts)],'uint32'))
        assert len(indices)>0 and len(indices)%3==0
        record = struct.pack('<HBB',h,len(pts),len(indices))+pts.tobytes()+indices.astype('u1').tobytes()
        tiles[math.floor(x/256),math.floor(z/256)][0].append(record)
    for x,z in trees:
        tiles[math.floor(x/256),math.floor(z/256)][1].append((x,z))
    with (root/'Districts.bin').open('wb') as f:
        f.write(struct.pack('<4sII',b'DS01',guide['worldBytes'],len(drop)))
        drop.astype('<i4').tofile(f)
        f.write(struct.pack('<i',len(tiles)))
        for (x,z),(blocks,pts) in sorted(tiles.items()):
            data = b''.join(blocks)+np.asarray(pts,dtype='<f4').tobytes()
            f.write(struct.pack('<iiiHH',x,z,len(data)+4,len(blocks),len(pts)))
            f.write(data)
    print(len(tiles),'district tiles')


if __name__ == '__main__':
    compile_layer()

