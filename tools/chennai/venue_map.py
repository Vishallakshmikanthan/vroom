"""Build an offline visual index alongside the Windows player."""
import base64
import json
from pathlib import Path
import struct
import sys

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')
def load(name):
    return json.loads((root/name).read_text(encoding='utf8'))

data = load('Destinations.json')
guide = load('Places.json')['places']
venues = data['places'] + data['upgrades']
venues.sort(key=lambda p:(p['group']!='Mall',bool(p.get('mall'))))
symbols = dict(Tidel='tidel',Guindy='anna',Books='vrhigginbothams',Ripon='gcm',PostOffice='ip',
               Central='ir',Royapuram='ir',Egmore='ir',RailHQ='ir')
venues.extend(dict(p,logo=symbols.get(p['model'])) for p in guide if p.get('model'))
rows = [[p['name'],p['group'],p.get('area',''),p.get('street',''),round(p['x'],2),round(p['z'],2),
         p['source'],p.get('logo'),p.get('fx'),p.get('fz'),
         'Landmark' if p.get('model') else 'Frontage' if p.get('record') else 'Mall entrance' if p.get('mall')
         else 'Bus stop' if p.get('span') and p['group'].startswith('Bus') else 'Roadside sign' if p.get('span') else 'Map pin']
        for p in venues]
with (root/'World.bin').open('rb') as world:
    bounds = struct.unpack('<4f',world.read(16))
out = Path(sys.argv[1] if len(sys.argv)>1 else 'VroomUnity/Builds/ChennaiStreets/Chennai Map.html')
out.parent.mkdir(parents=True,exist_ok=True)
page = Path(__file__).with_name('venue_map.html').read_text(encoding='utf8')
for name in ['City','Logos']:
    page = page.replace('@'+name+'@',base64.b64encode((root/(name+'.png')).read_bytes()).decode())
for key,value in [('bounds',bounds),('marks',load('Logos.json')['marks']),('places',rows)]:
    page = page.replace('@'+key+'@',json.dumps(value,separators=(',',':')).replace('<',r'\u003c'))
out.write_text(page,encoding='utf8')
print(len(rows),out)
