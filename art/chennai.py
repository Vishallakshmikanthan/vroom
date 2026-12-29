"""Blender 5.2, metres. Facades face south, vehicles travel north."""
import bpy, math, random, runpy
from math import cos,sin,pi,tau
from pathlib import Path
from mathutils import Vector
here=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.name='Chennai'
rng=random.Random(19)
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
    if name in ('Hatch','Compact','Taxi','SUV','Estate','Saloon','Auto','Scooter','Bus','ApexGT','AlloyL','AlloyR'):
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
def clock(y,z,r):
    for i,(R,c) in enumerate([(1.16,cream),(1.05,ink),(.99,white)]):rod((0,y,z),(0,y-.08*(i+1),z),r*R,c,48)
    for j in range(12):
        a=j*tau/12
        def pt(d):return (r*d*sin(a),y-.28,z+r*d*cos(a))
        rod(pt(.75),pt(.94),.048,ink,6)
    for dx,dz in ((-.43,.34),(.75,.32)):rod((0,y-.29,z),(dx*r,y-.29,z+dz*r),.073,ink)
def rotate_section(begin,x,y,angle):
    for i in range(begin,len(V)):
        a,b,z=V[i];a-=x;b-=y
        V[i]=(x+a*cos(angle)-b*sin(angle),y+a*sin(angle)+b*cos(angle),z)
def gable(x,y,z,w,h,body,trim):
    for sign in (-1,1):
        face([(x,y,z),(x+sign*w,y,z),(x,y,z+h)],body)
        rod((x+sign*w,y-.09,z),(x,y-.09,z+h),.126,trim,6)
def rail(x,y,z,w,c):
    for h in (.08,1):box(x,y,z+h,w,.16,.13,c)
    for i in range(int(w/.26)+1):pole(x-w/2+i*.26,y,z,.047,1,c,6)
