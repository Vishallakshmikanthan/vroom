"""Validate the packed traffic vertex layout and full catalogue offline."""
from pathlib import Path
import json
import struct
import numpy as np

CITY=Path("VroomUnity/Assets/StreamingAssets/Chennai")


def validate():
    entries=json.loads((CITY/"Imports.json").read_text(encoding="utf8"))["vehicles"]
    expected={e["mesh"] for e in entries}
    layout=np.dtype([("v","<f4",3),("n","i1",4),("c","u1",4),("uv","<f2",2),("pivot","<f2",2)])
    assert layout.itemsize==28
    triangles=[]
    wheels=0
    with (CITY/"Roaming.bin").open("rb") as stream:
        def read(count):
            data=stream.read(count)
            assert len(data)==count
            return data

        def integer():
            return struct.unpack("<I",read(4))[0]

        assert integer()==1
        count=integer()
        assert count==len(expected)==len(entries)
        for _ in range(count):
            key=read(integer()).decode("utf8")
            expected.remove(key)
            size=integer()
            end=stream.tell()+size
            n,index_count,x,y,z=struct.unpack("<II3f",read(20))
            assert x>0 and y>.45 and z>0 and index_count%3==0,key
            vertices=np.frombuffer(read(n*28),layout)
            width=2 if n<65536 else 4
            faces=np.frombuffer(read(index_count*width),"<u%d"%width).reshape(-1,3)
            assert len(faces)>50 and faces.max()<n,key
            assert all(np.isfinite(vertices[k]).all() for k in ("v","uv","pivot")),key
            assert (np.abs(vertices["v"]-[0,y*.5,0])<=[x*.5+.04,y*.5+.04,z*.5+.04]).all(),key
            assert not np.ptp(vertices["c"][faces,3],axis=1).any(),key
            assert not np.ptp(vertices["pivot"][faces],axis=1).any(),key
            tex=read(integer())
            if 44 in vertices["c"][:,3]:
                assert tex.startswith(b"\xff\xd8") and tex.endswith(b"\xff\xd9"),key
            assert stream.tell()==end,key
            triangles.append(len(faces))
            wheels+=int((vertices["pivot"][:,0]>0).any())
        assert not stream.read(1) and not expected
    print(f"Verified {count} entries, {np.median(triangles):.0f} median triangles, {wheels} with rolling components")


if __name__=="__main__":
    validate()
