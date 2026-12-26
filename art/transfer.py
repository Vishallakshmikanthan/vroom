"""Export evaluated Blender objects as one compressed vertex stream per mesh.
Run on PortMeridian.blend via blender --background ... --python art/transfer.py.
Coordinates in metres, Y up, +Z forward. A stores the surface kind for the URP shader.
"""
import bpy, numpy as np, struct, gzip, re
from pathlib import Path
root=Path(__file__).resolve().parent.parent
target=globals().get('export_folder',root/'VroomUnity'/'SourceArt')
target.mkdir(exist_ok=True)
S=bpy.context.scene
assert S.name.startswith(globals().get('scene_prefix','Vroom | Port Meridian'))
def surface(m):
    if 'surface' in m:return m['surface']
    return {'Carmine':5,'Smoke':6,'Tail':7,'Beam':4,'BeaconBlue':8,'BeaconRed':9,'Obsidian':10,'Titanium':11,'Graphite':11}.get(m.name.split('.')[0],0)
dg=bpy.context.evaluated_depsgraph_get()
objs=[o for o in S.objects if o.type in ('MESH','FONT')]
count=0
with gzip.open(target/globals().get('export_name','Meridian.bin.gz'),'wb',compresslevel=3) as f:
    def integer(n):f.write(struct.pack('<I',n))
    def string(s):
        b=s.encode();integer(len(b));f.write(b)
    integer(len(objs))
    for ob in objs:
        o=ob.evaluated_get(dg)
        mesh=o.to_mesh()
        mesh.calc_loop_triangles()
        name=ob.get('model',ob.name)
        string(ob.users_collection[0].name);string(name)
        pos=o.matrix_world.translation
        f.write(struct.pack('<fff',pos.x,pos.z,pos.y))
        n=len(mesh.loops);count+=n;integer(n)
        def get(items,key,dim=3,kind=np.float32):
            arr=np.empty(len(items)*dim,dtype=kind)
            items.foreach_get(key,arr)
            return arr.reshape(-1,dim)
        p=get(mesh.vertices,'co')@np.array(o.matrix_world.to_3x3(),dtype=np.float32).T
        p=p[get(mesh.loops,'vertex_index',1,np.int32).ravel()]
        normal=get(mesh.corner_normals,'vector')@np.array(o.matrix_world.to_3x3().inverted(),dtype=np.float32)
        normal/=np.maximum(.00001,np.linalg.norm(normal,axis=1)[:,None])
        cols=np.array([(*[round(v**(1/2.2)*255) for v in m.diffuse_color[:3]],surface(m)) for m in mesh.materials],dtype=np.uint8)
        color=np.repeat(cols[get(mesh.polygons,'material_index',1,np.int32).ravel()],get(mesh.polygons,'loop_total',1,np.int32).ravel(),axis=0)
        if name=='Boulevard trees':
            color[:,:2]=np.rint(get(mesh.uv_layers.active.data,'uv',2)*255).astype(np.uint8)
            color[:,2]=198
        f.write(p[:,[0,2,1]].tobytes());f.write(normal[:,[0,2,1]].tobytes());f.write(color.tobytes())
        triangles=get(mesh.loop_triangles,'loops',3,np.int32)
        integer(triangles.size)
        f.write(triangles[:,[0,2,1]].tobytes())
        o.to_mesh_clear()
print(len(objs),'meshes and',count,'vertices',target)