for central in [True,False]:
    wall='a33225:24' if central else white
    bay=4.25;N=14 if central else 10;W=N*bay*2;D=19 if central else 32;front=-D/2
    box(0,0,0,W,D,15.6,wall)
    for h in (.3,6.8,7.3,14.2,15.4):box(0,0,h,W+.82,D+.84,.32,cream)
    for i in range(-N,N):
        x=(i+.5)*bay
        for j in range(2 if central else 3):
            z=(7.42 if central else 5.1)*j+.4
            if central and j:
                for dx in (-.91,.91):
                    arch(x+dx,front-.52,z,.77,3.94,cream,ink,.137,1.29)
                    box(x+dx,front-.41,z,.11,.091,3.94,roof)
                    for dz in (1.38,2.55,3.4):box(x+dx,front-.41,z+dz,1.48,.096,.054,iron)
                box(x,front-.52,z,.18,.34,4.04,cream)
                box(x,front-.47,13.27,4.25,.51,.13,cream)
            else:arch(x,front-.44,z,1.4 if central else 1.07,3.58 if central else 2.69,cream,glass,.19,1)
            if not central:
                for sign in (-1,1):
                    box(x+sign*1.32,front-.37,z,.18,.38,3.78,white)
                for h in (0,3.91,4.24):box(x,front-.37,z+h,3.68,.48,.14,cream)
                rail(x,front-.49,z,2.4,white)
            box(x,front-.26,z-.16,3.6,.7,.18,cream)
            if central:
                for v in (-.72,.72):
                    box(x+v,front-.33,z+2.6,.042,.072,2.42,cream)
                for level in (2.66,3.23):
                    box(x,front-.35,z+level,2.8,.1,.046,cream)
                for k in range(4):box(x+2.05,front-.12,z+.4+k*1.12,.32,.3,.21,cream)
            else:
                pole(x+1.98,front-.38,z,.29,4.7,white,16,.24)
                box(x+1.98,front-.38,z+4.4,.88,.82,.5,cream)
        if central:
            for b in range(7):box(x-1.88+b*.59,front-.49,15.13,.29,.57,.66,cream,.65)
            continue
        for z in (15.72,):
            for k in range(4):box(x-1.6+k*1.04,front,z,.47,.58,.84,wall)
            box(x,front,z+.84,4.26,.68,.18,cream)
    if central:
        zinc='b1bcc1:11'
        for s in (-1,1):
            face([(-W/2,s*10,15.83),(W/2,s*10,15.83),(W/2,0,19),(-W/2,0,19)],zinc)
            for x in range(-58,59,2):rod((x,s*10,15.84),(x,0,19.05),.042,steel,5)
    for s in (-1,1):
        X=s*(W/2-5)
        box(X,0,0,11,D+3,17,wall)
        for z in (0,7.5):arch(X,front-2.04,z,2.3,3.8,white,glass,.48,1.32)
        for z in (7,15,16.8):box(X,0,z,11.6,D+3.75,.48,cream)
        if central:
            box(X,0,17.25,11.6,D+3.8,6.8,zinc,.49)
            box(X,0,24,6.1,11.5,.44,iron)
            rail(X,-5.6,24.45,6,gold)
            gable(X,front-2.18,16.72,2.74,3.6,wall,cream)
            arch(X,front-2.56,15.86,1.05,1.05,cream,ink)
            for v in (-4.6,4.6):
                box(X+v,front-1.3,14.3,.31,.29,3,cream)
        for k in range(10):
            for j in (1,8.3):box(s*(W/2+.63),-D/2+(k+.5)*D/10,j,.14,D*.064,4,glass)
    Y=front-2.7
    box(0,front+3.3,0,11,12,31,wall)
    for h in (7.3,15,16.2,23,30.8):box(0,front+3.3,h,12,13,.44,cream)
    for s in (-1,1):
        box(4.9*s,Y,0,.64,1,31.8,cream)
        for z in (16.5,19,21.5,24,26.5,29):box(s*4.9,Y,z,1.1,1.28,.39,white)
        for j in (0,7.7):arch(s*2.24,Y-.55,j,1.61,4.1,cream,glass,.38,1.5)
    if not central:
        for j in range(-1,2):arch(j*2.66,Y-.4,17,.91,3.61,cream,glass)
    # Clock faces on all four sides with individual mouldings and trim.
    for side in range(4):
        start=len(V);yy=Y-.64
        if central:
            box(0,yy,29.7,5,.34,3.05,wall)
            gable(0,yy-.16,32.74,2.52,3.9,wall,cream)
            clock(yy-.41,31.95,1.89)
            box(0,yy+.23,19.1,5.5,1.56,.32,cream)
            for s in (-1,1):arch(s*1.24,yy-.1,19.3,.91,4.15,white,ink,.25,1.43)
            rail(0,yy-.52,19.36,5.54,iron)
            for x in (-2.31,-1.54,-.77,0,.77,1.54,2.31):box(x,yy,18.57,.32,.68,.52,cream)
        else:
            clock(yy-.15,27,1.25)
            for x in (-4.1,-3.53,3.53,4.1):
                pole(x,yy,21,.27,9.93,white,12)
                box(x,yy,30.27,.83,.83,.49,cream)
        rotate_section(start,0,front+3.3,side*pi/2)
    if central:
        box(0,front+3.3,31.1,11.4,12.22,9,zinc,.52)
        box(0,front+3.3,40.1,6.1,6.53,.48,iron)
        for side in range(4):
            idx=len(V);rail(0,front+.08,40.55,6,gold)
            rotate_section(idx,0,front+3.3,side*pi/2)
        for s in (-1,1):
            # Shade canopies on the lower station bays, with diagonal brackets and columns.
            box(s*27,front-3.53,4.45,45,7.8,.22,'555854')
            box(s*27,front-7.45,3.91,45,.15,.69,red)
            for k in range(8):
                x=s*(8.55+k*5.04)
                pole(x,front-4,0,.13,4.42,iron)
                pole(x,front-4,0,.27,.67,cream)
                for m in (-1,1):rod((x,front-4,3.1),(x+m*1.19,front-4,4.35),.064,iron)
        box(0,front-5.4,4.39,10,4,.26,iron)
        box(0,front-7.46,3.91,10,.18,.69,red)
        label("CHENNAI CENTRAL",0,front-7.58,4.22,.52,cream)
        for s in (-1,1):
            for k in range(4):label("SOUTHERN RAILWAY",s*(10+10*k),front-7.56,4.25,.44,cream)
        for h in (5.2,13.65,22.1,29.8):
            box(0,Y-.27,h,10.7,.38,.17,cream)
        for s in (-1,1):
            for j in range(11):
                box(s*5.63,front+1,17+j*.46,.42,6,.14,cream)
            arch(s*2.24,Y-.78,.45,1.86,4.1,cream,None,.12,1.49)
        for s in (-1,1):
            for k in range(5):
                box(s*4.87,front-3.48,25.86+k*.94,.48,.47,.18,cream)
        for x in range(-48,49,2):
            if abs(x)>5:rod((x,front-7.32,4.58),(x,front-.08,6.38),.047,iron,6)
    else:
        for x in (-5.8,-4.9,4.9,5.8):
            pole(x,Y-5,0,.38,6.4,white,16)
            box(x,Y-5,0,.97,.97,.93,cream)
            box(x,Y-5,5.92,1.04,1.04,.57,cream)
        box(0,Y-2.4,6.43,13.3,6,.65,white)
        gable(0,Y-5.57,7.06,5.4,2.1,white,cream)
        for j in range(-1,2):arch(j*3.51,Y-5.44,.03,1.47,4.35,white,None,.35)
        box(0,Y-.79,16.1,14,.45,2,white)
        label('CORPORATION OF CHENNAI',0,Y-1.05,17.03,.89,ink)
        box(0,front+3.3,31,8,8,6,white)
        for i in (-3,0,3):arch(i,Y+1.59,32,.83,2.8,cream,ink)
        box(0,front+3.3,37,9,9,.68,cream)
        pole(0,front+3.3,37.68,4.38,4.6,white,24,.91);pole(0,front+3.3,42.28,.34,.72,gold)
        # Recessed clock base and shallow stepped crown.
        for i in range(4):
            start=len(V)
            for x in (-3.3,3.3):
                pole(x,front-1,31,.32,6.21,white)
            rotate_section(start,0,front+3.3,i*pi/2)
        for j in range(4):
            box(0,front+3.3,37.5+j*.82,9.2-j*1.26,9.2-j*1.26,.44,white)
        for x in (-33.8,-20.7,20.7,33.8):
            box(x,front-.36,5.4,4.41,.8,10.84,white)
            arch(x,front-1.09,7.21,1.39,6.49,cream,glass,.23,1.19)
            for a in (-1.86,1.86):
                pole(x+a,front-1,5.41,.23,10.93,white)
            rod((x,front-.88,15.21),(x,front-1.09,15.21),2.02,white,24)
    finish('Central'  if central else 'Ripon')

