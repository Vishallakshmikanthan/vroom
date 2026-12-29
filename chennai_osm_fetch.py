#!/usr/bin/env python3
"""Download real Chennai map data from OpenStreetMap into game-ready JSON.
Usage:  pip install requests
        python chennai_osm_fetch.py              (places, stops, roads)
        python chennai_osm_fetch.py --buildings  (also building outlines; slow, large)
Data (c) OpenStreetMap contributors, ODbL. Credit them in your game."""
import json, math, re, sys, time

BBOX = (12.80, 80.03, 13.25, 80.35)      # south, west, north, east
ORIGIN = (13.0827, 80.2707)              # Chennai Central area = (0, 0)
URL = "https://overpass-api.de/api/interpreter"

LAYERS = {
    "bus_stops":   ['nwr["highway"="bus_stop"]', 'nwr["amenity"="bus_station"]'],
    "stations":    ['nwr["railway"~"^(station|halt|subway_entrance)$"]', 'nwr["aeroway"="terminal"]'],
    "malls_shops": ['nwr["shop"]["name"]'],
    "cinemas":     ['nwr["amenity"~"^(cinema|theatre)$"]'],
    "food":        ['nwr["amenity"~"^(restaurant|fast_food|cafe)$"]["name"]'],
    "services":    ['nwr["amenity"~"^(hospital|school|college|university|bank|fuel|police|fire_station|post_office|marketplace|library)$"]'],
    "landmarks":   ['nwr["historic"]', 'nwr["tourism"~"^(attraction|museum|hotel)$"]', 'nwr["amenity"="place_of_worship"]["name"]', 'nwr["leisure"~"^(park|stadium)$"]["name"]'],
    "roads":       ['way["highway"~"^(motorway|trunk|primary|secondary|tertiary)$"]'],
    "rail_lines":  ['way["railway"~"^(rail|subway|light_rail)$"]'],
    "water":       ['way["natural"~"^(water|coastline|beach)$"]', 'way["waterway"~"^(river|canal)$"]'],
}
BRANDS = {"Bilal": r"\bbilal\b", "Saravana Stores": r"saravana\s*(stores|selvarath)",
    "Pothys": r"pothy", "Nalli": r"\bnalli\b", "Chennai Silks": r"chennai silks",
    "RMKV": r"\brmkv\b", "GRT": r"\bgrt\b", "Max": r"^max\b", "Trends": r"\btrends\b",
    "Pantaloons": r"pantaloons", "Zudio": r"zudio", "Westside": r"westside",
    "PVR INOX": r"\b(pvr|inox)\b", "Saravana Bhavan": r"saravana\s*bhavan",
    "A2B": r"adyar ananda|\ba2b\b", "Croma": r"croma", "Reliance": r"reliance"}

def xy(lat, lon):
    """Metres east (x) and north (y) of ORIGIN."""
    x = (lon - ORIGIN[1]) * 111320 * math.cos(math.radians(ORIGIN[0]))
    y = (lat - ORIGIN[0]) * 110574
    return [round(x, 1), round(y, 1)]

def num(v):
    m = re.match(r"\s*(\d+(\.\d+)?)", v or "")
    return float(m.group(1)) if m else None

def convert(el):
    t = el.get("tags", {})
    geom = el.get("geometry") or []
    if not geom:                                   # relation: use outer members
        for m in el.get("members", []):
            if m.get("role") == "outer":
                geom += m.get("geometry") or []
    if "lat" in el:
        lat, lon = el["lat"], el["lon"]
    elif geom:
        lat = sum(p["lat"] for p in geom) / len(geom)
        lon = sum(p["lon"] for p in geom) / len(geom)
    elif "bounds" in el:
        b = el["bounds"]
        lat, lon = (b["minlat"] + b["maxlat"]) / 2, (b["minlon"] + b["maxlon"]) / 2
    else:
        return None
    name = t.get("name:en") or t.get("name")
    h, lv = num(t.get("height")), num(t.get("building:levels"))
    label = f'{name or ""} {t.get("brand", "")}'.lower()
    return {"id": f'{el["type"]}/{el["id"]}', "name": name, "lat": round(lat, 7), "lon": round(lon, 7),
            "pos": xy(lat, lon), "outline": [xy(p["lat"], p["lon"]) for p in geom],
            "height_m": h or (lv * 3.0 if lv else None),
            "brand_match": next((b for b, rx in BRANDS.items() if re.search(rx, label.strip())), None),
            "tags": t}

def fetch(filters, box):
    import requests
    b = ",".join(f"{v:.4f}" for v in box)
    q = f'[out:json][timeout:240];({"".join(f"{f}({b});" for f in filters)});out geom;'
    for attempt in range(5):
        r = requests.post(URL, data={"data": q}, timeout=300,
                          headers={"User-Agent": "chennai-game-map/1.0"})
        if r.status_code == 200:
            j = r.json()
            if "remark" not in j:                  # remark = server cut the query short
                return j["elements"]
        print("  retrying after", r.status_code)
        time.sleep(30 * (attempt + 1))
    raise RuntimeError("Overpass kept failing; run again later")

def tiles(n):
    s, w, nn, e = BBOX
    for i in range(n):
        for j in range(n):
            yield (s + (nn-s)*i/n, w + (e-w)*j/n, s + (nn-s)*(i+1)/n, w + (e-w)*(j+1)/n)

def main():
    layers = dict(LAYERS)
    if "--buildings" in sys.argv:
        layers["buildings"] = ['way["building"]', 'relation["building"]']
    out = {"attribution": "(c) OpenStreetMap contributors, ODbL", "origin_latlon": ORIGIN, "layers": {}}
    for name, filters in layers.items():
        seen = {}
        for box in tiles(8 if name == "buildings" else 2):
            for el in fetch(filters, box):
                rec = convert(el)
                if rec: seen[rec["id"]] = rec
            time.sleep(5)
        out["layers"][name] = list(seen.values())
        print(f"{name}: {len(seen)}")
        with open("chennai_game_data.json", "w", encoding="utf-8") as f:
            json.dump(out, f, ensure_ascii=False)
    print("\nBrand branches found on the map:")
    for b in BRANDS:
        c = len({r["id"] for l in out["layers"].values() for r in l if r["brand_match"] == b})
        print(f"  {b}: {c}" + ("   <- add by hand" if c == 0 else ""))

if __name__ == "__main__":
    main()
