"""Assemble the Unity vehicle library and the catalogue source ledger."""
import gzip
import json
from pathlib import Path
import struct

import numpy as np
from import_vehicles import PRIMARY, SKIP, DEST, OUT, CACHE

# Corrections follow visual review of each exported car in +Z view.
BACKWARDS={34,87,99,134,139,162}
SCALE={71:1.5,167:1.28,182:.64,206:.67,171:.82}


def block(value):
    return struct.pack("<i",len(value))+value


def channels(path,i):
    with np.load(path) as data:
        v,n,c,f=(data[k] for k in "vncf")
        uv=data["uv"] if "uv" in data else np.zeros((len(v),2))
        tex=data["image"].tobytes() if "image" in data else b''
    if i==122:
        # Undo the staged rollover and level the measured wheel centres.
        v[:,1:]*=-1
        n[:,1:]*=-1
        pitch=np.arctan2(.886,2.794)
        cs,sn=np.cos(pitch),np.sin(pitch)
        for a in (v,n):
            a[:,1:]=a[:,1:]@np.array([[cs,sn],[-sn,cs]])
        v[:,2]-=(v[:,2].max()+v[:,2].min())*.5
        v[:,1]-=v[:,1].min()
    if i==161:
        # Only the left rims and tyres survived the source's glTF export.
        # Mirror whole wheel components, preserving the material boundaries.
        from scipy.sparse import coo_matrix
        from scipy.sparse.csgraph import connected_components
        triangles=f.reshape(-1,3)
        edges=(triangles.ravel(),np.roll(triangles,1,axis=1).ravel())
        count,labels=connected_components(coo_matrix((np.ones(f.size),edges),shape=(len(v),len(v))),directed=False)
        x,y,z=v.T
        tyre=(abs(x+.786)<.222)&((np.hypot(y-.38,z+1.353)<.392)|(np.hypot(y-.364,z-1.487)<.376))
        complete=np.ones(count,bool)
        np.logical_and.at(complete,labels,tyre)
        selected=complete[labels]
        assert selected.sum()>8000 and not np.any((x>0)&(y<.1))
        remap=np.cumsum(selected)+len(v)-1
        reflected=remap[triangles[selected[triangles[:,0]],::-1]]
        f=np.concatenate([f.ravel(),reflected.ravel()])
        for a in (v,n):
            assert a.shape[1]==3
        v,n=(np.concatenate([a,a[selected]*[-1,1,1]]) for a in (v,n))
        uv,c=(np.concatenate([a,a[selected]]) for a in (uv,c))
    if i in BACKWARDS:
        v[:,::2]*=-1
        n[:,::2]*=-1
    if i in SCALE:
        v*=SCALE[i]
    assert np.isfinite(v).all() and np.isfinite(uv).all() and np.isfinite(n).all()
    assert f.min()>=0 and f.max()<len(v) and len(v)==len(uv)==len(n)==len(c)
    assert f.size%3==0 and (np.ptp(c[f.reshape(-1,3),3],axis=1)==0).all()
    if i >= 0:
        n=polish_normals(v,n,f)
    return v,n,c,uv,f,tex


def polish_normals(v,n,f):
    # Smooth small discrepancies left by edge collapses. Weight by area so
    # tiny bevels don't dent the broad surfaces beside them. Never weld across
    # hard normals, UV islands or material boundaries.
    faces=f.reshape(-1,3)
    a,b,c=v[faces].transpose(1,0,2)
    cross=np.cross(b-a,c-a)
    area=np.linalg.norm(cross,axis=1)
    face=cross/np.maximum(area[:,None],1e-10)
    weighted=np.zeros_like(n)
    for ids in faces.T:
        aligned=np.sum(n[ids]*face,axis=1)
        w=np.sqrt(area)*np.clip((aligned-.54)*3,0,1)
        np.add.at(weighted,ids,face*w[:,None])
    weighted/=np.maximum(np.linalg.norm(weighted,axis=1)[:,None],1e-9)
    # Blend gently to preserve authored curvature on bonnets and wheel arches.
    result=n+.32*weighted
    return result/np.maximum(np.linalg.norm(result,axis=1)[:,None],1e-9)


def read(path,i):
    v,n,c,uv,f,tex=channels(path,i)
    return (struct.pack('<i',len(v))+v.astype('<f4').tobytes()+n.astype('<f4').tobytes()+
            c.tobytes()+struct.pack('<i',f.size)+f.astype('<i4').tobytes(),
            uv.astype('<f4').tobytes(),tex)


def pack():
    snapshot=Path(__file__).with_name("import_sources.json")
    entries=json.loads(snapshot.read_text(encoding="utf8"))
    indices = {row["index"] for row in entries}
    if len(indices) != len(entries) or indices != set(range(251)) - SKIP:
        raise ValueError("Check manifest against the reviewed 251-item snapshot")
    expected = [CACHE / "Covered-uv.npz"]
    for i in indices:
        tiers = ("Traffic", "Dealer") if i in PRIMARY else ("Import",)
        expected.extend(DEST / f"{tier}{i}.npz" for tier in tiers)
    missing = [path.name for path in expected if not path.is_file()]
    if missing:
        raise FileNotFoundError("Missing baked vehicles " + ", ".join(missing))
    records=[]
    credits=["Chennai | Vehicle models", "",
             "Adapted for real-time use with scale, mesh, paint, UV, lighting and handling changes.",
             "Blendkit   https://www.blendkit.com/docs/licenses/", "",
             "Covered Car by MP | Poly Haven (CC0)", "https://polyhaven.com/a/covered_car", ""]
    with (OUT/'Imports.bin').open('wb') as archive:
        with (OUT/'Catalogue.gz').open('wb') as output,gzip.GzipFile(filename="",fileobj=output,mode='wb',mtime=0,compresslevel=2) as original:
            original.write(struct.pack('<i',2*len(PRIMARY)+1))
            for i,car in PRIMARY.items():
                for tier in ['Dealer','Traffic']:
                    mesh=tier+'-'+car['key']
                    data,uv,texture=read(DEST/f'{tier}{i}.npz',i)
                    original.write(block(b'')+block(mesh.encode())+bytes(12)+data)
                    archive.write(block(mesh.encode())+uv+block(texture if tier=='Dealer' else b''))
            data,_,_=read(CACHE/'Covered-uv.npz',-1)
            original.write(block(b'')+block(b'Dealer-Covered')+bytes(12)+data)
        archive.write(block(b''))
        for row in entries:
            i=row['index']
            name=row['name']
            if i in PRIMARY:
                mesh='Dealer-'+PRIMARY[i]['key']
                offset=-1
            else:
                path=DEST/f'Import{i}.npz'
                offset=archive.tell()
                mesh=f'Import-{i}'
                data,uv,texture=read(path,i)
                archive.write(data+uv+block(texture))
            records.append(dict(name=name,mesh=mesh,offset=offset,bike=False))
            licence='CC0' if row['license']=='cc_zero' else 'Blendkit Royalty Free'
            credits+=[f"{name} by {row['author']} ({licence})",
                      "https://www.blendkit.com/asset-gallery-detail/"+row['asset']+"/",""]
    records.sort(key=lambda e:e['name'].lower())
    (OUT/'Imports.json').write_text(json.dumps(dict(vehicles=records),indent=1)+'\n',encoding='utf8')
    (OUT/'VehicleCredits.txt').write_text('\n'.join(credits),encoding='utf8')
    print('Packaged',len(records),'vehicles')


if __name__=='__main__':
    pack()
