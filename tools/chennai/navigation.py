"""Build the motor graph by OSM node identity, including ramps and roundabouts."""
from pathlib import Path
import math,struct,osmium
import numpy as np
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components
names={};nodes={};edges={};coords=[]
# Simulated campus drives. Keep public navigation and AI traffic separate
# from private service roads. These lanes are for in-game exploration only.
sairam={385417121,385417122,740102480,740102494,740102495,740102500,
        740102507,740102510,740102511,740102515,740102518,740102519,
        *range(740102522,740102533),740102534,740102538,740102539,
        740102540,*range(740105149,740105156),740146565,740151026}
# Relative speeds for the game, not posted speed limits.
speeds=dict(motorway=72,trunk=60,primary=48,secondary=42,tertiary=36,residential=25,unclassified=28,service=15,living_street=12)
def put(id,p):
    if id not in nodes:
        nodes[id]=len(coords)
        coords.append(p)
    return nodes[id]
src=osmium.FileProcessor('.local/tn.osm.pbf').with_locations().with_filter(osmium.filter.KeyFilter('highway'))
for way in src:
    if not way.is_way():continue
    t=way.tags
    kind=t.get('highway','')
    hw=kind.removesuffix('_link')
    if hw not in speeds or t.get('tunnel')=='yes' or t.get('area')=='yes':continue
    access=t.get('motorcar',t.get('motor_vehicle',t.get('vehicle',t.get('access','yes'))))
    campus=hw=='service' and way.id in sairam and access=='private'
    if not campus and access in ('no','private','agricultural','forestry','emergency'):continue
    if not way.nodes[0].location.valid() or not (79.985<way.nodes[0].lon<80.365 and 12.815<way.nodes[0].lat<13.26):continue
    label=t.get('name:en',t.get('name',''))
    if campus:label='Sai Leo Nagar (campus drive)'
    name=names.setdefault(label if label.isascii() else '',len(names))
    rule=t.get('oneway:motor_vehicle',t.get('oneway'))
    one=rule in ('yes','1','-1','true') or (rule is None and (hw=='motorway' or t.get('junction')=='roundabout'))
    speed=min(speeds[hw],32 if kind.endswith('_link') else 72)
    if t.get('maxspeed','').isdigit():speed=max(8,min(speed,int(t.get('maxspeed'))))
    factor=72/(12 if campus else speed)
    prev=None
    for r in way.nodes:
        if not r.location.valid() or not (80.0293<r.lon<80.3497 and 12.8553<r.lat<13.2307):
            prev=None;continue
        p=round((r.lon-80.2)*108484,2),round((r.lat-13)*110631,2)
        cur=put(r.ref,p)
        if prev is not None and prev!=cur:
            x,z=coords[prev];n=math.ceil(math.dist(p,(x,z))/20)
            for k in range(1,n+1):
                end=cur if k==n else put(-len(coords)-1,(x+(p[0]-x)*k/n,z+(p[1]-z)*k/n))
                if rule!='-1':edges[prev,end]=(name,factor)
                if rule=='-1' or not one:edges[end,prev]=(name,factor)
                prev=end
        prev=cur
# A short, game-only driveway across the gap between the end of way
# 30066181 and the Sairam service lane (740102480). The street renderer
# supplies the same paving. Keep the internal one-way rules intact.
gate=nodes[1185598078]
drive=min((i for i,p in enumerate(coords) if abs(p[0]+15831)<3 and abs(p[1]+4433.2)<2),
          key=lambda i:math.dist(coords[gate],coords[i]))
assert 14<math.dist(coords[gate],coords[drive])<19, (coords[gate],coords[drive])
print('Sairam driveway',coords[gate],coords[drive])
edges[gate,drive]=edges[drive,gate]=(names.setdefault('Sai Leo Nagar',len(names)),72/12)
i,j=np.array(list(edges),dtype=np.int32).T
graph=csr_matrix((np.ones(len(edges)),(i,j)),shape=(len(nodes),len(nodes)))
_,comp=connected_components(graph,directed=True,connection='strong')
connected=comp==np.argmax(np.bincount(comp))
number=connected.cumsum()-1
pts=np.array(coords)[connected]
data=[(int(number[i]),int(number[j]),n,cost) for (i,j),(n,cost) in edges.items() if connected[i] and connected[j]]
data.sort()
counts=np.bincount([i for i,j,n,c in data],minlength=len(pts))
print(len(pts),len(data),len(names))
with open('VroomUnity/Assets/StreamingAssets/Chennai/Routes.bin','wb') as f:
    f.write(struct.pack('<iii',len(pts),len(data),len(names)))
    for name in names:
        b=name.encode();f.write(struct.pack('<i',len(b)));f.write(b)
    f.write(pts.astype('<f4').tobytes());f.write(counts.astype('<i4').tobytes())
    for i,j,n,c in data:f.write(struct.pack('<iif',j,n,c))