# Triangular daymark with a ventilated screen, wraparound gallery and curved annex.
for i in range(5):
    z=i*8.4;paint=red if i%2==0 else white
    loft([(-5,-3,z),(5,-3,z),(0,5.66,z)],[(-5,-3,z+8.4),(5,-3,z+8.4),(0,5.66,z+8.4)],paint)
    box(2.22,-3.05,z,2.33,.16,8.4,'492c24')
    for j in range(6):box(1.08+.445*j,-3.21,z,.11,.21,8.4,paint)
    for j in range(19):box(2.22,-3.23,z+j*.442,2.35,.21,.134,paint)
for z in (38,42):
    box(0,-2.88,z,11.41,3.78,.38,red if z==38 else white)
    rail(0,-4.7,z+.39,11.28,red if z==38 else iron)
for i in range(-4,5,2):box(i,-3.6,37.22,.23,1.6,.8,red,.63)
box(0,-3.18,38.42,3,.32,2.29,glass)
for x in (-4.94,4.94):box(x,-2.46,0,.51,1.42,42,'cf754e')
for x,y,z,r,h,c in [(0,0,41.77,5.97,.55,white),(0,0,42.32,2.92,1.08,white),(0,0,43.4,2.44,1.65,glass)]:
    pole(x,y,z,r,h,c,32)
for j in range(24):pole(2.45*cos(j*tau/24),2.45*sin(j*tau/24),43,.047,2.13,steel)
pole(0,0,45,2.76,1,red,24,.26)
for z in (0,3.45,6.9):
    pole(-3,4,z,6.33,3.42,glass,40)
    pole(-3,4,z,6.57,1.55,'d88a65',40)
    pole(-3,4,z+3.3,6.94,.2,'c36d54',40)
    for i in range(12):pole(-3+6.41*cos(tau*i/12),4+6.41*sin(tau*i/12),z,.16,3.4,cream)
finish('Light')

