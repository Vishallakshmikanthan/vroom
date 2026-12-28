"""Bake approach boards from the same directed motor graph and metre projection as the player."""
import json
import math
import struct
from collections import defaultdict
from pathlib import Path

import numpy as np
import shapely as geo
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import dijkstra
from scipy.spatial import cKDTree

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')


def roads():
    # Use rendered widths, including lane/width overrides and split carriageways.
    lines, widths = [], []
    with (root/'World.bin').open('rb') as file:
        tiles = struct.unpack('<4fI', file.read(20))[-1]
        for _ in range(tiles):
            data = file.read(struct.unpack('<iiI', file.read(12))[2])
            i = 0
            while i < len(data):
                kind, width, n, m = struct.unpack_from('<BfHH', data, i)
                i += 9
                if 11 <= kind <= 15:
                    p = np.frombuffer(data, '<f4', 2*n, i).reshape(-1, 2)
                    lines.append(geo.LineString(p))
                    widths.append(width/2 if kind < 14 else 3.5)
                i += 8*n + 2*m
    return geo.STRtree(lines), np.array(widths)


with (root/'Routes.bin').open('rb') as file:
    n, m, labels = struct.unpack('<iii', file.read(12))
    for _ in range(labels):
        file.read(struct.unpack('<i', file.read(4))[0])
    xy = np.fromfile(file, '<f4', 2*n).reshape(n, 2).astype(float)
    counts = np.fromfile(file, '<i4', n)
    edges = np.fromfile(file, [('end','<i4'), ('name','<i4'), ('factor','<f4')], m)

start = np.repeat(np.arange(n), counts)
end = edges['end']
delta = xy[end] - xy[start]
length = np.linalg.norm(delta, axis=1)
reverse = csr_matrix((length, (end, start)), shape=(n, n))
tree = cKDTree(xy)
places = json.loads((root/'Places.json').read_text(encoding='utf8'))['places']
# Keep a spread of short, legible names, favouring the main directory entries.
targets = {}
for place in places:
    name = place['name']
    if place['group'] not in ('Neighbourhood', 'City highlights') or len(name) > 16 or name in targets:
        continue
    v = tree.query([place['sx'], place['sz']])[1]
    if all(math.dist(xy[v], xy[u]) > 1200 for u in targets.values()):
        targets[name] = v

corridors, widths = roads()
# Thin each travel direction independently. Keep both sides of divided roads.
sites = []
cells = defaultdict(list)
for i in np.flatnonzero((edges['factor'] <= 2.01) & (length > 6)):
    p = (xy[start[i]] + xy[end[i]])/2
    f = delta[i]/length[i]
    x, z = np.floor(p/60).astype(int)
    if any(math.dist(p, q) < 56 and np.dot(f, g) > .5
           for a in range(x-1,x+2) for b in range(z-1,z+2) for q,g in cells[a,b]):
        continue
    nearest = corridors.nearest(geo.Point(p))
    half = widths[nearest]
    if half < 2.4 or geo.distance(corridors.geometries[nearest], geo.Point(p)) > .25:
        continue
    pole = geo.Point(p + np.array([-f[1],f[0]])*(half+.84))
    close = corridors.query(pole, predicate='dwithin', distance=20)
    if np.any(geo.distance(corridors.geometries[close], pole) < widths[close]+.36):
        continue
    cells[x,z].append((p,f))
    sites.append((i,p,f,half))

print(len(sites), 'sites,', len(targets), 'centres', flush=True)
indices = np.array([s[0] for s in sites])
choices = defaultdict(dict)
for name, dest in targets.items():
    # Reverse traversal gives the actual next edge towards this destination.
    dist, step = dijkstra(reverse, indices=dest, return_predecessors=True, limit=8500)
    good = (step[start[indices]] == end[indices]) & (dist[end[indices]] > 720)
    for k in np.flatnonzero(good):
        i, p, f, half = sites[k]
        v = end[i]
        metres = length[i]/2 + dist[v]
        direct = math.dist(p,xy[dest])
        if direct < .6*metres or np.dot(xy[dest]-p,f) < -.25*direct:
            continue
        turn = 0
        while metres-dist[v] < 65:
            u = step[v]
            d = xy[u]-xy[v]
            angle = math.atan2(f[1]*d[0]-f[0]*d[1], np.dot(f,d))
            if abs(angle) > .64:
                # Don't advertise U-turns, bends or turns immediately below the board.
                if abs(angle) > 2.38 or metres-dist[v] < 23 or counts[v] < 2:
                    turn = None
                else:
                    turn = 1 if angle > 0 else -1
                break
            v = u
        if turn is None:
            continue
        if turn not in choices[k] or metres < choices[k][turn][0]:
            choices[k][turn] = (metres,name)

boards = []
cells.clear()
for k, options in sorted(choices.items(), key=lambda item: -len(item[1])):
    i, p, f, half = sites[k]
    x, z = np.floor(p/300).astype(int)
    if any(math.dist(p,q) < (265 if np.dot(f,g) > .45 else 48)
           for a in range(x-1,x+2) for b in range(z-1,z+2) for q,g in cells[a,b]):
        continue
    cells[x,z].append((p,f))
    rows = [dict(turn=t, name=name, metres=round(m)) for t,(m,name) in options.items()]
    rows.sort(key=lambda r: (abs(r['turn']),r['metres']))
    boards.append(dict(x=round(p[0],2), z=round(p[1],2), yaw=round(math.degrees(math.atan2(*f)),2),
                       half=round(half,2), rows=rows[:2]))
print(len(boards), 'boards,', sum(len(b['rows']) == 2 for b in boards), 'double')
assert all(700 < r['metres'] < 8500 for b in boards for r in b['rows'])
(root/'RoadSigns.json').write_text(json.dumps(dict(boards=boards),separators=(',',':')), encoding='utf8')
