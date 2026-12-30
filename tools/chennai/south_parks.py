"""Compile the OMR and GST clusters outside World.bin as an orbit-only study."""
import json
import math
import struct
from pathlib import Path

import mapbox_earcut
import numpy as np
import shapely as geo

from destinations import latin, root

SITES = {
    'Siruseri': 'w98357336 w98358103 w129081717 w549080432 w549133327 n5304289719 '
                'n6572344272 w699889519 w699889522 w699890112 n5304205191 r5310688',
    'Navalur': 'n3385582361 n3385585585 n5304607220 n9591525122 w355088432',
    'Estancia': 'w263483403 w263484104 w355603598 w1050482300',
    'Potheri': 'w188582618 w676318049 w616844036',
}
AREAS = {k: area for area, keys in SITES.items() for k in keys.split()}


def project(points):
    return (np.array(points)-[80.2, 13])*[108484, 110631]


def surfaces(shape):
    for part in geo.get_parts(shape):
        if part.geom_type != 'Polygon' or part.area < 6:
            continue
        part = geo.orient_polygons(part)
        rings = [np.array(r.coords[:-1]) for r in [part.exterior, *part.interiors]]
        pts = np.vstack(rings).round(2)
        ends = np.cumsum([len(r) for r in rings]).astype('uint32')
        triangles = mapbox_earcut.triangulate_float64(pts, ends)
        if not len(triangles):
            continue
        yield dict(points=pts.ravel().tolist(), edges=len(rings[0]), triangles=triangles.tolist())


def main():
    with (root/'World.bin').open('rb') as f:
        south = struct.unpack('<4f', f.read(16))[1]
    sites, features, campuses = [], [], {}
    for line in Path('.local/venues.ndjson').open(encoding='utf8'):
        a, k, t, q = json.loads(line)
        if k not in AREAS:
            continue
        name = latin(t.get('name:en') or t['name'])
        if a == 'a':
            region = geo.Polygon(project(q[0][0])).buffer(0)
            pt = region.representative_point()
            if k in ('w98357336', 'w263483403', 'w98358103'):
                campuses[k] = region
            radius = min(360, max(94, math.sqrt(region.area)*1.03))
        else:
            pt = geo.Point(project(q))
            radius = 160
        assert pt.y < south
        sites.append(dict(source=k, name=name, area=AREAS[k], x=round(pt.x,2), z=round(pt.y,2),
                          radius=round(radius,2)))
        features.append(dict(type='Feature', geometry=dict(type='Point',
            coordinates=[round(80.2+pt.x/108484,7),round(13+pt.y/110631,7)]),
            properties=dict(name=name, area=AREAS[k], source=k, routable=False)))
    assert len(sites) == len(AREAS)
    boundary = geo.union_all([geo.Point(s['x'],s['z']).buffer(s['radius']+235) for s in sites])
    layers = []
    for k, p in campuses.items():
        for row in surfaces(p):
            layers.append(dict(**row, source=k, kind=1 if k=='w98358103' else 2, height=0))
    for line in Path('.local/chennai.ndjson').open(encoding='utf8'):
        if not (line.startswith('["a"') or line.startswith('["w"') and '"highway"' in line):
            continue
        a, k, t, q = json.loads(line)
        point = q[0] if a=='w' else q[0][0][0]
        if point[1] > 12.862:
            continue
        if a=='w':
            if t.get('highway') in ('path','footway','steps','construction','proposed'):
                continue
            path = geo.LineString(project(q))
            if not boundary.intersects(path):
                continue
            width = 5 if t.get('highway') in ('primary','trunk','secondary') else 2.7
            shape = path.intersection(boundary).buffer(width, quad_segs=1, join_style='bevel')
            kind, height = 3, 0
        else:
            if 'building' not in t and t.get('natural')!='water':
                continue
            shell, *holes = [project(ring) for ring in q[0]]
            shape = geo.Polygon(shell, holes).buffer(0)
            if shape.area<45 or not boundary.covers(shape.representative_point()):
                continue
            if t.get('natural')=='water':
                kind, height = 4, 0
            else:
                kind = 5
                for code, site in [(6,'w98357336'),(7,'w263483403')]:
                    if campuses[site].covers(shape.representative_point()):
                        kind = code
                if k=='w1105742945':
                    kind = 8
                default = 5 if kind==6 else 4 if kind==7 or shape.area>800 else 2
                raw = t.get('building:levels','')
                levels = int(raw) if raw.isdigit() and int(raw)>0 else default
                h = t.get('height','').strip(' m')
                height = min(105, float(h) if h.replace('.','',1).isdigit() else levels*3.7)
                if kind==8:
                    height = 25
                if kind==6 and k.startswith('w110574'):
                    height = 9
        for row in surfaces(shape.simplify(.12)):
            layers.append(dict(**row, source=k, kind=kind, height=round(height,2)))
    # Seed planting only in open ground, clear of roofs, roads and water.
    occupied = geo.STRtree([geo.Polygon(np.asarray(layer['points']).reshape(-1, 2)[:layer['edges']])
                            for layer in layers if layer['kind']>=3])
    rng = np.random.default_rng(81)
    trees = []
    for campus in campuses.values():
        a,b,c,d = campus.bounds
        for x,z in rng.uniform([a,b],[c,d], (min(2400, int(campus.area/210)), 2)):
            pt = geo.Point(x,z)
            if campus.contains(pt) and not occupied.query(pt, predicate='dwithin', distance=5).size:
                trees.extend([round(x,2),round(z,2)])
    print(len(sites), 'sites', len(layers), 'surfaces', sum(x['kind']>=5 for x in layers), 'buildings')
    assert len([x for x in layers if x['kind']==8])==1
    (root/'SouthParks.json').write_text(json.dumps(dict(sites=sites, layers=layers, trees=trees),
        separators=(',',':'), allow_nan=False),encoding='utf8')
    Path('docs/Chennai-south.geojson').write_text(json.dumps(
        dict(type='FeatureCollection',features=features),indent=2),encoding='utf8')


if __name__=='__main__':
    main()
