"""Compile georeferenced city tiles and a directory. Run from repository root."""
from pathlib import Path
import collections, math, re, json, struct, random, csv
import shapely as S
import numpy as np
import mapbox_earcut as ear
from PIL import Image,ImageDraw
from shapely import affinity
from math import floor,hypot
out=Path('VroomUnity/Assets/StreamingAssets/Chennai')
out.mkdir(parents=True,exist_ok=True)
tiles=collections.defaultdict(bytearray)
stats=collections.Counter()
X,Z=108484,110631
def point(lon,lat):return (round((lon-80.2)*X,2),round((lat-13)*Z,2))
x0,z0=point(80.029,12.855)
x1,z1=point(80.35,13.231)
bounds=S.box(x0,z0,x1,z1)
def valid(x,z):return x0<x<x1 and z0<z<z1
def tile(x,z):return (floor(x/256),floor(z/256))
def put(t,k,h,pts,idx=()):
    # Positive codes < 10 are extruded or flat polygons. Lines use the same XY format.
    b=tiles[t];b.extend(struct.pack('<BfHH',k,h,len(pts),len(idx)))
    b.extend(np.asarray(pts,dtype='<f4').tobytes())
    if len(idx):b.extend(np.asarray(idx,dtype='<u2').tobytes())
    stats[k]+=1
def polygon(p,k,h):
    if p.is_empty or p.area<1:return
    if p.geom_type!='Polygon':
        for sub in getattr(p,'geoms',[]):polygon(sub,k,h)
        return
    p=S.orient_polygons(p)
    pts=[];ends=[]
    for r in [p.exterior,*p.interiors]:
        pts.extend(list(r.coords)[:-1]);ends.append(len(pts))
    if len(pts)<3:return
    idx=ear.triangulate_float64(np.asarray(pts),np.asarray(ends,dtype='uint32'))
    if k<5:
        # Keep the exterior vertex count before the triangle list for walls.
        idx=np.concatenate(([ends[0]],idx))
    put(tile(*p.centroid.coords[0]),k,h,pts,idx)
def surface(p,k):
    if not p.is_valid:p=S.make_valid(p)
    a,b,c,d=p.bounds
    for i in range(floor(max(a,x0)/256),floor(min(c,x1)/256)+1):
        for j in range(floor(max(b,z0)/256),floor(min(d,z1)/256)+1):
            polygon(p.intersection(S.box(i*256,j*256,i*256+256,j*256+256)),k,0)
def number(s,fallback):
    try:return float(str(s).split(' ')[0])
    except ValueError:return fallback
roads=[];coast=[];terrain=[];blocks=[];places={};metro=[];streetnames=[]
widths=dict(motorway=11,trunk=10,primary=9,secondary=8,tertiary=7,residential=5.4,unclassified=5.6,service=4,living_street=4.5,pedestrian=3,footway=1.65,path=1.3,cycleway=2.5)
skip={'r60184','w379696345','w1115403900','w1552618806','w214739119','w1228658189','w1229031166'}
rng=random.Random(27)
def line(pts,k,w):
    seg=[pts[0]]
    for a,b in zip(pts,pts[1:]):
        d=math.dist(a,b)
        if d<.1:continue
        n=math.ceil(d/115)
        for j in range(1,n+1):
            p=(a[0]+(b[0]-a[0])*j/n,a[1]+(b[1]-a[1])*j/n)
            seg.append(p)
            if tile(*p)!=tile(*seg[0]):
                put(tile(*seg[0]),k,w,seg);seg=[p]
    if len(seg)>1:put(tile(*seg[0]),k,w,seg)
