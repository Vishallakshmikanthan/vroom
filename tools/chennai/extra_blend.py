"""Blender CLI helper. Run with --background --factory-startup --disable-autoexec."""
import bpy
from pathlib import Path
import sys
src = Path(sys.argv[-1]).resolve()
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
for mod in (m for obj in bpy.context.scene.objects for m in obj.modifiers):
    if src.stem=="122" and mod.type=="NODES":
        mod.show_viewport=False
        mod.show_render=False
    if mod.type == "SUBSURF":
        mod.levels = min(1, mod.levels) if src.stem in {"46","47","158"} else 0
if src.stem == "122":
    for mat in bpy.data.materials:
        if mat.node_tree:
            bs = next((n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED"),None)
            if bs:
                mat.diffuse_color=bs.inputs["Base Color"].default_value
            mat.node_tree.nodes.clear()
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in bpy.context.visible_objects:
        if obj.type=="MESH":
            obj.select_set(True)
            bpy.context.view_layer.objects.active=obj
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
bpy.ops.export_scene.gltf(filepath=str(src.with_suffix('.glb')),export_format='GLB',
    export_animations=False,export_apply=True,export_cameras=False,export_lights=False,
    use_visible=True,use_renderable=True,export_yup=True,export_skins=False,export_morph=False,
    export_materials='EXPORT',export_image_format='NONE',export_jpeg_quality=88)
