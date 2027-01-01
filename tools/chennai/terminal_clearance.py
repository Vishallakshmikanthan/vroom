"""Fit landside walls inside the departures loop, preserving the mapped airside."""
import json
import struct
from pathlib import Path

import mapbox_earcut as ear
import numpy as np
import shapely as s

ROOT = Path('VroomUnity/Assets/StreamingAssets/Chennai')
ANGLE = np.radians(69)
AXES = np.array([[np.sin(ANGLE), np.cos(ANGLE)], [np.cos(ANGLE), -np.sin(ANGLE)]])


def fit_hall(t):
    # The OSM terminal outline also covers the approach canopy, especially at T2.
    # The anchor stays put so apron stands and the map pin do not move.
    origin = np.array([t['x'], t['z']])
    front = {1: 67, 2: 56, 4: 62}[t['number']]
    local = (np.array(t['points']).reshape(-1, 2) - origin) @ AXES
    hall = s.Polygon(local).intersection(s.box(-300, -200, 300, front))
    pts = np.round(s.get_coordinates(hall)[:-1] @ AXES + origin, 2)
    pts = s.get_coordinates(s.orient_polygons(s.Polygon(pts)))[:-1]
    t.update(front=front, points=pts.ravel().tolist(),
             indices=ear.triangulate_float64(pts, np.array([len(pts)], 'uint32')).tolist())


def check(halls):
    # Include the end overlap, guardrail, and a widening allowance. The
    # projecting entrance canopy reaches 3.92 m beyond the hall wall.
    with (ROOT / 'Decks.bin').open('rb') as f:
        count, = struct.unpack('<i', f.read(4))
        spans = np.fromfile(f, dtype=[('ends','<f4',(2,3)),('width','<f4'),('post','u1')])
        assert count == len(spans)
    for t in halls:
        origin = np.array([t['x'], t['z']])
        pts = np.array(t['points']).reshape(-1, 2)
        assert abs(((pts-origin) @ AXES)[:,1].max() - t['front']) < .02
        hall = s.Polygon(pts)
        triangles = pts[np.array(t['indices']).reshape(-1,3)]
        assert hall.is_valid and abs(s.area(s.polygons(triangles)).sum()-hall.area)<.01
        nearby = spans[(np.abs(spans['ends'][:,0,:2]-origin)<350).all(axis=1)]
        clearance = (s.distance(s.linestrings(nearby['ends'][:,:,:2]), hall)
                     - nearby['width']*.5 - .85).min()
        print(f"T{t['number']} wall clearance including bridge margin: {clearance:.2f} m")
        assert clearance > 4.0


if __name__ == '__main__':
    check(json.loads((ROOT / 'Hubs.json').read_text(encoding='utf8'))['air'])
