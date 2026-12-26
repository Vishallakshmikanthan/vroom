"""Compile campus uses, rail shelters and planting in Chennai's open spaces."""
import csv, json, math, random, struct
from collections import Counter
from pathlib import Path

import numpy as np
import shapely as S
from shapely import affinity

root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
data=json.loads((root/'Places.json').read_text(encoding='utf8'))
pins=data['places']
skipped=set(data['replaced'])
rows=list(csv.DictReader(open('docs/Chennai-coverage.csv',encoding='utf-8-sig')))
entries=[e for b in json.load(open('chennai_all_zones.json',encoding='utf8'))['batches'] for e in b['entries']]
uses={}
for e,r in zip(entries,rows,strict=True):
    assert e['name']==r['Name']
    use={'schools':1,'colleges_and_universities':2,'buses_and_depots':4}.get(e['category'])
    if e['subcategory'] in ('hospital','health_centre'):use=3
    if e['subcategory'] in ('it_park','research_institute'):use=5
    if use and r['Source id']:uses[r['Source id']]=use
campus=[]
platforms=[]
gardens=[]
# Only use exact OSM area IDs. Do not associate arbitrary buildings with nearby pins.
for line in open('.local/chennai.ndjson',encoding='utf8'):
    if not line.startswith('["a"'):continue
    _,i,t,g=json.loads(line)
    ground=i in ('w24240071','w31726931','w31726933','w1080616303','w34326333','w209535268',
                 'w1510447381','w23895842','w1178009706','w33622823','w217662069','w211772507')
    if not (ground or i in uses or t.get('railway')=='platform'):continue
    for rings in g:
        rings=[[(108484*(x-80.2),110631*(z-13)) for x,z in ring] for ring in rings]
        p=S.Polygon(rings[0],rings[1:]).buffer(0)
        if p.is_empty or p.area<32:continue
        if not (-18550<p.centroid.x<16272 and -16040<p.centroid.y<25555):continue
        if ground:gardens.append(p)
        if i in uses:campus.append((i,p))
        if t.get('railway')=='platform':platforms.append((i,p))
campus_idx=S.STRtree([p for i,p in campus])
park_idx=S.STRtree(gardens)
# The bases compiled from Blender take precedence over the old generic extrusions.
obstacles=[]
bases=json.loads(Path('.local/bases.json').read_text())
for p in pins:
    name=p['model']
    if not name:continue
    if name=='Kilambakkam':shape=S.union_all([S.MultiPoint(part).convex_hull for part in bases[name]])
    elif name in bases:shape=S.MultiPoint(bases[name]).convex_hull
    else:
        w,d={'Central':(123,36),'Ripon':(90,51),'Light':(21,22),'Schmidt':(14,8),'Santhome':(32,69)}[name]
        shape=S.box(-w/2,-d/2,w/2,d/2)
    obstacles.append(affinity.translate(affinity.rotate(shape,-p['yaw'],origin=(0,0)),p['x'],p['z']))
sites=S.STRtree(obstacles)
# Leave sight lines towards each tour facade clear of new plantings.
for p in pins:
    if p.get('distance'):
        a=math.radians(p['yaw'])
        eye=(p['x']-math.sin(a)*p['distance']-math.cos(a)*p['side'],
             p['z']-math.cos(a)*p['distance']+math.sin(a)*p['side'])
        obstacles.append(S.LineString([(p['x'],p['z']),eye]).buffer(4))
for p in pins:
    if p['model'] in {'Santhome','Ripon','Guindy','Victory','Royapuram','Library','LawCollege','Tidel','Wallajah','RailHQ'}:
        gardens.append(S.Point(p['x'],p['z']).buffer(62 if p['model']!='Victory' else 21))
