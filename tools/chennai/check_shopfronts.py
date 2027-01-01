"""Verify shipped dealer meshes, frontage clearances, map pins and route anchors offline."""
from collections import Counter
import gzip
import json
import math
from pathlib import Path
import struct

import numpy as np
from scipy.spatial import cKDTree
import shapely as geo

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')
original = json.loads((root/'Destinations.json').read_text(encoding='utf8'))
base = {p['source']:p for p in original['places']+original['upgrades']}
data = json.loads((root/'Shopfronts.json').read_text(encoding='utf8'))
patches = data['places']
assert data['worldBytes']==(root/'World.bin').stat().st_size
assert data['districtBytes']==(root/'Districts.bin').stat().st_size
assert len({p['source'] for p in patches})==len(patches)
dealers = [p for p in patches if 'dealer' in p]
brands = Counter(p['dealer'] for p in dealers)
cars={'BMW','MINI','Skoda','Audi','Maruti Suzuki','Hyundai','Mercedes-Benz','Tata','Nissan'}
assert len(dealers)==47 and set(brands)==cars|{'Honda','BMW Motorrad','Royal Enfield','Yamaha','KTM','TVS'}
assert {p['source'] for p in patches if p['source'] not in base}=={'kun-mini','mch-w634144271','mch-w355637768'}
merged = {**base,**{p['source']:p for p in patches}}
walls = [(p['record'],p['edge']) for p in merged.values() if p.get('record')]
assert len(walls)==len(set(walls))
with (root/'Routes.bin').open('rb') as f:
    count,_,names=struct.unpack('<iii',f.read(12))
    for _ in range(names):
        f.seek(struct.unpack('<i',f.read(4))[0],1)
    routes=cKDTree(np.fromfile(f,'<f4',2*count).reshape(-1,2))
assert routes.query([(p['sx'],p['sz']) for p in patches])[0].max()<.01
meshes={}
for archive in ('Models.gz','Catalogue.gz'):
    with gzip.open(root/archive,'rb') as f:
        def number():
            return struct.unpack('<i',f.read(4))[0]
        for _ in range(number()):
            f.read(number())
            name=f.read(number()).decode('utf8')
            f.read(12)
            count=number()
            vertex=np.frombuffer(f.read(count*12),'<f4').reshape(-1,3)
            normals=np.frombuffer(f.read(count*12),'<f4').reshape(-1,3)
            f.read(count*4)
            indices=np.frombuffer(f.read(number()*4),'<i4')
            if name.startswith('Show-'):
                meshes[name[5:]]=vertex
            if archive=='Catalogue.gz':
                assert np.isfinite(normals).all() and np.isfinite(vertex).all(),name
                assert indices.min()>=0 and indices.max()<count and not len(indices)%3,name
                assert abs(vertex[:,1].min())<.001,name
                assert len(indices)//3<=(42000 if name.startswith('Traffic-') else 101000),name
                meshes[name]=vertex
catalogue={'BMW':['M4','M8'],'Audi':['e-tron','Q3'],'Hyundai':['Veloster'],
           'Mercedes-Benz':['AMG'],'Nissan':['R34'],'Maruti Suzuki':['Alto'],'Tata':['Nexon']}
for line in catalogue.values():
    for model in line:
        hi,lo=(meshes[lod+'-'+model] for lod in ('Dealer','Traffic'))
        # Exterior mirrors can disappear in the distant mesh.
        assert np.all(np.abs(np.ptp(hi,axis=0)-np.ptp(lo,axis=0))<[.23,.065,.07]),model
assert set(brands)<=meshes.keys()
assert all(len(a)>500 and np.isfinite(a).all() for a in meshes.values())
added=Counter()
with (root/'World.bin').open('rb') as world,(root/'Districts.bin').open('rb') as district:
    for p in patches:
        key=p['source']
        origin=base.get(key)
        center=np.array([p.get('fx',p['x']),p.get('fz',p['z'])])
        if origin:
            assert (p['x'],p['z'])==(origin['x'],origin['z']),key
        elif p.get('mall'):
            mall=base[p['mall']]
            assert (p['x'],p['z'])==(mall['x'],mall['z'])
        if not p.get('span'):
            continue
        if p.get('record'):
            if not origin.get('record'):
                added[p['group']]+=1
                assert math.dist(center,(p['x'],p['z']))<=12,key
            record=p['record']
            if record<0:
                district.seek(-record)
                _,count,_=struct.unpack('<HBB',district.read(4))
                pts=np.fromfile(district,'<f4',2*count).reshape(-1,2)
            else:
                world.seek(record)
                _,_,count,_=struct.unpack('<BfHH',world.read(9))
                pts=np.fromfile(world,'<f4',2*count).reshape(-1,2)
                pts=pts[:struct.unpack('<H',world.read(2))[0]]
            a,b=pts[p['edge']],pts[(p['edge']+1)%len(pts)]
            segment=geo.LineString([a,b])
            assert segment.distance(geo.Point(center))<.012,key
            assert min(math.dist(center,a),math.dist(center,b))>=p['span']/2-.015,key
            assert abs(math.remainder(math.degrees(math.atan2(b[1]-a[1],a[0]-b[0]))-p['facing'],360))<.01,key
        if 'dealer' not in p:
            continue
        # The actual unscaled meshes, at the angles used by DealerWindow.
        car=p['dealer'] in cars
        depth=5.8 if car else 2.7
        half=p['span']*.48
        units=1 if car else min(3,max(1,math.floor((half-1.08)/1.72)))
        bay=(half-1.08)/units
        angle=max(0,min(24,(bay-2.4)*11) if car else min(34,(bay-1.09)*18))
        brand=p['dealer']
        exhibits=['Dealer-'+m for m in catalogue.get(brand,[])]
        exhibits.extend([brand]*(3-len(exhibits)))
        for j,name in enumerate(exhibits):
            x,y,z=meshes[name].T
            assert y.max()<2.5 and y.min()>-.05,key
            def fits(degrees,w,d):
                r=math.radians(degrees)
                return (np.abs(x*math.cos(r)+z*math.sin(r)).max()<w and
                        np.abs(z*math.cos(r)-x*math.sin(r)).max()<d)
            assert fits([191,200,178][j],2.19 if car else 1.44,2.91 if car else 1.6),(key,name)
            if j==2:
                continue
            yaw=angle
            ex,_,ez=np.ptp(meshes[name],axis=0)/2
            while yaw>0:
                r=math.radians(yaw)
                if (math.cos(r)*ex+math.sin(r)*ez<bay*.5-.04 and
                        math.sin(r)*ex+math.cos(r)*ez<depth*.5-.1):
                    break
                yaw=max(0,yaw-1)
            assert fits(yaw if j else -yaw,bay*.5,depth*.5),(key,name)
assert added['Pharmacy']>=14 and added['Cafe & food']>=27
print(f'{len(patches)} map entries, {sum(added.values())} new wall assignments, {len(dealers)} showrooms, {len(brands)} brands, 9 catalogue pairs')
