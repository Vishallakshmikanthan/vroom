"""Compile Chennai teaching blocks and source-specific campus views.

Run from the repository root after destinations.py. Ground truth for a roof
is a mapped outline or a pin actually inside it, never a proximity radius.
"""
import csv
import json
import math
import re
import struct
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np
import shapely as geo

from heights import root, records

ACADEMIC = ('College', 'University')
# Duplicate node, Wikidata and area identities in the existing guide.
# Resolve these to the same campus instead of moving to a neighbouring roof.
ALIASES = {
    'Q7529010': 'w217860912', 'Q3523242': 'w28162037', 'Q3276757': 'r14377740',
    'Q6694542': 'w24375417', 'Q8030853': 'w28152150', 'Q15270388': 'w24483965',
    'Q17054255': 'w28507322', 'Q6728493': 'w30749075', 'Q6973705': 'w31240968',
    'n612556884': 'w32551143', 'n5231956170': 'w634149700',
    'n3615415200': 'w355663420', 'n5964208543': 'w37133365',
    'n4421925894': 'w24375417', 'n4421948894': 'w28152150',
    'n12470984409': 'w28120384', 'n11004539791': 'w82874918',
    'n2117666024': 'w1409953860', 'n9333222435': 'w1409953860',
}
# These buildings already exist in the landmark atlas. Their corresponding
# pin lies in a hole left by the city compiler, so preserve the original pose.
LANDMARKS = {
    'Q5303959': 'w1122111817', 'w1122111817': 'w1122111817',
    'Q3577799': 'Q3577799', 'w33622823': 'Q3577799',
    'Q165053': 'Q165053', 'n5846492985': 'Q165053',
    'r2451721': 'Q165053', 'w24831558': 'Q165053',
}
# The school tag is also used on several degree-granting institutions.
# Junior colleges and schools sharing the name of a college are excluded.
SCHOOL_PINS = {
    'n4421925894', 'n4231249091', 'n1330443392', 'n2064178200', 'n2059560611',
    'n2117666024', 'n4929975722', 'n4290851202', 'n4421948894',
}


def guide():
    rows = csv.DictReader(Path('docs/Chennai-coverage.csv').read_text(encoding='utf-8-sig').splitlines())
    areas = json.loads(Path('chennai_all_zones.json').read_bytes())['batches']
    entries = (e for b in areas for e in b['entries'])
    original = set()
    for e, row in zip(entries, rows, strict=True):
        assert row['Name'] == e['name']
        if e['category'] == 'colleges_and_universities' and row['Source id']:
            original.add(row['Source id'])
    atlas = json.loads((root/'Places.json').read_bytes())
    shops = json.loads((root/'Destinations.json').read_bytes())
    places = {p['source']: p for p in atlas['places'] + shops['places'] + shops['upgrades']}
    selected = original | SCHOOL_PINS | LANDMARKS.keys()
    pins = {i: p for i, p in places.items() if (i in selected or p['group'] in ACADEMIC)
            and p['group'] not in ('Railway', 'Metro', 'Bus stop', 'Bus terminus')}
    return places, pins


def plots(places, pins):
    # Keep the original amenity assignments ahead of supplementary land-use
    # and individual building outlines where polygons nest or overlap.
    plots = {}
    extra = {}
    outlines = {}
    with (root/'World.bin').open('rb') as f:
        playable = geo.box(*struct.unpack('<4f', f.read(16)))
    with open('.local/chennai.ndjson', encoding='utf8') as source:
        for line in source:
            if not line.startswith('["a"'):
                continue
            _, ref, tags, polygons = json.loads(line)
            campus = tags.get('amenity') in ('college', 'university')
            land = tags.get('landuse') in ('college', 'university') and ref != 'w47415300'
            if not (campus or land or ref in pins):
                continue
            rings = []
            for polygon in polygons:
                shell, *holes = [(np.array(ring)-[80.2, 13])*[108484, 110631] for ring in polygon]
                area = geo.Polygon(shell, holes).buffer(0)
                if not area.is_empty:
                    rings.append(area)
            if not rings:
                continue
            area = geo.union_all(rings)
            outlines[ref] = area
            if campus and 'building' not in tags and area.area > 500:
                plots[ref] = area
            elif land or campus or ref in pins and tags.get('building') in ('college', 'university'):
                extra[ref] = area
            if (land or campus) and ref not in places and tags.get('name'):
                at = area.representative_point()
                if not playable.contains(at):
                    continue
                pins[ref] = dict(source=ref, name=tags.get('name:en') or tags['name'],
                                 group='College', x=at.x, z=at.y)
    return plots, extra, outlines


