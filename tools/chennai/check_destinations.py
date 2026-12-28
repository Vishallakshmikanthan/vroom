"""Validate the player assets without a network connection or an OSM source file."""
import json
import math
import struct
import sys
from collections import Counter
from pathlib import Path

import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components
from PIL import Image
from brands import logo_for

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')
data = json.loads((root/'Destinations.json').read_text(encoding='utf8'))
places = data['places']+data['upgrades']
base = {p['source']:p for p in json.loads((root/'Places.json').read_text(encoding='utf8'))['places']}
assert all(p['source'] in base and not base[p['source']]['model'] for p in data['upgrades'])
assert not any(p['source'] in base for p in data['places'])
assert len(places) == len({p['source'] for p in places})
assert data['worldBytes'] == (root/'World.bin').stat().st_size
assert data['districtBytes'] == (root/'Districts.bin').stat().st_size
assert len(places)>13500
with Image.open(root/'Logos.png') as atlas:
    assert atlas.size==(2048,2048)
    marks = json.loads((root/'Logos.json').read_text())['marks']
    keys = set()
    pixels = np.zeros(atlas.size,bool)
    for m in marks:
        assert m['key'] not in keys and m['url'].startswith('https://')
        keys.add(m['key'])
        x,y,w,h = (m[k] for k in ('x','y','w','h'))
        area = pixels[y:y+h,x:x+w]
        assert area.shape==(h,w) and not area.any()
        area[:]=True
        assert atlas.crop((x,2048-y-h,x+w,2048-y)).getbbox()
assert {p['logo'] for p in places if 'logo' in p} <= keys
assert len(keys)>=150 and {'metro','ir','aai','tidel','vr','ea','ssW','pothys','pvr','a2b'} <= keys
assert logo_for('HP','Fuel')=='hpmark' and not logo_for('HP','Showroom')
assert not logo_for('Phoenix Mall','Bus stop') and not logo_for('Max Hospital','Hospital')
print(len(keys),'verified atlas rectangles,',sum(bool(p.get('logo')) for p in places),'logo matches')
malls={p['source']:p for p in places if p['group']=='Mall'}
tenants=[p for p in places if 'mall' in p]
assert len(tenants)>=200 and all(malls[p['mall']].get('record') for p in tenants)
assert any(p['logo']=='starbucks' and p['mall']=='r15321422' for p in tenants if p.get('logo'))
if '--source' in sys.argv:
    # Re-project source geometry independently of Unity's wall and road coordinates.
    import shapely as geo
    pins={p['source']:p for p in places}
    pins.pop('triplicane-bilal')
    with open('.local/venues.ndjson',encoding='utf8') as f:
        for line in f:
            kind,key,tags,shape=json.loads(line)
            if key not in pins:
                continue
            p=pins.pop(key)
            if kind=='n':
                lon,lat=shape
            else:
                polygons=[geo.Polygon(rings[0]) for rings in shape]
                lon,lat=max(polygons,key=lambda a:a.area).representative_point().coords[0]
            assert math.dist(((lon-80.2)*108484,(lat-13)*110631),(p['x'],p['z']))<.008,key
    assert not pins
    print(len(places)-1,'pins matched the OSM source geometry')
with (root/'Routes.bin').open('rb') as f:
    n,m,labels = struct.unpack('<iii',f.read(12))
    for _ in range(labels):
        f.seek(struct.unpack('<i',f.read(4))[0],1)
    xy = np.fromfile(f,'<f4',2*n).reshape(-1,2)
    counts = np.fromfile(f,'<i4',n)
    ends = np.fromfile(f,[('end','<i4'),('name','<i4'),('factor','<f4')],m)['end']
    graph = csr_matrix((np.ones(m,'u1'),ends.copy(),np.r_[0,counts.cumsum()]),shape=(n,n))
    assert connected_components(graph,connection='strong',return_labels=False)==1
access = np.array([(p['sx'],p['sz']) for p in places])
assert cKDTree(xy).query(access)[0].max()<.01
dist = np.linalg.norm(access-[(p['x'],p['z']) for p in places],axis=1)
print(len(places),'connected pins, road gap in metres (median, p90, max)',np.percentile(dist,[50,90,100]))

walls,stops,brands = set(),[],Counter()
wall_counts=Counter()
posts=0
with (root/'World.bin').open('rb') as world,(root/'Districts.bin').open('rb') as district:
    west,south,east,north = struct.unpack('<4f',world.read(16))
    for p in places:
        assert p['name'].strip() and p['area'] and p['group']
        assert west<p['x']<east and south<p['z']<north
        if 'span' not in p:
            continue
        assert math.dist((p['fx'],p['fz']),(p['sx'],p['sz']))<1200
        if 'record' not in p:
            transit=p['group'] in ('Bus stop','Bus terminus')
            assert p['span']==2.1 or (transit and p['span']==5.4)
            assert math.dist((p['fx'],p['fz']),(p['x'],p['z']))<(16.02 if transit else 12.02)
            if not transit:
                posts+=1
            stops.append((p['fx'],p['fz']))
            continue
        record,edge = p['record'],p['edge']
        assert (record,edge) not in walls
        walls.add((record,edge))
        wall_counts[p['group']]+=1
        if record<0:
            district.seek(-record)
            h,count,_ = struct.unpack('<HBB',district.read(4))
            pts = np.fromfile(district,'<f4',count*2).reshape(-1,2)
        else:
            world.seek(record)
            kind,h,count,_ = struct.unpack('<BfHH',world.read(9))
            assert 0<kind<4
            pts = np.fromfile(world,'<f4',count*2).reshape(-1,2)
            count = struct.unpack('<H',world.read(2))[0]
        assert 0<=edge<count
        a,b = pts[edge],pts[(edge+1)%count]
        length=math.dist(a,b)
        tangent=(b-a)/length
        delta=np.array([p['fx'],p['fz']])-a
        along=delta@tangent
        assert np.linalg.norm(delta-tangent*along)<.012
        assert min(along,length-along)>=p['span']/2-.015
        angle = math.degrees(math.atan2(b[1]-a[1],a[0]-b[0]))
        assert abs(math.remainder(angle-p['facing'],360))<.01
        if p['style']:
            brands[p['style']]+=1
assert not cKDTree(stops).query_pairs(5.98)
assert set(brands)=={'pvr','pantaloons','max','trends','bilal','pothys','saravana stores'}
assert len(walls)>8000 and len(stops)-posts>850 and posts>2000
assert wall_counts['Mall']>=20 and wall_counts['Apartment']>550 and wall_counts['Office']>400
assert wall_counts['Industry']>=60 and wall_counts['Cinema']>50
print(len(walls),'unique walls,',len(stops)-posts,'stop models,',posts,'roadside signs,',sum(brands.values()),'featured facades',brands)
