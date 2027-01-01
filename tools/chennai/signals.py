"""Compile OSM signal locations and selected large junctions for the Chennai player."""
import collections
import json
import math
import struct
from pathlib import Path

ROOT = Path("VroomUnity/Assets/StreamingAssets/Chennai")
lights = {}
with Path(".local/chennai.ndjson").open(encoding="utf8") as source:
    for line in source:
        if not line.startswith('["n"') or 'traffic_signals' not in line:
            continue
        _, oid, tags, (lon, lat) = json.loads(line)
        if tags.get("highway") == "traffic_signals":
            lights[round((lon-80.2)*108484, 2), round((lat-13)*110631, 2)] = oid

def node(p):
    return round(p[0]*10), round(p[1]*10)

with (ROOT/"Junctions.bin").open("rb") as data:
    data.read(4)
    junctions = {(x,z):(r,count) for x,z,r,count in struct.iter_unpack("<iifB",data.read())}
with (ROOT/"Decks.bin").open("rb") as data:
    data.read(4)
    raised = {node(p) for x,z,h,u,v,y,w,col in struct.iter_unpack("<7fB",data.read())
              for p in ((x,z,h),(u,v,y)) if p[2] > .25}

# Match the rendered road samples and directions, including tile boundaries.
arms = collections.defaultdict(dict)
with (ROOT/"World.bin").open("rb") as data:
    data.seek(16)
    for _ in range(struct.unpack("<I",data.read(4))[0]):
        tx,tz,size = struct.unpack("<iiI",data.read(12))
        buf = data.read(size)
        offset = 0
        while offset < size:
            kind,width,n,m = struct.unpack_from("<BfHH",buf,offset)
            start = offset+9
            offset = start+n*8+m*2
            if kind not in (11,12,13):
                continue
            points = list(struct.iter_unpack("<ff",buf[start:start+n*8]))
            for i,pt in enumerate(points):
                p = round(pt[0],2),round(pt[1],2)
                radius,count = junctions.get(node(pt),(0,0))
                if node(pt) in raised or (p not in lights and (radius<3.5 or count<3)):
                    continue
                for j in (i-1,i+1):
                    if 0<=j<n and (kind!=12 or j<i):
                        q=points[j]
                        length=math.dist(pt,q)
                        if length>.1:
                            arms[p][q]=(kind,round(width+.64,2),length)

sites=[]
for p,roads in sorted(arms.items(),key=lambda entry:(entry[0] not in lights,entry[0])):
    radius,count=junctions.get(node(p),(0,0))
    real=p in lights
    if not real:
        # Restrict inferred control to open major-road intersections.
        if count<4 or sum(k>=12 for k,w,d in roads.values())<2:
            continue
        if any(math.dist(p,q)<125 for q,*_ in sites):
            continue
    approaches=[]
    for q,(kind,width,length) in roads.items():
        if width<3.4:
            continue
        centre=round(radius+2.80,2) if count>=3 else 0
        # A short link between carriageways is inside the junction box.
        # Its stop line belongs on the outside approach.
        far,branches=junctions.get(node(q),(0,0))
        end=tuple(round(v,2) for v in q)
        if length<centre+4.6 or (branches>=3 and length<centre+far+7.0) or (end in lights and length<43):
            continue
        angle=round(math.degrees(math.atan2(q[0]-p[0],q[1]-p[1])),2)
        approaches.append(dict(x=p[0],z=p[1],yaw=angle,width=width,cross=centre,one=kind==12))
    if not approaches or (not real and len(approaches)<3):
        continue
    sites.append((p,lights.get(p,""),approaches))

# Multiple OSM nodes often represent one divided intersection. Synchronise
# both carriageways, opposite approaches and all pedestrian clearance times.
groups=[]
for p,oid,approaches in sites:
    nearby=[g for g in groups if math.dist(g[0],p)<43]
    if not nearby:
        nearby=[[p,[]]]
        groups.extend(nearby)
    nearby[0][1].extend(approaches)
    for arm in approaches:
        arm['source']=oid
compiled=[]
for p,group in groups:
    primary=max(group,key=lambda a:a['width'])['yaw']
    phase=round((p[0]*.471+p[1]*.692)%53,2)
    for arm in group:
        arm['secondary']=abs(math.cos(math.radians(arm['yaw']-primary)))<.69
    two=any(a['secondary'] for a in group)
    walk=max(11,math.ceil((max(a['width'] for a in group)+1.5)/1.42)+2)
    for arm in group:
        arm.update(phase=phase,two=two,walk=walk)
        compiled.append(arm)
assert len(compiled)>300
assert all(0<a['width']<=22 and 10<a['walk']<=20 for a in compiled)
print(len(groups),'controllers,',len(sites),'sites,',sum(bool(o) for _,o,_ in sites),'mapped sites,',len(compiled),'approaches')
print('central',min(compiled,key=lambda a:math.dist((a['x'],a['z']),(8030,9130)) if a['two'] and a['cross'] else 1e6))
(ROOT/'Signals.json').write_text(json.dumps(dict(arms=compiled),separators=(',',':')),encoding='utf8')
