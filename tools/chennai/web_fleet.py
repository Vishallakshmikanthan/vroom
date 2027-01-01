"""Make a smaller fleet in an isolated WebGL project, preserving dealer textures."""
import json
import struct
import sys
from pathlib import Path

src = Path("VroomUnity/Assets/StreamingAssets/Chennai")
out = Path(sys.argv[1]) / "Assets/StreamingAssets/Chennai"
if out.resolve() == src.resolve() or not out.is_dir():
    raise ValueError("Pass a separate Unity project copy")
cars = json.loads((src / "Imports.json").read_text())["vehicles"]
dynamic = sorted((v for v in cars if v["offset"] >= 0), key=lambda v: v["offset"])
size = (src / "Imports.bin").stat().st_size
ends = [v["offset"] for v in dynamic[1:]] + [size]
length = {v["mesh"]: end - v["offset"] for v, end in zip(dynamic, ends)}
assert min(length.values()) > 0
# Keep more models than all simultaneously active drivers and the staging queue.
featured = {"Dealer-M4", "Import-77", "Import-0"}
chosen = sorted(cars, key=lambda v: (v["mesh"] not in featured, length.get(v["mesh"], 0)))[:72]
assert featured.issubset({v["mesh"] for v in chosen})
keys = {v["mesh"] for v in chosen}
with (src / "Imports.bin").open("rb") as f, (out / "Imports.bin").open("wb") as g:
    g.write(f.read(dynamic[0]["offset"]))
    for v in chosen:
        if v["offset"] >= 0:
            f.seek(v["offset"])
            v["offset"] = g.tell()
            g.write(f.read(length[v["mesh"]]))
with (src / "Roaming.bin").open("rb") as f, (out / "Roaming.bin").open("wb") as g:
    version, n = struct.unpack("<ii", f.read(8))
    g.write(struct.pack("<ii", version, len(keys)))
    for _ in range(n):
        name = f.read(struct.unpack("<i", f.read(4))[0])
        record = f.read(struct.unpack("<i", f.read(4))[0])
        if name.decode() in keys:
            keys.remove(name.decode())
            for chunk in (name, record):
                g.write(struct.pack("<i", len(chunk)))
                g.write(chunk)
    assert not keys and not f.read()
(out / "Imports.json").write_text(json.dumps({"vehicles": chosen}))
