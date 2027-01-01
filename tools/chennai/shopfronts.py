"""Build the optional shopfront overlay after destinations.py. See docs/Chennai-showrooms.md."""
import json
import math
from collections import Counter

import numpy as np
import shapely as geo

from destinations import geometry, network, read, root, wall

# OSM IDs, not name fragments. Never turn service centres, unrelated shops or
# Honda car outlets into motorcycle dealers. Only confirmed models get a room.
DEALERS = {
    'BMW': ['n2135029834', 'n7184524990'],
    'MINI': ['kun-mini'],
    'Audi': ['n5229777169'],
    'Skoda': ['n4739621421'],
    'BMW Motorrad': ['n14119463062'],
    'Royal Enfield': ['n10156175408', 'n3377475842', 'n10675642762', 'n12568206913',
                      'n7796519359', 'n8108613661'],
    'Yamaha': ['n10316571886', 'n2457028339'],
    'KTM': ['n8095390757', 'n7796519360'],
    'Honda': ['n7796532548', 'n14065915990', 'n14119459897', 'w626013285', 'n8488724663',
              'n11559170669', 'n8108595004', 'n1104843930'],
    'Maruti Suzuki': ['n4740539921','n10156205639','n10593328476','n12581525300','n3029325033','w274535118'],
    'Hyundai': ['n7796519363','w1546001493','n1453434167','n12581554801','n4739621422'],
    'Mercedes-Benz': ['n7184570377','n10269875505'],
    'Tata': ['n7796519364','n10316066384','n12581525298','w1184738727'],
    'Nissan': ['n7184572459','n10593328469'],
    'TVS': ['w851388382','n4411798693','n5230370405','n2162614537'],
}
BRAND = {source: brand for brand, sites in DEALERS.items() for source in sites}
CARS = {'BMW', 'MINI', 'Skoda', 'Audi','Maruti Suzuki','Hyundai','Mercedes-Benz','Tata','Nissan'}
ADDRESSES = {
    'n2135029834': ('BMW KUN Exclusive', 'Meenambakkam', '20 GST Road'),
    'kun-mini': ('MINI KUN Exclusive', 'Meenambakkam', '20 GST Road'),
    'n7184524990': ('BMW KUN Exclusive', 'Ambattur / Mogappair West', '69 Southern Avenue'),
    'n14119463062': ('BMW Motorrad KUN', 'Teynampet', '377 Anna Salai'),
    'n5229777169': ('Audi Chennai', 'Nandanam', '535 Anna Salai'),
    'n4739621421': ('Gurudev Skoda', 'Teynampet', '528 Anna Salai'),
    'n8108613661': ('Royal Enfield Nexus Motorrad', 'Jafferkhanpet', '298/1 Jawaharlal Nehru Salai'),
    'n10316571886': ('Sky Motors Yamaha', 'Adyar', '70 Besant Avenue Road'),
    'n1104843930': ('KUN Honda', 'Adyar', '33 First Main Road, Kasturiba Nagar'),
    'n3450053562': ('Apollo Pharmacy', 'West Saidapet', '122 Jones Road'),
    'n3029325033': ('Maruti Suzuki ARENA Chromepet', 'Chromepet', 'GST Road'),
    'n7796519363': ('FPL Hyundai', 'Ambattur / Mogappair West', 'L-6 SIDCO Industrial Estate, Vavin'),
    'n7184570377': ('Mercedes-Benz Sundaram Motors', 'Ambattur', '80/81 South Avenue Road'),
    'n7796519364': ('Concorde Tata Motors', 'Ambattur', '79-80 Ambattur Industrial Estate'),
    'n7184572459': ('Lakshmi Nissan', 'Ambattur / Mogappair West', '67 & 68 Ambattur Industrial Estate'),
    'w851388382': ('Ramkay TVS', 'Adyar', '1 First Cross Road, Kasturiba Nagar'),
}
# A few OSM nodes have no footprint. Recess these pavilions from the street.
# KUN's two adjoining sales rooms share a single mapped site and access road.
# Values: frontage yaw, offset along facade, offset towards road, width.
PAVILIONS = {
    'n2135029834': (-34.98, 3.8, 6, 12),
    'kun-mini': (-34.98, -7.1, 6, 9.6),
    'n2457028339': (-178.4, 0, 0, 10),
    'n8488724663': (-111.41, 0, 0, 9),
    'n8095390757': (-164.5, 0, -3.6, 9),
    'n12581554801': (37.07,0,4,15),
    'n7184572459': (5.75,0,3,14),
    'n12581525298': (-15.82,0,-2,12),
    'n5230370405': (71.74,0,0,7.6),
    'n2162614537': (5.75,2,-5,8),
}


def pad(p, depth, extra=0):
    a = math.radians(p['facing'])
    n = np.array([math.sin(a), math.cos(a)])
    d = np.array([-n[1], n[0]])
    center = np.array([p['fx'], p['fz']])
    return geo.Polygon([center + d*x*(p['span']*.48) - n*z
                        for x,z in [(1, .04-extra), (1,depth), (-1,depth), (-1,.04-extra)]])