box(0,0,-.14,11,4.2,1.18,'c8b9a4',.9)
for i in range(6):box(0,-2.37+i*.23,i*.175,3.66,.52,.18,'d1beaa')
box(0,.22,1.02,3.54,.48,3.96,'c5b7a5')
box(0,-.05,1.88,1.46,.17,.99,cream)
box(0,-.16,1.98,1.25,.08,.77,iron)
for j in range(6):box(0,-.208,2.11+j*.087,.87,.02,.012,gold)
arch(0,-.32,.72,1.35,2.25,white,None,.53)
for s in (-1,1):
    box(s*1.71,0,.72,.76,.99,4.12,white)
    box(s*3.88,0,.72,.53,.82,2.15,white)
    for k in range(7):box(s*(2.14+k*.24),0,.72,.1,.34,2,white)
    for k in range(9):box(s*2.94,0,.72+k*.245,1.88,.34,.095,white)
    box(s*2.97,0,2.68,2.08,.71,.22,white)
box(0,0,4.48,4.21,.84,.28,white)
box(0,0,4.72,4.21,.95,1.17,white)
box(0,0,5.86,4.6,1.14,.29,white)
label('KARL SCHMIDT',0,-.5,5.33,.37,ink)
for s in (-1,1):
    for i in range(23):pole(i*.5-5.5,s*2.5,0,.035,1,steel)
    rod((-5.5,s*2.5,1),(5.5,s*2.5,1),.05,steel)
finish('Schmidt')

