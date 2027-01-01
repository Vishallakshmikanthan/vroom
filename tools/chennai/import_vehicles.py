"""Build the on-demand game library from approved local Blendkit source files."""
import argparse
import concurrent.futures as cf
import json
from pathlib import Path
import struct
import subprocess
import tempfile

import cv2
import numpy as np
import trimesh
from catalogue_cars import CARS, CACHE, OUT, load_scene, sample

ROOT = Path(".local/imports")
DEST = Path(".local/drive")
PRIMARY = dict(zip([2,13,22,50,146,164,179,208,98], CARS))
cv2.setNumThreads(1)
# Only powered complete vehicles in this collection. Keep game-specific
# vehicles, accessories, horse drawn carriages and static covers out.
SKIP = {20,121,61,67,178,185,218,227,228,229,232,233,234,238,246,248,183,
        40,126,135,137,155,156,187,193,202,203,204,211,223}


REFINISH={r["index"]:r["cache"] for r in json.loads(Path(__file__).with_name("import_sources.json").read_text(encoding="utf8")) if "cache" in r}

def source(i):
    if i in REFINISH:
        return ROOT/(REFINISH[i]+'.glb')
    if i==179:
        return ROOT/"NexonSmall.glb"
    if i in PRIMARY:
        return CACHE/(PRIMARY[i]['key']+'.glb')
    return ROOT/f'{i}.glb'


