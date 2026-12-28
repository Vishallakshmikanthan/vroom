"""Bake Chennai destinations, street-facing shop bays and kerbside stops from the city extract."""
from collections import Counter, defaultdict
import json
import math
from pathlib import Path
import re
import struct
import unicodedata

import numpy as np
from scipy.spatial import cKDTree
import shapely as geo

from neighbourhoods import protected_sites, records, root
from brands import logo_for


def read(filename):
    return json.loads((root/filename).read_text(encoding='utf8'))


def xy(lon, lat):
    return round((lon-80.2)*108484, 2), round((lat-13)*110631, 2)


def category(tags, name):
    shop, amenity = tags.get('shop'), tags.get('amenity')
    building, land, office = tags.get('building'), tags.get('landuse'), tags.get('office')
    if tags.get('highway') == 'bus_stop':
        return 'Bus stop'
    if amenity == 'bus_station':
        return 'Bus terminus'
    if amenity in ('cinema', 'theatre'):
        return 'Cinema' if amenity == 'cinema' else 'Theatre'
    if amenity in ('restaurant', 'cafe', 'fast_food', 'food_court', 'ice_cream', 'bar', 'pub'):
        return 'Restaurant' if amenity == 'restaurant' else 'Cafe & food'
    if shop in ('car', 'motorcycle', 'appliance', 'electronics', 'furniture'):
        return 'Showroom'
    if shop == 'mall' or shop and re.search(r'\bmall\b',name,re.I) and shop in ('department_store','supermarket'):
        return 'Shop' if name.lower()=='viveks home needs shop' else 'Mall'
    if shop in ('department_store', 'supermarket', 'hypermarket') or amenity == 'marketplace':
        return 'Shopping'
    if shop in ('clothes', 'fabric', 'shoes', 'jewelry', 'watches', 'fashion_accessories'):
        return 'Fashion & jewellery'
    if shop and shop not in ('vacant', 'no', 'closed', 'construction'):
        return 'Shop'
    if tags.get('building') and re.fullmatch(r'(?:super )?saravana stores(?:, porur)?|max fashions?|pantaloons', name, re.I):
        return 'Shopping'
    if amenity in ('hospital', 'college', 'university', 'school', 'fuel', 'pharmacy', 'police', 'library', 'bank', 'post_office', 'fire_station'):
        return amenity.replace('_', ' ').title()
    if amenity == 'place_of_worship':
        return 'Place of worship'
    if tags.get('leisure') in ('park', 'stadium'):
        return tags['leisure'].title()
    if tags.get('tourism') in ('hotel', 'museum', 'attraction'):
        return tags['tourism'].title()
    if tags.get('historic') in ('monument', 'memorial', 'fort'):
        return 'Heritage'
    if amenity in ('clinic','dentist','doctors','veterinary','blood_bank') or tags.get('healthcare'):
        return 'Clinic'
    if amenity in ('events_venue','conference_centre','community_centre','townhall','arts_centre'):
        return 'Hall'
    if amenity == 'kindergarten':
        return 'School'
    if tags.get('leisure') in ('fitness_centre','sports_centre','sports_hall','water_park','amusement_arcade'):
        return 'Sports & leisure'
    if amenity or building in ('house','detached','construction','no','roof') or land == 'construction':
        return
    if tags.get('craft'):
        return 'Workshop'
    if building in ('industrial','warehouse') or land == 'industrial' or tags.get('industrial'):
        return 'Industry'
    if office == 'courier':
        return 'Courier'
    if office == 'government' or building in ('public','civic'):
        return 'Public office'
    if office or building == 'office':
        return 'Office'
    if not (building or land in ('commercial','retail','residential','apartments')):
        return
    if re.search(r'\bmall\b',name,re.I):
        return 'Mall'
    if re.search(r'\b(?:cinemas?|theatres?|S2 Theyagaraja)\b',name,re.I):
        return 'Cinema'
    if re.search(r'\b(?:apartments?|appartments?|flats?|residences?|residency|enclave|casagrand|ramaniyam|ceebros)\b',name,re.I) or building=='apartments' or land=='apartments':
        return 'Apartment'
    if re.search(r'\b(?:pvt|ltd|limited|technologies|software|solutions|infotech|it park|tech park|techpark|business park|tcs|wipro|infosys|cognizant|finance)\b',name,re.I):
        return 'Office'
    if re.search(r'\b(?:factories|factory|industries|industrial|manufacturing|mills|refinery|foundry|warehouse)\b',name,re.I):
        return 'Industry'
    if re.search(r'\b(?:mahal|mandapam|marriage hall|auditorium)\b',name,re.I) or building=='marriage_hall':
        return 'Hall'
    if re.search(r'\b(?:restaurant|biryani|cafe|bakery|sweets|ice cream|ibaco|aavin|coffee)\b',name,re.I):
        return 'Cafe & food'
    if re.search(r'\b(?:supermarket|hypermarket|super market|shopping|plaza|shopping complex)\b',name,re.I) or land=='retail':
        return 'Shopping'
    if re.search(r'\b(?:stores?|shops?|mart|textiles|fashions?|jewellers|silks|dresses|mobiles|furniture|electronics|showroom|vasanth & co|bookshop|pharmacy)\b',name,re.I) or building=='retail':
        return 'Shop'
    if building in ('school','college','university','hospital','hotel','bank'):
        return building.title()
    if building=='commercial' or land=='commercial':
        return 'Commercial complex'


