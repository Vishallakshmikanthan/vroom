"""Tessellate the game's Barlow display face for cast shop letters, including counters."""
from pathlib import Path
import struct
import numpy as np
import shapely as s
import mapbox_earcut as ear
from fontTools.pens.basePen import BasePen
from fontTools.ttLib import TTFont

assets = Path('VroomUnity/Assets')


class Outlines(BasePen):
    def __init__(self, glyphs):
        super().__init__(glyphs)
        self.shape = s.Polygon()

    def _moveTo(self, pt):
        self.ring = [pt]

    def _lineTo(self, pt):
        self.ring.append(pt)

    def _qCurveToOne(self, b, c):
        a = np.array(self.ring[-1])
        for t in (.25, .5, .75, 1.):
            self.ring.append(a*(1-t)**2 + np.array(b)*2*t*(1-t) + np.array(c)*t*t)

    def _closePath(self):
        self.shape = self.shape.symmetric_difference(s.Polygon(self.ring).buffer(0))


def export():
    font = TTFont(assets/'Meridian/Resources/Display.ttf')
    glyphs = font.getGlyphSet()
    cap = font['OS/2'].sCapHeight
    with (assets/'StreamingAssets/Chennai/Letters.bin').open('wb') as f:
        for code in range(32, 127):
            glyph = glyphs[font.getBestCmap()[code]]
            pen = Outlines(glyphs)
            glyph.draw(pen)
            shape = s.orient_polygons(pen.shape.simplify(cap*.004))
            parts = [p for p in s.get_parts(shape) if p.area]
            assert parts or code == 32
            f.write(struct.pack('<fB', glyph.width/cap, len(parts)))
            for p in parts:
                rings = [np.array(r.coords)[:-1] for r in [p.exterior, *p.interiors]]
                xy = np.concatenate(rings)
                ends = np.cumsum(list(map(len, rings)), dtype='<u4')
                idx = ear.triangulate_float64(xy, ends)
                assert abs(s.area(s.polygons(xy[idx.reshape(-1,3)])).sum()-p.area)<1e-4
                f.write(struct.pack('<BHH', len(ends), len(xy), len(idx)))
                f.write(ends.astype('<u2').tobytes())
                f.write((xy/cap).astype('<f4').tobytes())
                f.write(idx.astype('<u2').tobytes())


if __name__ == '__main__':
    export()
