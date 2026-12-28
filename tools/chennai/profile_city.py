"""Run a Chennai study with Windows GPU engine counters. Python standard library only.

Usage: python tools/chennai/profile_city.py path/to/Chennai.exe new-output-directory [--lite]
Use a development player built with ChennaiStudyBuild.Build. Busy time is an estimate
over 12 settle frames + 64 samples, including polling and asynchronous queue error.
"""

import csv
import ctypes as c
import subprocess
import sys
import time
from pathlib import Path

if sys.platform != "win32" or len(sys.argv) < 3 or sys.argv[3:] not in ([], ["--lite"]):
    sys.exit(__doc__)
pdh = c.WinDLL("pdh")
ptr = c.c_void_p


# PDH_RAW_COUNTER_ITEM_W with the embedded PDH_RAW_COUNTER fields.
class Counter(c.Structure):
    _fields_ = [
        ("name", c.c_wchar_p),
        ("status", c.c_ulong),
        ("t1", c.c_ulong),
        ("t2", c.c_ulong),
        ("value", c.c_longlong),
        ("second", c.c_longlong),
        ("multi", c.c_ulong),
    ]


def check(code):
    if code:
        raise OSError(f"Windows PDH error {code:#x}")


q, k = ptr(), ptr()
check(pdh.PdhOpenQueryW(None, None, c.byref(q)))
check(pdh.PdhAddEnglishCounterW(q, r"\GPU Engine(*)\Running Time", None, c.byref(k)))
buf = c.create_string_buffer(4194304)


def gpu(pid):
    check(pdh.PdhCollectQueryData(q))
    n = c.c_ulong()
    sz = c.c_ulong(len(buf))
    check(pdh.PdhGetRawCounterArrayW(k, c.byref(sz), c.byref(n), buf))
    a = c.cast(buf, c.POINTER(Counter))
    return sum(
        a[i].value
        for i in range(n.value)
        if a[i].name.startswith("pid_%d_" % pid) and "engtype_3D" in a[i].name
    )


exe = Path(sys.argv[1]).resolve(strict=True)
out = Path(sys.argv[2]).resolve()
out.mkdir(parents=True)
s = subprocess.STARTUPINFO()
s.dwFlags |= subprocess.STARTF_USESHOWWINDOW
s.wShowWindow = 0
p = subprocess.Popen(
    [
        str(exe),
        *(["-chennaiLite"] if "--lite" in sys.argv[3:] else []),
        "-batchmode",
        "-screen-width",
        "1280",
        "-screen-height",
        "720",
        "-screen-fullscreen",
        "0",
        "-chennaiStudy",
        str(out),
        "-logFile",
        str(out / "game.log"),
    ],
    startupinfo=s,
)
print(p.pid, flush=True)
with (out / "gpu.csv").open("w", newline="") as f:
    w = csv.writer(f)
    w.writerow(["view", "gpu3d_ms_per_frame", "frames"])
    txt = ""
    start = None
    log = out / "game.log"
    frames = out / "frames.csv"
    last = 0
    view = ""
    while p.poll() is None:
        if log.exists():
            txt = log.read_text(errors="replace")
            if "CHENNAI view " in txt:
                name = txt.split("CHENNAI view ")[-1].splitlines()[0].strip()
                if name != view:
                    view = name
                    start = gpu(p.pid)
                if (
                    frames.exists()
                    and frames.stat().st_size > last
                    and start is not None
                ):
                    final = gpu(p.pid)
                    lines = frames.read_text().splitlines()
                    if len(lines) > 1 and lines[-1].startswith(view + ",63,"):
                        last = frames.stat().st_size
                        w.writerow([view, (final - start) / 10000 / 76, 76])
                        f.flush()
                        start = None
        time.sleep(0.005)
txt = log.read_text(errors="replace")
pdh.PdhCloseQuery(q)
if (
    p.returncode
    or "CHENNAI STUDY COMPLETE" not in txt
    or "check failed" in txt
    or "Exception" in txt
):
    sys.exit(f"Check {log} for errors")
with (out / "gpu.csv").open() as f:
    rows = list(csv.DictReader(f))
if len(rows) != 22 or any(float(row["gpu3d_ms_per_frame"]) <= 0 for row in rows):
    sys.exit("Incomplete GPU samples. Check 3D engine counter support.")
