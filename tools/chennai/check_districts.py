"""Audit the bytes Unity consumes, including footprints on opposite sides of tile seams."""
import json
import struct

import numpy as np
import shapely as s
from neighbourhoods import barriers, clear, records, root
from heights import tagged

guide = json.loads((root/'Places.json').read_text(encoding='utf8'))
with (root/'Heights.bin').open('rb') as f:
    magic,size,n = struct.unpack('<4sII',f.read(12))
    assert magic==b'HT01' and size==guide['worldBytes']
    changes = np.fromfile(f,[('offset','<i4'),('height','<u2')],n)
    assert (np.diff(changes['offset'])>0).all()
    assert ((changes['height']>=30)&(changes['height']<=1200)).all()
    assert len(changes)==n and not f.read(1)
changed = set(changes['offset'])
polys = []
for offset,k,h,pts in records():
    if offset in changed:
        assert k in (1,2,3)
        polys.append(s.Polygon(pts))
assert len(polys)==n and not tagged().query(polys,predicate='intersects').size
print(n,'height records, no explicitly tagged buildings overridden')
del polys, changed

obstacles,parks,filler,ids = barriers(guide)
roofs,trees = [],[]
with (root/'Districts.bin').open('rb') as f:
    magic,size,n = struct.unpack('<4sII',f.read(12))
    assert magic==b'DS01' and size==guide['worldBytes']
    removed = np.fromfile(f,'<i4',n)
    assert np.isin(removed,ids).all() and len(np.unique(removed))==n
    filler = filler[~np.isin(ids,removed)]
    seen = set()
    for _ in range(struct.unpack('<i',f.read(4))[0]):
        x,z,size,count,plant = struct.unpack('<iiiHH',f.read(16))
        assert (x,z) not in seen
        seen.add((x,z))
        end = f.tell()+size-4
        for _ in range(count):
            h,v,m = struct.unpack('<HBB',f.read(4))
            xy = np.frombuffer(f.read(8*v),'<f4').reshape(-1,2)
            idx = np.frombuffer(f.read(m),'u1').reshape(-1,3)
            assert 30<=h<=1200 and idx.max()<v and m==3*(v-2)
            roofs.append(s.Polygon(xy))
        trees.extend(np.frombuffer(f.read(8*plant),'<f4').reshape(-1,2))
        assert f.tell()==end
    assert not f.read(1)
roofs = np.asarray(roofs)
assert s.is_valid(roofs).all() and s.is_ccw(s.get_exterior_ring(roofs)).all()
i,j = s.STRtree(roofs).query(roofs,predicate='intersects')
assert not (i<j).any()
for layer in [obstacles,parks,s.STRtree(filler)]:
    assert clear(layer,roofs,.4).all()
print(len(roofs),'verified footprints,',len(removed),'speculative records suppressed')
points = s.points(trees)
assert clear(obstacles,points,4).all()
assert clear(s.STRtree(np.concatenate([filler,roofs])),points,4).all()
print(len(points),'canopy positions clear of buildings and route reserves')