def brand(name, group):
    low = name.lower()
    if re.fullmatch(r'(?:reliance )?trends(?: woman)?', low):
        return 'trends'
    for key in ('bilal', 'pothys', 'saravana stores', 'pantaloons', 'pvr'):
        if re.search(r'\b'+key+r'\b', low):
            return key
    if group in ('Fashion & jewellery', 'Shopping') and re.match(r'^max\b', low):
        return 'max'
    return ''


def latin(value):
    value = value.replace('’',"'").replace('–','-').replace('é','e')
    return ' '.join(unicodedata.normalize('NFKD',value).encode('ascii','ignore').decode().split())


def directory(guide):
    existing = {p['source']:p for p in guide['places']}
    towns = [p for p in guide['places'] if p['group']=='Neighbourhood']
    town_index = cKDTree([(p['x'],p['z']) for p in towns])
    # Attribution and street references for these high-profile locations are in docs/Chennai-places.md.
    districts = {'triplicane-bilal':'Anna Salai / Triplicane','n13935509159':'Akkarai / ECR',
                 'w634144271':'Anna Nagar West / Thirumangalam','w154030370':'Royapettah',
                 'r15321422':'Velachery','w1132414645':'Velachery','w396824231':'Velachery',
                 'w1128509238':'Anna Salai','w29267290':'Mylapore','w355637768':'Vadapalani',
                 'w1552400417':'VR Chennai / Anna Nagar','w635188365':'Padi',
                 'w1534023217':'Padi','w1534023218':'Padi','w1559399089':'Porur'}
    features = [('triplicane-bilal', 'Mount Road Bilal', 'Restaurant', xy(80.26740,13.06606),{})]
    for line in open('.local/venues.ndjson',encoding='utf8'):
        kind, source, tags, shape = json.loads(line)
        old = existing.get(source)
        if old and (old['model'] or old['group'] in ('Neighbourhood','Heritage') or tags.get('railway') or tags.get('highway')):
            continue
        name = latin(tags.get('name:en') or tags.get('name','')) or latin(tags.get('brand:en') or tags.get('brand',''))
        group = category(tags,name)
        if not group or (len(name)<2 and name!='W') or name.lower() in ('yes','no','unknown','unnamed','private','building','home','house','empty ground'):
            continue
        if old and group not in ('Mall','Shopping','Office','Industry','Apartment','Commercial complex','Cinema','Theatre','Hotel','Hospital','School','University','College','Hall','Shop','Showroom'):
            continue
        if group=='Apartment' and re.fullmatch(r'(block )?[a-z]?\d{0,3}( block)?|apartments?|flats?',name,re.I):
            continue
        if kind == 'n':
            pin = xy(*shape)
        else:
            polygon = max((geo.Polygon(rings[0]) for rings in shape), key=lambda p:p.area)
            pin = xy(*polygon.representative_point().coords[0])
        if not (-18550 < pin[0] < 16272 and -16041 < pin[1] < 25555):
            continue
        features.append((source,name,group,pin,tags))
    seen = defaultdict(list)
    places = []
    for source,name,group,pin,tags in sorted(features,key=lambda row:row[0] not in existing):
        key = re.sub('[^a-z0-9]', '', name.lower()).replace('chennaicitycenter','chennaiciticenter')
        if source in ('n6239054386','w211774101','w1542982524','w198258763'):
            # Duplicate tenant or campus records for VR, Citi Center, Padi and Grand Square.
            continue
        if not key or any(math.dist(pin,p)<(6 if group=='Bus stop' else 25) for p in seen[key]):
            continue
        seen[key].append(pin)
        style = brand(name,group)
        if style == 'max':
            name = 'Max Fashion'
        if name.lower() == 'reliance trends':
            name = 'Reliance Trends'
        x,z = pin
        area = latin(tags.get('addr:suburb','')) or towns[town_index.query(pin)[1]]['name']
        if 3000<x<4070 and 3720<z<4870:
            area = 'T. Nagar'
        if -6600<x<-5860 and -4930<z<-4400:
            area = 'Chromepet / GST Road'
        p = dict(source=source,name=name,group=group,area=districts.get(source,area),
                 x=x,z=z,style=style,model='')
        mark = logo_for(name,group,latin(tags.get('brand:en') or tags.get('brand','')))
        if mark:
            p['logo'] = mark
        if street:=latin(tags.get('addr:street','')):
            p['street'] = street
        places.append(p)
    # Give the main branches first choice of a wall where several occupants share a roof.
    first = ['triplicane-bilal','w1127416926','w635188365','w819428970','w199149149','w356192719','w1552400417']
    places.sort(key=lambda p:(first.index(p['source']) if p['source'] in first else len(first),
                              not p['style'],p['group']!='Mall',not p.get('logo'),p['group'] not in ('Cinema','Showroom','Shopping'),p['name'].lower()))
    return places


