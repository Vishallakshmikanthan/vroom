"""Blender 5.2, metres. Generates additive mission props for Living City Round 2.
Run: blender --background --factory-startup --python-exit-code 1 --python art/living_props.py
Outputs VroomUnity/Assets/StreamingAssets/Chennai/LivingProps.gz without touching Models.gz.
"""
import bpy, gzip, struct
from math import cos, sin, pi, tau
from pathlib import Path
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
parts = []


def add_box(cx, cy, cz, sx, sy, sz, color):
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    vs = [
        Vector((cx - hx, cy - hy, cz - hz)),
        Vector((cx + hx, cy - hy, cz - hz)),
        Vector((cx + hx, cy + hy, cz - hz)),
        Vector((cx - hx, cy + hy, cz - hz)),
        Vector((cx - hx, cy - hy, cz + hz)),
        Vector((cx + hx, cy - hy, cz + hz)),
        Vector((cx + hx, cy + hy, cz + hz)),
        Vector((cx - hx, cy + hy, cz + hz)),
    ]
    fs = [
        (0, 3, 2, 1),
        (4, 5, 6, 7),
        (0, 1, 5, 4),
        (2, 3, 7, 6),
        (0, 4, 7, 3),
        (1, 2, 6, 5),
    ]
    parts.append((vs, fs, color, False))


def add_cylinder(cx, cy, z0, z1, r0, r1, color, n=12):
    vs = []
    for k in range(n):
        a = tau * k / n
        vs.append(Vector((cx + r0 * cos(a), cy + r0 * sin(a), z0)))
    for k in range(n):
        a = tau * k / n
        vs.append(Vector((cx + r1 * cos(a), cy + r1 * sin(a), z1)))
    fs = []
    for k in range(n):
        kn = (k + 1) % n
        fs.append((k, kn, n + kn, n + k))
    fs.append(tuple(range(n - 1, -1, -1)))
    fs.append(tuple(range(n, 2 * n)))
    parts.append((vs, fs, color, True))


def race_gate():
    """Illuminated Marina Midnight checkpoint gantry (11.6 m clear width, 4.9 m clear height)."""
    steel = "25323c:11"
    base_col = "151d24:17"
    saffron = "ffb838:4"
    mint = "48efc9:4"
    dark = "121c22:17"
    white = "f6f1e4:4"

    span = 5.8  # half width -> 11.6 m centre-to-centre
    height = 5.2
    for side in (-1, 1):
        x = side * span
        # Concrete plinth & twin vertical truss uprights
        add_box(x, 0, 0.22, 0.85, 0.95, 0.44, base_col)
        for dy in (-0.28, 0.28):
            add_box(x, dy, height * 0.5 + 0.22, 0.14, 0.14, height, steel)
        # Cross ties + glowing side signal bars
        for z in (1.1, 2.2, 3.3, 4.4):
            add_box(x, 0, z, 0.12, 0.62, 0.1, steel)
        add_box(x - side * 0.18, 0, 2.75, 0.14, 0.24, 4.3, saffron)
        add_box(x + side * 0.18, 0, 2.75, 0.1, 0.18, 4.1, mint)
        # Crown beacon
        add_cylinder(x, 0, height + 0.22, height + 0.72, 0.24, 0.16, saffron, 12)

    # Overhead truss banner beam
    beam_z = height + 0.05
    add_box(0, 0, beam_z, span * 2 + 0.4, 0.46, 0.68, dark)
    add_box(0, 0, beam_z + 0.38, span * 2 + 0.5, 0.52, 0.1, saffron)
    add_box(0, 0, beam_z - 0.38, span * 2 + 0.5, 0.52, 0.1, mint)
    # Checkered glowing tiles along both sides of the banner
    tiles = 14
    tile_w = (span * 2 - 0.8) / tiles
    for i in range(tiles):
        tx = -span + 0.4 + (i + 0.5) * tile_w
        for row in (0, 1):
            col = white if (i + row) % 2 == 0 else saffron
            tz = beam_z + (0.14 if row == 0 else -0.14)
            add_box(tx, 0.26, tz, tile_w * 0.9, 0.04, 0.24, col)
            add_box(tx, -0.26, tz, tile_w * 0.9, 0.04, 0.24, col)