for family in ("Bus","Train","Suburban"):
    train=family!="Bus"
    L=20 if train else 10.8;Y=L/2
    paint=('854874:10' if family=='Suburban' else '2874b7:10') if train else '962336:10'
    box(0,0,.39,2.46,L-.4,.55,black)
    if train:
        box(0,0,.77,2.76,L,1.02,'dedcd6:10' if train else paint)
        box(0,0,1.78,2.77,L,1.38,glass)
        box(0,0,3.16,2.77,L,.33,paint,.96)
        box(0,0,3.49,2.68,L-.1,.16,white,.95)
    else:
        # Rounded coach corners and a rolled roof above the destination display.
        def coach(z,w,d):
            points=[]
            for i in range(4):
                for j in range(6):
                    a=pi*(i/2+j/10)
                    points.append((math.copysign(w-.23,cos((i+.5)*pi/2))+.23*cos(a),
                                   math.copysign(d-.21,sin((i+.5)*pi/2))+.21*sin(a),z))
            return points
        prev=None
        for z,w,d,c in [(.62,1.29,Y-.08,paint),(.81,1.375,Y,paint),(1.79,1.38,Y,paint),
                        (3.15,1.378,Y,glass),(3.32,1.36,Y-.02,paint),(3.46,1.32,Y-.05,paint),
                        (3.57,1.216,Y-.139,white),(3.63,1.07,Y-.24,white)]:
            ring=coach(z,w,d)
            if prev:loft(prev,ring,c,False)
            prev=ring
        face(prev,white)
        for side in (-1,1):
            for y in (-Y+2.32,Y-2.32):
                for i in range(16):
                    def edge(j):return (side*1.413,y+.59*cos(j*pi/16),.53+.59*sin(j*pi/16))
                    rod(edge(i),edge(i+1),.041,black,6)
    if train:box(0,0,3.65,1.95,10,.31,steel)
    for s in (-1,1):
        box(0,s*Y,1.02,2.72,.04,.16,cream)
        box(0,s*Y,2.78,1.94,.09,.34,black)
        for k in range(14):box(k*.097-.7,s*(Y+.05),2.85,.072,.03,.16 if k%3 else .11,'ea9824:4')
        for x in (-1.08,1.08):
            box(x,s*Y,1.16,.43,.09,.27,ink)
            for j in (-.09,.09):rod((x+j,s*Y,1.3),(x+j,s*(Y+.08),1.3),.078,lamp if s>0 else 'd51a0e:7')
        X=s*1.39
        box(X,0,1.55,.046,L,.22,paint if train else cream)
        count=16 if train else 10
        for j in range(count+1):
            y=-Y+.065+j*(L-.13)/count
            box(X,y,1.76,.045,.115,1.43,ink if not train else white)
        for y in ([-7.4,-2.55,2.55,7.4] if train else [-3.94,3.88]):
            box(X,y,.88,.093,1.53,2.32,paint if train else ink)
            for j in (-.35,.35):box(X+s*.06,y+j,1.67,.04,.58,1.3,glass)
            box(X+s*.06,y,.88,.04,.032,2.35,black)
        for j in (-1,1):
            y=j*(Y-2.32)
            for k in ([-.85,.85] if train else [0]):
                for r,i,c in [(.52,0,black),(.31,.04,steel),(.18,.08,ink)]:
                    rod((s*1.13,y+k,.53),(s*(1.44+i),y+k,.53),r,c,24)
        if not train:
            rod((X,Y-.3,3),(s*1.65,Y+.15,3),.04,steel)
            box(s*1.65,Y+.14,2.44,.23,.12,.61,black)
            box(0,s*Y,.74,.52,.07,.17,'ffc428')
        if family=='Suburban':
            box(X,0,1.04,.057,L,.48,paint)
            for i in range(16):
                for h in (2.03,2.34,2.65,2.96):box(X,-Y+.656+i*1.24,h,.066,1.08,.035,steel)
            box(0,Y*s,.83,2.72,.091,1.02,'cc922a')
            for j in (-1,1):
                rod((j*.49,s*(Y+.043),1.22),(j*.49,s*(Y+.09),1.22),.109,lamp,12)
        if not train:
            for h in (.98,1.13):box(X,0,h,.058,L,.056,cream)
            for j in (-1,1):
                for k in range(8):
                    a=tau*k/8
                    rod((s*1.479,j*(Y-2.32),.53),(s*1.482,j*(Y-2.32)+.236*cos(a),.53+.236*sin(a)),.019,steel,6)
            for j in range(9):box(s*(1.421),-2.86+j*.714,2.33,.049,.039,.97,iron)
    if not train:
        # Framed split windscreen, two wipers, front service door, vents and bumpers.
        for side in (-1,1):
            y=side*(Y+.045)
            box(0,y,.459,2.795,.142,.24,iron,.973)
            box(0,y+side*.09,.574,2.592,.059,.04,steel)
            for j in (-1,1):
                box(j*1.324,y,1.686,.079,.063,1.492,ink)
                box(j*.976,y+side*.014,.976,.48,.05,.051,cream)
                box(j*1.281,y+side*.052,1.176,.109,.084,.242,'ef8d26:4')
                rod((j*.664,y+side*.044,1.814),(j*.444,y+side*.086,2.281),.021,black,7)
                rod((j*.65,y+side*.09,1.994),(j*.39,y+side*.09,2.44),.017,iron,7)
                box(j*.93,y+side*.049,.457,.212,.055,.104,ink)
            box(0,y,1.763,.048,.077,1.18,ink)
            for h in (1.745,2.61):box(0,y,h,2.715,.092,.062,ink)
            for j in range(6):box(0,y+side*.024,1.29+j*.071,1.28,.067,.044,ink)
            for x in (-.51,-.26,0,.26,.51):box(x,y+side*.063,1.275,.019,.026,.43,steel)
            rod((0,y+side*.07,1.51),(0,y+side*.095,1.51),.106,steel,16)
            rod((0,y+side*.096,1.51),(0,y+side*.104,1.51),.071,ink,16)
            box(0,y+side*.07,.739,.586,.049,.171,'fcc431')
            for j in range(9):box(-.214+j*.053,y+side*.102,.773,.015,.016,.066,black)
    if family=='Suburban':
        for y in (-5,5):
            for s in (-1,1):
                rod((s*.43,y-.61,3.91),(s*.43,y+.36,4.43),.041,iron,6)
                rod((s*.43,y+.36,4.43),(s*.43,y-.34,5.02),.041,iron,6)
            box(0,y-.34,5,1.63,.091,.071,iron)
    label('SOUTHERN RAILWAY' if family=='Suburban' else 'CHENNAI METRO' if train else 'M T C',0,-Y-.075,1.44,.18,white)
    finish(family)

exec(compile((here/'chennai_transport.py').read_text(encoding='utf-8-sig'),'chennai_transport.py','exec'))
exec(compile((here/'streetkit.py').read_text(encoding='utf-8-sig'),'streetkit.py','exec'))
for i in range(24):
    rod((.002*i*i,0,.41*i),(.002*(i+1)**2,0,.41*(i+1)),.245-.004*i,rng.choice(['695348','775a45','544437']),8,.215-.004*i)
