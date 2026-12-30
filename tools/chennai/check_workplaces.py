"""Audit the offline employment overlay without the local PBF or an editor."""
import csv
import json
import math
import struct
from pathlib import Path

import numpy as np
from scipy.spatial import cKDTree

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')


def read(name):
    return json.loads((root/name).read_bytes())


def audit():
    data = read('Workplaces.json')
    for name, key in [('World.bin','worldBytes'),('Districts.bin','districtBytes')]:
        assert data[key] == (root/name).stat().st_size
    with (root/'World.bin').open('rb') as f:
        west, south, east, north = struct.unpack('<4f', f.read(16))
    with (root/'Routes.bin').open('rb') as f:
        count, _, labels = struct.unpack('<iii', f.read(12))
        for _ in range(labels):
            f.seek(struct.unpack('<i', f.read(4))[0], 1)
        graph = cKDTree(np.fromfile(f, '<f4', count*2).reshape(-1,2))
    dest = read('Destinations.json')
    base = read('Places.json')
    places = {p['source']: p for p in base['places'] + dest['places'] + dest['upgrades']}
    sites = {s['source']: s for s in data['entries']}
    assert len(sites) == len(data['entries']) >= 1000
    assert all(p['source'] in sites for p in places.values()
               if p['group'] in ('Industry','Office','Workshop','Commercial complex'))
    roofs = [block for s in sites.values() for block in s['blocks']]
    assert len(roofs) == len(set(roofs)) >= 2700
    assert not set(roofs).intersection(base['replaced'] + read('Hubs.json')['remove'])
    assert not set(roofs).intersection(r for s in read('Colleges.json')['sites'] for r in s['blocks'])
    assert all(0 < r < data['worldBytes'] or 0 < -r < data['districtBytes'] for r in roofs)
    assert sites['w1115505188']['blocks'] and sites['w1115505189']['blocks']
    for key, s in sites.items():
        assert s['site'] in sites and s['area']
        if s.get('name'):
            assert key not in places
            places[key] = s
        assert 0 < math.hypot(s['dx'],s['dz']) < 500 and 0 < s['rise'] < 500
        assert west < s['cx'] < east and south < s['cz'] < north
    tenants = {(row['site'], row['name']) for row in data['tenants']}
    assert len(tenants) == len(data['tenants']) >= 350
    for site, name in tenants:
        assert name.strip() and sites[site]['mapped']
    with Path('docs/Chennai-employment.csv').open(encoding='utf8') as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == len(sites) + len(tenants)
    assert {(r['Site ID'],r['Name']) for r in rows if not r['Place ID']} == tenants
    for row in rows:
        key = row['Place ID'] or row['Site ID']
        p = places[key]
        x = (float(row['Longitude'])-80.2)*108484
        z = (float(row['Latitude'])-13)*110631
        assert math.dist((x,z), (p['x'],p['z'])) < .025, key
        host = places[row['Site ID']]
        if 'sx' in host:
            assert graph.query([host['sx'],host['sz']])[0] < .1, key
            gap = math.hypot(host['sx']-x,host['sz']-z)
        else:
            gap = graph.query([x,z])[0]
        assert abs(gap-float(row['Road gap m'])) < .1, key
    atlas = read('SouthParks.json')
    regional = json.loads(Path('docs/Chennai-south.geojson').read_bytes())['features']
    assert len(atlas['sites']) == len(regional) >= 24
    for p, f in zip(atlas['sites'], regional, strict=True):
        assert p['source'] == f['properties']['source'] and not f['properties']['routable']
        assert p['source'] not in places and p['z'] < south
        lon, lat = f['geometry']['coordinates']
        assert math.dist(((lon-80.2)*108484, (lat-13)*110631), (p['x'],p['z'])) < .025
    for s in atlas['layers']:
        n = len(s['points'])//2
        assert len(s['points']) == 2*n and 3 <= s['edges'] <= n
        assert all(math.isfinite(v) for v in s['points'])
        assert len(s['triangles'])%3 == 0 and min(s['triangles']) >= 0 and max(s['triangles']) < n
        assert 0 <= s['height'] <= 105
    print(len(sites), 'site entries,', len(tenants), 'tenants,', len(roofs), 'building records,',
          len(regional), 'regional previews. All coordinates and road gaps checked.')


if __name__ == '__main__':
    audit()