def buildings():
    skip = set(json.loads((root/'Places.json').read_bytes())['replaced'])
    skip.update(json.loads((root/'Hubs.json').read_bytes())['remove'])
    with (root/'Heights.bin').open('rb') as f:
        f.seek(8)
        heights = dict(struct.iter_unpack('<iH', f.read(struct.unpack('<i', f.read(4))[0]*6)))
    for name, offset in [('Grounds.bin', 0), ('Districts.bin', 8)]:
        with (root/name).open('rb') as f:
            f.seek(offset)
            skip.update(np.fromfile(f, '<i4', struct.unpack('<i', f.read(4))[0]))
            if name == 'Districts.bin':
                for _ in range(struct.unpack('<i', f.read(4))[0]):
                    x, z, size, count, trees = struct.unpack('<iiiHH', f.read(16))
                    for _ in range(count):
                        record = -f.tell()
                        height, n, m = struct.unpack('<HBB', f.read(4))
                        points = np.frombuffer(f.read(n*8), '<f4').reshape(-1, 2)
                        f.seek(m, 1)
                        if height >= 29:
                            yield record, points, height*.1
                    f.seek(8*trees, 1)
    for record, kind, h, points in records():
        if kind < 4 and h >= 2.9 and record not in skip:
            yield record, points, heights[record]*.1 if record in heights else h


def non_college_uses():
    with (root/'Grounds.bin').open('rb') as f:
        f.seek(struct.unpack('<i', f.read(4))[0]*4, 1)
        rows = struct.iter_unpack('<iB', f.read(struct.unpack('<i', f.read(4))[0]*5))
        return {record for record, use in rows if use != 2}


def match(plots, extra, outlines, pins, protected):
    ids = [*plots, *extra]
    # Street vertices have been rounded to float32. Allow 2 cm at an edge
    # shared with the source outline and use the outer ring of a courtyard
    # block when the city mesh has already filled in its light well.
    shapes = [g.buffer(.02) for g in plots.values()]
    shapes.extend((geo.Polygon(g.exterior) if g.geom_type=='Polygon' else g).buffer(.02)
                  for g in extra.values())
    tree = geo.STRtree(shapes)
    points = {k: geo.Point(p['x'], p['z']) for k, p in pins.items()}
    # Retain only actual named standalone roofs and the two mixed-use teaching
    # hospitals. An institution covering many departments is handled below.
    single = defaultdict(list)
    for i, p in pins.items():
        if p.get('record') and i not in plots and i not in ALIASES:
            single[p['record']].append(i)
    matched = defaultdict(list)
    roofs = {}
    direct = {}
    for record, vertices, h in buildings():
        hits = tree.query(geo.Point(vertices[0]))
        if not len(hits) and record not in single:
            continue
        roof = geo.Polygon(vertices)
        if roof.area < 35 or not roof.is_valid:
            continue
        owner = None
        if roof.area >= 65:
            for j in sorted(hits, key=lambda j: (j >= len(plots), shapes[j].area, ids[j])):
                if shapes[j].covers(roof):
                    owner = ids[j]
                    break
        if record not in protected:
            for i in single.get(record, ()):
                area = outlines.get(i)
                # Point features require containment. For a named mapped
                # building the pin may lie in a courtyard of the actual roof.
                if area is None:
                    valid = roof.covers(points[i])
                else:
                    valid = area.intersection(roof).area >= .8*roof.area
                if valid:
                    direct[i] = record
                    owner = owner or i
        if owner:
            matched[owner].append(record)
            roofs[record] = (vertices.astype(float), round(h, 2), roof, owner)
    return matched, roofs, direct

def frontage(p, record, roofs, index, busy):
    verts, height, roof, owner = roofs[record]
    # The world compiler emits counterclockwise rings. A shorter edge with
    # a clear approach is preferable to a long inward-facing courtyard wall.
    incoming = p.get('record') == record
    edges = []
    for i, (a, b) in enumerate(zip(verts, np.roll(verts, -1, axis=0))):
        w = math.dist(a, b)
        if w < .1:
            continue
        right = (b-a)/w
        back = np.array([-right[1], right[0]])
        if not roof.exterior.is_ccw:
            back = -back
        mid = (a+b)*.5
        depth = max((verts-mid) @ back)
        if depth < .1:
            continue
        path = geo.LineString([mid-back*.08, mid-back*min(40., max(w*.83, height*1.3, 15.))])
        daylight = not len(index.query(path, predicate='intersects'))
        span = np.ptp(verts @ right)
        score = min(w, 65.) + 28*daylight + 12*(w >= 9)
        if incoming and i == p.get('edge'):
            score += 12
        if (record, i) in busy and busy[record, i] != p['source']:
            score -= 45
        anchor = mid + back*depth*.5
        edges.append((score, dict(edge=i, length=w, width=w, span=span, depth=depth, height=height,
                                  x=anchor[0], z=anchor[1], yaw=math.degrees(math.atan2(*back)))))
    return max(edges, key=lambda choice: choice[0])[1]


def overview(p, area):
    # An area with no verified roof can still be seen from above. Keep a
    # point exactly where it was surveyed instead of borrowing a nearby wall.
    if area is None:
        return dict(x=p['x'], z=p['z'], width=0, depth=0, yaw=p.get('angle', 0))
    rect = area.minimum_rotated_rectangle
    a, b, c, *_ = rect.exterior.coords
    if math.dist(b, c) > math.dist(a, b):
        a, b, c = b, c, rect.exterior.coords[3]
    return dict(x=rect.centroid.x, z=rect.centroid.y, width=math.dist(a, b), depth=math.dist(b, c),
                yaw=math.degrees(math.atan2(c[0]-b[0], c[1]-b[1])))


