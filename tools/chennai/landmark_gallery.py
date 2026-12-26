"""Index a complete -chennaiLandmarks capture directory for offline visual review."""
from html import escape
import json
from pathlib import Path
import sys

from PIL import Image, ImageStat

folder = Path(sys.argv[1]).resolve()
data = Path('VroomUnity/Assets/StreamingAssets/Chennai/Places.json')
places = [p for p in json.loads(data.read_text(encoding='utf8'))['places'] if p['model']]
cards = []
for i, p in enumerate(places, 1):
    src = p['model'] + '.png'
    with Image.open(folder / src) as img:
        assert img.size == (1280, 720) and ImageStat.Stat(img.convert('L')).stddev[0] > 5, src
    name = escape(p['name'])
    note = ' · Estimated location' if p['model'] == 'TwinTemples' else ''
    cards.append(f'''<a href="{src}">
    <img loading="lazy" width="1280" height="720" src="{src}" alt="{name}">
    <div><small>{i:02d}</small>{name}{note}</div></a>''')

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
input{font:inherit;width:min(100%,22rem);border:1px solid #82928c;color:inherit;background:transparent;padding:.75rem 1rem;border-radius:5px}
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
<p>Vroom · <span id="count" aria-live="polite">COUNT</span> views in tour order · Select a view for full size</p></div>
<input type="search" aria-label="Find a landmark" placeholder="Find a landmark"></header>
<section>CARDS</section>
<footer>Windows player captures · 1280 × 720 · Approximate exteriors
<p>Map data © <a href="https://www.openstreetmap.org/copyright">OpenStreetMap contributors</a></p></footer></main>
<script>
const list=Array.from(document.querySelectorAll('section a'));
document.querySelector('input').addEventListener('input',e=>{
    const q=e.target.value.toLowerCase().trim();
    for (const a of list) a.hidden=!a.textContent.toLowerCase().includes(q);
    document.getElementById('count').textContent=list.filter(a=>!a.hidden).length;
});
</script></html>"""
(folder/'index.html').write_text(page.replace('COUNT',str(len(cards))).replace('CARDS','\n'.join(cards)),encoding='utf8')
print('Verified and indexed',len(cards),'views in',folder)