for k,id,t,g in map(json.loads,open('.local/chennai.ndjson',encoding='utf8')):
    name=t.get('name:en',t.get('name','')).strip()
    if k=='n':x,z=point(*g)
    elif k=='w':
        pts=[point(*v) for v in g]
        if t.get('natural')=='coastline':
            coast.append(S.LineString(pts));continue
        if not any(valid(*v) for v in pts):continue
        hw=t.get('highway','').removesuffix('_link')
        if hw in widths and t.get('tunnel')!='yes':
            one=t.get('oneway') in ('1','yes','-1')
            w=number(t.get('width'),number(t.get('lanes'),0)*3.28 or widths[hw]*(.76 if one and widths[hw]>=7 else 1))
            w=max(1.2,min(21,w))
            code=10 if widths[hw]<4 else 11 if widths[hw]<7 else 12 if one else 13
            if t.get('oneway')=='-1':pts.reverse()
            line(pts,code,w)
            roads.append((pts,code,w,name))
        elif t.get('railway')=='subway' and (t.get('bridge') in ('yes','viaduct') or number(t.get('layer'),0)>0) and t.get('tunnel')!='yes':
            metro.append(S.LineString(pts));line(pts,14,3.7)
        elif t.get('railway')=='rail' and t.get('tunnel')!='yes':line(pts,15,2.4)
        elif t.get('waterway') in ('river','canal','stream') and not t.get('tunnel'):
            line(pts,16,number(t.get('width'),6 if t['waterway']!='river' else 24))
        if not t.get('historic'):continue
        x,z=pts[len(pts)//2]
    else:
        for group in g:
            ring=[point(*v) for v in group[0]]
            if len(ring)<4:continue
            if not valid(*ring[0]) and not any(valid(*v) for v in ring):continue
            p=S.Polygon(ring,[[point(*v) for v in r] for r in group[1:] if len(r)>=4])
            x,z=p.centroid.coords[0]
            nat=t.get('natural');land=t.get('landuse')
            code=5 if nat=='water' or t.get('waterway')=='riverbank' or land in ('reservoir','basin') else 6 if nat=='beach' else 7 if t.get('leisure') in ('garden','park','nature_reserve','golf_course','pitch') or land in ('forest','grass','meadow','recreation_ground') or nat in ('wood','scrub','grassland','wetland') else 0
            if code:
                terrain.append((p,code));surface(p,code)
            b=t.get('building')
            if not b or b in ('no','roof','carport','shed') or id in skip or p.area<12 or not valid(x,z):continue
            retail=t.get('shop')=='mall' or b in ('commercial','office','retail','hotel')
            h=number(t.get('height'),number(t.get('building:levels'),0)*3.4)
            if not h:h=18 if t.get('shop')=='mall' else 3.35*rng.choice([2,3,4,4,5] if p.area>470 else [1,1,2,2,2,3])
            code=2 if retail else 3 if 'historic' in t else 1
            polygon(p,code,min(180,max(3,h)));blocks.append(p)
    if valid(x,z) and (name or 'historic' in t):
        places[id]=(name,t,x,z)

shore=S.line_merge(S.MultiLineString(coast))
assert shore.geom_type=='LineString'
ocean=S.Polygon([*shore.coords,(x1+5000,shore.coords[-1][1]),(x1+5000,shore.coords[0][1])])
surface(ocean,8);terrain.append((ocean,8))
for a in [(80.1150525,12.9245279),(80.2682259,12.9996907)]:
    p=S.Point(point(*a));print('Distance to coast',a,p.distance(shore))
    assert not p.within(ocean)
    assert (p.distance(shore)>14000 if a[0]<80.2 else p.distance(shore)<1000)
print('Geometry',stats,flush=True)
# Merge elevated track sections for continuous animated consists.
trains=[]
for track in S.get_parts(S.line_merge(S.MultiLineString(metro))):
    if track.length>90:trains.append(list(track.coords))
print('Elevated',len(trains),sum(S.LineString(a).length for a in trains))
# Only use interpolated frontages on sparse major corridors, behind the road reserve.
roadindex=S.STRtree([S.LineString(pts) for pts,c,w,n in roads if c>10])
solid=S.STRtree(blocks+[p for p,k in terrain])
# Keep speculative development out of the surveyed landmark grounds.
protected=[(*point(x,z),r) for x,z,r in [
    (80.277799,13.033606,90),(80.27547,13.08242,95),(80.271579,13.081893,80),
    (80.270287,13.033596,64),(80.27942,13.039699,60),(80.272115,12.999425,125)]]
fill=collections.defaultdict(list)
for pts,c,w,n in roads:
    if c<12:continue
    path=S.LineString(pts)
    for d in np.arange(13,path.length,22):
        p=path.interpolate(d)
        q=path.interpolate(d-3)
        a=math.atan2(p.y-q.y,p.x-q.x)
        for sign in (-1,1):
            off=sign*(w/2+13)
            x=p.x-math.sin(a)*off;z=p.y+math.cos(a)*off
            if not valid(x,z):continue
            if any(hypot(x-u,z-v)<r for u,v,r in protected):continue
            mid=S.Point(x,z)
            if len(solid.query(mid,predicate='dwithin',distance=19)) or len(roadindex.query(mid,predicate='dwithin',distance=12)):continue
            key=(floor(x/25),floor(z/25))
            if any(hypot(x-u,z-v)<21 for i in (-1,0,1) for j in (-1,0,1) for u,v in fill.get((key[0]+i,key[1]+j),())):continue
            poly=affinity.rotate(S.box(x-8,z-6,x+8,z+6),a,use_radians=True)
            polygon(poly,4,rng.choice([6.7,10,13.4]));fill[key].append((x,z))
print('Tiles',len(tiles),stats,flush=True)
with Path('.local/World-raw.bin').open('wb') as f:
    f.write(struct.pack('<4fI',x0,z0,x1,z1,len(tiles)))
    for (i,j),data in tiles.items():
        f.write(struct.pack('<iiI',i,j,len(data)));f.write(data)
    f.write(struct.pack('<I',len(trains)))
    for a in trains:f.write(struct.pack('<I',len(a)));f.write(np.asarray(a,dtype='<f4').tobytes())

import pickle
with open('.local/geo.pkl','wb') as f:pickle.dump((roads,terrain,places,metro,blocks),f)