for i in range(17):
    a=i*2.4;d=Vector((cos(a),sin(a),0));side=Vector((-sin(a),cos(a),0))
    def leaf(t):return Vector((1.15,0,9.84+sin(t*2.9)*1.36+t*(i*.24-2.41)))+d*t*(4.45-i*.085)
    for j in range(13):
        t=j/13;v=leaf(t);u=leaf(t+.077)
        rod(v,u,.065*(1-t), '797335',4)
        for s in (-1,1):
            q=side*s*(.18+.61*sin(t*3.4))+Vector((0,0,-.43))+d*.46
            face([v,v+q,u+q*.84,u],rng.choice(['47732c','586d26','658133','325827']))
finish('Palm')

box(0,0,0,19,55,12,white)
gable(0,-27.61,12,9.58,7.21,white,cream)
for sign in (-1,1):
    for y in (-28.45,-21.48):
        x=sign*3.68
        pole(x,y,24.8,.78,3.11,white,8)
        pole(x,y,27.9,.93,4.54,white,8,.035)
        for j in range(5):pole(x,y,25+j*.58,.89,.079,cream,8)
    for k in range(11):
        x=sign*9.82;y=-25+k*5
        for h in (2.2,9.8):box(x,y,h,.18,2.1,.21,cream)
        for v in (-.68,0,.68):box(x,y+v,2.21,.15,.07,7,cream)
for i in range(8):
    side=len(V)
    box(0,-28.74,25.7,3.42,.28,4.8,white)
    arch(0,-29.16,26.05,.65,1.88,cream,ink,.17,1.8)
    gable(0,-28.99,30.45,1.73,3.79,white,cream)
    pole(1.65,-28.78,28.46,.28,4.25,white,6,.06)
    rotate_section(side,0,-25,pi*i/4)
for s in (-1,1):
    for j in range(11):
        y=-25+j*5
        box(s*9.6,y,2,.24,1.8,7,glass)
        box(s*9.76,y,2,.33,.12,7,white)
        box(s*10,y-2.4,0,1.31,1,14,white,.52)
        pole(s*10,y-2.4,14,.52,2,white,4,.04)
    face([(0,-27.5,19),(0,27.5,19),(s*10,27.5,12),(s*10,-27.5,12)],roof)
    arch(s*6.4,-27.96,1,1.63,5.4,cream,glass,.34,2.4)
    for x in (s*8.96,s*3.54):
        box(x,-27.4,0,1.26,2,17 if abs(x)>5 else 26,white)
        pole(x,-27.4,17 if abs(x)>5 else 26,.95,5,white,8,.06)
box(0,-25,0,7.4,8,26,white)
for z in (0,10.5,17.8,25.6):box(0,-25,z,8,8.52,.42,cream)
arch(0,-29.61,.34,2.48,4,cream,roof,.36,1.94)
for j in (-1,0,1):
    for h in (11,18.3):arch(j*1.86,-29.48,h,.61,4.9,cream,glass,.19,2.4)
pole(0,-25,29.87,4.1,15.53,white,8,.12)
rail(0,-29.44,25.89,7.28,white)
for j in (-1,0,1):gable(j*1.86,-29.66,14.9,.96,2.21,white,cream)
for s in (-1,1):
    for i in range(2):
        arch(s*(4.97+2.53*i),-28.36,.26,.94,2.66,white,roof,.16,1.6)
        gable(s*(4.97+2.53*i),-28.56,4.71,1.29,1.54,white,cream)
    for k in range(6):
        pole(s*8.96+.59*cos(k*tau/6),-27.4+.59*sin(k*tau/6),15.8,.127,4.1,white,6,.02)
pole(0,-25,45.4,.11,1.83,gold)
box(0,-25,46.42,1.34,.22,.19,gold)
# Gothic tracery and buttress caps.
def lancet(x,y,z,w,h):
    for s in (-1,1):
        last=(x+s*w,y,z)
        for j in range(1,10):
            t=j/9
            p=(x+s*w*(1-t**1.48),y,z+h*t)
            rod(last,p,.089,white,6)
            face([last,p,(x,y+.06,z)],'562e25')
            last=p
        box(x+s*w,y,z-2.6,.122,.11,2.64,white)
    for i in range(-2,3):
        box(x+i*w*.32,y-.045,z-2.64,.049,.057,2.67+h*(1-abs(i)*.29),iron)
