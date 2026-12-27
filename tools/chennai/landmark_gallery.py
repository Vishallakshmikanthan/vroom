"""Index a complete -chennaiLandmarks capture directory for offline visual review."""
from html import escape
import json
import os
from pathlib import Path
import sys
from urllib.parse import quote

from PIL import Image, ImageStat

folder = Path(sys.argv[1]).resolve()
data = Path('VroomUnity/Assets/StreamingAssets/Chennai/Places.json')
places = [p for p in json.loads(data.read_text(encoding='utf8'))['places'] if p['model']]
cards = []
def card(path,name,kind,note=''):
    src = quote(Path(os.path.relpath(path,folder)).as_posix())
    with Image.open(path) as img:
        assert img.size == (1280, 720) and ImageStat.Stat(img.convert('L')).stddev[0] > 5, src
    name = escape(name)
    cards.append(f'''<a href="{src}" data-kind="{kind}">
    <img loading="lazy" width="1280" height="720" src="{src}" alt="{name}">
    <div><small>{kind}</small>{name}{note}</div></a>''')

if len(sys.argv)>2:
    aerials=sorted(Path(sys.argv[2]).resolve().glob('*.png'))
    assert len(aerials)==12
    for path in aerials:
        card(path,path.stem,'Aerial')
for i,p in enumerate(places,1):
    note = ' · Estimated location' if p['model'] == 'TwinTemples' else ''
    card(folder/(p['model']+'.png'),p['name'],f'{i:02d}',note)

page = """<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Chennai · Landmark tour</title>
<style>
*{box-sizing:border-box}
body{margin:0;background:#faf8f2;color:#113c37;font:16px/1.4 "Segoe UI",sans-serif}
main{width:min(94%,1500px);margin:3rem auto}
header{display:flex;justify-content:space-between;align-items:flex-end;flex-wrap:wrap;gap:1rem}
h1{font:normal clamp(2.6rem,6vw,5.6rem)/1.08 Georgia,serif;margin:0 0 .5rem;letter-spacing:-.04em}
p{color:#485e5a;margin:0}
input,select{font:inherit;max-width:100%;border:1px solid #82928c;color:inherit;background:transparent;padding:.75rem 1rem;border-radius:5px}
section{margin-top:2.2rem;display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,360px),1fr));gap:2rem 1.25rem}
a{color:inherit;text-decoration:none;font-weight:600;max-width:780px}
a:hover{text-decoration:underline}
img{display:block;width:100%;height:auto;border-radius:4px}
div{display:flex;gap:.75rem;align-items:baseline;margin-top:.7rem}
small{font:14px Consolas,monospace;color:#ab4724}
footer{padding:2rem 0;border-top:1px solid #becac5;margin-top:3rem}
</style>
<main>
<header><div style="display:block"><h1>Chennai</h1>
<p>Vroom · <span id="count" aria-live="polite">COUNT</span> views · Select a view for full size</p></div>
<div><select aria-label="View type"><option value="">All views</option><option value="a">Aerials</option><option value="t">Tour stops</option></select>
<input type="search" aria-label="Find a place" placeholder="Find a place"></div></header>
<section>CARDS</section>
<footer>Windows player captures · 1280 × 720 · Approximate exteriors
<p>Map data © <a href="https://www.openstreetmap.org/copyright">OpenStreetMap contributors</a> ·
<a href="https://sites.research.google/gr/open-buildings/">Google Open Buildings (ODbL)</a> ·
<a href="https://esa-worldcover.org/en/data-access">Modified ESA WorldCover 2021 (CC BY 4.0)</a></p></footer></main>
<script>
const list=Array.from(document.querySelectorAll('section a'));
const types=document.querySelector('select'), search=document.querySelector('input');
types.hidden=!list.some(a=>a.dataset.kind==='Aerial');
function filter(){
    const q=search.value.toLowerCase().trim();
    for (const a of list){
        const type=a.dataset.kind==='Aerial'?'a':'t';
        a.hidden=(types.value && types.value!==type)||!a.textContent.toLowerCase().includes(q);
    }
    document.getElementById('count').textContent=list.filter(a=>!a.hidden).length;
}
search.addEventListener('input',filter);
types.addEventListener('change',filter);
</script></html>"""
(folder/'index.html').write_text(page.replace('COUNT',str(len(cards))).replace('CARDS','\n'.join(cards)),encoding='utf8')
print('Verified and indexed',len(cards),'views in',folder)