def views(places, pins, outlines, matched, roofs, direct, protected):
    roof_ids = list(roofs)
    index = geo.STRtree([r[2] for r in roofs.values()])
    busy = {(p['record'], p['edge']): k for k, p in places.items() if p.get('record')}
    standalones = {k for k in matched if k not in outlines}
    for source, pin in sorted(pins.items()):
        site = ALIASES.get(source, source)
        p = pins.get(site, pin)
        view = dict(source=source, site=site, record=0, edge=-1, length=0, span=0, height=0)
        if source not in places:
            view['name'] = pin['name']
        if source in LANDMARKS:
            landmark = places[LANDMARKS[source]]
            view.update(site=landmark['source'], kind='landmark', x=landmark['x'], z=landmark['z'],
                        width=0, depth=0, yaw=landmark['yaw'])
        else:
            area = outlines.get(site)
            options = [r for r in matched.get(site, ()) if r not in protected]
            record = direct.get(site)
            # A named point inside a campus can be an individual building.
            # It must be under the correct roof, not merely near one.
            if not record and area is None and site not in standalones:
                at = geo.Point(p['x'], p['z'])
                if p.get('record') in roofs and roofs[p['record']][2].covers(at):
                    record = p['record']
            # Areas nested inside another campus may share streamed records.
            if not record and not options and area is not None and p.get('record') in roofs:
                candidate = roofs[p['record']][2]
                if area.intersection(candidate).area >= .8*candidate.area:
                    record = p['record']
            if not record and not options and area is not None and area.area<25000:
                # Named building within a larger campus polygon. Test both
                # directions to avoid selecting e.g. a small neighbouring shed.
                shell = geo.Polygon(area.exterior) if area.geom_type=='Polygon' else area
                for j in index.query(shell, predicate='intersects'):
                    r = roof_ids[j]
                    candidate = roofs[r][2]
                    if r not in protected and shell.intersection(candidate).area >= .88*max(shell.area, candidate.area):
                        record = r
                        break
            if record in protected:
                record = None
            if record or options:
                kind = 'building' if record else 'campus'
                if not record:
                    # A campus pin is an overview of the largest verified
                    # block. It does not assert that it is an admin building.
                    record = max(options, key=lambda k: (roofs[k][2].area, k))
                view.update(record=record, site=roofs[record][3], kind=kind)
                view.update(frontage(p, record, roofs, index, busy))
            else:
                view.update(kind='boundary' if area is not None else 'point')
                view.update(overview(p, area))
        yield {k: round(float(v), 3) if isinstance(v, (float, np.floating)) else v for k, v in view.items()}


def main():
    places, pins = guide()
    original, extra, outlines = plots(places, pins)
    protected = non_college_uses()
    matched, roofs, direct = match(original, extra, outlines, pins, protected)
    cameras = list(views(places, pins, outlines, matched, roofs, direct, protected))
    assert len(cameras) == len(pins)
    assert all(i in pins for i, p in places.items() if p['group'] in ACADEMIC)
    assert sum(map(len, matched.values())) == len(roofs)
    for v in cameras:
        if not v['record']:
            assert v['edge'] == -1
            continue
        ring, _, roof, site = roofs[v['record']]
        assert site == v['site'] and v['record'] not in protected
        edge = v['edge']
        midpoint = (ring[edge]+ring[(edge+1) % len(ring)])*.5
        yaw = math.radians(v['yaw'])
        center = np.array([v['x'], v['z']])
        assert math.dist(center - np.array([math.sin(yaw), math.cos(yaw)])*v['depth']*.5, midpoint) < .01
    data = dict(worldBytes=(root/'World.bin').stat().st_size, districtBytes=(root/'Districts.bin').stat().st_size,
                sites=[dict(source=k, blocks=sorted(v)) for k, v in sorted(matched.items())], views=cameras)
    print(len(matched), 'areas with', len(roofs), 'records,', len(roofs.keys()-protected), 'teaching blocks')
    print(len(cameras), 'views', Counter(v['kind'] for v in cameras))
    (root/'Colleges.json').write_text(json.dumps(data, separators=(',', ':'), allow_nan=False), encoding='utf8')
    # Account for aliases and unmapped sites explicitly in the coverage report.
    with Path('docs/Chennai-campus-coverage.csv').open('w', newline='', encoding='utf-8-sig') as f:
        writer = csv.writer(f)
        writer.writerow(['Directory source name', 'Source ID', 'Site ID', 'Map evidence', 'Building record', 'Mapped blocks in site'])
        for v in sorted(cameras, key=lambda row: pins[row['source']]['name'].casefold()):
            name = pins[v['source']]['name']
            if v['source'] == 'w102655671':
                name = 'Sri Sairam Institutions'
            writer.writerow([name, v['source'], v['site'], v['kind'], v['record'] or '',
                             sum(r not in protected for r in matched.get(v['site'], ()))])


if __name__ == '__main__':
    main()
