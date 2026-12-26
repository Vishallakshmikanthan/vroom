"""Sanity checks for the compiled geography and the 712-row inventory."""
import collections,csv,json,math,struct,gzip
from pathlib import Path
root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
pins=json.loads((root/'Places.json').read_text(encoding='utf8'))['places']
with (root/'World.bin').open('rb') as f:
    xmin,zmin,xmax,zmax,count=struct.unpack('<4fI',f.read(20))
    tiles=set()
    for i in range(count):
        x,z,n=struct.unpack('<iiI',f.read(12))
        tiles.add((x,z))
        f.seek(n,1)
    assert len(tiles)==count
    trains=struct.unpack('<i',f.read(4))[0]
    for i in range(trains):f.seek(struct.unpack('<i',f.read(4))[0]*8,1)
    assert f.tell()==(root/'World.bin').stat().st_size
with gzip.open(root/'Models.gz') as f:
    assert struct.unpack('<i',f.read(4))[0]>=10
with (root/'Streets.bin').open('rb') as f:
    def count32():return struct.unpack('<i',f.read(4))[0]
    for i in range(count32()):f.seek(count32(),1)
    f.seek(count32()*20,1)
    coast=[struct.unpack('<ff',f.read(8)) for _ in range(count32())]
    assert not f.read(1)
def sea(x,z):
    return sum(1 for (a,b),(c,d) in zip(coast,coast[1:]) if (b>z)!=(d>z) and x>a+(z-b)*(c-a)/(d-b))%2
for p in pins:
    assert xmin<p['x']<xmax and zmin<p['z']<zmax,p
    assert all(math.isfinite(p[k]) for k in ('x','z','sx','sz','angle'))
    assert (p['sx']//256,p['sz']//256) in tiles,p
assert len(set(p['source'] for p in pins))==len(pins)
assert [s['model'] for s in pins[:6]]==['Central','Light','Schmidt','Ripon','Santhome','Gopuram']
assert sea(10500,0)
for j in [6,7]:
    p=pins[j]
    assert not sea(p['x'],p['z'])
    distance=min(math.dist((p['x'],p['z']),pt) for pt in coast)
    print(p['name'],round(distance),'m to nearest coast vertex')
    assert (distance>14000 if j==6 else distance<1000)
coverage=list(csv.DictReader(open('docs/Chennai-coverage.csv',encoding='utf-8-sig')))
assert len(coverage)==sum(len(b['entries']) for b in json.load(open('chennai_all_zones.json',encoding='utf8'))['batches'])
print(len(tiles),'tiles,',trains,'tracks,',len(pins),'destinations')
print(collections.Counter(p['Match method'] for p in coverage))
print('Review offshore pins:',[p['name'] for p in pins if sea(p['x'],p['z'])])
