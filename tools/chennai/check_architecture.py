"""Verify the checked-in Blender export, map bindings and streaming overlays offline."""
import csv
import gzip
import json
from pathlib import Path
import struct
import numpy as np

root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
guide=json.loads((root/'Places.json').read_text(encoding='utf8'))
sites=list(csv.DictReader(open('art/chennai-sites.csv',encoding='utf8')))
pins={p['model']:p for p in guide['places'] if p['model']}
assert len(pins)==6+len(sites)
for site in sites:
    p=pins[site['model']]
    assert p['source']==site['source']
    for key in ('x','z','yaw','distance','side','height','aim'):
        assert p[key]==float(site[key]),(site['model'],key)
    assert p['distance']>0
    assert abs(p['sx']-p['x'])+abs(p['sz']-p['z'])<600,site

def count(f):
    return struct.unpack('<I',f.read(4))[0]

meshes={}
with gzip.open(root/'Models.gz','rb') as f:
    for _ in range(count(f)):
        f.read(count(f))
        key=f.read(count(f)).decode()
        assert key not in meshes
        f.read(12)
        n=count(f)
        coords=np.frombuffer(f.read(12*n),'<f4').reshape(-1,3)
        normals=np.frombuffer(f.read(12*n),'<f4').reshape(-1,3)
        assert np.isfinite(coords).all() and np.isfinite(normals).all()
        f.read(4*n)
        idx=np.frombuffer(f.read(count(f)*4),'<i4')
        assert len(idx)%3==0 and idx.min()>=0 and idx.max()<n
        meshes[key]=coords.max(axis=0)
    assert f.read(1)==b''
for name in pins:
    assert meshes[name][1]>0,name
for name,h in {'MGR':2.8,'Ripon':43,'Victoria':34,'Kottam':39,'PostOffice':38,'Santhome':47.23,'HighCourt':53.34,'OldLight':38.1}.items():
    assert abs(meshes[name][1]-h)<.1,(name,meshes[name])

with (root/'Grounds.bin').open('rb') as f:
    extra=np.fromfile(f,'<u4',count(f))
    styles=np.fromfile(f,[('record','<i4'),('use','u1')],count(f))
    assert ((1<=styles['use'])&(styles['use']<=5)).all()
    for _ in range(2):
        pts=np.fromfile(f,'<f4',3*count(f))
        assert np.isfinite(pts).all()
    assert not f.read(1)
removed=guide['replaced']
styled=styles['record'].tolist()
all_records=removed+extra.tolist()+styled
assert len(all_records)==len(set(all_records))
pending=set(all_records)
with (root/'World.bin').open('rb') as f:
    assert guide['worldBytes']==(root/'World.bin').stat().st_size
    f.seek(16)
    for _ in range(count(f)):
        f.seek(8,1)
        size=count(f)
        base=f.tell()
        data=f.read(size)
        pos=0
        while pos<size:
            k,_,n,m=struct.unpack_from('<BfHH',data,pos)
            offset=base+pos
            if offset in pending:
                assert k<5 or k in (30,31,32) and offset in removed
                if offset in extra:assert k==4
                if offset in styled:assert k<4
                pending.remove(offset)
            pos+=9+n*8+m*2
assert not pending
print(len(meshes),'valid meshes,',len(pins),'tour views,',len(all_records),'verified tile record offsets')

