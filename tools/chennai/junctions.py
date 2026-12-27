"""Find joined approaches on final OSM polylines, including tile boundaries."""
import math,struct
from collections import defaultdict
from heights import records,root

arms=defaultdict(dict)
for _,kind,width,points in records():
    if kind not in (11,12,13):continue
    pts=[(round(x*10),round(z*10)) for x,z in points.tolist()]
    for a,b in zip(pts,pts[1:]):
        if a==b:continue
        for p,q in ((a,b),(b,a)):
            arms[p][q]=max(arms[p].get(q,0),width)
junctions=[]
for (x,z),links in arms.items():
    ordered=sorted(math.atan2(j-z,i-x) for i,j in links)
    size=len(links)
    if size<2:continue
    # Retain significant elbows where rectangular segment caps would leave wedges.
    if size==2 and math.cos(ordered[0]-ordered[1])<-.91:continue
    radius=min(max(links.values())*.5,10.5)
    junctions.append((x,z,radius,min(255,size)))
with (root/'Junctions.bin').open('wb') as f:
    f.write(struct.pack('<i',len(junctions)))
    for item in sorted(junctions):f.write(struct.pack('<iifB',*item))
print(len(junctions),'junctions and bends,',sum(n>=3 for _,_,_,n in junctions),'multi-arm nodes')
