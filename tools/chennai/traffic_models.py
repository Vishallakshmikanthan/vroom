"""Bake compact, non-readable render meshes for roaming traffic."""
import concurrent.futures as futures
from pathlib import Path
import json
import struct
import subprocess
import tempfile

import cv2
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from pack_imports import channels, block, PRIMARY, DEST, OUT

# Compound tread, split rims, and the three-wheeler need measured centres.
# Values match the showroom rig, after the source orientation corrections.
monster=((-1.162,.622,.921,.323),(1.424,.622,.921,.323))
AXLES={
    41:((-1.108,.344,.72,.168),(1.522,.344,.70,.168)),
    106:((-1.347,.358,.827,.198),(1.25,.358,.827,.198)),
    143:((-1.151,.224,0,.075),(.949,.224,.585,.075)),
    168:((-1.442,.365,.853,.187),(1.835,.365,.853,.187)),
    220:monster,224:monster,230:monster,
    226:((-1.797,.486,1.05,.228),(2.144,.486,1.05,.228)),
    237:((-1.174,.34,.915,.176),(1.315,.34,.915,.176)),
    240:((-1.559,.36,.717,.166),(1.277,.366,.717,.165)),
    241:((-1.31,.366,.967,.214),(1.643,.366,.957,.214)),
    243:((-1.184,.35,.881,.24),(1.302,.35,.876,.235))
}


def axle_vertices(i,v,faces):
    # Rotate whole components only. Find the tyre cylinder furthest out in
    # each quadrant, then include the hub, rim and surrounding tread pieces.
    wheels=np.zeros((len(v),2),dtype='<f2')
    edges=(faces.ravel(),np.roll(faces,1,axis=1).ravel())
    count,tags=connected_components(coo_matrix((np.ones(faces.size),edges),shape=(len(v),len(v))),directed=False)
    lo=np.full((count,3),np.inf)
    hi=-lo
    np.minimum.at(lo,tags,v)
    np.maximum.at(hi,tags,v)
    x,y,z=((hi+lo)*.5).T
    w,h,d=(hi-lo).T
    extent=v[:,0].max()
    for sign in [-1,1]:
        ok=(lo[:,1]<.15)&(abs(x)>extent*.44)&(sign*z>.38)&(d>.23)&(d<1.96)&(w<extent*.62)&(abs(h-d)<.12*d)&(y>.13)
        if i in AXLES:
            centre,radius,track,width=AXLES[i][int(sign>0)]
        elif ok.any():
            j=(ok*d).argmax()
            centre,radius,track=z[j],y[j],abs(x[j])
            width=max(w[j]*.5+.04,radius*.45)
        else:
            continue
        inside=(abs(abs(v[:,0])-track)<width)&(np.hypot(v[:,1]-radius,v[:,2]-centre)<radius+.026)
        valid=np.ones(count,bool)
        np.logical_and.at(valid,tags,inside)
        mask=valid[tags]
        if min((mask&(v[:,0]>0)).sum(),(mask&(v[:,0]<0)).sum())<16:continue
        wheels[mask]=[radius,centre]
    return wheels


def bake(row):
    i=row["index"]
    car=PRIMARY.get(i)
    path=DEST/(f'Dealer{i}.npz' if car else f'Import{i}.npz')
    key='Dealer-'+car['key'] if car else f'Import-{i}'
    dest=DEST/f'Roaming{i}.bin'
    inputs=[path,Path(__file__),Path(__file__).with_name('road_lod.mjs'),Path(__file__).with_name('pack_imports.py')]
    if dest.exists() and all(dest.stat().st_mtime>src.stat().st_mtime for src in inputs):
        return key,dest
    v,n,c,uv,f,image=channels(path,i)
    faces=f.reshape(-1,3)
    wheels=axle_vertices(i,v,faces)
    # Panel-heavy imports need a larger budget to retain shut lines,
    # particularly around the wheel wells and door handles.
    budget=38600 if i in {37,46,47,49,52,80,158,162} else 20500
    if len(faces)>budget+500:
        with tempfile.TemporaryDirectory(dir=DEST) as td:
            src=Path(td)/'raw'
            lod=Path(td)/'lod'
            with src.open('wb') as output:
                output.write(struct.pack('<I',len(v)))
                v.astype('<f4').tofile(output)
                np.column_stack([n,uv]).astype('<f4').tofile(output)
                kind=c[faces[:,0],3].astype(int)+256*np.sign(wheels[faces[:,0],1]).astype(int)
                for k in np.unique(kind):
                    part=faces[kind==k]
                    target=max(64,round(len(part)*budget/len(faces)))
                    output.write(struct.pack('<II',part.size,3*target))
                    part.astype('<u4').tofile(output)
            subprocess.run(['node',str(inputs[2]),str(src),str(lod)],check=True,timeout=120)
            faces=np.fromfile(lod,'<u4').reshape(-1,3)
    ids,indices=np.unique(faces.ravel(),return_inverse=True)
    assert not np.ptp(c[faces,3],axis=1).any()
    assert not np.ptp(wheels[faces,0],axis=1).any()
    assert len(ids)>50 and len(faces)>50
    layout=np.dtype([('v','<f4',3),('n','i1',4),('c','u1',4),('uv','<f2',2),('pivot','<f2',2)])
    packed=np.zeros(len(ids),layout)
    packed['v']=v[ids]
    packed['n'][:,:3]=np.rint(n[ids]*127).clip(-127,127)
    packed['c']=c[ids]
    packed['uv']=uv[ids]
    packed['pivot']=wheels[ids]
    if image:
        pic=cv2.imdecode(np.frombuffer(image,np.uint8),cv2.IMREAD_COLOR)
        scaled=cv2.resize(pic,(512,512),interpolation=cv2.INTER_AREA)
        image=cv2.imencode('.jpg',scaled,[cv2.IMWRITE_JPEG_QUALITY,92])[1].tobytes()
    with dest.open('wb') as output:
        output.write(struct.pack('<ii3f',len(ids),indices.size,*np.ptp(v,axis=0)))
        packed.tofile(output)
        indices.astype('<u2' if len(ids)<65536 else '<u4').tofile(output)
        output.write(block(image))
    print(i,len(faces),len(ids),flush=True)
    return key,dest


if __name__=='__main__':
    rows=json.loads(Path(__file__).with_name('import_sources.json').read_text(encoding='utf8'))
    with futures.ProcessPoolExecutor(3) as pool:
        files=list(pool.map(bake,rows))
    assert len(dict(files))==221
    with (OUT/'Roaming.bin').open('wb') as archive:
        archive.write(struct.pack('<ii',1,len(files)))
        for name,file in files:
            archive.write(block(name.encode('utf8')))
            archive.write(block(file.read_bytes()))
    print('Roaming pool complete',len(files))