for sign in (-1,1):
    gable(sign*6.4,-28.41,11.49,2.59,4.97,white,cream)
    for dx in (-.83,.83):lancet(sign*6.4+dx,-28.57,8.94,.703,1.86)
    for j in range(2):
        x=sign*(4.97+2.53*j)
        lancet(x,-28.72,2.87,.96,1.62)
    rod((sign*6.4,-28.63,12.84),(sign*6.4,-28.79,12.84),.411,ink,20)
    for y in [-28.36,-21.36]:
        for j in range(6):
            x=sign*3.68+.68*cos(tau*j/6)
            pole(x,y+.68*sin(tau*j/6),27.6,.123,1.9,white,6,.012)
    for j in range(11):
        y=-25+j*5
        for i in range(-2,3):box(sign*9.95,y+i*.32,2.3,.147,.072,6.5,cream)
        for h in (4.6,7.9):box(sign*9.96,y,h,.16,1.94,.09,cream)
for j in (-1,0,1):
    lancet(j*1.86,-29.7,13.96,.621,1.71)
    rod((j*1.86,-29.28,29.26),(j*1.86,-29.42,29.26),.39,roof,24)
for j in range(8):
    theta=j*pi/4
    rod((4.1*sin(theta),-25+4.1*cos(theta),29.91),(.13*sin(theta),-25+.13*cos(theta),45.33),.063,cream,6)
for height in (1.1,5.6,10.3,17.44):
    for sign in (-1,1):
        box(sign*3.53,-29.11,height,1.1,1.1,.24,cream)
# Extend the nave to the apse, with a narrower body and two transepts.
for i,(x,y,z) in enumerate(V):
    V[i]=(x*(1 if abs(x)<4.8 else .72), y*1.14, z)
box(0,15,0,30,11,12,white)
for sign in (-1,1):
    start=len(V)
    gable(0,-15.1,12,5.5,5.14,white,cream)
    for x in (-2.61,0,2.61):
        arch(x,-15.5,2.02,.94,6.38,cream,glass,.23,2.16)
        lancet(x,-15.64,8.4,.93,2.24)
    rotate_section(start,0,0,sign*pi/2)
    for i in range(start,len(V)):
        x,y,z=V[i];V[i]=(x,y+15,z)
    face([(-15,15+sign*5.5,12),(15,15+sign*5.5,12),(15,15,17),(-15,15,17)][::-sign],roof)
finish("Santhome")

borders=['456b87','ad5541','589187','c48947','c56a78','638298']
for s in (-1,1):
    box(s*5.6,0,0,6.4,9.5,8,'51484a')
    for j in range(7):box(s*5.6,0,j*1.25,6.8,10,.21,'827678')
