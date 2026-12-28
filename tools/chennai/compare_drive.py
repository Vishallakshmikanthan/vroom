"""Build a local report from matched Windows player captures and profile_city CSVs."""

import csv
import json
import math
import statistics
import sys
from pathlib import Path


def summarize(folder):
    def read(name):
        with (folder / name).open() as f:
            return list(csv.DictReader(f))

    samples = read("frames.csv")
    timings = read("gpu.csv")
    assert len(samples) == 22 * 64 and len(timings) == 22
    assert {x["view"] for x in samples} == {x["view"] for x in timings}
    wall = sorted(float(x["wall_ms"]) for x in samples)
    return [
        statistics.median(wall),
        wall[math.ceil(.95 * len(wall)) - 1],
        statistics.median(float(x["main_ms"]) for x in samples),
        statistics.mean(float(x["gpu3d_ms_per_frame"]) for x in timings),
        max(int(x["unity_bytes"]) for x in samples) / 2**20,
        statistics.median(int(x["draws"]) for x in samples),
        statistics.median(int(x["triangles"]) for x in samples) / 1e6,
    ]


def report(root):
    rows = ["Frame median · ms", "Frame p95 · ms", "Main CPU median · ms",
            "GPU 3D mean · ms", "Unity peak · MiB", "Draws median", "Triangles median · M"]
    before, after, lite = [summarize(root / folder) for folder in ("reference", "verified", "lite")]
    comparisons = []

    def add(label, a, b):
        assert (root / a).is_file() and (root / b).is_file(), (a, b)
        comparisons.append((label, a, b))

    for label, name in [("Tambaram · directions", "route"), ("Driving", "6"), ("Walking", "walk"),
                        ("Chennai Central", "0"), ("Lighthouse", "1"), ("Schmidt Memorial", "2"),
                        ("Full city map", "map"), ("Turn guidance", "guidance")]:
        add(label, f"preTest/{name}.png", f"checkedTest/{name}.png")
    for name in ("Cars", "CarsRear", "Vehicles", "Rear", "Shore", "Street218", "Street7"):
        add(name, f"btStreets/{name}.png", f"shipStreets/{name}.png")
    for label, stop in [("Tambaram", 6), ("Chennai Central", 0), ("Lighthouse", 1),
                        ("Schmidt Memorial", 2), ("Mylapore", 5)]:
        for hour in (1750, 1900, 2200):
            name = f"Stop{stop}-{hour}.png"
            add(f"{label} · {hour // 100}:{int(hour % 100 * .6):02}", "oldLighting/" + name, "checkedLighting/" + name)
    for path in sorted((root / "reference").glob("*.png")):
        add(path.stem.replace("-", " · "), "reference/" + path.name, "verified/" + path.name)
    add("Headlamps · off / on", "soloRoadTest/Off.png", "soloRoadTest/On.png")
    stats = "".join(f"<tr><th>{key}</th><td>{x:,.2f}</td><td>{y:,.2f}</td>"
                    f"<td>{y/x-1:+.1%}</td><td>{z:,.2f}</td></tr>" for key, x, y, z in zip(rows, before, after, lite))
    html = """<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Vroom · Chennai road study</title>
<style>
body{max-width:1150px;margin:3vw auto;background:#0d1b22;color:#f5f2dd;font:16px/1.55 system-ui;padding:0 20px}
header,nav{display:flex;align-items:center;gap:15px;flex-wrap:wrap}header{justify-content:space-between}
h1{font-size:clamp(25px,4vw,44px);letter-spacing:-.04em;margin:0 0 12px}
small,a,th{color:#76e3c5}a{text-underline-offset:4px}select,button{border:1px solid #436268;background:#162d35;color:inherit;padding:9px;border-radius:6px;font:inherit}
#stage{position:relative;margin:12px 0;aspect-ratio:16/9;background:black}img{position:absolute;width:100%;inset:0}
input{width:100%;accent-color:#76e3c5;margin:0}table{width:100%;border-collapse:collapse;margin-top:1em}
th{text-align:left;font-weight:500}td,th{border-bottom:1px solid #28434b;padding:6px}
td{text-align:right;font-variant-numeric:tabular-nums}p{max-width:85ch;color:#bed0d3}
</style>
<header><div><small>VROOM &nbsp; / &nbsp; CHENNAI</small><h1>On the road</h1></div>
<nav><button id="prev" aria-label="Previous view">←</button><select aria-label="Location" id="place"></select><button id="next" aria-label="Next view">→</button></nav></header>
<div id="stage"><img id="right" alt="Updated player"><img id="left" alt="Original player"></div>
<input aria-label="Before and after slider" type="range" id="cut" value="50">
<header><a id="a">Before</a><small>Slide to compare</small><a id="b">After</a></header>
<h2>Windows · 1280 × 720</h2>
<p>Each development player rendered the same 11 locations in clear weather and rain, with 64 measured frames per view. The HUD was hidden. Animated waves, traffic and reflection updates may differ. The final headlamp comparison uses two states of the new build.</p>
<table><tr><th>Measure</th><td>Before</td><td>After</td><td>Change</td><td>Lite</td></tr>STATS</table>
<p>Frame time includes scripted transit and offscreen rendering. GPU time estimates 3D engine activity via Windows counters over 76 frames per view, including settling. Unity memory is sampled allocation, excluding other process memory and dedicated VRAM. Results do not measure interactive frame pacing.</p>
<nav><a href="reference/frames.csv">Before CSV</a><a href="verified/frames.csv">After CSV</a>
<a href="reference/gpu.csv">Before GPU</a><a href="verified/gpu.csv">After GPU</a>
<a href="lite/frames.csv">Lite CSV</a><a href="lite/gpu.csv">Lite GPU</a>
<a href="reference/trace.csv">Before trace</a><a href="verified/trace.csv">After trace</a>
<a href="soloRoadTest/Spray.png">Water spray</a><a href="soloRoadTest/game.log">Road test log</a></nav>
<script>
const views=VIEWS, el=id=>document.getElementById(id), place=el('place');
views.forEach(([title],i)=>place.add(new Option(title,i)));
function show(i){
 place.selectedIndex=(i+views.length)%views.length;
 const [label,a,b]=views[place.selectedIndex];
 el('left').src=el('a').href=a;el('right').src=el('b').href=b;
 el('a').textContent=label.startsWith('Headlamps')?'Off':'Before';
 el('b').textContent=label.startsWith('Headlamps')?'On':'After';
}
el('prev').onclick=()=>show(place.selectedIndex-1);el('next').onclick=()=>show(place.selectedIndex+1);
place.onchange=()=>show(place.selectedIndex);
el('cut').oninput=()=>el('left').style.clipPath='inset(0 '+(100-el('cut').value)+'% 0 0)';
show(0);el('cut').oninput();
</script></html>"""
    (root / "index.html").write_text(html.replace("STATS", stats).replace("VIEWS", json.dumps(comparisons)), encoding="utf8")
    print(stats)


if __name__ == "__main__":
    report(Path(sys.argv[1]))
