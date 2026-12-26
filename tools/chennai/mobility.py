"""Road decks, rail paths, real shop points, bus destination and stop labels. Run after buses.py."""
import collections,heapq,struct,math,osmium,json,csv
from pathlib import Path
import numpy as np
import shapely as s
from scipy.spatial import cKDTree
root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
def pt(x,z):return round((x-80.2)*108484,2),round((z-13)*110631,2)
def inside(p):return -18550<p[0]<16250 and -16000<p[1]<25500
def num(v,base):
    try:return float(str(v).split(' ')[0])
    except ValueError:return base
def title(t):
    a=t.get('name:en',t.get('name','')).strip()
    return a if a.isascii() else ''
refs={}; tracks=[];metros=[]
for r in osmium.FileProcessor('.local/tn.osm.pbf',osmium.osm.RELATION):
    if r.tags.get('route')=='bus' and 'Metropolitan Transport Corporation (Chennai)' in r.tags.get('operator',''):
        refs[r.id]=(r.tags.get('ref',''),r.tags.get('from',''),r.tags.get('to',''))
railids=set()
for r in osmium.FileProcessor('.local/tn.osm.pbf',osmium.osm.WAY).with_filter(osmium.filter.KeyFilter('railway')):
    if r.tags.get('railway')=='rail' and not r.tags.get('service') and r.tags.get('usage','main') in ('main','branch'):railids.add('w'+str(r.id))
roads=[];radii=[];links=[];stops=[];shops=[];towns=[];rails=[];stations=[]
widths=dict(motorway=11,trunk=10,primary=9,secondary=8,tertiary=7,residential=5.4,unclassified=5.6,service=4,living_street=4.5)
trades={'coffee':0,'tea':0,'cafe':0,'grocery':1,'convenience':1,'supermarket':1,'greengrocer':2,'fruit':2,'pharmacy':3,'chemist':3,'clothes':4,'fabric':4,'tailor':4,'bakery':5,'confectionery':5}
for k,id,t,g in map(json.loads,open('.local/chennai.ndjson',encoding='utf8')):
    name=title(t)
    if k=='n':
        p=pt(*g)
        if not inside(p):continue
        if t.get('place') in ('suburb','neighbourhood','village','town','quarter','locality') and name:towns.append((p,name))
        if t.get('highway')=='bus_stop' and name:stops.append((p,name))
        if t.get('railway') in ('station','halt') and name:stations.append((p,name))
        trade=trades.get(t.get('shop',t.get('amenity','')))
        if name and trade is not None:shops.append((p,name,trade,id))
        continue
    if k!='w' or len(g)<2:continue
    pts=[pt(*v) for v in g]
    if not any(map(inside,pts)) or t.get('tunnel')=='yes':continue
    line=s.LineString(pts)
    if line.length<.2:continue
    if t.get('railway') in ('rail','subway'):
        rails.append(line)
        if id in railids and 'MRTS' not in name and not t.get('location')=='underground':tracks.append(line)
        continue
    hw=t.get('highway','').removesuffix('_link')
    if hw not in widths:continue
    one=t.get('oneway') in ('1','yes','-1')
    w=max(1.2,min(21,num(t.get('width'),num(t.get('lanes'),0)*3.28 or widths[hw]*(.76 if one and widths[hw]>=7 else 1))))
    if t.get('bridge','no') not in ('no','culvert') and hw not in ('service','living_street') and all(map(inside,pts)):
        links.append((id,name,line,w,max(1,min(2,num(t.get('layer'),1)))))
    else:roads.append(line);radii.append(.5*w)
print('bridge ways',len(links),'localities',len(towns),'bus stops',len(stops),'retail',len(shops),flush=True)
# Use network distance to the ends of the elevated road network to shape ramps.
adj=collections.defaultdict(list); parts=[]
for id,name,line,w,layer in links:
    coords=list(s.segmentize(line,9).coords)
    for a,b in zip(coords,coords[1:]):
        d=math.dist(a,b)
        if d<.01:continue
        adj[a].append((d,b));adj[b].append((d,a))
    parts.append((id,name,coords,w,layer))
dist={p:0 for p in adj if len(adj[p])==1}
q=[(0,p) for p in dist];heapq.heapify(q)
while q:
    d,p=heapq.heappop(q)
    if d!=dist[p]:continue
    for v,b in adj[p]:
        if d+v<dist.get(b,1e9):dist[b]=d+v;heapq.heappush(q,(d+v,b))
level={}
for _,_,coords,w,layer in parts:
    for p in coords:level[p]=min(level.get(p,100),6.55+(layer-1)*5.65,dist.get(p,200)*.064)
