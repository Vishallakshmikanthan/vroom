"""Reconcile mapped and infill geometry before streaming. Coordinates in metres."""
import struct, math, random, collections
from pathlib import Path
import shapely as s
from shapely import affinity
import numpy as np
import mapbox_earcut as ear
import json

root=Path("VroomUnity/Assets/StreamingAssets/Chennai")
cache=Path(".local")
raw=cache/"World-raw.bin"
out=collections.defaultdict(bytearray)
bld=[];lines=[];trees=[];water=[];streets=[]
rng=random.Random(932)
def key(x,z):return math.floor(x/256),math.floor(z/256)
def emit(p,k,h,pts,idx=()):
    b=out[p]
    b.extend(struct.pack('<BfHH',k,h,len(pts),len(idx)))
    b.extend(np.asarray(pts,dtype='<f4').tobytes())
    if len(idx):b.extend(np.asarray(idx,dtype='<u2').tobytes())
with raw.open('rb') as f:
    bounds=f.read(16)
    for _ in range(struct.unpack('<I',f.read(4))[0]):
        i,j,size=struct.unpack('<iiI',f.read(12))
        data=f.read(size);a=0
        while a<size:
            beg=a
            k,h,n,m=struct.unpack_from('<BfHH',data,a);a+=9
            pts=np.frombuffer(data,dtype='<f4',offset=a,count=2*n).reshape(-1,2)
            a+=8*n+2*m
            if k<=4:
                count=struct.unpack_from('<H',data,a-2*m)[0]
                if count>=3:bld.append((k,h,s.Polygon(pts[:count])))
                continue
            out[(i,j)].extend(data[beg:a])
            if k in (5,6,8):water.append(s.Polygon(pts))
            if k in range(10,17):
                for (x,y),(u,v) in zip(pts.tolist(),pts.tolist()[1:]):
                    d=math.hypot(u-x,v-y)
                    if d<.04:continue
                    dx=(u-x)/d;dy=(v-y)/d
                    pad=min(h*.4,d*.32) if k<14 else .32
                    r=h*.5 if k<14 else (3.4 if k==15 else 2.75 if k==14 else min(60,h*.5))
                    lines.append((x-pad*dx,y-pad*dy,u+pad*dx,v+pad*dy,r,k))
                    if k in (11,12,13) and d>7:
                        for at in np.arange(rng.uniform(4,12),d,17 if k>11 else 24):
                            side=rng.choice([-1,1])
                            dis=(r+2.7)*side
                            trees.append((x+dx*at+dy*dis,y+dy*at-dx*dis,dx,dy,side,k))
    tail=f.read()
print('Corridors',len(lines),'buildings',len(bld),'candidate trees',len(trees),flush=True)
# Match the road mesh's end caps as well as rail ballast and train widths.
a=np.array(lines)
q=a[:,2:4]-a[:,:2];q/=np.linalg.norm(q,axis=1)[:,None]
r=q[:,::-1]*np.array([1,-1])*a[:,4:5]
reserves=s.polygons(np.stack([a[:,:2]+r,a[:,2:4]+r,a[:,2:4]-r,a[:,:2]-r],axis=1))
rail=a[:,5]>=14
del q,r,a,lines
hero=[]
for p,(w,depth) in zip(json.loads((root/'Places.json').read_text(encoding='utf8'))['places'],[(121,29),(25,16),(13,7),(89,44),(22,62),(19,11)]):
    x,z=p['x'],p['z']
    hero.append(affinity.rotate(s.box(x-w/2,z-depth/2,x+w/2,z+depth/2),-p['yaw']))
obstacles=s.STRtree([*reserves,*hero])
# Higher priority for individually named and historic buildings. Keep a clear
# band around final footprints for cornices, shutters, signboards and balconies.
bld.sort(key=lambda v:({3:0,2:1,1:2,4:3}[v[0]],v[2].area))
polys=np.asarray([p for _,_,p in bld])
invalid=~s.is_valid(polys)
polys[invalid]=s.make_valid(polys[invalid])
lookup=s.STRtree(polys)
solid=[None]*len(bld)
def parts(p):
    if p.geom_type=='Polygon':yield p
    elif hasattr(p,'geoms'):
        for part in p.geoms:yield from parts(part)
counts=collections.Counter()
# Use vector queries to avoid repeated Python spatial lookups.
def pairs(index,items,dist):
    result=collections.defaultdict(list)
    for k,j in zip(*index.query(items,predicate='dwithin',distance=dist)):
        result[k].append(j)
    return result
roadHits=pairs(obstacles,polys,1.12)
contacts=pairs(lookup,polys,.01)
print('Checking',len(roadHits),'footprints near rights of way',flush=True)
for i,(k,h,_) in enumerate(bld):
    p=polys[i]
    near=roadHits.get(i)
    if near:
        if k==4:continue
        cut=s.union_all(obstacles.geometries[near])
        if p.intersects(cut):
            counts['road or rail']+=1
            p=p.difference(cut)
    for j in contacts.get(i,()):
        if j>=i or solid[j] is None:continue
        if p.intersects(solid[j]):
            counts['shared or overlapping boundary']+=1
            p=p.difference(solid[j])
    solid[i]=p
    for part in parts(p.buffer(-.65,join_style='bevel')):
        if part.area<9:continue
        part=s.orient_polygons(part.simplify(.035))
        pts=[];ends=[]
        for ring in [part.exterior,*part.interiors]:
            pts.extend(list(ring.coords)[:-1]);ends.append(len(pts))
        idx=ear.triangulate_float64(np.asarray(pts),np.asarray(ends,dtype='uint32'))
        if not len(idx):continue
        emit(key(*part.centroid.coords[0]),k,h,pts,np.concatenate(([ends[0]],idx)))
        counts['infill' if k==4 else 'mapped']+=1
    if i%75000==0:print('Footprints processed',i,flush=True)
# Choose the same coordinates for the planter, trunk and lamp. Never plant a
# second random point in Unity. Reserve clearances across tile edges.
T=np.array(trees)
points=s.points(T[:,:2])
valid=np.ones(len(points),dtype=bool)
for index,dist in ((obstacles,1.85),(lookup,1.85),(s.STRtree(water),1.7)):
    valid[index.query(points,predicate='dwithin',distance=dist)[0]]=False
buckets=collections.defaultdict(list)
for ok,(x,z,dx,dz,sign,k) in zip(valid,trees):
    if not ok:continue
    i,j=math.floor(x/9),math.floor(z/9)
    if any(math.hypot(x-u,z-v)<8 for di in (-1,0,1) for dj in (-1,0,1) for u,v in buckets.get((i+di,j+dj),())):continue
    buckets[i,j].append((x,z))
    kind=rng.choice([30,30,30,31,32] if k>11 else [30,30,30,31])
    emit(key(x,z),kind,rng.uniform(7,12),[(x,z),(dx*sign,dz*sign)])
    counts['lamp' if kind==32 else 'tree']+=1
print(counts,flush=True)
with (root/'World.bin').open('wb') as f:
    f.write(bounds);f.write(struct.pack('<i',len(out)))
    for (i,j),data in out.items():
        f.write(struct.pack('<iiI',i,j,len(data)));f.write(data)
    f.write(tail)