def network():
    with (root/'Routes.bin').open('rb') as f:
        n,m,labels = struct.unpack('<iii', f.read(12))
        for _ in range(labels):
            f.read(struct.unpack('<i', f.read(4))[0])
        pts = np.fromfile(f,'<f4',2*n).reshape(-1,2).astype(float)
        first = np.cumsum(np.fromfile(f,'<i4',n))-1
        ends = np.fromfile(f,[('end','<i4'),('name','<i4'),('cost','<f4')],m)['end']
    return cKDTree(pts),pts[ends[first]]-pts


def geometry(guide):
    hubs = read('Hubs.json')
    skip = set(guide['replaced']) | set(hubs['remove'])
    with (root/'Grounds.bin').open('rb') as f:
        skip.update(np.fromfile(f,'<i4',struct.unpack('<i',f.read(4))[0]))
        campus = set(np.fromfile(f,[('id','<i4'),('kind','u1')],struct.unpack('<i',f.read(4))[0])['id'])
    shapes, ids, roads, widths, obstacles = [],[],[],[],list(protected_sites(guide['places']))
    obstacles.extend(geo.Point(s['ex'],s['ez']).buffer(5) for s in hubs['sites'])
    obstacles.extend(geo.Polygon(np.array(t['points']).reshape(-1,2)) for t in hubs['air'])
    with (root/'Districts.bin').open('rb') as f:
        f.seek(8)
        skip.update(np.fromfile(f,'<i4',struct.unpack('<i',f.read(4))[0]))
        for _ in range(struct.unpack('<i',f.read(4))[0]):
            x,z,size,count,trees = struct.unpack('<iiiHH',f.read(16))
            for _ in range(count):
                ids.append(-f.tell())  # Negative IDs address the satellite overlay.
                h,v,m = struct.unpack('<HBB',f.read(4))
                shapes.append(geo.Polygon(np.frombuffer(f.read(8*v),'<f4').reshape(-1,2)))
                f.seek(m,1)
            f.seek(8*trees,1)
    for record,k,h,pts in records():
        if record in skip:
            continue
        if k<5:
            shapes.append(geo.Polygon(pts))
            ids.append(0 if k==4 or h<2.95 else record)
        elif 11<=k<=13:
            roads.append(geo.LineString(pts))
            widths.append(h/2)
        elif k in (14,15):
            obstacles.append(geo.LineString(pts).buffer(3.5))
        elif k in (5,8):
            obstacles.append(geo.Polygon(pts))
    return geo.STRtree(shapes), ids, geo.STRtree(roads), np.array(widths), geo.STRtree(obstacles), campus


