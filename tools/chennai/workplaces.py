"""Bind employment sites to the packaged city. Run after colleges.py from the repo root."""
import csv
import json
import math
import re
import struct
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np
import shapely as geo

from colleges import buildings, root
from destinations import latin, network, read

GROUPS = ('Office', 'Commercial complex', 'Workshop', 'Industry')
# A campus, a building and an organisation occupying it can have different IDs.
# Keep the original destination/road IDs, sharing only the camera and tenant list.
ALIASES = {'Q17007967': 'w28225303', 'Q28169389': 'w1153743743',
           'w28234109': 'Q566225', 'w102580572': 'Q566225',
           'w1539684772': 'w1539684773'}
EXTRA = set("""
n1821078821 n2567455743 n3632309191 n4381055589 n5027815571 n5229552667
n11004539753 n11081775012 n11081775013 n11801745369 n11834575455 n14173012069
w132190862 w156250610 w211889963 w354258344 w354281556 w354532499 w354565775
w355022169 w355090891 w355615661 w442874736 w736521034 w1160809997 w1536001836
w1115505188 w1115505189
""".split())
# Display area and additional lookup names. Site positions always come from map data.
PARKS = {
    'Q566225': ('Taramani', 'tidel park chennai omr tharamani'),
    'w102580647': ('Taramani', 'iit madras research park iitmrp tharamani kanagam'),
    'w28225303': ('Manapakkam', 'dlf cybercity porur ramapuram mugalivakkam sez'),
    'w1153743743': ('Perungudi', 'wtc world trade centre omr brigade'),
    'w1115505188': ('Perungudi', 'wtc omr brigade'),
    'w1115505189': ('Perungudi', 'wtc omr brigade'),
    'w102580578': ('Taramani', 'ramanujan it city intellion park tril infopark tharamani omr'),
    'w32014471': ('Taramani', 'ascendas international tech park chennai itpc capitaland omr'),
    'w1539684773': ('Pattabiram', 'tidel park avadi'),
    'w1136406530': ('Guindy', 'olympia tech park sidco'),
    'w131425307': ('Perungudi', 'rmz millenia business park omr kandanchavadi'),
    'w158846663': ('Thoraipakkam', 'chennai one it sez thoraippakkam'),
    'w82874932': ('Sholinganallur', 'elcot sez elcosez omr'),
    'w132459611': ('Perungudi', 'global infocity sp infocity mapletree kandanchavadi omr'),
    'w35457760': ('Thoraipakkam', 'asv suntech omr'),
    'w746669341': ('Sholinganallur', 'tek meadows omr'),
    'w1558781672': ('Ambattur', 'ambit industrial estate'),
    'w363860550': ('Ambattur', 'kosmo one india land industrial estate'),
    'w1063644572': ('Pallavaram', 'itpc radial road capitaland'),
    'w1409128291': ('Pallavaram', 'embassy splendid tech zone radial road'),
    'n13011503001': ('Perungalathur', 'shriram gateway sez gst road'),
    'w767761372': ('Kandanchavadi', 'prince infocity omr'),
    'w540617460': ('Sholinganallur', 'futura omr'),
    'w354280578': ('Ambattur', 'prince info park'),
    'w354279961': ('Ambattur', 'prince info park'),
    'w1016681321': ('Guindy', 'olympia cyberspace'),
    'w132073133': ('Perungudi', 'cognizant tharamani omr'),
    'w154089806': ('Sholinganallur', 'hcl elcot sez'),
    'w158850084': ('Sholinganallur', 'infosys omr'),
    'w468136482': ('Sholinganallur', 'cts ckc campus elcot sez'),
}
ZONES = {
    'w23648236': ('Tambaram', 'mepz sanatorium gst road sez electronics exports'),
    'r21454021': ('Ambattur', 'industrial estate sidco'),
    'r21459081': ('Guindy', 'industrial estate thiru vi ka sidco'),
    'w175799894': ('Thirumudivakkam', 'sidco industrial estate'),
    'r21457151': ('Madhavaram', 'logistics warehouses'),
    'w28348128': ('Perambur', 'icf rail manufacturing'),
    'w907941491': ('Tiruvottiyur', 'royal enfield automotive'),
    'r8321893': ('Ennore', 'ashok leyland automotive'),
    'w53482205': ('Padi', 'lucas tvs automotive'),
    'w102565505': ('Manali', 'cpcl petroleum refinery'),
    'r2882852': ('Chennai Port', 'shipping logistics harbour'),
}
REGIONS = PARKS | ZONES
IT = re.compile(r'\b(?:tech park|techpark|it|infotech|software\w*|technologies|digital|'
                r'freshworks|infosys|paypal|cognizant|wipro|hcl|tcs|tata consult\w*|'
                r'capgemini|accenture|sutherland|cybertek|infocity|saas|systems|zilogic)\b', re.I)


