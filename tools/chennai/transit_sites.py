"""Bind operating station pins, public entrances and MAA terminals to local OSM geometry."""
import math,json,struct
from collections import Counter
import numpy as np
import osmium
import shapely as s
from shapely import affinity
import mapbox_earcut as ear
from heights import root,records
from neighbourhoods import barriers
from terminal_clearance import fit_hall, check

guide=json.loads((root/'Places.json').read_text(encoding='utf8'))
places=guide['places']
def xy(n):
    return (round((n.lon-80.2)*108484,2),round((n.lat-13)*110631,2))

def flattened(p):
    return [round(v,2) for pt in p for v in pt]

def surface(poly):
    pts=s.get_coordinates(s.orient_polygons(poly))[:-1]
    return dict(points=flattened(pts),indices=ear.triangulate_float64(pts,np.array([len(pts)],'uint32')).tolist())

sources={p['source'] for p in places}
stations=set()
entrances=[]
paths=[]
terminals=[]
fp=osmium.FileProcessor('.local/tn.osm.pbf').with_locations().with_filter(osmium.filter.KeyFilter('aeroway','railway'))
for o in fp:
    if o.is_node():
        key='n'+str(o.id)
        if key in sources and o.tags.get('railway') in ('station','halt') and not o.tags.get('construction'):
            stations.add(key)
        if o.tags.get('railway')=='subway_entrance' and o.location.valid():
            entrances.append(xy(o.location))
    if not o.is_way() or not o.tags.get('aeroway') or len(o.nodes)<2:continue
    if not o.nodes[0].location.valid():continue
    if not 80.145<o.nodes[0].lon<80.19 or not 12.97<o.nodes[0].lat<13.016:continue
    points=[xy(n) for n in o.nodes if n.location.valid()]
    use=o.tags['aeroway']
    if use=='terminal' and o.id in (158081441,158081445,1061239870):
        poly=s.Polygon(points)
        terminals.append((poly,dict(number={158081441:4,158081445:1,1061239870:2}[o.id],source='w'+str(o.id),
                        x=round(poly.centroid.x,2),z=round(poly.centroid.y,2),**surface(poly))))
    if use in ('runway','taxiway'):
        paths.append(dict(width=45 if use=='runway' else 19,points=flattened(points)))
assert len(terminals)==3
print('Airport',len(terminals),'terminals,',len(paths),'runway and taxiway ways')
airport=s.union_all([p for p,t in terminals])
rail={14:[],15:[]}
remove=[]
for off,k,h,pts in records():
    if k in rail:rail[k].append(s.LineString(pts))
    elif (k<5 or k>=30) and -4750<pts[0,0]<-3150 and -2400<pts[0,1]<-1360:
        if k<5:
            b=s.Polygon(pts)
            if b.intersection(airport).area>b.area*.4:remove.append(off)
        elif airport.contains(s.Point(pts[0])):remove.append(off)
tracks={k:s.STRtree(v) for k,v in rail.items()}
obstacles,_,filler,_=barriers(guide)
reserved=s.STRtree(filler)
# Additional district roofs also take precedence over new entrance kiosks.
district=[]
with (root/'Districts.bin').open('rb') as f:
    f.seek(8)
    def count():return struct.unpack('<i',f.read(4))[0]
    f.seek(count()*4,1)
    for _ in range(count()):
        x,z,size,n,m=struct.unpack('<iiiHH',f.read(16))
        for i in range(n):
            _,v,t=struct.unpack('<HBB',f.read(4))
            district.append(s.Polygon(np.frombuffer(f.read(v*8),'<f4').reshape(-1,2)))
            f.seek(t,1)
        district.extend(s.points(np.frombuffer(f.read(m*8),'<f4').reshape(-1,2)))
built=s.STRtree(district)
entries=s.STRtree(s.points(entrances))
sites=[]
used=[]
for i,p in enumerate(places):
    metro=p['group']=='Metro' or i in (9,17)
    if not (metro or p['group']=='Railway' or p['model'] in ('Central','Egmore','Royapuram')
            or p['group']=='Station' and p['source'] in stations):continue
    at=s.Point(p['x'],p['z'])
    if any(other==metro and at.distance(q)<65 for other,q in used):continue
    tree=tracks[14 if metro else 15]
    line=tree.geometries[tree.nearest(at)]
    nearest=line.interpolate(line.project(at))
    elevated=metro and at.distance(nearest)<42
    if not metro and at.distance(nearest)>55:continue
    if not metro and p['name'] in ('Puzhudivakkam','Adambakkam'):continue
    used.append((metro,at))
    # Use mapped entrance nodes where possible, then seek a clear roadside opening.
    ref=s.Point(p['sx'],p['sz'])
    origin=ref
    if metro and len(entrances):
        gate=entries.geometries[entries.nearest(at)]
        if gate.distance(at)<160:origin=gate
    path=line.project(at)
    u,v=line.interpolate(max(0,path-15)),line.interpolate(min(line.length,path+15))
    angle=math.degrees(math.atan2(v.x-u.x,v.y-u.y))
    if not elevated and metro:angle=p['angle']
    candidates=[origin]
    for r in range(4,61,2):
        for k in range(24):
            a=math.radians(15*k+angle)
            candidates.append(s.Point(origin.x+r*math.cos(a),origin.y-r*math.sin(a)))
    ok=np.ones(len(candidates),dtype=bool)
    for index in (obstacles,reserved,built):
        ok[index.query(candidates,predicate='dwithin',distance=4.35)[0]]=False
    ix=np.flatnonzero(ok)
    entry=candidates[ix[0]] if len(ix) else ref
    if metro and not elevated:nearest=at
    sites.append(dict(index=i,mode=2 if elevated else 1 if metro else 0,
        x=round(nearest.x,2),z=round(nearest.y,2),angle=round(angle,2),
        ex=round(entry.x,2),ez=round(entry.y,2),kiosk=bool(len(ix)),gap=round(at.distance(nearest),1)))
# Long platform roofs are tagged as buildings in the extract. An extrusion
# turns these canopies into solid walls that swallow the platform and train.
spans=[]
for v in sites:
    if v['mode']==1:continue
    half,run=(9.6,55) if v['mode']==2 else (7.4,45)
    zone=affinity.rotate(s.box(-half,-run,half,run),-v['angle'])
    spans.append(affinity.translate(zone,v['x'],v['z']))
span_index=s.STRtree(spans)
for off,k,h,pts in records():
    if k>=5:continue
    footprint=s.Polygon(pts)
    for i in span_index.query(footprint,predicate='intersects'):
        span=spans[i]
        overlap=footprint.intersection(span).area
        if k==4 or overlap>footprint.area*.25 or (overlap>45 and footprint.length>100 and footprint.area<footprint.length*5):
            remove.append(off)
            break
remove=sorted(set(remove))
for _, hall in terminals:
    fit_hall(hall)
check([hall for _, hall in terminals])
print(Counter(v['mode'] for v in sites),sum(v['kiosk'] for v in sites),'entrances',len(remove),'replacements')
(root/'Hubs.json').write_text(json.dumps(dict(sites=sites,air=[t for p,t in terminals],paths=paths,remove=remove),
    separators=(',',':')),encoding='utf8')