# Keep ramps continuous even where OSM layer tags change at a shared node.
q=[(v,p) for p,v in level.items()]
heapq.heapify(q)
while q:
    h,p=heapq.heappop(q)
    if level[p]!=h:continue
    for d,b in adj[p]:
        if h+d*.064<level[b]:
            level[b]=h+d*.064;heapq.heappush(q,(level[b],b))
def ease(p):return level[p]
ground=s.STRtree(roads+rails)
width=np.array(radii+[3.6]*len(rails))
def clear(p):
    pos=s.Point(p);hits=ground.query(pos,predicate='dwithin',distance=14)
    return not np.any(s.distance(pos,ground.geometries[hits])<width[hits]+1.4)
spans=[];fly={};report=[]
for id,name,coords,w,layer in parts:
    peak=max(ease(p) for p in coords)
    if peak<.26:continue
    at=12;run=0
    for a,b in zip(coords,coords[1:]):
        if math.dist(a,b)<.03:continue
        u,v=ease(a),ease(b);run+=math.dist(a,b)
        support=False
        if run>=at and u>3.5 and clear(a):support=True;at=run+24
        spans.append((*a,u,*b,v,w,int(support)))
        if name and ('flyover' in name.lower() or 'interchange' in name.lower()) and u>3 and u>fly.get(name,[0])[0]:
            fly[name]=(u,a,b,id)
    report.append((id,name,round(run,1),round(w,2),round(peak,2)))
with open('docs/Chennai-bridges.csv','w',encoding='utf-8-sig',newline='') as fp:
    out=csv.writer(fp);out.writerow(['OSM way','Road','Length m','Width m','Estimated peak m']);out.writerows(report)
with (root/'Decks.bin').open('wb') as f:
    f.write(struct.pack('<i',len(spans)))
    for seg in spans:f.write(struct.pack('<7fB',*seg))
extras=[]
for name,(h,(x,z),(a,b),id) in sorted(fly.items()):
    extras.append(dict(name=name,group='Flyover',source=id,model='',x=x,z=z,sx=x,sz=z,angle=math.degrees(math.atan2(a-x,b-z)),yaw=0))
print(len(spans),'spans',sum(x[-1] for x in spans),'supports',len(fly),'flyover names',flush=True)
# Through tracks only, drop depot sidings. Keep whole consists on one continuous run.
lines=[]
for line in s.get_parts(s.line_merge(s.MultiLineString(tracks))):
    for p in s.get_parts(line.intersection(s.box(-18550,-16000,16250,25500))):
        if p.length>720:lines.append(p)
print(len(lines),'suburban rail runs',sum(round(l.length) for l in lines),'m',flush=True)
with (root/'Suburban.bin').open('wb') as f:
    f.write(struct.pack('<i',len(lines)))
    for line in lines:
        f.write(struct.pack('<i',len(line.coords)))
        f.write(np.array(line.coords,dtype='<f4').tobytes())
# Route boards track map locality and named stops along each continuous section.
loc=cKDTree([p for p,n in towns]);stop=cKDTree([p for p,n in stops])
routes=[]
with (root/'Bus.bin').open('rb') as f:
    for _ in range(struct.unpack('<i',f.read(4))[0]):
        rel,length,n=struct.unpack('<iii',f.read(12))
        xy=np.frombuffer(f.read(n*8),dtype='<f4').reshape(n,2)
        line=s.LineString(xy)
        marks=[];last=''
        for d in np.arange(0,length,70):
            a=line.interpolate(d)
            name=towns[loc.query((a.x,a.y))[1]][1]
            if name!=last:marks.append(dict(m=float(d),area=name));last=name
        stopsAt=[]
        sampled=s.get_coordinates(s.segmentize(line,25))
        for j in {j for js in stop.query_ball_point(sampled,32) for j in js}:
            a,name=stops[j];position=s.Point(a)
            if line.distance(position)<26:stopsAt.append((line.project(position),name))
        calls=[]
        for d,name in sorted(stopsAt):
            if d<20 or d>length-20 or (calls and d-calls[-1]['m']<135):continue
            calls.append(dict(m=d,area=name))
        code,origin,dest=refs[rel]
        routes.append(dict(number=code,origin=origin or marks[0]['area'],destination=dest or marks[-1]['area'],marks=marks,calls=calls))
print('scheduled stop locations',sum(len(r['calls']) for r in routes))
(root/'Services.json').write_text(json.dumps(dict(routes=routes,extra=extras,shops=[dict(x=x,z=z,name=name,trade=t,id=id) for (x,z),name,t,id in shops]),ensure_ascii=False,separators=(',',':')),encoding='utf8')
