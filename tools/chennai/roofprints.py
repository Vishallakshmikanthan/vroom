"""Subset Google's Open Buildings v3 polygon tile to the driving map."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import gzip
import requests
from satellite import chunk

URL = ('https://storage.googleapis.com/open-buildings-data/v3/'
       'polygons_s2_level_4_gzip/3a5_buildings.csv.gz')
cache = Path('.local/footprints')
cache.mkdir(exist_ok=True,parents=True)
r = requests.get(URL,headers={'Range':'bytes=0-0'},timeout=30)
r.raise_for_status()
length = int(r.headers['Content-Range'].split('/')[-1])
step = 4_000_000


def get(i):
    part = cache / f'{i:010d}.gzpart'
    end = min(i+step, length)
    if not part.exists() or part.stat().st_size != end-i:
        part.write_bytes(chunk(URL, i, end))
    return part


# Consume ranges in order. Reaching gzip EOF verifies the decompressed CRC.
archive = cache/'3a5.csv.gz'
if not archive.exists() or archive.stat().st_size != length:
    with ThreadPoolExecutor(8) as pool, archive.open('wb') as f:
        for i, part in enumerate(pool.map(get,range(0,length,step))):
            f.write(part.read_bytes())
            if i%20==0:
                print(i*step, 'of', length)
out = cache/'chennai.csv'
with gzip.open(archive) as data, out.with_suffix('.tmp').open('wb') as dest:
    dest.write(next(data))
    count = 0
    for line in data:
        lat, lon, area, confidence, _ = line.split(b',',4)
        if 12.855 < float(lat) < 13.231 and 80.029 < float(lon) < 80.35:
            if float(confidence) >= .8 and float(area) >= 30:
                count += 1
                dest.write(line)
    print('Chennai detections',count)
out.with_suffix('.tmp').replace(out)
for i in range(0,length,step):
    (cache / f'{i:010d}.gzpart').unlink(missing_ok=True)