def terms(name, sector='', it=False):
    words = ['jobs employment workplaces', sector]
    if it or IT.search(name) or sector in ('IT services', 'AI & Data Science', 'Cybersecurity', 'Fintech'):
        words.append('it software tech technology')
    for pattern, alias in [('tata consult', 'tcs'), ('cognizant', 'cts'), ('freshworks', 'saas'),
                           ('hewlett packard', 'hp'), ('hcl', 'hcltech'), ('l&t infotech', 'ltimindtree')]:
        if pattern in name.lower():
            words.append(alias)
    return ' '.join(filter(None, words))


def directory():
    data = read('Destinations.json')
    all_places = {p['source']: p for p in read('Places.json')['places'] + data['places'] + data['upgrades']}
    hosts = {k: p for k, p in all_places.items() if p['group'] in GROUPS or k in REGIONS or k in ALIASES}
    towns = [p for p in all_places.values() if p['group']=='Neighbourhood']
    outlines, tags = {}, {}
    roads, _ = network()
    with (root/'World.bin').open('rb') as f:
        playable = geo.box(*struct.unpack('<4f', f.read(16)))
    for line in Path('.local/venues.ndjson').open(encoding='utf8'):
        kind, key, info, coordinates = json.loads(line)
        if key not in hosts and key not in EXTRA:
            continue
        tags[key] = info
        if kind == 'a':
            rings = []
            for raw in coordinates:
                shell, *holes = [(np.array(r) - [80.2, 13])*[108484, 110631] for r in raw]
                rings.append(geo.Polygon(shell, holes).buffer(0))
            outlines[key] = geo.union_all(rings)
            point = outlines[key].representative_point()
        else:
            point = geo.Point((np.array(coordinates) - [80.2, 13])*[108484, 110631])
        if key in EXTRA and key not in all_places and playable.contains(point):
            name = latin(info.get('name:en') or info['name'])
            group = 'Industry' if re.search('industries|rubber|aluminium|witzenmann|clothing', name, re.I) else 'Office'
            nearest = min(towns, key=lambda p: math.hypot(p['x']-point.x, p['z']-point.y))
            area = {'w442874736':'Sholinganallur', 'w355022169':'Alwarpet', 'w211889963':'Teynampet',
                    'n11081775012':'Chromepet', 'n11081775013':'Chromepet'}.get(key, nearest['name'])
            hosts[key] = dict(name=name, source=key, group=group, area=area, x=point.x, z=point.y, extra=True)
    for key, p in hosts.items():
        assert playable.covers(geo.Point(p['x'], p['z'])), key
        if key in ALIASES:
            p['sx'], p['sz'] = (hosts[ALIASES[key]][v] for v in ('sx','sz'))
        elif p.get('extra'):
            p['sx'], p['sz'] = roads.data[roads.query([p['x'], p['z']])[1]]
        else:
            assert roads.query([p['sx'], p['sz']])[0] < .1, key
    with (root/'Grounds.bin').open('rb') as f:
        f.seek(struct.unpack('<i', f.read(4))[0]*4, 1)
        rows = struct.iter_unpack('<iB', f.read(struct.unpack('<i', f.read(4))[0]*5))
        protected = {record for record, use in rows if use != 5}
    protected |= {r for s in read('Colleges.json')['sites'] for r in s['blocks']}
    protected.update(p['record'] for k, p in all_places.items() if k not in hosts and p.get('record')
                     and p['group'] in ('Mall','School','Apartment','Hospital','University','College','Showroom'))
    return hosts, tags, outlines, protected