def wall(pin, roofs, ids, roads, used, featured, campus, group):
    # Keep a single tenant per wall. Prefer a wide outside face looking onto a road.
    options = []
    candidates = roofs.query(pin,predicate='dwithin',distance=12 if featured else 5)
    inside = [i for i in candidates if roofs.geometries[i].covers(pin)]
    for index in inside or candidates:
        record = ids[index]
        if not record or record in campus and group not in CIVIC:
            continue
        roof = roofs.geometries[index]
        gap = roof.distance(pin)
        if gap and roads.query(geo.LineString([pin,roof.exterior.interpolate(roof.exterior.project(pin))]),predicate='intersects').size:
            continue
        ring = np.asarray(roof.exterior.coords)
        for edge,(a,b) in enumerate(zip(ring,ring[1:])):
            length = math.dist(a,b)
            if length<4.3 or (record,edge) in used:
                continue
            d = (b-a)/length
            normal = np.array([d[1],-d[0]])
            mid = (a+b)/2
            # Long blocks may span an entire street. Keep the sign near its pin.
            span = min(length, 38 if group=='Mall' else 28 if featured else 16)
            offset = np.clip((np.asarray(pin.coords[0])-mid)@d, (span-length)/2, (length-span)/2)
            mid = mid + d*offset
            face = geo.Point(mid)
            reach = 120 if group in CIVIC or group in ('Mall','Industry') else 65
            hits = roads.query(face,predicate='dwithin',distance=reach)
            if not len(hits):
                continue
            links = roads.geometries[hits]
            toward = geo.get_coordinates(geo.line_interpolate_point(links,geo.line_locate_point(links,face)))-mid
            lengths = np.linalg.norm(toward,axis=1)
            visible = (lengths>=1) & (lengths<reach) & (toward@normal>.35*lengths)
            if not visible.any():
                continue
            nearest = np.where(visible,lengths,np.inf).argmin()
            dist,toward = lengths[nearest],toward[nearest]
            if roofs.query(geo.LineString([mid+normal*.15, mid+normal*min(dist,3)]), predicate='intersects').size:
                continue
            score = gap*6 + dist + face.distance(pin)*.38 - span*.85 - min(9,toward@normal*.52)
            if featured:
                # A nearby service lane can point straight at a neighbouring wall.
                approach = geo.LineString([mid+normal*.15,mid+normal*min(18,length*.8)])
                if roofs.query(approach,predicate='intersects').size:
                    score += 40
                if not roads.query(approach,predicate='intersects').size:
                    score += 6
            options.append((score,record,edge,mid,normal,span))
    if not options:
        return {}
    _,record,edge,mid,n,length = min(options,key=lambda v:v[:3])
    used.add((record,edge))
    return dict(record=record,edge=edge,fx=round(mid[0],2),fz=round(mid[1],2),
                facing=round(math.degrees(math.atan2(*n)),2),span=round(length,2))


