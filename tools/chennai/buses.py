"""Stitch continuous mapped MTC route segments, excluding gaps between members."""
import osmium,collections,json,math,struct
from pathlib import Path
routes={};ways={}
for r in osmium.FileProcessor('.local/tn.osm.pbf',osmium.osm.RELATION):
    if r.tags.get('route')=='bus' and 'Metropolitan Transport Corporation (Chennai)' in r.tags.get('operator',''):
        routes[r.id]=(r.tags.get('ref',''),['w'+str(m.ref) for m in r.members if m.type=='w' and not m.role.startswith('platform')])
wanted={w for name,ids in routes.values() for w in ids}
for k,id,t,g in map(json.loads,open('.local/chennai.ndjson',encoding='utf8')):
    if k=='w' and id in wanted and 'highway' in t:
        ways[id]=[((lon-80.2)*108484,(lat-13)*110631) for lon,lat in g]
paths=[]
for id,(ref,ids) in routes.items():
    parts=[ways[i] for i in ids if i in ways]
    current=[]
    for j,part in enumerate(parts):
        if current:
            if math.dist(current[-1],part[-1])<math.dist(current[-1],part[0]):part=part[::-1]
            if math.dist(current[-1],part[0])>2:current=[]
        if not current:
            if j+1<len(parts) and part[0] in (parts[j+1][0],parts[j+1][-1]):part=part[::-1]
            current=part[:];paths.append((id,ref,current))
        else:current.extend(part[1:])
def length(p):return sum(map(math.dist,p,p[1:]))
paths=[(i,n,p) for i,n,p in paths if length(p)>400 and all(-18550<x<16250 and -16000<z<25500 for x,z in p)]
print(len(paths),sorted(set(n for i,n,p in paths)))
out=Path('VroomUnity/Assets/StreamingAssets/Chennai')
with (out/'Bus.bin').open('wb') as f:
    f.write(struct.pack('<i',len(paths)))
    for i,n,p in paths:
        f.write(struct.pack('<iii',i,int(length(p)),len(p)))
        for x,z in p:f.write(struct.pack('<ff',x,z))
with open('docs/Chennai-buses.csv','w',encoding='utf8') as f:
    print('Route,OSM relation,Continuous section length (m)',file=f)
    for i,n,p in paths:print(n,i,round(length(p)),sep=',',file=f)
