"""Render orthographic landmark medallions and a mesh inspection sheet."""
from mathutils import Vector
import pathlib
scene.render.engine='BLENDER_WORKBENCH'
scene.render.film_transparent=True
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA'
scene.display.shading.color_type='MATERIAL'
scene.display.shading.light='STUDIO'
scene.display.shading.show_cavity=True
scene.display.shading.cavity_type='BOTH'
scene.display.shading.show_shadows=False
scene.view_settings.exposure=.84
scene.view_settings.view_transform='Standard'
cam=bpy.data.objects.new('Map camera',bpy.data.cameras.new('Lens'))
scene.collection.objects.link(cam)
cam.data.type='ORTHO'
scene.camera=cam
folder=here.parent/'VroomUnity'/'Assets'/'StreamingAssets'/'Chennai'/'Icons'
folder.mkdir(exist_ok=True)
for o in scene.objects:o.hide_render=(o.type=='MESH')
for name in ['Central','Light','Schmidt','Ripon','Santhome','Gopuram','Shop2','Home4','Auto','SUV','Scooter']:
    o=scene.objects[name];o.hide_render=False
    size=o.dimensions
    hero=name in ('Central','Light','Schmidt','Ripon','Santhome','Gopuram')
    scene.render.resolution_x=scene.render.resolution_y=320 if hero else 720
    center=o.location+sum((Vector(v) for v in o.bound_box),Vector())/8
    v=Vector((.39,-1 if hero or name.startswith(('Shop','Home')) else 1,.29))
    if name=='SUV':v.x=1.23
    cam.location=center+v*170
    cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=max(size.x+size.y*.37,size.z+size.y*.24)*1.05
    if name=='SUV':cam.data.ortho_scale=5.4
    if name=='Scooter':cam.data.ortho_scale=2.18
    scene.render.filepath=str((folder if hero else here.parent/'.local')/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    o.hide_render=True
