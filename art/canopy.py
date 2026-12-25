"""Build a spreading street tree with scanned leaf cards and render its game canopy."""
import bpy, random
from math import cos,sin,pi
from mathutils import Vector as V
from pathlib import Path
p=Path(__file__).resolve().parent
folder=p.parent/'VroomUnity'/'Assets'/'Meridian'/'Surfaces'
s=bpy.data.scenes.new('Meridian | Street trees')
bpy.context.window.scene=s
r=random.Random(110)
bark=bpy.data.materials.new("Plane bark");bark.diffuse_color=(.15,.09,.048,1)
leaf=bpy.data.materials.new('Canopy');leaf.use_nodes=True
nt=leaf.node_tree
bs=nt.nodes.get('Principled BSDF')
for file,slot in [('Leaf','Base Color'),('LeafMask','Alpha')]:
    node=nt.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(folder/(file+'.jpg')));node.image.pack()
    nt.links.new(node.outputs[0],bs.inputs[slot])
verts=[];faces=[];uv=[];idx=[]
def quad(c,a,b,d,e):
    n=len(verts);verts.extend([a,b,d,e])
    faces.append(tuple(range(n,n+4)));idx.append(c)
    uv.extend([(.01,.48),(.201,.48),(.201,.99),(.01,.99)])
def stem(a,b,r1,r2):
    t=(b-a).normalized();u=t.orthogonal().normalized();v=t.cross(u)
    def ring(k):return u*cos(k*pi/4)+v*sin(k*pi/4)
    for k in range(8):
        q=ring(k);o=ring(k+1)
        quad(0,a+q*r1,a+o*r1,b+o*r2,b+q*r2)
stem(V((0,0,0)),V((.12,.12,3.6)),.21,.127)
for i in range(16):
    a=i*2.39;t=i/16
    direction=V((cos(a),sin(a),0));lateral=V((-sin(a),cos(a),0))
    base=V((.1,.1,2.1+t*1.48))
    mid=base+direction*(.84-.5*t)+V((0,0,.9+t))
    stem(base,mid,.11,.074)
    for j in range(5):
        end=mid+direction*r.uniform(.6,1.86)*(1-.67*t)+lateral*r.uniform(-1.1,1.1)+V((0,0,r.uniform(.2,1.27)+.78*t))
        stem(mid,end,.045,.018)
        for k in range(4):
            def offset(scale):return V((r.uniform(-1,1),r.uniform(-1,1),r.uniform(-1,1)))*scale
            tip=end+offset(.61);stem(end,tip,.024,.008)
            for n in range(59):
                pos=tip+offset(.51)
                axis=offset(.135);axis.z+=.028
                spread=axis.orthogonal().normalized()*.07
                quad(1,pos-spread-axis,pos+spread-axis,pos+spread+axis,pos-spread+axis)
mesh=bpy.data.meshes.new('Canopy');mesh.from_pydata(verts,[],faces);mesh.materials.append(bark);mesh.materials.append(leaf)
mesh.polygons.foreach_set('material_index',idx)
layer=mesh.uv_layers.new(name="Leaf cards")
layer.data.foreach_set('uv',[f for pair in uv for f in pair])
def add(data,pos,rot):
    o=bpy.data.objects.new(data.name,data);s.collection.objects.link(o)
    o.location=pos;o.rotation_euler=rot
    return o
add(mesh,(0,0,0),(0,0,0))
sun=bpy.data.lights.new('Canopy sun','SUN');sun.energy=3.1;sun.angle=.29
add(sun,(0,-5,15),(.71,-.39,0))
s.world=bpy.data.worlds.new('Diffuse');s.world.color=(1.1,1.25,1.35)
cam=bpy.data.cameras.new('Street elevation');cam.type='ORTHO';cam.ortho_scale=8.8
s.camera=add(cam,(0,-22,4.29),(pi/2,0,0))
s.render.engine='CYCLES';s.cycles.samples=5;s.cycles.max_bounces=1;s.cycles.transparent_max_bounces=18;s.cycles.use_denoising=True
s.render.film_transparent=True;s.render.resolution_x=896;s.render.resolution_y=896;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA'
s.render.filepath=str(folder/'Broadleaf.png')
bpy.ops.wm.save_as_mainfile(filepath=str(p/'StreetTree.blend'),compress=True)
bpy.ops.render.render(write_still=True,scene=s.name)

