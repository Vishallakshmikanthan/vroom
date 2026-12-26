"""Directed ALT bounds. Store both directions for eight distributed graph anchors."""
import numpy as np
import struct
from pathlib import Path
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import dijkstra
from scipy.spatial import cKDTree
root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
with (root/'Routes.bin').open('rb') as f:
    n,m,k=struct.unpack('<iii',f.read(12))
    for i in range(k):f.seek(struct.unpack('<i',f.read(4))[0],1)
    p=np.fromfile(f,'<f4',n*2).reshape(n,2)
    counts=np.fromfile(f,'<i4',n)
    data=np.fromfile(f,dtype=[('end','<i4'),('name','<i4'),('factor','<f4')],count=m)
end=data['end'].copy()
src=np.repeat(np.arange(n),counts)
length=np.linalg.norm(p[src]-p[end],axis=1)*data['factor']
net=csr_matrix((length,end,np.r_[0,counts.cumsum()]),shape=(n,n))
rev=net.T.tocsr()
tree=cKDTree(p)
ids=tree.query([[-14100,-11800],[-17000,2500],[-15500,18500],[-2500,21800],[7300,14800],[7500,4900],[5500,-12300],[-4300,3500]])[1]
with (root/'Bounds.bin').open('wb') as f:
    f.write(struct.pack('<ii',n,len(ids)))
    for i in ids:
        for g in (net,rev):
            dist=dijkstra(g,indices=int(i))
            assert np.isfinite(dist).all()
            dist.astype('<f4').tofile(f)
print('anchors',ids)
