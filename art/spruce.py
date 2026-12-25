"""Blender source for the Sierra fir canopy. Bake in background with Blender -b -t 5 -P art/spruce.py."""
import bpy, random
from math import cos,sin,pi
from mathutils import Vector as V
from pathlib import Path
p=Path(__file__).resolve().parent
folder=p.parent/'VroomUnity'/'Assets'/'Meridian'/'Surfaces'
s=bpy.data.scenes.new('Sierra | white fir')
bpy.context.window.scene=s
r=random.Random(372)
def material(name,col):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    bs=mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*col,1)
    bs.inputs['Roughness'].default_value=.91
    return mat
bark=material('Trunk',(.127,.067,.034))
needles=[material('Needles '+str(i),col) for i,col in enumerate([(.032,.065,.024),(.079,.124,.051),(.093,.143,.06),(.053,.104,.055),(.166,.206,.085)])]
verts=[];faces=[];ids=[]
def stem(a,b,r1,r2,col,n=5):
    d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
    j=len(verts)
    for p,w in ((a,r1),(b,r2)):
        for i in range(n):
            t=i*2*pi/n;verts.append(p+(u*cos(t)+v*sin(t))*w)
    for i in range(n):
        k=(i+1)%n
        faces.append((j+i,j+k,j+n+k,j+n+i));ids.append(col)
def cluster(base,axis,length,width,mat):
    side=axis.orthogonal().normalized()
    up=axis.cross(side).normalized()
    j=len(verts)
    for i in range(7):
        angle=i*2*pi/7
        verts.append(base+axis*(length*r.uniform(.05,.44))+(side*sin(angle)+up*cos(angle))*width*r.uniform(.65,1.3))
    verts.extend([base,base+axis*length])
    for i in range(7):
        k=(i+1)%7
        faces.extend([(j+k,j+i,j+7),(j+i,j+k,j+8)]);ids.extend([mat,mat])
stem(V((0,0,0)),V((0,0,12)),.228,.017,0,14)
for i in range(149):
    t=i/149
    a=i*2.399+r.uniform(-.23,.23)
    z=1.34+10.48*t+r.uniform(-.12,.12)
    direction=V((cos(a),sin(a),0))
    side=V((-sin(a),cos(a),0))
    span=(1-t)**.73*r.uniform(2.12,3.24)+.16
    base=V((0,0,z))
    def point(q):return base+direction*span*q+V((0,0,span*(q*(-.65+.53*t)+q*q*.47)))
    end=point(1)
    stem(base,point(.55),.05,.024,0)
    stem(point(.55),end,.026,.008,0)
    for j in range(1,20):
        f=j/20
        origin=point(f)
        twig=span*(1-f*.67)*r.uniform(.17,.33)
        vec=(side*(-1 if j%2 else 1)+direction*f+V((0,0,r.uniform(-.38,.58)))).normalized()
        for k in range(5):
            shoot=(vec*.62+V((0,0,r.uniform(.03,1.3)))+direction*r.uniform(-.4,.4)+side*r.uniform(-.4,.4)).normalized()
            cluster(origin+vec*(k*.17*twig),shoot,r.uniform(.17,.44)*(.61+twig),r.uniform(.048,.125),r.choice([1,2,3,4,4,5]))
mesh=bpy.data.meshes.new('Fir boughs')
mesh.from_pydata(verts,[],faces)
for mat in [bark]+needles:mesh.materials.append(mat)
mesh.polygons.foreach_set('material_index',ids)
obj=bpy.data.objects.new('Abies',mesh);s.collection.objects.link(obj)
def add(data,pos,rot):
    o=bpy.data.objects.new(data.name,data);s.collection.objects.link(o)
    o.location=pos;o.rotation_euler=rot
    return o
sun=bpy.data.lights.new('Sky light','SUN');sun.energy=2.6;sun.angle=.28
add(sun,(0,-5,15),(.37,-.62,0))
s.world=bpy.data.worlds.new('Diffuse sky')
s.world.color=(.71,.8,.91)
cam=bpy.data.cameras.new('Canopy elevation');cam.type='ORTHO';cam.ortho_scale=12.45
s.camera=add(cam,(0,-22,6.07),(pi/2,0,0))
s.render.engine='CYCLES';s.cycles.samples=5;s.cycles.max_bounces=2;s.cycles.use_denoising=True
s.render.film_transparent=True;s.render.resolution_x=640;s.render.resolution_y=1024;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA'
s.render.filepath=str(folder/'Fir.png')
bpy.ops.wm.save_as_mainfile(filepath=str(p/'SierraFir.blend'),compress=True)
bpy.ops.render.render(write_still=True,scene=s.name)