def courier_parcel():
    """Wrapped cardboard courier parcel with red urgent tape and white dispatch slip."""
    kraft = "b98a56:17"
    kraft_dark = "92683d:17"
    tape = "cf3228:17"
    slip = "f6f1e4:17"
    wax = "9b1b1b:5"
    twine = "e5d4b3:17"

    add_box(0, 0, 0.22, 0.62, 0.44, 0.44, kraft)
    add_box(0, 0, 0.445, 0.63, 0.07, 0.014, tape)
    add_box(0, 0, 0.22, 0.64, 0.04, 0.455, twine)
    add_box(0, 0, 0.22, 0.04, 0.46, 0.455, twine)
    add_box(0.12, -0.06, 0.452, 0.22, 0.16, 0.01, slip)
    add_cylinder(-0.14, 0.08, 0.445, 0.468, 0.055, 0.048, wax, 10)
    # Second stacked flat ledger envelope on top
    add_box(-0.04, 0.02, 0.48, 0.34, 0.24, 0.055, kraft_dark)


def grocery_crate():
    """South Indian slatted grocery crate with rice sack, plantain leaves and spice bags."""
    wood = "8a5a32:17"
    trim = "674021:17"
    rice = "f2ebd4:17"
    turmeric = "eab02b:17"
    chilli = "bc2b22:17"
    leaf = "3f8434:17"

    # Base & corner posts
    add_box(0, 0, 0.04, 0.84, 0.58, 0.08, trim)
    for sx in (-0.38, 0.38):
        for sy in (-0.25, 0.25):
            add_box(sx, sy, 0.26, 0.07, 0.07, 0.44, trim)
    # Side slats
    for z in (0.15, 0.29, 0.42):
        for sy in (-0.27, 0.27):
            add_box(0, sy, z, 0.82, 0.04, 0.085, wood)
        for sx in (-0.4, 0.4):
            add_box(sx, 0, z, 0.04, 0.54, 0.085, wood)
    # Goods tucked inside
    add_cylinder(-0.16, 0, 0.08, 0.56, 0.2, 0.17, rice, 12)
    add_cylinder(0.18, -0.1, 0.08, 0.5, 0.14, 0.11, turmeric, 10)
    add_cylinder(0.19, 0.12, 0.08, 0.48, 0.13, 0.1, chilli, 10)
    add_box(-0.02, 0.02, 0.52, 0.48, 0.32, 0.03, leaf)


def export(f, name):
    verts, normals, colors, indices = [], [], [], []

    def point(v, n, c):
        # Convert Blender (X, Y, Z-up) -> Unity (X, Z-up->Y, Y->Z) matching art/marina.py
        verts.extend((v.x, v.z, v.y))
        normals.extend((n.x, n.z, n.y))
        colors.extend(c)

    for vs, fs, color, smooth in parts:
        rgb, kind = color.split(":")
        c = bytes.fromhex(rgb) + bytes([int(kind)])
        geo = bpy.data.meshes.new("Piece")
        geo.from_pydata(vs, [], fs)
        geo.update()
        geo.calc_loop_triangles()
        off = len(verts) // 3
        if smooth:
            for v in geo.vertices:
                point(v.co, v.normal, c)
        for tri in geo.loop_triangles:
            for i in reversed(tri.vertices[:]):
                if smooth:
                    indices.append(off + i)
                else:
                    indices.append(len(verts) // 3)
                    point(geo.vertices[i].co, tri.normal, c)
        bpy.data.meshes.remove(geo)
    parts.clear()

    def write(fmt, *data):
        f.write(struct.pack("<" + fmt, *data))

    print(f"LivingProps: {name} -> {len(verts)//3} verts, {len(indices)//3} tris")
    write("ii", 0, len(name))
    f.write(name.encode())
    write("3fi", 0, 0, 0, len(verts) // 3)
    for data in (verts, normals):
        write(str(len(data)) + "f", *data)
    f.write(bytes(colors))
    write("i", len(indices))
    write(str(len(indices)) + "i", *indices)


target = Path(__file__).resolve().parents[1] / "VroomUnity/Assets/StreamingAssets/Chennai/LivingProps.gz"
with gzip.GzipFile(str(target), "wb", mtime=0) as f:
    f.write(struct.pack("<i", 3))
    race_gate()
    export(f, "RaceGate")
    courier_parcel()
    export(f, "CourierParcel")
    grocery_crate()
    export(f, "GroceryCrate")
print("Wrote", target, target.stat().st_size, "bytes")
