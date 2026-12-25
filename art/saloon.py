"""Civilian body and wheel rig for Meridian."""
import bpy,bmesh
s=bpy.context.scene
cars={o.get("model"):o for o in s.objects if o.get("model")}
if "Sable" not in cars:
    src=cars["Interceptor"]
    saloon=src.copy()
    saloon.data=src.data.copy()
    saloon.name=saloon["model"]="Sable"
    src.users_collection[0].objects.link(saloon)
    saloon.location.x-=4
    m=saloon.data
    lacquer=bpy.data.materials.new("Sable | Alpine silver")
    lacquer.diffuse_color=(.33,.42,.44,1)
    lacquer['surface']=5
    m.materials.append(lacquer)
    bm=bmesh.new();bm.from_mesh(m)
    gone=[]
    for f in bm.faces:
        name=m.materials[f.material_index].name.split('.')[0]
        pos=f.calc_center_median()
        if name.startswith("Beacon") or pos.z>1.518 or pos.y>2.46:
            gone.append(f)
        elif name in ('Porcelain','Obsidian'):
            f.material_index=len(m.materials)-1
    bmesh.ops.delete(bm,geom=gone,context='FACES')
    bm.normal_update();bm.to_mesh(m);bm.free()
    for name in ['FrontL','FrontR','RearL','RearR']:
        ob=cars['Unit'+name].copy()
        ob.name=ob['model']='Sable'+name
        ob.location.x-=4
        src.users_collection[0].objects.link(ob)

