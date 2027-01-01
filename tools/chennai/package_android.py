"""Restore gzip packs expanded by Android packaging, align and sign a local test APK."""
from pathlib import Path
import gzip
import shutil
import subprocess
import sys
import tempfile
import zipfile

source, destination, tools = map(Path, sys.argv[1:])
assets = Path("VroomUnity/Assets/StreamingAssets")
packs = {"assets/Chennai/" + f.stem: f for f in (assets / "Chennai").glob("*.gz")}
with tempfile.TemporaryDirectory(dir=destination.parent) as tmp:
    tmp = Path(tmp)
    raw, aligned, signed = [tmp / (s + ".apk") for s in ("raw", "aligned", "signed")]
    with zipfile.ZipFile(source) as old, zipfile.ZipFile(raw, "w") as new:
        for item in old.infolist():
            if item.filename == "assets/Chennai.mp4":
                # The opening film is a loose StreamingAsset. Refresh it before
                # alignment and signing when editing a cut for the same player.
                new.write(assets / "Chennai.mp4", item.filename, zipfile.ZIP_STORED)
            elif item.filename in packs:
                pack = packs[item.filename]
                with gzip.open(pack) as data:
                    assert old.read(item) == data.read(), pack
                new.write(pack, item.filename + ".gz")
            else:
                with old.open(item) as reader:
                    item.extra = b""
                    with new.open(item, "w") as writer:
                        shutil.copyfileobj(reader, writer, 1024 * 1024)
    subprocess.run([tools / "zipalign.exe", "-P", "16", "4", raw, aligned], check=True)
    signer = tools / "apksigner.bat"
    subprocess.run([signer, "sign", "--ks", Path.home() / ".android/debug.keystore",
                    "--ks-pass", "pass:android", "--out", signed, aligned], check=True)
    subprocess.run([signer, "verify", "--verbose", signed], check=True)
    subprocess.run([sys.executable, "tools/chennai/check_package.py", signed], check=True)
    signed.replace(destination)
