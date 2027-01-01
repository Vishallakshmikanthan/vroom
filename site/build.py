"""Package the verified WebGL release for Vercel. Run from site/."""
import gzip
import hashlib
from pathlib import Path
import shutil
import sys
import tempfile
from urllib.request import urlopen
from zipfile import ZipFile

URL = ("https://github.com/Vishallakshmikanthan/vroom/releases/download/"
       "v0.9.0-chennai/Vroom-Chennai-WebGL.zip")
SHA256 = "c8533c95b4df0f93d9012fb75866d9fc776d6efc081669236c429e65de198f8a"
output = Path("public")
assets = output / "game/090"
MEDIA_COMMIT = "a43d9b9227f654bd08b53fa13d8f2c4d5fa84776"
MEDIA_HASH = "5b806a457ec5fdea09259a30b08beda8bb0d9f8068e298e6fcaae1c7001ac7ea"


def publish_media():
    if Path("media/cover.webp").is_file() and Path("media/trailer.mp4").is_file():
        shutil.copytree("media", output / "media", dirs_exist_ok=True)
        return
    # The CLI upload omits the already published gallery. Take only the media
    # directory from the matching repository snapshot, then serve it on Vercel.
    url = "https://codeload.github.com/Vishallakshmikanthan/vroom/zip/" + MEDIA_COMMIT
    prefix = f"vroom-{MEDIA_COMMIT}/media/"
    digest = hashlib.sha256()
    with tempfile.TemporaryFile() as archive:
        with urlopen(url, timeout=120) as source:
            shutil.copyfileobj(source, archive)
        with ZipFile(archive) as snapshot:
            for name in sorted(snapshot.namelist()):
                if not name.startswith(prefix) or name.endswith("/"):
                    continue
                relative = name[len(prefix):]
                if ".." in Path(relative).parts or Path(relative).is_absolute():
                    raise ValueError("Invalid media path")
                data = snapshot.read(name)
                target = output / "media" / relative
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(data)
                if target.suffix == ".txt":
                    data = data.replace(b"\r\n", b"\n")
                digest.update(relative.encode() + b"\0" + hashlib.sha256(data).digest())
    if digest.hexdigest() != MEDIA_HASH:
        raise ValueError("Unexpected media files in repository snapshot")


def package(archive):
    digest = hashlib.sha256()
    with archive.open("rb") as file:
        for chunk in iter(lambda: file.read(1024 * 1024), b""):
            digest.update(chunk)
    if digest.hexdigest() != SHA256:
        raise ValueError("The WebGL archive does not match the published checksum")

    with ZipFile(archive) as game:
        for info in game.infolist():
            name = info.filename
            if info.is_dir() or not name.startswith(("StreamingAssets/", "Build/")):
                continue
            target = assets / name
            target.parent.mkdir(parents=True, exist_ok=True)
            # The browser decompresses these. Unity decompresses its own .gz packs.
            encode = name.endswith((".wasm", ".data", ".bin"))
            with game.open(info) as source, target.open("wb") as dest:
                if encode:
                    with gzip.GzipFile(filename="", fileobj=dest, mode="wb",
                                       compresslevel=5, mtime=0) as compressed:
                        shutil.copyfileobj(source, compressed, 1024 * 1024)
                else:
                    shutil.copyfileobj(source, dest, 1024 * 1024)
    (output / "play").mkdir(exist_ok=True)
    shutil.copyfile("player.html", output / "play/index.html")
    for name in ("index.html", "sitemap.xml"):
        shutil.copyfile(name, output / name)
    publish_media()
    if not (output / "media/cover.webp").is_file() or not (output / "media/fonts/Anton.ttf").is_file():
        raise ValueError("Missing launch page media")
    print("Published gallery files:", sum(p.is_file() for p in (output / "media").rglob("*")))
    size = sum(p.stat().st_size for p in assets.rglob("*") if p.is_file())
    print(f"Verified WebGL release. Static game files total {size:,} bytes.")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as temp:
        if len(sys.argv) > 1:
            archive = Path(sys.argv[1])
        else:
            archive = Path(temp) / "game.zip"
            with urlopen(URL, timeout=120) as source, archive.open("wb") as dest:
                shutil.copyfileobj(source, dest, 1024 * 1024)
        package(archive)
