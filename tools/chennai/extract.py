"""Read OSM France's Tamil Nadu PBF. Cache the city subset for the world compiler."""
import osmium,sys,json
from pathlib import Path

def inside(p):
    return p.valid() and 79.985 < p.lon < 80.365 and 12.815 < p.lat < 13.26

src=Path(sys.argv[1] if len(sys.argv)>1 else '.local/tn.osm.pbf')
geo=osmium.geom.GeoJSONFactory()
keys="name name:en name:ta historic tourism amenity shop building building:levels height natural landuse leisure highway lanes width oneway bridge tunnel water waterway railway layer location place man_made station subway".split()
directory = '--directory' in sys.argv[2:]
if directory:
    keys += 'office industrial craft healthcare brand brand:en addr:suburb addr:street'.split()
fp=osmium.FileProcessor(str(src)).with_locations().with_areas().with_filter(osmium.filter.KeyFilter(*keys))
with open('.local/venues.ndjson' if directory else '.local/chennai.ndjson','w',encoding='utf8') as f:
    for o in fp:
        if directory and (o.is_way() or not any(k in o.tags for k in ('name','name:en','brand','brand:en'))):
            continue
        if o.is_node():
            if not inside(o.location):continue
            g=[o.location.lon,o.location.lat]
        elif o.is_way():
            if len(o.nodes)<2 or not inside(o.nodes[0].location):continue
            if o.is_closed() and not ('highway' in o.tags or 'railway' in o.tags or 'name' in o.tags or 'historic' in o.tags or o.tags.get('natural')=='coastline'):continue
            g=[(n.lon,n.lat) for n in o.nodes if n.location.valid()]
        elif o.is_area():
            ring=next(iter(o.outer_rings()),None)
            if not ring or not inside(ring[0].location):continue
            try:g=json.loads(geo.create_multipolygon(o))['coordinates']
            except RuntimeError:continue
        else:continue
        tags={t.k:t.v for t in o.tags if t.k in keys}
        key=('w' if o.from_way() else 'r')+str(o.orig_id()) if o.is_area() else o.type_str()+str(o.id)
        print(json.dumps([o.type_str(),key,tags,g],ensure_ascii=False,separators=(',',':')),file=f)
