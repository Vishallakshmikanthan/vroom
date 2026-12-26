"""Replace untagged building heights with interior Open Buildings estimates."""
import json
from pathlib import Path
import struct

import numpy as np
import shapely as s
from satellite import CACHE, projection

root = Path('VroomUnity/Assets/StreamingAssets/Chennai')


class Grid:
    left, top = 394000, 1463200

    def __init__(self):
        tiles = sorted(CACHE.glob('*.npz'))
        assert len(tiles) == 20, 'Run satellite.py first'
        self.h = np.zeros((10600,9100), 'uint16')  # decimetres
        self.p = np.zeros_like(self.h, 'uint8')   # presence in percent
        valid = np.zeros_like(self.h, bool)
        for path in tiles:
            x, y = map(int,path.stem.split('_'))
            i, j = (self.top-y)//4, (x-self.left)//4
            assert x%4 == y%4 == 0
            a,b = max(0,i),max(0,j)
            c,d = min(i+3125,self.h.shape[0]),min(j+3125,self.h.shape[1])
            region = np.s_[a:c,b:d]
            with np.load(path) as data:
                src = np.s_[a-i:c-i,b-j:d-j]
                p,h = data['presence'][src],data['height'][src]
                keep = (p>=0) & ~valid[region]
                self.h[region][keep] = np.rint(h[keep]*10)
                self.p[region][keep] = np.rint(p[keep]*100)
                valid[region] |= keep
        assert valid[150:10400,200:8800].all(), 'Missing observation tiles'

    def sample(self, polys):
        # Sample inside the roof, avoiding the edge of a neighbouring building.
        mid = s.get_coordinates(s.point_on_surface(polys))
        bounds = s.bounds(polys)
        span = np.minimum((bounds[:,2:]-bounds[:,:2])*.29,9)
        best = np.zeros(len(polys),'uint8')
        height = np.zeros(len(polys),'uint16')
        for dx,dz in ((0,0),(0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,1),(1,-1),(-1,-1)):
            x,z = (mid+span*[dx,dz]).T
            east,north = projection.transform(80.2+x/108484,13+z/110631)
            i,j = ((self.top-north)//4).astype(int),((east-self.left)//4).astype(int)
            p = self.p[i,j]
            use = (p>best) & s.contains_xy(polys,x,z)
            best[use] = p[use]
            height[use] = self.h[i[use],j[use]]
        return height,best


def tagged():
    # Protect even clipped pieces from buildings with explicit floor counts.
    explicit = []
    for line in open('.local/chennai.ndjson',encoding='utf8'):
        if not line.startswith('["a"') or ('"height"' not in line and '"building:levels"' not in line):
            continue
        _,_,tags,shapes = json.loads(line)
        if not tags.get('building'):
            continue
        for rings in shapes:
            coords = (np.array(rings[0])-[80.2,13])*[108484,110631]
            explicit.append(s.Polygon(coords).buffer(.1))
    return s.STRtree(explicit)


def records():
    with (root/'World.bin').open('rb') as f:
        f.seek(16)
        for _ in range(struct.unpack('<I',f.read(4))[0]):
            x,z,size = struct.unpack('<iiI',f.read(12))
            base = f.tell()
            buf = f.read(size)
            a = 0
            while a<size:
                k,h,n,m = struct.unpack_from('<BfHH',buf,a)
                pts = np.frombuffer(buf,'<f4',2*n,a+9).reshape(-1,2)
                b = a+9+n*8+m*2
                if k<5:
                    count = struct.unpack_from('<H',buf,b-2*m)[0]
                    pts = pts[:count]
                yield base+a,k,h,pts
                a = b


if __name__ == '__main__':
    grid = Grid()
    print('Loaded the Chennai height grid')
    mapped = tagged()
    guide = json.loads((root/'Places.json').read_text(encoding='utf8'))
    skip = set(guide['replaced'])
    with (root/'Grounds.bin').open('rb') as f:
        skip.update(np.fromfile(f,'<i4',struct.unpack('<i',f.read(4))[0]))
    offsets,polys,original = [],[],[]
    for offset,k,h,pts in records():
        if k not in (1,2,3) or offset in skip:
            continue
        if min(abs(h-v) for v in (3.35,6.7,10.05,13.4,16.75))>.001:
            continue
        polys.append(s.Polygon(pts))
        offsets.append(offset)
        original.append(h)
    polys = np.asarray(polys)
    protected = mapped.query(polys,predicate='intersects')[0]
    h,p = grid.sample(polys)
    use = (p>=60) & (h>=30) & (h<=1200)
    use[protected] = False
    print('Protected',len(np.unique(protected)),'tagged or adjoining parts')
    print('Applied',use.sum(),'of',len(h),'eligible parts. Height percentiles in metres')
    print(np.percentile(h[use]/10,[5,50,95,99,100]))
    print('Previous',np.percentile(np.asarray(original)[use],[5,50,95,99,100]))
    out = np.empty(use.sum(),dtype=[('record','<i4'),('dm','<u2')])
    out['record'],out['dm'] = np.asarray(offsets)[use],h[use]
    with (root/'Heights.bin').open('wb') as f:
        f.write(struct.pack('<4sII',b'HT01',guide['worldBytes'],len(out)))
        out.tofile(f)

