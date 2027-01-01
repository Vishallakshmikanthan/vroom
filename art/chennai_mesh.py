"""Mesh primitives shared by the Chennai scene and vehicle bake."""
V,F,C=[],[],[]
iron='46494c';cream='fff1d6';white='faf7ef';red='b64030';brick='9b3929';roof='644e47';ink='262831'
glass='273d49:6';gold='dca344:11';steel='899392:11';black='14181c';lamp='ffe2a5:4'
def face(v,c):
    F.append(tuple(range(len(V),len(V)+len(v))));V.extend(v);C.append(c)
def loft(a,b,c,caps=True):
    if caps:face(a[::-1],c);face(b,c)
    for i in range(len(a)):face([a[i-1],a[i],b[i],b[i-1]],c)
def box(x,y,z,w,d,h,c,taper=1):
    def row(k,Z):return [(x+i*w*k/2,y+j*d*k/2,Z) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))]
    loft(row(1,z),row(taper,z+h),c)
def rod(a,b,r,c,n=10,end=None):
    a,b=Vector(a),Vector(b);w=(b-a).normalized();u=w.orthogonal().normalized();v=w.cross(u)
    def row(p,R):return [tuple(p+R*(u*cos(i*tau/n)+v*sin(i*tau/n))) for i in range(n)]
    loft(row(a,r),row(b,r if end==None else end),c)
def pole(x,y,z,r,h,c,n=12,end=None):rod((x,y,z),(x,y,z+h),r,c,n,end)
def arch(x,y,z,r,h,c,fill=None,th=.22,rise=1):
    def p(i,R,Y):return (x+R*cos(pi*i/18),Y,z+h+rise*R*sin(pi*i/18))
    for i in range(18):
        def row(k):return [p(k,r,y),p(k,r+th,y),p(k,r+th,y+.32),p(k,r,y+.32)]
        loft(row(i),row(i+1),c,False)
        if fill:face([(x,y+.19,z+h),p(i,r,y+.19),p(i+1,r,y+.19)],fill)
    if fill:
        box(x,y+.23,z,2*r,.1,h,fill)
        for j in (-.55,0,.55):box(x+j*r,y+.14,z,.066,.08,h,roof)
        box(x,y+.14,z+h-.1,2*r,.1,.12,cream)
    for s in (-1,1):
        X=x+s*(r+th/2)
        box(X,y+.14,z,th,.31,h,c)
        box(X,y+.13,z+h-.18,th+.19,.43,.19,c)
def label(text,x,y,z,size,c):
    data=bpy.data.curves.new('Lettering','FONT');data.body=text
    data.align_x='CENTER';data.align_y='CENTER';data.size=size;data.extrude=.025
    t=bpy.data.objects.new('letters',data);scene.collection.objects.link(t)
    t.location=(x,y,z);t.rotation_euler.x=pi/2
    bpy.context.view_layer.update()
    obj=t.evaluated_get(bpy.context.evaluated_depsgraph_get());m=obj.to_mesh()
    for p in m.polygons:face([tuple(t.matrix_world@m.vertices[v].co) for v in p.vertices],c)
    obj.to_mesh_clear();bpy.data.objects.remove(t,do_unlink=True)
# Site-specific plan adjustments for the driving and rail corridors.
plan_fit={'Moore':(1,.91),'Dare':(.8,1),'Ezhilagam':(.69,1),'Books':(.8,1),
          'PostOffice':(1,.96),'RailHQ':(1,.91),'Royapuram':(1,.96),
          'FortMuseum':(1,.96),'Secretariat':(.69,.86),'Mylapore':(1,.96)}
def finish(name):
    if name in plan_fit:
        sx,sy=plan_fit[name]
        V[:]=[(x*sx,y*sy,z) for x,y,z in V]
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(V,[],F);mesh.update()
    materials=list(dict.fromkeys(C))
    for col in materials:
        key,_,kind=col.partition(':')
        m=bpy.data.materials.get(col) or bpy.data.materials.new(col)
        m.diffuse_color=(*[(int(key[i:i+2],16)/255)**2.2 for i in (0,2,4)],1)
        m['surface']=int(kind or 17);mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',[materials.index(k) for k in C])
    if name.startswith('Show-') or name in ('Hatch','Compact','Taxi','SUV','Estate','Saloon','Auto','Scooter','Bus','ApexGT','AlloyL','AlloyR'):
        # Share normals across curved panels, leaving trim and creases sharp.
        import bmesh
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.0001)
        bm.normal_update()
        for f in bm.faces:f.smooth=True
        for e in bm.edges:
            e.smooth=(e.is_manifold and e.link_faces[0].material_index==e.link_faces[1].material_index
                      and e.calc_face_angle(pi)<.64)
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
    o=bpy.data.objects.new(name,mesh);scene.collection.objects.link(o)
    o.location.x=((len(scene.objects)-1)%12)*215
    o.location.y=((len(scene.objects)-1)//12)*215
    V.clear();F.clear();C.clear()
