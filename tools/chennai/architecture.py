"""Bind Blender exteriors to the atlas without changing existing destination indices.
Run after atlas, clearance, navigation and the Blender export. All distances in metres.
"""
import csv, json, math, struct
from pathlib import Path
import numpy as np
import shapely as S
from shapely import affinity, ops
from scipy.spatial import cKDTree

root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
sites=list(csv.DictReader(open('art/chennai-sites.csv',encoding='utf8')))
guide=json.loads((root/'Places.json').read_text(encoding='utf8'))
places=guide['places']
by_id={s['source']:s for s in places}
bases=json.loads(Path('.local/bases.json').read_text())
assert set(bases)=={'Gopuram'}|{s['model'] for s in sites}
assert len(set(s['source'] for s in sites))==len(sites)
# Route vertices already belong to the strongly connected driving component.
with (root/'Routes.bin').open('rb') as f:
    n,_,labels=struct.unpack('<iii',f.read(12))
    for _ in range(labels):f.seek(struct.unpack('<i',f.read(4))[0],1)
    points=np.fromfile(f,'<f4',count=2*n).reshape(n,2)
    counts=np.fromfile(f,'<i4',count=n)
    edges=np.fromfile(f,'<i4',count=3*int(counts.sum())).reshape(-1,3)
    starts=np.cumsum(counts)-counts
tree=cKDTree(points)
shapes=[]
for site in sites:
    key=site['source']
    if key not in by_id:
        assert site['title']
        places.append(dict(source=key))
        by_id[key]=places[-1]
    p=by_id[key]
    name=site['model']
    attrs={a:float(site[a]) for a in ['x','z','yaw','distance','height','side','aim']}
    p.update(attrs,group='Landmark',model=name,name=site['title'] or p['name'])
    # Concave hulls preserve the space between the wings of the High Court.
    if name=='Kilambakkam':
        hull=S.union_all([S.MultiPoint(part).convex_hull for part in bases[name]])
    elif name=='HighCourt':
        hull=S.concave_hull(S.MultiPoint(bases[name]),ratio=.26)
    else:hull=S.MultiPoint(bases[name]).convex_hull
    hull=affinity.translate(affinity.rotate(hull,-p['yaw'],origin=(0,0)),p['x'],p['z'])
    shapes.append(hull)
idx=S.STRtree(shapes)
# The bookshop's lettering faces Anna Salai. Reserve the central approach
# for the sign, leaving the other generated roadside trees in place.
books=next(s for s in sites if s['model']=='Books')
sign_view=affinity.translate(affinity.rotate(S.box(-4,-22,4,-7),-float(books['yaw']),origin=(0,0)),
                             float(books['x']),float(books['z']))
for site,hull in zip(sites,shapes):
    p=by_id[site['source']]
    for j in tree.query([p['x'],p['z']],k=512)[1]:
        pt=S.Point(points[j])
        if len(idx.query(pt,predicate='dwithin',distance=3.2)):continue
        dx,dz=points[edges[starts[j],0]]-points[j]
        p.update(sx=float(points[j,0]),sz=float(points[j,1]),angle=math.degrees(math.atan2(dx,dz)))
        break
    else:raise ValueError(site)
    assert len(idx.query(hull,predicate='intersects'))==1,site
# Keep tile files intact. Suppress the exact records covered by the custom
# meshes, including their original walls, shops, colliders, trees and lights.
blocked=[]
road=[[] for s in sites]
removed=[0]*len(sites)
with (root/'World.bin').open('rb') as f:
    f.seek(16)
    for _ in range(struct.unpack('<I',f.read(4))[0]):
        x,z,size=struct.unpack('<iiI',f.read(12))
        todo=idx.query(S.box(x*256-170,z*256-170,x*256+426,z*256+426))
        if len(todo)==0:
            f.seek(size,1)
            continue
        base=f.tell()
        data=f.read(size)
        a=0
        while a<size:
            start=a
            k,h,n,m=struct.unpack_from('<BfHH',data,a)
            xy=np.frombuffer(data,dtype='<f4',offset=a+9,count=2*n).reshape(-1,2)
            a+=9+8*n+2*m
            if k<5:
                end=struct.unpack_from('<H',data,a-2*m)[0]
                shape=S.Polygon(xy[:end]).buffer(0)
            elif k>=30:
                shape=S.Point(xy[0]).buffer(.89)
                if k in (30,31) and sign_view.intersects(shape):
                    blocked.append(base+start)
                    continue
            elif k in (11,12,13,15):
                line=S.LineString(xy)
                for i in idx.query(line,predicate='dwithin',distance=h/2+3):
                    gap=line.distance(shapes[i])-(3.4 if k==15 else h/2)
                    road[i].append((gap,k,tuple(round(v,1) for v in ops.nearest_points(line,shapes[i])[0].coords[0])))
                continue
            else:continue
            for i in idx.query(shape,predicate='dwithin',distance=.58):
                blocked.append(base+start)
                if k<5:removed[i]+=1
                break
for i,s in enumerate(sites):
    assert all(gap>=.5 for gap,_,_ in road[i]),(s['model'],min(road[i]))
    print(s['model'],removed[i],*[f'{k} gap {g:.1f} near {pt}' for k in (11,12,13,15)
        if (entry:=min((r for r in road[i] if r[1]==k),default=None))
        for g,_,pt in [entry]])
guide['replaced']=blocked
guide['worldBytes']=(root/'World.bin').stat().st_size
(root/'Places.json').write_text(json.dumps(guide,ensure_ascii=False,indent=1),encoding='utf8')
print('Replaced',len(blocked),'records including',sum(removed),'buildings')