for j in range(7):
    z=8+j*3.6;w=18-j*1.45;d=10-j*.66
    box(0,0,z,w,d,3.62,borders[j%6],.95)
    for i in range(4):box(0,0,z+i*.22,w+.98-i*.18,d+1-i*.18,.21,borders[(j+i)%6])
    for s in (-1,1):
        for k in range(15- j*2 if j<5 else 5):
            n=15-j*2 if j<5 else 5
            x=(k-(n-1)/2)*w/n;y=s*d/2
            pole(x,y,z+.86,.39,1.12,rng.choice(borders),8,.25)
            pole(x,y,z+1.98,.27,.51,'da9977',8,.23)
            pole(x,y,z+2.49,.32,.58,rng.choice(borders),8,.033)
            for m in (-1,1):rod((x,y,z+1.85),(x+m*.42,y,z+1.43),.097,gold,6)
            pole(x,y,z+2.98,.51,.55,rng.choice(borders),8,.19)
    for side in (-1,1):
        y=side*(d*.5+.39)
        for i in range(int(w*2)):
            x=-w*.5+.25+i*.5
            pole(x,y,z+.14,.114,.41,rng.choice(borders),6,.041)
            pole(x,y,z+3.2,.116,.32,gold,6,.046)
        for x in (-.47*w,-.28*w,0,.28*w,.47*w):
            box(x,y,z+.36,.22,.27,2.82,'ce9d68')
            for h in (1,2.3,2.7):box(x,y,z+h,.42,.38,.16,rng.choice(borders))
            pole(x,y,z+2.87,.49,.78,rng.choice(borders),8,.072)
        box(0,y,z+.7,1.12,.31,1.87,'302a2a')
        for s in (-1,1):
            box(.68*s,y,z+.74,.15,.52,1.88,gold)
        box(0,y,z+2.64,2.23,.61,.21,'dfbc7c')
    # Ornaments on the side faces and cornices.
    for side in (-1,1):
        for k in range(max(3,8-j)):
            x=side*(w*.5+.19)
            y=((k+.5)/max(3,8-j)-.5)*d
            pole(x,y,z+.65,.34,1.24,rng.choice(borders),7,.24)
            pole(x,y,z+1.89,.277,.5,'c58a62',7,.21)
            pole(x,y,z+2.39,.31,.88,gold,7,.023)
        y=side*(d*.5+.56)
        for k in range(11):
            x=(k-5)*w/11
            box(x,y,z+.45,w/11,.38,.113,cream)
            pole(x,y,z+3.02,.32,.225,rng.choice(borders),6,.47)
            pole(x,y,z+3.24,.47,.34,rng.choice(borders),6,.088)
            for m in (-1,1):
                pole(x+m*.21,y,z+.74,.109,.57,rng.choice(borders),6,.036)
                pole(x+m*.21,y,z+1.31,.072,.109,gold,6)
for s in (-1,1):
    for x in (2.97,4.35,6.83,8.29):
        pole(s*x,-4.91,.24,.4,7.52,'8d7659',8)
        for h in (.6,1,1.29,5.61,6.07,6.58):box(s*x,-4.98,h,.92,.89,.19,'a48b67')
for y in (-5.18,5.18):
    for dz in (6.92,7.33,7.67):box(0,y,dz,18.19,.81,.21,'a58252')
    for k in range(-20,21):box(.429*k,y,7.1,.2,.46,.577,'665746')
    for k in range(-10,11):
        pole(k*.832,y,7.78,.234,.25,gold,7,.053)
for i in range(-4,5):
    x=i*.99
    pole(x,0,33.2,.82,1.26,'8d5553',8,.73)
    for side in (-1,1):
        arch(x,side*2.6,33.26,.337,.62,cream,ink,.087)
box(0,0,33.2,9.3,5.04,1.41,'527969',.94)
for j in range(7):
    box(0,0,34.61+.16*j,9.35-j*.15,4.8-j*.64,.173,borders[j%6])
for s in (-1,1):
    gable(0,s*2.78,34.2,1.65,1.91,'863433',gold)
    for x in (-4.39,4.39):pole(x,s*2.15,33.26,.544,2.72,'5d9297',9,.068)
for j in range(-4,5):pole(j*.82,0,35.71,.27,1.32,gold,10,.03)
finish('Gopuram')
exec(compile((here/'landmarks.py').read_text(encoding='utf8'),'landmarks.py','exec'))
# Low-level geometry is used for street clearance checks by architecture.py.
import json
cache=here.parent/'.local'
cache.mkdir(exist_ok=True)
bases={}
for o in scene.objects:
    if o.type!='MESH':continue
    if o.name=='Gopuram' or bases:
        bases[o.name]=[[round(v.co.x,3),round(v.co.y,3)] for v in o.data.vertices if v.co.z<2.7]
terminal=scene.objects['Kilambakkam'].data.vertices
bases['Kilambakkam']=[[[round(terminal[i].co.x,3),round(terminal[i].co.y,3)]
                       for i in range(a,b) if terminal[i].co.z<2.7] for a,b in zip(terminal_parts,terminal_parts[1:])]
(cache/'bases.json').write_text(json.dumps(bases))
scene.render.engine='CYCLES'
bpy.ops.wm.save_as_mainfile(filepath=str(here/'Chennai.blend'),compress=True)
runpy.run_path(str(here/'transfer.py'), init_globals={'scene_prefix':'Chennai',
    'export_folder':here.parent/'VroomUnity'/'Assets'/'StreamingAssets'/'Chennai','export_name':'Models.gz'})
exec(compile((here/'mapicons.py').read_text(encoding='utf-8-sig'),'mapicons.py','exec'))
