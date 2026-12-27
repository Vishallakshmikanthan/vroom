"""Clip pedestrian paving and seating to unoccupied strips along Sir Thyagaraya Road."""
import json
from pathlib import Path
import numpy as np
import shapely as s
import mapbox_earcut as ear
from heights import records,root

lines=[]
for raw in Path('.local/chennai.ndjson').open(encoding='utf8'):
    if 'Sir Thyagaraya Road' not in raw:continue
    _,_,tags,pts=json.loads(raw)
    if tags.get('highway')!='secondary':continue
    line=s.LineString([((x-80.2)*108484,(z-13)*110631) for x,z in pts])
    if line.bounds[0]<4490:lines.append(line)
area=s.box(3688,4430,4490,4610)
walk=s.intersection(area,s.union_all(lines).buffer(11,quad_segs=3))
keep=[];trees=[]
for _,k,h,p in records():
    x,z=p[0]
    if not (3200<x<4980 and 4000<z<5050):continue
    if k<5:keep.append(s.Polygon(p).buffer(.16,quad_segs=1))
    elif k>=30:trees.append(s.Point(p[0]))
    elif 11<=k<=15:keep.append(s.LineString(p).buffer(h/2+.1,quad_segs=4))
walk=walk.difference(s.union_all(keep)).simplify(.14)
spots=[]
for path in lines:
    for m in np.arange(9,path.length,19):
        p=path.interpolate(m);a=path.interpolate(m-2)
        dx=(p.x-a.x)/2;dz=(p.y-a.y)/2
        for side in (-1,1):
            q=s.Point(p.x+side*8.1*dz,p.y-side*8.1*dx)
            if not walk.contains(q.buffer(1.62)):continue
            if any(q.distance(t)<2 for t in trees) or any(q.distance(t)<12 for t in spots):continue
            spots.append(q)
out=[]
for part in s.get_parts(walk):
    if part.area<2:continue
    part=s.orient_polygons(part)
    rings=[s.get_coordinates(r)[:-1] for r in s.get_rings(part)]
    ends=np.cumsum([len(r) for r in rings],dtype='uint32')
    coords=np.vstack(rings)
    out.append(dict(points=coords.round(3).flatten().tolist(),indices=ear.triangulate_float64(coords,ends).tolist()))
benches=[]
for p in spots:
    l=min(lines,key=lambda r:r.distance(p))
    near=l.interpolate(l.project(p))
    benches.extend(round(v,3) for v in [p.x,p.y,near.x-p.x,near.y-p.y])
print(len(out),'paved sections',len(spots),'benches')
(root/'Plaza.json').write_text(json.dumps(dict(slabs=out,benches=benches),separators=(',',':')))
