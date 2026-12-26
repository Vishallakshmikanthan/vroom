"""Check the final binary meshes including tile boundaries, without loading Unity."""
from pathlib import Path
import numpy as np,struct,math
import shapely as s
buildings=[];segments=[];trees=[]
with Path('VroomUnity/Assets/StreamingAssets/Chennai/World.bin').open('rb') as f:
    *_,n=struct.unpack('<4fI',f.read(20))
    for _ in range(n):
        i,j,num=struct.unpack('<iiI',f.read(12))
        data=f.read(num);a=0
        while a<num:
            k,h,v,m=struct.unpack_from('<BfHH',data,a);a+=9
            p=np.frombuffer(data,dtype='<f4',count=2*v,offset=a).reshape(-1,2);a+=8*v
            if k<5:
                outer=struct.unpack_from('<H',data,a)[0]
                if outer==v:
                    buildings.append(s.Polygon(p))
                else:
                    # Courtyards can contain separate buildings or paths. Use
                    # the rendered roof triangles to reconstruct interior rings.
                    idx=np.frombuffer(data,dtype='<u2',count=m-1,offset=a+2)
                    buildings.append(s.union_all(s.polygons(p[idx.reshape(-1,3)])))
            elif k>=30:trees.append(p[0])
            elif 10<=k<=15:
                for (x,y),(u,v) in zip(p.tolist(),p.tolist()[1:]):
                    d=math.hypot(x-u,y-v)
                    if d<.04:continue
                    dx,dy=(u-x)/d,(v-y)/d
                    pad=min(.4*h,.32*d) if k<14 else .32
                    half=h/2 if k<14 else 2.75 if k==14 else 3.4
                    segments.append((x-pad*dx,y-pad*dy,u+pad*dx,v+pad*dy,half,k))
            a+=m*2
a=np.array(segments)
q=a[:,2:4]-a[:,:2];q/=np.linalg.norm(q,axis=1)[:,None]
r=q[:,::-1]*np.array([1,-1])*a[:,4:5]
corridors=s.polygons(np.stack([a[:,:2]+r,a[:,2:4]+r,a[:,2:4]-r,a[:,:2]-r],axis=1))
roads=s.STRtree(corridors)
print(len(buildings),'buildings',len(segments),'segments',len(trees),'planting and lamp sites')
items=np.asarray(buildings)
trunks=s.points(trees)
i,j=s.STRtree(items).query(items,predicate='intersects')
print('Footprint conflicts',int((i<j).sum()))
overlap=roads.query(items,predicate='intersects')
print('Road or railway conflicts with building footprints',overlap.shape[1])
badTrees=roads.query(trunks,predicate='dwithin',distance=1.45)
print('Road or railway conflicts with trunks or lamp bases',badTrees.shape[1])
assert not (i<j).any() and not overlap.size and not badTrees.size
