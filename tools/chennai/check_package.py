import hashlib
import json
import sys
import zipfile
from pathlib import Path

base = Path("VroomUnity/Assets/StreamingAssets")
target = Path(sys.argv[1])
trailer = (base / "Chennai.mp4").read_bytes()
if target.suffix == ".apk":
    with zipfile.ZipFile(target) as apk:
        assert apk.testzip() is None
        assert "lib/arm64-v8a/libil2cpp.so" in apk.namelist()
        assert apk.read("assets/Chennai.mp4") == trailer, "Stale Android trailer"
        lines = apk.read("assets/CityFiles.txt").decode("utf-8-sig").splitlines()
        for entry in lines:
            name, size = entry.split("|")
            assert apk.getinfo("assets/Chennai/" + name).file_size == int(size), name
else:
    assert (target / "index.html").is_file()
    assert list(target.glob("Build/*.wasm"))
    files = target / "StreamingAssets"
    assert (files / "Chennai.mp4").read_bytes() == trailer, "Stale web trailer"
    lines = (files / "CityFiles.txt").read_text(encoding="utf-8-sig").splitlines()
    for entry in lines:
        name, size = entry.split("|")
        assert (files / "Chennai" / name).stat().st_size == int(size), name
    fleet = json.loads((files / "Chennai/Imports.json").read_text())["vehicles"]
    assert {"Dealer-M4", "Import-77", "Import-0"} <= {v["mesh"] for v in fleet}
assert len(lines) == len([f for f in (base / "Chennai").rglob("*") if f.is_file() and f.suffix != ".meta"])
print(target, len(lines), "city assets, trailer SHA256", hashlib.sha256(trailer).hexdigest())
