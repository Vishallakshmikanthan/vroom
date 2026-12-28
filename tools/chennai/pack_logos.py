"""Pack reviewed PNGs with source URLs for the offline Unity player."""
from pathlib import Path
import json
from PIL import Image

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')
raw = Path('.local/branding/raw')
# Use the original colour versions. Reverse wordmarks need dark backing.
backing = dict(axis=0x97144d, bob=0xf26323, canara=0x0269ae, icici=0xa33417,
               murugan=0x602b24, naturals=0x422463, pnb=0x811137, poorvika=0xf46920,
               inox=0x171620, vrril=0x19223c, green=0x442050)
data = json.loads((root/'Destinations.json').read_text(encoding='utf8'))
keys = {p['logo'] for p in data['places']+data['upgrades'] if p.get('logo')}
keys.update(('aai','ir','metro','tidel','anna','ip','gcm','vrhigginbothams','mtc'))
entries = []
previous = {}
if (root/'Logos.json').exists() and (root/'Logos.png').exists():
    previous = {m['key']:m for m in json.loads((root/'Logos.json').read_text())['marks']}
    old_sheet = Image.open(root/'Logos.png').convert('RGBA')
sheet = Image.new('RGBA',(2048,2048))
x = y = row = 8
logos = []
for key in sorted(keys):
    if (raw/(key+'.png')).exists():
        im = Image.open(raw/(key+'.png')).convert('RGBA')
        url = (raw/(key+'.url')).read_text().split('?utm_source=')[0]
    else:
        # Retain the distributed artwork when only some marks have been replaced.
        if key not in previous:
            raise FileNotFoundError(f'Provide {key}.png and {key}.url in {raw}')
        item = previous[key]
        u,v = item['x'],old_sheet.height-item['y']-item['h']
        im = old_sheet.crop((u,v,u+item['w'],v+item['h']))
        url = item['url']
    im = im.crop(im.getbbox())
    im.thumbnail((280,106),Image.Resampling.LANCZOS)
    logos.append((key,im,url))
for key,im,url in sorted(logos,key=lambda v:-v[1].height):
    w,h = im.size
    if x+w+8 > sheet.width:
        x,y,row = 8,y+row+16,0
    assert y+h+8 <= sheet.height
    sheet.paste(im,(x,y))
    entries.append(dict(key=key,x=x,y=sheet.height-y-h,w=w,h=h,back=backing.get(key,0xffffff),url=url))
    x += w+16
    row = max(row,h)
sheet.save(root/'Logos.png',optimize=True)
(root/'Logos.json').write_text(json.dumps(dict(marks=entries),indent=2)+'\n',encoding='utf8')
print(len(entries),'marks, occupied height',y+row)
