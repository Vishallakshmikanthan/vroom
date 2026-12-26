"""Add raised kerbs and place metro supports only where clear of vehicle paths."""
from check_clearance import a, corridors, items, roads, s, np, struct, Path, math
import collections

tiles=collections.defaultdict(bytearray)
def add(kind,p,end):
    tile=math.floor(p[0]/256),math.floor(p[1]/256)
    tiles[tile].extend(struct.pack('<B4f',kind,*p,*end))
buildings=s.STRtree(items)
# Keep short spans so crossing streets have a dropped kerb.
segments=[]
for x,z,u,v,r,k in a:
    if k not in (12,13,14):continue
    length=math.hypot(u-x,v-z)
    dx,dz=(u-x)/length,(v-z)/length
    start=0.32 if k==14 else min(.8*r,length*.32/1.64)
    if k==14:
        for at in np.arange(start+7,length-start,25):
            segments.append((x+at*dx,z+at*dz,dx,dz))
        continue
    count=math.floor((length-2*start)/4.0)
    if count<1:continue
    step=(length-2*start)/count
    for side in [-1,1]:
        px,pz=x+start*dx+side*dz*(r+.48),z+start*dz-side*dx*(r+.48)
        for j in range(count):
            add(1,(px,pz),(px+dx*step,pz+dz*step))
            px+=step*dx;pz+=step*dz
data=np.frombuffer(b''.join(tiles.values()),dtype=[('k','u1'),('xy','<f4',(2,2))])['xy']
tiles.clear()
printed=0
for off in range(0,len(data),60000):
    pts=data[off:off+60000]
    geom=s.linestrings(pts)
    ok=np.ones(len(pts),dtype=bool)
    for index,dist in [(roads,.464),(buildings,1.1)]:
        ok[index.query(geom,predicate='dwithin',distance=dist)[0]]=False
    for p,end in pts[ok]:add(1,p,end)
    printed+=ok.sum()
columns=np.array(segments)
points=s.points(columns[:,:2])
ground=s.STRtree(corridors[a[:,5]!=14])
ok=np.ones(len(points),dtype=bool)
for index in (ground,buildings):
    ok[index.query(points,predicate='dwithin',distance=1.3)[0]]=False
for x,z,dx,dz in columns[ok]:add(2,(x,z),(dx,dz))
print(printed,'kerbs',ok.sum(),'columns')
with Path('VroomUnity/Assets/StreamingAssets/Chennai/Verges.bin').open('wb') as out:
    out.write(struct.pack('<i',len(tiles)))
    for (x,z),data in tiles.items():
        out.write(struct.pack('<iii',x,z,len(data)//17))
        out.write(data)