def atlas(parts, size):
    # Retain the actual diffuse atlas and UV seams of large body panels.
    # Mip-safe margins keep a neighbouring texture out of the paint at distance.
    groups={}
    for part in parts:
        mesh=part['mesh']
        mat=getattr(mesh.visual,'material',None)
        tex=getattr(mat,'baseColorTexture',None)
        uv=getattr(mesh.visual,'uv',None)
        if tex is None or uv is None or np.min(uv)<-.001 or np.max(uv)>1.001:
            continue
        k=id(tex)
        if k not in groups:
            groups[k]=[0,tex,[]]
        groups[k][0]+=part['area']
        groups[k][2].append(part)
    if not groups:
        return b''
    rgb=np.zeros((size,size,3),np.uint8)
    ordered=sorted(groups.values(),key=lambda a:-a[0])[:13]
    if len(ordered)==1:
        slots=[(0,0,size)]
    else:
        h=size//2
        slots=[(0,0,h),(h,0,h),(0,h,h),(h,h,h)]
        if len(ordered)>4:
            slots=slots[:2]+[(x*h//2,h+y*h//2,h//2) for y in range(2) for x in range(4)]
            if len(ordered)>10:
                slots=slots[:-1]+[(3*h//2+x*h//4,3*h//2+y*h//4,h//4) for y in range(2) for x in range(2)]
    for (_,tex,refs),(x,y,d) in zip(ordered,slots):
        pix=np.asarray(tex.convert("RGBA"))[:,:,:3]
        tile=cv2.resize(pix,(d-8,d-8),interpolation=cv2.INTER_AREA)
        rgb[y:y+d,x:x+d]=cv2.copyMakeBorder(tile,4,4,4,4,cv2.BORDER_REPLICATE)
        for ref in refs:
            ref['tile']=(np.array([x+4,size-y-d+4])/size,(d-8)/size)
    ok, jpeg=cv2.imencode('.jpg',rgb[:,:,::-1],[cv2.IMWRITE_JPEG_QUALITY,94])
    assert ok
    return jpeg.tobytes()


def finish(index,material,node,c):
    # Native Blender models can have complex procedural materials that do not
    # export as PBR. Match named surface slots, retaining split boundaries.
    name=material.lower()
    def has(*terms):
        return any(t in name for t in terms)
    def shade(rgb,kind=10):
        c[:]=[rgb>>16,(rgb>>8)&255,rgb&255,kind]
    if index==179 and name=="clear glass. rough":
        shade(0x22272b,10)
    elif index==179 and name=="headlight chrome":
        shade(0x8496a7,11)
    elif index==179 and name=="tail light chrome":
        shade(0x68202b,10)
    elif has('red emission' ,'red__light','red_glass','red glass','tail light','red indicator'):
        shade(0xc4131e,7)
    elif has('clear glass','white emission','headlight','light glass','indicator glass','white_glass'):
        shade(0xd5e3e6,4)
    elif has('orange light','amber'):
        shade(0xf29123)
    elif has('glass','window','windscreen','windshield'):
        shade(0x273847,6)
    elif has('rubber','tyre','tire','schwarz-kunststoff'):
        shade(0x202123,17)
    elif has('rim paint','white metal','chrome','aluminium','steel','mirror','brake disk','nickel'):
        shade(0xadb6bf,11)
    elif has('car paint','carpaint'):
        shade({179:0xb82129,122:0x333b43,43:0xcf1623,46:0x3369aa,47:0x346f9c,
               39:0xf3b51b,158:0x23728d,115:0x164477}.get(index,0xb0b4b6))
    elif has('plastic','interior','black','carbon','schwarz','bamper'):
        shade(0x272930,17)
    elif index==179:
        shade(0x99171e if has('red','calliper') else 0x444953)
    elif index==122:
        shade(0x364452 if 'blue' not in name else 0x164a93)
    elif c[:,:3].mean()>232 and 'wheel' in node.lower():
        shade(0x313138,17)
    return c


def restored(i,tag,c,verts):
    # Restore procedural colours lost in the provider's all-black atlas.
    # Keep separate materials for tyres, lights and glazing on the native model.
    name=tag.lower().strip()
    def tint(rgb,kind=10):
        c[:]=[rgb>>16,(rgb>>8)&255,rgb&255,kind]
    def any_of(*words):
        return any(word in name for word in words)
    if (i==215 and name in ("material.067","material.042","material.068","material.069") or
            i==241 and name=="material.001" or i==243 and name=="material.007"):
        tint(0x293e4c,6)
    elif i==243 and np.ptp(verts[:,2])<.85 and verts[:,1].min()<-.55:
        tint(0x23242b,17)
    elif i==3 and name=="disk.002":
        tint(0x414955,11)
    elif i==217 and name=="carpaint high quality":
        tint(0x757c86,11)
    elif any_of("red glass","red light","taillight","vidre vermell","back light red","redlight","tail light","red car lights"):
        tint(0xac1821,7)
    elif any_of("headlight","head-light","lamp_glass","head light","head lamp"):
        tint(0xb2c5d4,11)
    elif any_of("orange","vidre tronja","blinker"):
        tint(0xed862b)
    elif any_of("glass","window","windscreen","windshield","vidre") or (i, name)==(237,"material.005"):
        tint(0x293e4c,6)
    elif any_of("tyre","tire","rubber","goma","side wall"):
        tint(0x212329,17)
    elif any_of("chrome","cromat","chromat","rim","alloy","silver metal","shiny_metal_light"):
        tint(0xa1aab4,11)
    elif any_of("plastic","black","grills","carbon fiber","interior","carbon fibre.001","outline","dark grey","soft black"):
        tint(0x252931)
    elif name=="carbon fibre body":
        tint(0x38404a if i==21 else 0xced2cf)
    elif i==157:
        tint(0x294463 if name=="exterior" else 0x343b40)
    elif (i,name) in [(241,"material"),(243,"material.001")]:
        tint(0xc76629 if i==241 else 0x337661)
    elif any_of("car paint","carpaint","carpiant") or (i,name)==(59,"body"):
        tint({0:0xea6724,37:0xb51c26,49:0x305784,59:0x42525f,80:0x35404d,
              88:0x96432c,100:0xa61420,107:0x305b5c,162:0xea9c28,
              217:0x4488bf,221:0x376aa1}.get(i,0xb8bfc3))
    elif i==52 and name=="material":
        tint(0x87afbe)
    elif i==78 and name=="strip":
        tint(0x2267bc)


def panel_finish(i, tag, node, colors, verts):
    # The glTF exporter flattens some transmission shaders into opaque white.
    # Use only named panels, never paint a single combined/atlased car.
    title=(tag+" "+node).lower()
    if np.ptp(verts,axis=0)[2]>3.8 and np.ptp(verts,axis=0)[1]>1.15:
        return
    def match(*terms):
        return any(term in title for term in terms)
    if match('lamp','light','led strip','reflector','signal','speedo','emission','indicator'):
        if match('brake light','red glass','taillight glass','tail light glass'):
            colors[:]=[155,18,24,7]
        elif match('headlight-glass','headlight glass','glass headlight'):
            colors[:]=[157,177,192,11]
    elif match('window','windscreen','windshield','wind shield','frontdoorglass','reardoorglass','quarterpanelglass','glass.001','glass imperfec','black glass','clearglass','rear glass') and not match('trim','frame','seal','motor','rubber','switch','wiper','handle','sticker'):
        if np.ptp(verts,axis=0).max()>.34:
            colors[:]=[37,56,68,6]
    elif match('tyre','tire','rubber') and not match('writing','letter','logo','whitewall'):
        colors[:]=[32,34,37,17]
    elif tag.lower() in ('car paint','carpaint','car paint.001') and i in (35,167):
        colors[:]=[159,25,36,10] if i==35 else [35,81,131,10]


def geometry(i):
    scene=load_scene(source(i))
    key=PRIMARY.get(i,{}).get('key','')
    size=scene.extents
    axis=0 if size[0]>size[2] else 2
    length=PRIMARY.get(i,{}).get("length",size[axis])
    if not 2.45<length<6.4:
        length=4.5
    rotate=np.array([[-1,0,0],[0,1,0],[0,0,1]]) if axis==2 else np.array([[0,0,1],[0,1,0],[1,0,0]])
    scale=min(length/size[axis],2.46/size[2-axis],3.2/size[1])
    parts=[]
    for node in scene.graph.nodes_geometry:
        transform,name=scene.graph[node]
        m=scene.geometry[name]
        # The headlamp and rear lens shells are transparent in the source.
        # Omit that outer film in the opaque vehicle pass to expose the lamps.
        if i==179 and getattr(getattr(m.visual,"material",None),"name","")=="Clear Glass":
            continue
        if not isinstance(m,trimesh.Trimesh) or not len(m.faces):
            continue
        basis=rotate@transform[:3,:3]
        if abs(np.linalg.det(basis))<1e-16:
            continue
        v=((m.vertices@basis.T + rotate@(transform[:3,3]-scene.bounds.mean(0)))*scale).astype('<f4')
        n=m.vertex_normals@np.linalg.inv(basis)
        n/=np.maximum(1e-12,np.linalg.norm(n,axis=1))[:,None]
        f=np.array(m.faces,dtype='<i4')
        if np.linalg.det(basis)<0:
            f=f[:,::-1].copy()
        area=trimesh.triangles.area(v[f]).sum()
        if area<1e-7:
            continue
        # Avoid turning an artist's floor plane into a car-sized floor.
        if np.ptp(v[:,1])<.0005 and np.ptp(v[:,0])>1.45 and np.ptp(v[:,2])>3.4:
            continue
        parts.append(dict(mesh=m,area=area,node=node,v=v,n=n.astype('<f4'),f=f,
                          weight=area**.63*len(f)**.37))
    image=atlas(parts,2048 if i in PRIMARY else 1024)
    weight=sum(p["weight"] for p in parts)
    for p in parts:
        m=p["mesh"]
        uv=getattr(m.visual,'uv',None)
        if uv is None:
            uv=np.zeros((len(p['v']),2))
        p['uv']=np.clip(np.nan_to_num(uv),0,1).astype('<f4')
    for tier,budget in ([('Dealer',86500),('Traffic',35500)] if key else [('Import',76000)]):
        with tempfile.TemporaryDirectory(dir=DEST) as td:
            path=Path(td)
            with (path/'in').open('wb') as raw:
                for p in parts:
                    target=max(12,int(budget*p["weight"]/weight))
                    raw.write(struct.pack('<III',len(p['v']),p['f'].size,3*target))
                    p['v'].tofile(raw)
                    np.column_stack((p['n'],p['uv'])).tofile(raw)
                    p['f'].tofile(raw)
            subprocess.run(['node',str(Path(__file__).with_name('import_lod.mjs')),str(path/'in'),str(path/'out')],check=True,timeout=180)
            faces=[];verts=[];norms=[];uvs=[];colors=[];start=0
            with (path/'out').open('rb') as r:
                for p in parts:
                    count=struct.unpack('<I',r.read(4))[0]
                    if count==0:continue
                    ids,f=np.unique(np.fromfile(r,'<i4',count),return_inverse=True)
                    verts.append(p['v'][ids]);norms.append(p['n'][ids]);faces.append(start+f)
                    start+=len(ids)
                    uv=p['uv'][ids]
                    mesh=p['mesh']
                    tag=getattr(getattr(mesh.visual,'material',None),'name','')
                    custom=(key=='M4' and tag=='Carbon fiber' or key=='Veloster' and p['node']=='Body' or key=='R34' and p['node'] in ('Cube.004','Cube.033'))
                    if 'tile' in p and not custom:
                        pos,factor=p['tile']
                        uv=uv*factor+pos
                        c=np.full((len(ids),4),255,dtype=np.uint8)
                        tint=mesh.visual.material.baseColorFactor
                        if tint is not None:
                            c[:,:3]=255*(tint[:3]/255.)**(1/2.2)
                        c[:,3]=44
                    else:
                        c=sample(mesh,p['node'],key,ids)
                    if i in (39,43,46,47,115,122,123,158,179,210):
                        c=finish(i,tag or "",p["node"],c)
                    elif i in REFINISH:
                        restored(i,tag or "",c,p["v"])
                    elif not key:
                        panel_finish(i,tag or "",p["node"],c,p['v'])
                    # Some native tyre nodes carry a plain white default
                    # material. Restore rubber without darkening alloy rims.
                    if c[0,3]==17 and np.mean(c[:,:3])>124:
                        c[:,:3]=[35,36,39]
                    colors.append(c);uvs.append(uv)
        v,n,c,uv,f=map(np.concatenate,(verts,norms,colors,uvs,faces))
        v-=(v.min(0)+v.max(0))*[.5,0,.5]
        v[:,1]-=v[:,1].min()
        assert np.isfinite(v).all() and np.isfinite(n).all() and np.isfinite(uv).all()
        assert len(f)>90 and len(f)%3==0 and len(v)<1200000
        n[np.linalg.norm(n,axis=1)<.1]=[0,1,0]
        print(i,tier,len(f)//3,np.ptp(v,axis=0).round(2),flush=True)
        np.savez(DEST/f'{tier}{i}.npz',v=v,n=n,c=c,f=f.astype('<i4'),uv=uv.astype('<f4'),image=np.frombuffer(image,np.uint8))


def bake(i):
    try:
        if i in SKIP:return
        if not source(i).exists():raise FileNotFoundError(source(i))
        output=DEST/(('Traffic' if i in PRIMARY else 'Import')+f'{i}.npz')
        outputs=[output, DEST/f'Dealer{i}.npz'] if i in PRIMARY else [output]
        if all(path.exists() and path.stat().st_mtime>source(i).stat().st_mtime for path in outputs):return
        geometry(i)
    except Exception as exc:
        raise RuntimeError(f"Failed to bake vehicle {i}") from exc


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('ids',type=int,nargs='*')
    parser.add_argument('--jobs',type=int,default=3)
    args=parser.parse_args()
    DEST.mkdir(exist_ok=True,parents=True)
    with cf.ProcessPoolExecutor(args.jobs) as pool:
        rows=json.loads(Path(__file__).with_name("import_sources.json").read_text(encoding="utf8"))
        list(pool.map(bake,args.ids or [row["index"] for row in rows]))
