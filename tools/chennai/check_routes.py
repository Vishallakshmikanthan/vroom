"""Verify reachability on the packed route network and report pin offsets."""
import csv
import json
import struct
from pathlib import Path
import numpy as np
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')
with (root/'Routes.bin').open('rb') as file:
    n,m,labels = struct.unpack('<iii',file.read(12))
    for _ in range(labels):
        file.read(struct.unpack('<i',file.read(4))[0]).decode('utf8')
    vertices = np.fromfile(file,'<f4',count=2*n).reshape(n,2)
    counts = np.fromfile(file,'<i4',count=n)
    edges = np.fromfile(file,dtype=[('end','<i4'),('name','<i4'),('factor','<f4')],count=m)
    assert not file.read(1) and counts.sum()==m and len(edges)==m
    assert np.isfinite(vertices).all() and (counts>0).all()
    assert ((edges['name']>=0)&(edges['name']<labels)).all()
    assert ((edges['end']>=0)&(edges['end']<n)).all()
    assert np.isfinite(edges['factor']).all() and (edges['factor']>=1).all()
graph = csr_matrix((edges['factor'].copy(),edges['end'].copy(),np.r_[0,counts.cumsum()]),shape=(n,n))
assert connected_components(graph,directed=True,connection='strong',return_labels=False)==1
pins = json.loads((root/'Places.json').read_text(encoding='utf8'))['places']
tree = cKDTree(vertices)
dist,ids = tree.query([(p['sx'],p['sz']) for p in pins])
last = np.linalg.norm(vertices[ids]-np.asarray([(p['x'],p['z']) for p in pins]),axis=1)
print(n,'nodes',m,'edges. All vertices mutually reachable.')
print(len(ids),'destinations. Median and maximum distance from access point to network in metres',np.median(dist),max(dist))
print('Final straight-line distances from route endpoint to actual pin',np.percentile(last,[50,90,100]))
with open('docs/Chennai-access.csv','w',encoding='utf-8-sig',newline='') as file:
    output=csv.writer(file)
    output.writerow(['Destination','Source','Network vertex','Travel point to network (m)','Network to place pin (m)'])
    for i in np.argsort(-last):
        p=pins[i]
        output.writerow([p['name'],p['source'],ids[i],round(dist[i],1),round(last[i],1)])
