"""Bake licensed glTF vehicles for Chennai. Run from repo root, see docs/Chennai-vehicles.md."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import struct
import uuid

import fast_simplification
import numpy as np
from scipy.spatial import cKDTree
import trimesh

CACHE = Path(".local/cars")
OUT = Path("VroomUnity/Assets/StreamingAssets/Chennai")
CARS = json.loads(Path(__file__).with_name("catalogue.json").read_text())
COVER = dict(key="Covered", length=4.38)


def download():
    import requests
    CACHE.mkdir(parents=True, exist_ok=True)
    meta = Path("VroomUnity/Assets/Scenes/Chennai.unity.meta")
    scene = uuid.UUID(meta.read_text().split("guid: ")[1].splitlines()[0])
    approved = json.loads(Path(__file__).with_name("import_sources.json").read_text(encoding="utf8"))
    dealers = {car["asset"]: car["key"] for car in CARS}
    imports = Path(".local/imports")
    imports.mkdir(parents=True, exist_ok=True)
    for row in approved:
        key = dealers.get(row["asset"])
        if row["index"] == 179:
            file = imports / "NexonSmall.blend"
        elif key:
            file = CACHE / (key + ".glb")
        else:
            extension = ".blend" if row["format"] == "blend" else ".glb"
            file = imports / (row.get("cache", str(row["index"])) + extension)
        if not file.exists():
            resp = requests.get(row["url"], params={"scene_uuid": str(scene)}, timeout=30)
            resp.raise_for_status()
            data = requests.get(resp.json()["filePath"], timeout=240)
            data.raise_for_status()
            if hashlib.sha256(data.content).hexdigest() != row["sha256"]:
                raise ValueError("Review changed source and licence for " + row["name"])
            file.write_bytes(data.content)
        else:
            with file.open("rb") as handle:
                if hashlib.file_digest(handle, "sha256").hexdigest() != row["sha256"]:
                    raise ValueError("Unexpected cached file " + str(file))
    files = requests.get("https://api.polyhaven.com/files/covered_car", timeout=30).json()
    model = files["gltf"]["1k"]["gltf"]
    for name, entry in [("covered_car_1k.gltf", model), *model["include"].items()]:
        file = CACHE / name
        if not file.resolve().is_relative_to(CACHE.resolve()):
            raise ValueError(name)
        if not file.exists():
            file.parent.mkdir(parents=True, exist_ok=True)
            data = requests.get(entry["url"], timeout=60)
            data.raise_for_status()
            file.write_bytes(data.content)


def sample(mesh, node, key, indices):
    if not hasattr(mesh.visual, "material"):
        colors = mesh.visual.vertex_colors[indices].copy()
        colors[:, 3] = 10
        return colors
    mat = mesh.visual.material
    tag = (node + " " + str(mat.name)).lower()
    colors = np.full((len(indices), 4), 255, dtype=np.uint8)
    rgb = np.full((len(indices), 3), 255.)
    if mat.baseColorTexture is not None and mesh.visual.uv is not None:
        image = np.asarray(mat.baseColorTexture.convert("RGBA"))
        uv = mesh.visual.uv[indices]
        x, y = (np.mod(uv * [1, -1], 1) * image.shape[1::-1]).astype(int).T
        rgb = image[y, x, :3].astype(float)
    if mat.baseColorFactor is not None:
        rgb *= (mat.baseColorFactor[:3] / 255.) ** (1/2.2)
    # Differentiate the dark variants in traffic with two factory-style
    # colourways. Keep glazing, trim, lights and wheels in their own finishes.
    if key == "M4" and mat.name == "Carbon fiber":
        rgb = np.array([34, 104, 185]) * (.86 + np.minimum(rgb / 175., .22))
    elif key == "Veloster" and node == "Body":
        rgb = np.array([229, 137, 37]) * (.83 + np.minimum(rgb / 155., .24))
    elif key == "R34":
        lacquer = (np.abs(rgb - [70, 65, 66]) < [5, 4, 4]).all(1)
        rgb[lacquer] = [38, 83, 167]
    kind = 10
    if key == "Covered" or "tire" in tag or "tyre" in tag:
        kind = 17
    elif any(t in tag for t in ["window", "windshield", "windscreen", "glass.black"]):
        kind, rgb = 6, [43, 62, 70]
    elif "chrome" in tag:
        kind = 11
    colors[:, :3] = np.clip(rgb, 15, 245)
    colors[:, 3] = kind
    return colors


def reduce(v, f, budget):
    if len(f) <= budget:
        return v, f
    return fast_simplification.simplify(v, f, target_count=budget, agg=9)


def load_scene(src):
    if src.suffix != ".glb":
        return trimesh.load_scene(src, process=False)
    # The baked diffuse atlases often occupy UV1. The trimesh material
    # importer reads only UV0. Remap both the accessor and its Draco ID.
    raw = src.read_bytes()
    size = struct.unpack_from("<I", raw, 12)[0]
    gltf = json.loads(raw[20:20+size])
    for mesh in gltf["meshes"]:
        for part in mesh["primitives"]:
            if "material" not in part:
                continue
            pbr = gltf["materials"][part["material"]].get("pbrMetallicRoughness", {})
            channel = pbr.get("baseColorTexture", {}).get("texCoord", 0)
            if channel == 0:
                continue
            dest = f"TEXCOORD_{channel}"
            draco = part.get("extensions", {}).get("KHR_draco_mesh_compression")
            for attrs in [part["attributes"]] + ([draco["attributes"]] if draco else []):
                attrs["TEXCOORD_0"], attrs[dest] = attrs[dest], attrs["TEXCOORD_0"]
    header = json.dumps(gltf, separators=(",", ":")).encode()
    header += b" " * (-len(header) % 4)
    tail = raw[20+size:]
    data = struct.pack("<4sIII4s", b"glTF", 2, 20+len(header)+len(tail), len(header), b"JSON")
    return trimesh.load_scene(io.BytesIO(data + header + tail), file_type="glb", process=False)


def bake_cover():
    key = COVER["key"]
    src = CACHE / "covered_car_1k.gltf"
    cache = CACHE / "Covered-uv.npz"
    if cache.exists() and cache.stat().st_mtime > src.stat().st_mtime:
        return
    scene = load_scene(src)
    origin = scene.bounds.mean(axis=0)
    origin[1] = scene.bounds[0, 1]
    # Change handedness, preserve the nose on local +Z, and put tires at y=0.
    scale = np.array([-1, 1, 1]) * COVER["length"] / scene.extents[2]
    parts = []
    for node in scene.graph.nodes_geometry:
        transform, geom = scene.graph[node]
        mesh = scene.geometry[geom]
        if not isinstance(mesh, trimesh.Trimesh) or not len(mesh.faces):
            continue
        v = (trimesh.transform_points(mesh.vertices, transform) - origin) * scale
        f = np.array(mesh.faces, dtype=np.int32)
        if np.linalg.det(transform[:3, :3]) > 0:
            f = f[:, ::-1].copy()
        area = trimesh.triangles.area(v[f]).sum()
        weight = area ** .55 * len(f) ** .45
        parts.append((node, mesh, v, f, weight))
    total = sum(p[-1] for p in parts)
    out = {}
    vertices, triangles, colors = [], [], []
    start = 0
    for node, mesh, source, faces, weight in parts:
        budget = max(12, int(weight / total * 70000))
        v, f = source, faces
        if len(f) > budget:
            # Re-join glTF UV seams before simplification to avoid opening cracks.
            welded = trimesh.Trimesh(vertices=v, faces=f, process=False)
            welded.merge_vertices(digits_vertex=5)
            v, f = reduce(np.array(welded.vertices), np.array(welded.faces, dtype=np.int32), budget)
            ids = cKDTree(source).query(v)[1]
        else:
            ids = np.arange(len(v))
        if not len(f):
            continue
        vertices.append(v)
        triangles.append(f + start)
        colors.append(sample(mesh, node, key, ids))
        start += len(v)
    v, f, c = map(np.concatenate, (vertices, triangles, colors))
    # Compact and rebuild normals after topology changes.
    used, inverse = np.unique(f.ravel(), return_inverse=True)
    v, f, c = v[used], inverse.reshape(-1, 3), c[used]
    face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    n = np.zeros_like(v)
    for col in f.T:
        np.add.at(n, col, face)
    bad = np.linalg.norm(n, axis=1) < 1e-12
    n[bad] = [0, 1, 0]
    n /= np.linalg.norm(n, axis=1)[:, None]
    v -= (v.min(axis=0) + v.max(axis=0)) * [.5, 0, .5]
    v[:, 1] -= v[:, 1].min()
    assert np.isfinite(v).all() and np.isfinite(n).all()
    print(key, len(f), np.ptp(v, axis=0).round(3), c.mean(0).round(), flush=True)
    for field, value in zip("vncf", (v, n, c, f)):
        out[field] = value
    np.savez(cache, **out)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--download", action="store_true")
    if parser.parse_args().download:
        download()
    bake_cover()