local=S.STRtree(gardens+[p for _,p in platforms])
tracks=[]
facades=[]
hits=Counter()
with (root/'World.bin').open('rb') as f:
    f.seek(16)
    for _ in range(struct.unpack('<I',f.read(4))[0]):
        x,z,size=struct.unpack('<iiI',f.read(12))
        bounds=S.box(x*256-150,z*256-150,x*256+406,z*256+406)
        around=bool(len(local.query(bounds)))
        if not around and not len(campus_idx.query(bounds)):
            f.seek(size,1)
            continue
        base=f.tell()
        b=f.read(size)
        a=0
        while a<size:
            record=base+a
            k,h,n,m=struct.unpack_from('<BfHH',b,a)
            pts=np.frombuffer(b,dtype='<f4',offset=a+9,count=2*n).reshape(-1,2)
            a+=9+n*8+m*2
            if record in skipped:continue
            if k<5:
                count=struct.unpack_from('<H',b,a-2*m)[0]
                poly=S.Polygon(pts[:count])
                at=poly.representative_point()
                if k==4 and (len(park_idx.query(at,predicate='within')) or len(sites.query(poly,predicate='dwithin',distance=24))):
                    skipped.add(record)
                    continue
                if around:obstacles.append(poly)
                for j in campus_idx.query(at,predicate='within'):
                    key,area=campus[j]
                    if k==4:
                        skipped.add(record)
                    elif poly.area>55 and area.covers(poly):
                        facades.append((record,uses[key]))
                        hits[key]+=1
                    break
            elif around:
                if k in (5,6,8):obstacles.append(S.Polygon(pts))
                if k>=30:obstacles.append(S.Point(pts[0]).buffer(3))
                if 10<=k<=16:
                    path=S.LineString(pts)
                    obstacles.append(path.buffer(max(h/2,2.2 if k==15 else 1)))
                    if k==15:tracks.append(path)
barriers=S.STRtree(obstacles)
rail=S.STRtree(tracks)
shelters=[]
for key,p in platforms:
    # Walk the long axis of the surveyed polygon. Only add full 10 m bays
    # inside the platform, beside a surface railway and clear of the train.
    a,b,c=list(p.minimum_rotated_rectangle.exterior.coords)[:3]
    if math.dist(a,b)<math.dist(b,c):a=c
    length=math.dist(a,b)
    angle=math.degrees(math.atan2(a[1]-b[1],a[0]-b[0]))
    cx,cz=p.minimum_rotated_rectangle.centroid.coords[0]
    axis=math.radians(angle)
    for j in range(-int(length/20),int(length/20)+1):
        x,z=cx+10*j*math.cos(axis),cz+10*j*math.sin(axis)
        box=affinity.rotate(S.box(x-5,z-1.64,x+5,z+1.64),angle)
        if not p.covers(box) or len(barriers.query(box,predicate='intersects')):continue
        if not len(rail.query(box,predicate='dwithin',distance=8)):continue
        shelters.append((x,z,-angle))
rng=random.Random(452)
planting=[]
taken=set()
for p in gardens:
    x0,z0,x1,z1=p.bounds
    for _ in range(int(p.area/137)):
        x,z=rng.uniform(x0,x1),rng.uniform(z0,z1)
        at=S.Point(x,z)
        cell=(math.floor(x/6),math.floor(z/6))
        if cell in taken or not p.contains(at) or len(barriers.query(at,predicate='dwithin',distance=3.6)):continue
        if any(math.dist((x,z),q[:2])<6.1 for q in planting):continue
        taken.add(cell)
        planting.append((x,z,rng.uniform(5.8,11.2)))
with (root/'Grounds.bin').open('wb') as f:
    for fmt,items in [('i',[(r,) for r in sorted(skipped-set(data['replaced']))]),('iB',facades),('fff',shelters),('fff',planting)]:
        f.write(struct.pack('<I',len(items)))
        for item in items:f.write(struct.pack('<'+fmt,*item))
print(len(facades),'building parts on',len(hits),'campuses,',len(shelters),'platform bays and',len(planting),'plantings')
print('Generated infill removed',len(skipped)-len(data['replaced']))

# Retain the original atlas results alongside later site identifications.
fallback={'Chennakesava Perumal and Chenna Mallikeswarar Temples':'w217849590',
          'Kalaignar Centenary Bus Terminus':'w1065815388'}
models={p['source']:p['model'] for p in pins if p['model']}
totals=Counter()
with open('docs/Chennai-structures.csv','w',newline='',encoding='utf-8-sig') as f:
    out=csv.writer(f,lineterminator='\n')
    out.writerow(['Zone','Name','Atlas match','Source id','Representation','Model','Styled building parts'])
    for r in rows:
        key=r['Source id'] or fallback.get(r['Name'],'')
        model=models.get(key,'')
        if model:
            status='Estimated temple site' if model=='TwinTemples' else 'Custom exterior'
        elif hits[key]:
            status='Shared campus facades'
        elif key:
            status='Base map or pin only'
        else:
            status=r['Match method']
        totals[status]+=1
        out.writerow([r['Zone'],r['Name'],r['Match method'],key,status,model,hits[key]])
print(totals)