def match(hosts, outlines, protected):
    # Index the small set of sites. Traverse both building streams just once.
    ids = [k for k in hosts if k not in ALIASES and k != 'Q566225']
    regions = [outlines[k].buffer(.035) if k in outlines else
               geo.Point(hosts[k]['x'], hosts[k]['z']) for k in ids]
    index = geo.STRtree(regions)
    selected = defaultdict(list)
    blocks = {}
    for record, vertices, height in buildings():
        if record in protected:
            continue
        hits = index.query(geo.box(*vertices.min(axis=0), *vertices.max(axis=0)))
        if not len(hits):
            continue
        roof = geo.Polygon(vertices)
        if not roof.is_valid or roof.area < 35:
            continue
        # A company point must be inside the roof. A campus must contain it.
        # No nearest-wall fallback and no overlapping replacement meshes.
        owners = []
        for j in hits:
            k, area = ids[j], regions[j]
            if k in outlines:
                if not area.covers(roof):
                    continue
                if area.area > 100000 and roof.area < 350:
                    continue
                if area.area > 600000 and roof.area < 1600:
                    continue
            elif not roof.covers(area):
                continue
            owners.append((k not in REGIONS, area.area, k))
        if not owners:
            continue
        owner = min(owners)[2]
        blocks[record] = (owner, roof, height)
        for _, _, key in owners:
            selected[key].append(record)
    return blocks, selected


def camera(p, ids, blocks):
    # Frame the selected roof, or an oblique campus view for multi-block sites.
    x, z = p['x'], p['z']
    if not ids:
        return dict(cx=x, cz=z, aim=4, rise=55, dx=20, dz=-54)
    footprint = geo.union_all([blocks[r][1] for r in ids])
    a,b,c,d = footprint.bounds
    h = max(blocks[r][2] for r in ids)
    reach = min(270, max(26, h*1.26, max(c-a,d-b)*.83))
    if len(ids) == 1:
        poly = list(footprint.exterior.coords)
        edge = max(zip(poly, poly[1:]), key=lambda ab: math.dist(*ab))
        if p.get('record') in ids and p.get('span', 0) > 0:
            yaw = math.radians(p['facing'])
        else:
            yaw = math.atan2(edge[1][1]-edge[0][1], edge[0][0]-edge[1][0])
        yaw += .38
        return dict(cx=(a+c)/2, cz=(b+d)/2, aim=h*.48, rise=h*.75+reach*.19,
                    dx=math.sin(yaw)*reach, dz=math.cos(yaw)*reach)
    if max(c-a,d-b) > 580:
        # Keep a large industrial region's camera over the local part of the site.
        cx, cz = x, z
    else:
        cx, cz = (a+c)/2, (b+d)/2
    return dict(cx=cx, cz=cz, aim=h*.25, rise=reach*.78+h*.65, dx=reach*.42, dz=-reach*.88)


# Hand-composed viewpoints in the same east/north frame as the street tiles.
VIEWS = {
    'w1153743743': (4860,-4224,45,74,210,43),
    'w102580647': (4596,-1017,20,52,38,87),
    'w1539684773': (-15117,13747,39,51,43,-104),
    'w28225303': (-2680,2460,21,148,75,-269),
    'w1136406530': (388,1640,16,56,-43,-162),
    'w102580578': (5130,-955,24,125,168,133),
    'w32014471': (4998,-1640,19,116,146,-152),
    'Q566225': (5302,-1151,23,59,124,-143),
}