def build(layers):
    roofs, ids, roads, widths, obstacles, campus = layers
    lookup = {rec:i for i,rec in enumerate(ids) if rec}
    graph, headings = network()
    directory = read('Destinations.json')
    base = {p['source']:p for p in directory['places']+directory['upgrades']}
    used = {(p['record'],p['edge']) for p in base.values() if p.get('record')}
    # Aim for at most a 12 m walk from a named point to its frontage. Avoid
    # attaching a business across a road, or onto a mall, campus or civic hall.
    protected = {p['record'] for p in base.values() if p.get('record') and
                 (p['group'] in ('Mall','Hospital','College','University','School','Apartment','Hotel')
                  or p['source'] in BRAND or p.get('style'))}
    patches = []
    def access(p):
        a = math.radians(p['facing'])
        _, i = graph.query((p['fx']+math.sin(a)*4,p['fz']+math.cos(a)*4))
        x,z = graph.data[i]
        p.update(sx=round(x,2),sz=round(z,2),angle=round(math.degrees(math.atan2(*headings[i])),2))

    lots = []
    for key,brand in BRAND.items():
        p = dict(base['n2135029834' if key=='kun-mini' else key], dealer=brand,source=key)
        if key in ADDRESSES:
            p['name'],p['area'],p['street'] = ADDRESSES[key]
        if key in PAVILIONS:
            angle,across,out,span = PAVILIONS[key]
            a = math.radians(angle)
            p.update(fx=round(p['x']-math.cos(a)*across+math.sin(a)*out,2),
                     fz=round(p['z']+math.sin(a)*across+math.cos(a)*out,2),facing=angle,span=span)
            if key=='kun-mini':
                p.update(x=p['fx'],z=p['fz'])
            lot = pad(p,8 if brand in CARS else 5,.4).buffer(.24)
            assert not roofs.query(lot,predicate='intersects').size, key
            assert not obstacles.query(lot,predicate='intersects').size, key
            near = roads.query(lot,predicate='dwithin',distance=13)
            assert (geo.distance(roads.geometries[near],lot)>widths[near]*1.15+.45).all(), key
        else:
            roof = roofs.geometries[lookup[p['record']]]
            if key in ('n4740539921','n10316066384'):
                p['span']=8.5
            if key=='n10316066384':
                # Shift off the clipped south corner of the Pudupet block.
                a,b = np.asarray(roof.exterior.coords)[30:32]
                center=(a+b)/2-(b-a)/math.dist(a,b)*.91
                p.update(fx=round(center[0],2),fz=round(center[1],2))
            if key=='w1184738727':
                # The original sign is on a thin covered walkway. Use the west
                # return of the same OMR building where a car fits behind glass.
                a,b = np.asarray(roof.exterior.coords)[8:10]
                used.add((p['record'],8))
                p.update(edge=8,fx=round((a[0]+b[0])/2,2),fz=round((a[1]+b[1])/2,2),span=12,
                         facing=round(math.degrees(math.atan2(b[1]-a[1],a[0]-b[0])),2))
            lot = pad(p,5.8 if brand in CARS else 2.7)
            assert roof.buffer(.05).covers(lot), key
        assert all(not lot.intersects(other) for other in lots), key
        lots.append(lot)
        access(p)
        patches.append(p)

    for source in ('w634144271','w355637768'):
        mall = base[source]
        p = {k:mall[k] for k in ('x','z','sx','sz','angle')}
        p.update(source='mch-'+source,name='Madras Coffee House',group='Cafe & food',
                 area=mall['name']+' / '+mall['area'],style='',model='',logo='mch',mall=source)
        patches.append(p)
    for key,original in base.items():
        if key in BRAND or original.get('mall'):
            continue
        p = original.copy()
        if key in ADDRESSES:
            p['name'],p['area'],p['street'] = ADDRESSES[key]
        if p.get('logo')=='mch':
            p.update(name='Madras Coffee House',group='Cafe & food')
        if (p['group'] in ('Cafe & food','Restaurant','Pharmacy','Shop','Fashion & jewellery','Shopping')
                and not p.get('record') and not p.get('style')
                and p['name'].lower() not in ('coffee shop','tea shop','grocery shop','tea stall','bakery')):
            pin = geo.Point(p['x'],p['z'])
            pick = wall(pin,roofs,ids,roads,used.copy(),True,campus,p['group'])
            if pick and pick['record'] not in protected and math.dist((p['x'],p['z']),(pick['fx'],pick['fz']))<=12:
                used.add((pick['record'],pick['edge']))
                p.update(pick)
                p['span'] = min(9,p['span'])
                access(p)
        if p!=original:
            patches.append(p)

    data = dict(worldBytes=directory['worldBytes'],districtBytes=directory['districtBytes'],places=patches)
    (root/'Shopfronts.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8')
    print(len(lots),'showrooms:',Counter(BRAND.values()))
    print('New walls:',Counter(p['group'] for p in patches if p.get('record') and not base[p['source']].get('record')))


if __name__=='__main__':
    build(geometry(read('Places.json')))