def stop(pin, roofs, roads, widths, obstacles, prior, sign=False):
    candidates = []
    for i in roads.query(pin,predicate='dwithin',distance=18):
        line = roads.geometries[i]
        t = line.project(pin)
        d = np.subtract(line.interpolate(min(line.length,t+2)).coords[0],line.interpolate(max(0,t-2)).coords[0])
        if np.linalg.norm(d)<.2:
            continue
        d /= np.linalg.norm(d)
        base = np.array(line.interpolate(t).coords[0])
        n = np.array([d[1],-d[0]])
        if (base-np.array(pin.coords[0]))@n < 0:
            n = -n
        for shift in (0,3,-3,6,-6):
            p = base+d*shift-n*(widths[i]+1.48)
            candidates.append((geo.Point(p).distance(pin),p,d,n))
    for shelter in ((False,) if sign else (True,False)):
        for dist,p,d,n in sorted(candidates,key=lambda c:c[0]):
            if dist>(12 if sign else 16):
                break
            if sign and roads.query(geo.LineString([pin,geo.Point(p)]),predicate='intersects').size:
                continue
            a,b = (d*2.85,n*1.05) if shelter else (d*1.18,n*.28)
            pad = geo.Polygon([p-a-b,p+a-b,p+a+b,p-a+b])
            near = roads.query(pad,predicate='dwithin',distance=11)
            if (geo.distance(roads.geometries[near],pad)<widths[near]+.12).any():
                continue
            if any(layer.query(pad,predicate='intersects').size for layer in (roofs,obstacles)):
                continue
            cell = tuple(np.floor(p/6).astype(int))
            if any(math.dist(p,v)<6 for i in (-1,0,1) for j in (-1,0,1)
                   for v in prior.get((cell[0]+i,cell[1]+j),())):
                continue
            prior[cell].append(p)
            return dict(fx=round(p[0],2),fz=round(p[1],2),facing=round(math.degrees(math.atan2(*n)),2),
                        span=5.4 if shelter else 2.1)
    return {}


CIVIC = {'Hospital','School','College','University','Clinic','Library','Police','Fire Station',
         'Post Office','Public office','Museum','Hall'}
FRONTAGES = CIVIC | {'Shopping','Restaurant','Showroom','Fashion & jewellery','Cinema','Theatre',
                     'Shop','Cafe & food','Bank','Pharmacy','Hotel','Mall','Industry',
                     'Apartment','Office','Commercial complex','Workshop','Sports & leisure','Courier'}


def main():
    guide = read('Places.json')
    places = directory(guide)
    graph, headings = network()
    roofs,ids,roads,widths,obstacles,campus = geometry(guide)
    used, prior = set(), defaultdict(list)
    existing = {p['source'] for p in guide['places']}
    # Give transit priority over secondary roadside signs.
    for p in places:
        if p['group'] in ('Bus stop','Bus terminus'):
            p.update(stop(geo.Point(p['x'],p['z']),roofs,roads,widths,obstacles,prior))
    malls = {}
    for p in places:
        if p['group']=='Mall':
            pin = geo.Point(p['x'],p['z'])
            p.update(wall(pin,roofs,ids,roads,used,True,campus,p['group']))
            if p.get('record'):
                malls[ids.index(p['record'])] = p
    for p in places:
        pin = geo.Point(p['x'],p['z'])
        if p['group'] in FRONTAGES and p['group']!='Mall':
            if p['group'] not in CIVIC | {'Industry','Apartment','Office'}:
                for index in roofs.query(pin,predicate='within'):
                    if index in malls:
                        mall = malls[index]
                        p['mall'] = mall['source']
                        p['area'] = mall['name']+' / '+mall['area']
                        break
            p.update(wall(pin,roofs,ids,roads,used,bool(p['style']),campus,p['group']))
        if p['group'] in FRONTAGES | {'Fuel'} and not p.get('record'):
            p.update(stop(pin,roofs,roads,widths,obstacles,prior,True))
        access = (p['x'],p['z'])
        if p.get('span'):
            angle = math.radians(p['facing'])
            access = (p['fx']+math.sin(angle)*4,p['fz']+math.cos(angle)*4)
        _,i = graph.query(access)
        x,z = graph.data[i]
        p.update(sx=round(x,2),sz=round(z,2),angle=round(math.degrees(math.atan2(*headings[i])),2))
    print(len(places),Counter(p['group'] for p in places))
    print('Walls',len(used),'freestanding',sum(map(len,prior.values())),'shelters',sum(p.get('span')==5.4 and not p.get('record') for p in places))
    for p in places[:7]:
        print(p)
    data = dict(worldBytes=guide['worldBytes'],districtBytes=(root/'Districts.bin').stat().st_size,
                places=[p for p in places if p['source'] not in existing],
                upgrades=[p for p in places if p['source'] in existing])
    (root/'Destinations.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf8')


if __name__ == '__main__':
    main()