def main():
    hosts, tags, outlines, protected = directory()
    blocks, selected = match(hosts, outlines, protected)
    models = defaultdict(list)
    for r, (owner, roof, height) in blocks.items():
        assert r not in protected and height >= 2 and math.isfinite(height)
        models[owner].append(r)
    entries, coverage = [], []
    sites = {k: outlines[k] for k in REGIONS if k in outlines}
    for key, p in sorted(hosts.items()):
        site = ALIASES.get(key, key)
        host = hosts[site]
        related = [k for k, area in sites.items() if area.covers(geo.Point(p['x'], p['z']))]
        region = site if site in REGIONS else min(related, key=lambda k: sites[k].area, default=None)
        area, aliases = REGIONS.get(region, (p.get('area', ''), ''))
        words = terms(p['name'], it=tags.get(key, {}).get('office') == 'it')
        if region:
            words += ' ' + aliases
        if key=='w102580578':
            words += ' ramanujam sez'
        if key in REGIONS and key not in ('w1115505188', 'w1115505189'):
            words += ' employment hubs regions'
        if site in PARKS or re.search(r'\b(?:it|tech|technology) park\b', p['name'], re.I):
            words += ' it tech parks software'
        ids = selected[site]
        view = camera(host, ids, blocks)
        if site in VIEWS:
            view = dict(zip(('cx','cz','aim','rise','dx','dz'), VIEWS[site], strict=True))
        entry = dict(source=key, site=site, area=area, terms=words, blocks=sorted(models[key]),
                     mapped=bool(ids or site == 'Q566225'), **{k: round(v, 2) for k, v in view.items()})
        if p.get('extra'):
            entry.update(name=p['name'], group=p['group'], x=round(p['x'], 2), z=round(p['z'], 2))
        entries.append(entry)
        coverage.append([p['name'], p['group'], area, key, site, 'OSM / guide', p, len(ids)])
    tenants = []
    with Path(__file__).with_name('employers.csv').open(encoding='utf8') as f:
        for row in csv.DictReader(f):
            k = row['site']
            assert k in hosts and (selected[k] or k == 'Q566225'), k
            area = REGIONS.get(k, (hosts[k].get('area', ''),))[0]
            tenants.append(dict(**row, terms=terms(row['name'], row['sector'])))
            coverage.append([row['name'], row['sector'], area, '', k, row['reference'], hosts[k], len(selected[k])])
    assert len(set((t['site'], t['name'].casefold()) for t in tenants)) == len(tenants)
    print(len(entries), 'places', len(blocks), 'unique buildings', len(tenants), 'tenant listings')
    print('Views', Counter(e['mapped'] for e in entries))
    print('Park blocks', {k: len(selected[k]) for k in PARKS})
    data = dict(worldBytes=(root/'World.bin').stat().st_size, districtBytes=(root/'Districts.bin').stat().st_size,
                entries=entries, tenants=tenants)
    (root/'Workplaces.json').write_text(json.dumps(data, separators=(',', ':'), allow_nan=False), encoding='utf8')
    with Path('docs/Chennai-employment.csv').open('w', newline='', encoding='utf8') as f:
        w = csv.writer(f, lineterminator='\n')
        w.writerow(['Name','Category','Area','Place ID','Site ID','Source','Latitude','Longitude','Road gap m','Mapped roofs'])
        for name, group, area, key, site, ref, p, count in sorted(coverage, key=lambda r:r[0].casefold()):
            w.writerow([name,group,area,key,site,ref,round(13+p['z']/110631,7),round(80.2+p['x']/108484,7),
                        round(math.hypot(p['sx']-p['x'],p['sz']-p['z']),1), count if site!='Q566225' else 'landmark'])


if __name__ == '__main__':
    main()
