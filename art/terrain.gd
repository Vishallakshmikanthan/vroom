# Run from the Godot workshop root with Terrain3D installed.
extends SceneTree

func _initialize():
    call_deferred("bake")

func bake():
    var terrain = ClassDB.instantiate("Terrain3D")
    var camera = Camera3D.new()
    root.add_child(camera)
    camera.make_current()
    terrain.free_editor_textures = false
    terrain.set_camera(camera)
    root.add_child(terrain)
    await process_frame
    var img = Image.create(1024,1024,false,Image.FORMAT_RF)
    var hills=FastNoiseLite.new()
    hills.seed=65297
    hills.noise_type=FastNoiseLite.TYPE_SIMPLEX_SMOOTH
    hills.frequency=0.0058
    hills.fractal_octaves=6
    hills.fractal_gain=0.49
    var land=hills.get_seamless_image(1024,1024,false,false,0.2)
    for y in 1024:
        for x in 1024:
            img.set_pixel(x,y, Color(land.get_pixel(x,y).r*128.,0,0))
    var inputs:Array[Image]=[img,null,null]
    terrain.data.import_images(inputs,Vector3.ZERO,0.0,1.0)
    await process_frame
    var bytes=PackedByteArray()
    bytes.resize(1024*1024*2)
    for y in 1024:
        for x in 1024:
            var h:float=terrain.data.get_height(Vector3(x,0,y))
            if not is_finite(h):
                push_error("Invalid terrain sample")
                quit(1)
                return
            bytes.encode_u16((y*1024+x)*2,int(clamp(h*511.0,0,65535)))
    print("Terrain3D regions ",terrain.data.get_region_count()," range ",terrain.data.get_height_range())
    var file=FileAccess.open(OS.get_cmdline_user_args()[0],FileAccess.WRITE)
    file.store_buffer(bytes)
    file.close()
    quit()

