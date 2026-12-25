"""Plant the baked broadleaf crowns in the Port Meridian Blender scene."""
import bpy, math, json, random
from pathlib import Path
from math import cos,sin,pi
root=Path(__file__).resolve().parent.parent
s=bpy.context.scene
assert s.name.startswith("Vroom | Port Meridian")
if not any(o.get("model")=="Boulevard trees" for o in s.objects):
    path=root/'VroomUnity'/'SourceArt'/'Obstacles.json'
    data=json.loads(path.read_text())
    rnd=random.Random(355)
    p=[];f=[]
    def place(x,z,ground,ht):
        data['boxes'].append(dict(x=x,z=z,w=.38,d=.38,h=ht*.38))
        rot=rnd.random()*pi
        for i in range(3):
            a=rot+i*pi/3
            dx=cos(a)*ht*.5;dz=sin(a)*ht*.5
            b=len(p);y=ground-ht*.021
            p.extend([(x-dx,z-dz,y),(x+dx,z+dz,y),(x+dx,z+dz,y+ht),(x-dx,z-dz,y+ht)])
            f.append((b,b+1,b+2,b+3))
    for i in range(-3,3):
        for j in range(5):
            for side in (-1,1):
                for d in (-29,-9,13,28):
                    place(50+i*100+side*35.34,50+j*100+d,.211,rnd.uniform(6.9,11.4))
            if (i,j) in [(1,1),(-2,2)]:
                for n in range(11):
                    a=(n+.37)*pi*2/11
                    place(50+i*100+cos(a)*19.7,50+j*100+sin(a)*19.7,.39,rnd.uniform(8.5,13))
    mesh=bpy.data.meshes.new('Plane tree canopies');mesh.from_pydata(p,[],f)
    obj=bpy.data.objects.new('Boulevard trees',mesh);obj['model']='Boulevard trees'
    s.collection.children[0].objects.link(obj)
    uv=mesh.uv_layers.new(name='Elevation')
    uv.data.foreach_set('uv',[0.,0.,1.,0.,1.,1.,0.,1.]*len(f))
    mat=bpy.data.materials.new('Plane tree foliage');mat.use_nodes=True;mat['surface']=19
    mat.diffuse_color=(.17,.28,.11,1)
    tex=mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image=bpy.data.images.load(str(root/'VroomUnity'/'Assets'/'Meridian'/'Surfaces'/'Broadleaf.png'))
    tex.image.pack()
    bs=mat.node_tree.nodes.get('Principled BSDF')
    mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    mat.node_tree.links.new(tex.outputs['Alpha'],bs.inputs['Alpha'])
    mesh.materials.append(mat)
    path.write_text(json.dumps(data))

