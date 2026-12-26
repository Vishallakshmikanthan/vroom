"""Fetch the Chennai subset of Google's Open Buildings Temporal 2023 data.

Use only height and presence from the 4 m COG overview. The satellite product
has an effective resolution of about 4 m despite the native 50 cm file grid.
"""
import io
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from tempfile import TemporaryDirectory

import numpy as np
import rasterio
import requests
import tifffile
from pyproj import Transformer

ROOT = 'https://storage.googleapis.com/open-buildings-temporal-data/v1'
CACHE = Path('.local/ob2023')
CRS = 'EPSG:32644'
projection = Transformer.from_crs(4326, CRS, always_xy=True)


def chunk(url, start, end):
    for attempt in range(5):
        try:
            r = requests.get(url, headers={'Range': f'bytes={start}-{end-1}'}, timeout=55)
            r.raise_for_status()
            if (r.status_code != 206 or len(r.content) != end-start or
                    not r.headers['Content-Range'].startswith(f'bytes {start}-{end-1}/')):
                raise ValueError(f'Bad range for {url}')
            return r.content
        except (requests.RequestException, ValueError):
            if attempt == 4:
                raise
            time.sleep(2**attempt)


def fetch(tile):
    x, y, url = tile
    path = CACHE / f'{x}_{y}.npz'
    if path.exists():
        return
    header = chunk(url, 0, 131072)
    with tifffile.TiffFile(io.BytesIO(header)) as tif:
        page, = [p for p in tif.pages if p.shape == (3, 3125, 3125)]
        # Physical layout is band sequential. Preserve the original TIFF index
        # and fill just the byte ranges the overview reader will request.
        assert page.planarconfig == 2
        skip = len(page.dataoffsets)//3
        blocks = list(zip(page.dataoffsets, page.databytecounts))[skip:]
        begin = min(a for a, b in blocks)
        end = max(a+b for a, b in blocks)
        level = page.index - 1
    with TemporaryDirectory(dir=CACHE) as tmp:
        src = Path(tmp) / 'overview.tif'
        with src.open('wb') as f:
            f.write(header)
            f.seek(begin)
            for a in range(begin, end, 3000000):
                f.write(chunk(url, a, min(a+3000000, end)))
        with rasterio.open(src, overview_level=level) as ds:
            assert ds.crs == CRS and ds.shape == (3125, 3125)
            assert ds.transform == rasterio.Affine(4, 0, x, 0, -4, y)
            h, p = ds.read([2, 3])
        keep = (p >= 0) & (h >= 0)
        assert np.isfinite(h[keep]).all() and np.isfinite(p[keep]).all()
        print(path.name, 'valid', keep.sum(), 'ranges', h.max(), p.max(), flush=True)
        np.savez_compressed(Path(tmp)/'data.npz', height=np.where(keep,h,-99),
                            presence=np.where(keep,p,-99))
        (Path(tmp)/'data.npz').replace(path)


def tiles():
    r = requests.get(f'{ROOT}/manifests/3b_EPSG_32644_2023_06_30.json', timeout=60)
    r.raise_for_status()
    d = r.json()
    assert [b['id'] for b in d['bands']][1:] == ['building_height', 'building_presence']
    west, south, east, north = projection.transform_bounds(80.029,12.855,80.35,13.231)
    for t in d['tilesets'][0]['sources']:
        a = t['affineTransform']
        x, y = int(a['translateX']), int(a['translateY'])
        if west-12500 < x < east and south < y < north+12500:
            u = d['uriPrefix'] + t['uris'][0]
            yield x, y, u.replace('gs://', 'https://storage.googleapis.com/')


if __name__ == '__main__':
    CACHE.mkdir(exist_ok=True,parents=True)
    sources = sorted(tiles())
    with ThreadPoolExecutor(5) as pool:
        list(pool.map(fetch, sources))
    print('Complete', len(sources))

