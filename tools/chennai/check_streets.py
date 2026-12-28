"""Check street layers against the shipped map, including every compressed water tile."""
import gzip
import json
import math
from pathlib import Path
import struct

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')
def read(name):
    return json.loads((root/name).read_text(encoding='utf8'))

def unpack(file, fmt):
    return struct.unpack(fmt, file.read(struct.calcsize(fmt)))

hubs = read('Hubs.json')
places = read('Places.json')['places']
signs = read('RoadSigns.json')['boards']
access = {p['name'] for p in places
          if p['group'] in ('Neighbourhood','City highlights')}
turns = set()
for board in signs:
    point = board['x'],board['z']
    assert all(map(math.isfinite,point)) and -180 <= board['yaw'] <= 180
    assert board['half'] >= 2.4 and 1 <= len(board['rows']) <= 2
    assert len({r['turn'] for r in board['rows']}) == len(board['rows'])
    for row in board['rows']:
        turns.add(row['turn'])
        assert row['name'] in access and 700 < row['metres'] < 8500
assert turns == {-1,0,1}
print(len(signs),'approach signs,',sum(len(b['rows']) for b in signs),'directions')
indices = {s['index'] for s in hubs['sites']}
assert len(indices) == len(hubs['sites']) and {0,9,17,171,184,212} <= indices
for site in hubs['sites']:
    p = places[site['index']]
    assert site['mode'] in range(3)
    assert site['kiosk'] and math.dist((site['x'],site['z']), (p['x'],p['z'])) < 56
    assert math.isfinite(site['angle'] + site['ex'] + site['ez'])
assert {t['number'] for t in hubs['air']} == {1,2,4}
plaza = read('Plaza.json')
assert plaza['benches'] and len(plaza['benches']) % 4 == 0
for surface in hubs['air'] + plaza['slabs']:
    p = surface['points']
    tri = surface['indices']
    assert len(p)%2 == len(tri)%3 == 0 and all(map(math.isfinite,p))
    assert 0 <= min(tri) and max(tri) < len(p)//2
    for i in range(0,len(tri),3):
        a,b,c = (2*k for k in tri[i:i+3])
        assert (p[b]-p[a])*(p[c+1]-p[a+1]) >= (p[c]-p[a])*(p[b+1]-p[a+1])-1e-5
with (root/'World.bin').open('rb') as f:
    for offset in hubs['remove']:
        f.seek(offset)
        k,h,n,m = unpack(f,'<BfHH')
        assert (k<5 or 30<=k<=32) and n>=2 and math.isfinite(h)
with (root/'Water.bin').open('rb') as f:
    x0,z0,count = unpack(f,'<iii')
    addresses = set()
    for _ in range(count):
        x,z,size = unpack(f,'<HHH')
        assert x<1024 and (x,z) not in addresses
        addresses.add((x,z))
        block = gzip.decompress(f.read(size))
        assert len(block)==4096 and 0<max(block)<=125
    assert not f.read(1)
with (root/'Junctions.bin').open('rb') as f:
    junctions, = unpack(f,'<i')
    last = None
    for _ in range(junctions):
        x,z,r,n = unpack(f,'<iifB')
        assert n>=2 and 0<r<=10.5 and (last is None or last<(x,z))
        last = (x,z)
    assert not f.read(1)
print(len(indices),'station sites,',len(hubs['air']),'terminals,',len(plaza['benches'])//4,'benches')
print(count,'water blocks,',junctions,'road joins')
