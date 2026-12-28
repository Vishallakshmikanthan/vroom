"""Original Marina sculptures. Run in Blender 5.2 with -b -t 4 -P art/marina.py.
Sculpt in metres, Z up. Voxel weld the anatomy before adding fine cast details.
The separate pack can be rebuilt without editing Chennai.blend or Models.gz.
"""
import bpy, gzip, struct, random
from mathutils import Vector as V, Matrix, Euler
from math import sin, cos, pi, tau
from pathlib import Path

bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(1959)
origin=Matrix.Identity(4)
parts=[]
bronze='73624c:37'
edge='917a55:37'
cloth='84745a:37'
dark='413d31:37'
stone='564f4a:17'
granite='84796a:17'
lip='c2ac89:17'
gold='edc882:0'

def frame(at,scale=1,angle=0):
    global origin
    origin=Matrix.Translation(at) @ Matrix.Rotation(angle,4,'Z') @ Matrix.Scale(scale,4)

def mesh(points,faces,color=bronze,smooth=True):
    parts.append(([origin@V(v) for v in points],faces,color,smooth))

def skin(rows,color=bronze,smooth=True):
    n=len(rows[0])
    faces=[(i,i+1 if (i+1)%n else i+1-n,(i+1)%n+(i//n+1)*n,i+n)
           for i in range(n*(len(rows)-1))]
    top=n*(len(rows)-1)
    faces.extend([tuple(reversed(range(n))),tuple(range(top,top+n))])
    mesh(sum(rows,[]),faces,color,smooth)

def profile(rows,color=bronze,pleats=0,n=24,smooth=True):
    rings=[]
    for k,(x,y,z,w,d) in enumerate(rows):
        ring=[]
        for i in range(n):
            t=tau*i/n
            m=1+pleats*(.69*cos(11*t+k*.19)+.31*sin(17*t-k*.3))
            ring.append((x+w*cos(t)*m,y+d*sin(t)*m,z))
        rings.append(ring)
    skin(rings,color,smooth)

def ell(p,r,c=bronze,rot=(0,0,0),n=12):
    mat=Euler(rot).to_matrix()
    rings=[]
    for j in range(n//2+1):
        t=(j/(n//2)-.5)*3.10
        rings.append([V(p)+mat@V((r[0]*cos(t)*cos(a*tau/n),r[1]*cos(t)*sin(a*tau/n),r[2]*sin(t))) for a in range(n)])
    skin(rings,c)

def line(a,b,r,c=bronze,end=None,n=10):
    w=(V(b)-V(a)).normalized()
    u=w.orthogonal().normalized()
    v=w.cross(u)
    skin([[V(p)+R*(cos(i*tau/n)*u+sin(i*tau/n)*v) for i in range(n)] for p,R in [(a,r),(b,end or r)]],c)

def cord(path,r,c):
    for a,b in zip(path,path[1:]):
        line(a,b,r,c,n=7)
        ell(b,(r,r,r),c,n=6)

def box(x,y,z,w,d,h,c):
    skin([[(x+i*w*.5,y+j*d*.5,Z) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for Z in (z,z+h)],c,False)

def letters(word,y,z,width):
    font=bpy.data.curves.new(word,'FONT')
    font.body=word
    font.align_x=font.align_y='CENTER'
    font.resolution_u=4
    font.extrude=.014
    obj=bpy.data.objects.new(word,font)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.update()
    geo=bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    geo.calc_loop_triangles()
    s=width/obj.dimensions.x
    mesh([(s*v.co.x,y-s*v.co.z,z+s*v.co.y) for v in geo.vertices],
         [tuple(f.vertices) for f in geo.loop_triangles],gold,False)
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.meshes.remove(geo)

def weld(start,detail,ratio):
    points=[];faces=[]
    for vs,fs,_,_ in parts[start:]:
        base=len(points)
        points.extend(vs)
        faces.extend(tuple(i+base for i in f) for f in fs)
    del parts[start:]
    geo=bpy.data.meshes.new('Clay')
    geo.from_pydata(points,[],faces)
    geo.update()
    obj=bpy.data.objects.new('Cast',geo)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    geo.remesh_voxel_size=detail
    geo.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    soften=obj.modifiers.new('Polish','SMOOTH')
    soften.iterations=4
    soften.factor=.64
    reduce=obj.modifiers.new('Simplify','DECIMATE')
    reduce.ratio=ratio
    evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    parts.append(([v.co.copy() for v in evaluated.vertices],[tuple(f.vertices) for f in evaluated.polygons],bronze,True))
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.meshes.remove(geo)

def arm(a,b,c):
    a,b,c=map(V,(a,b,c))
    ell(a,(.082,.08,.085))
    line(a,b,.071,end=.049)
    line(b,b.lerp(c,.28),.049,end=.059)
    line(b.lerp(c,.28),c,.059,end=.034)
    ell(b,(.051,.05,.054))
    ell(c,(.049,.046,.067))
    ell(a.lerp(b,.48),(.074,.073,.079))

def leg(hip,knee,ankle):
    hip,knee,ankle=map(V,(hip,knee,ankle))
    line(hip,knee,.105,end=.058)
    ell(knee,(.066,.071,.067))
    line(knee,knee.lerp(ankle,.33),.058,end=.066)
    line(knee.lerp(ankle,.33),ankle,.066,end=.032)
    ell(ankle,(.041,.045,.048))
    ell(ankle+V((0,-.067,-.044)),(.054,.131,.041))
    line(ankle,ankle+V((0,-.115,-.041)),.039)

def face(glasses=False):
    # Head local frame at the jaw.
    profile([(0,-.049,0,.037,.04),(0,-.022,.037,.071,.077),(0,0,.096,.092,.104),
             (0,.006,.154,.096,.111),(0,.012,.204,.077,.094),(0,.018,.23,.052,.059),
             (0,.018,.239,.016,.023)],n=24)
    for s in (-1,1):
        ell((.095*s,.004,.095),(.019,.027,.043))
        line((s*.01,-.097,.126),(s*.072,-.074,.129),.012)
        ell((s*.041,-.092,.106),(.022,.007,.006),dark)
    line((0,-.092,.123),(0,-.128,.073),.012,end=.019)
    ell((0,-.119,.071),(.024,.016,.013))
    ell((0,-.098,.044),(.034,.01,.005),dark)
    if glasses:
        for s in (-1,1):
            cord([(.049*s+.041*cos(t*pi/9),-.118,.108+.041*sin(t*pi/9)) for t in range(19)],.0045,edge)
            line((s*.09,-.117,.111),(s*.104,.012,.114),.004,edge)
            ell((s*.019,-.103,.055),(.023,.008,.008),dark,(0,s*.26,0))
        line((-.011,-.118,.111),(.011,-.118,.111),.004,edge)
    else:
        ell((0,.023,.183),(.109,.119,.073),dark)
        for i in range(8):
            a=i*tau/8
            ell((.072*cos(a),.012+.084*sin(a),.166),(.036,.032,.046),dark,n=8)

def base(labour):
    frame((0,0,0))
    w,d=(7.9,3.9) if labour else (2.45,2.5)
    top=1.83 if labour else 3.66
    # Granite courses and stepped cornices, with shadow gaps and a brass plaque.
    for dz,expand,h,c in [(-.12,1.45,.29,granite),(.17,1,.18,lip),(.35,.64,.14,stone),
                          (.49,.45,.12,granite),(.61,0,top-1.02,stone),
                          (top-.41,.23,.11,granite),(top-.30,.43,.08,lip),(top-.22,.58,.22,stone)]:
        box(0,0,dz,w+expand,d+expand,h,c)
    for i in range(1,4 if labour else 8):
        box(0,0,.61+(top-1.02)*i/(4 if labour else 8),w+.013,d+.013,.018,'333431:0')
    pw=3.3 if labour else 1.96
    z=1.02 if labour else 1.98
    box(0,-d*.5-.024,z-.34,pw,.06,.68,edge)
    box(0,-d*.5-.061,z-.306,pw-.067,.023,.61,'242d2b:0')
    letters('TRIUMPH OF LABOUR' if labour else 'MAHATMA GANDHI',-d*.5-.082,z+.055,pw*.89)
    letters('M A R I N A    /    1 9 5 9',-d*.5-.082,z-.151,.87)
    for s in (-1,1):
        for j in (-1,1):
            ell((s*(pw*.5-.083),-d*.5-.079,z+j*.256),(.02,.016,.02),gold,n=8)
    return top

def gandhi():
    h=base(False)
    frame((0,0,h),2.23,.39)
    ell((0,0,.022),(.44,.65,.043),dark,n=24)
    start=len(parts)
    leg((-.092,.02,.9),(-.115,-.227,.515),(-.12,-.34,.134))
    leg((.097,.08,.9),(.107,.135,.484),(.12,.43,.144))
    profile([(0,.05,.78,.145,.122),(0,.031,.99,.127,.107),(0,-.01,1.16,.142,.116),
             (0,-.084,1.34,.185,.115),(0,-.077,1.425,.176,.087),(0,-.112,1.488,.063,.064)])
    arm((-.173,-.088,1.367),(-.26,-.138,1.079),(-.316,-.451,1.137))
    arm((.171,-.089,1.392),(.232,-.103,1.11),(.125,-.238,.901))
    line((0,-.098,1.385),(0,-.17,1.564),.082,end=.063)
    weld(start,.019,.32)
    # Folded dhoti with uneven lower hem. Pull one corner around the forward knee.
    profile([(0,-.037,.50,.218,.277),(0,-.038,.53,.208,.286),(0,-.006,.7,.194,.22),
             (0,.035,.85,.192,.172),(0,.016,.965,.156,.147),(0,.016,1,.146,.137)],cloth,.088,56)
    for i in range(5):
        cord([(.095,-.102,.96),(.084-i*.047,-.144,.827-i*.023),
              (.01-i*.046,-.206,.707-i*.026),(-.1-i*.022,-.205,.60-i*.018)],.011,cloth)
    # Loop the shawl around the shoulders and over the left hand.
    for j in range(9):
        y=-.175-.012*sin(j*.41)
        cord([(-.175,-.054,1.422),(-.124,y,1.38-j*.013),(.013,y-.02,1.33-j*.017),
              (.145,y,1.411-j*.017),(.18+j*.008,-.101,1.425-j*.01),
              (.162,.024,1.38-j*.018),(-.147,.026,1.36-j*.019),(-.175,-.054,1.422)],.026,cloth)
    profile([(.206,-.175,.6,.086,.079),(.216,-.168,.826,.072,.082),(.203,-.156,1.044,.071,.079),
             (.189,-.096,1.25,.092,.124),(.186,-.086,1.438,.075,.102)],cloth,.12,44)
    line((-.36,-.581,.045),(-.306,-.416,1.489),.016,edge,.012)
    for j in range(4):
        line((-.355,-.477,1.105+j*.018),(-.293,-.481,1.11+j*.018),.011,bronze)
    for x,y,z in [(-.12,-.34,.057),(.12,.43,.067)]:
        ell((x,y-.069,z),(.063,.147,.013),dark)
        cord([(x-.049,y-.089,z),(x,y-.126,z+.071),(x+.049,y-.089,z)],.009,dark)
    global origin
    origin=origin@Matrix.Translation((0,-.198,1.484))@Matrix.Rotation(.231,4,'X')
    face(True)

def labour():
    global origin
    z=base(True)
    frame((0,0,z))
    ell((0,0,.045),(4.05,1.93,.24),dark,n=28)
    for j in range(42):
        t=tau*j/42
        ell((3.68*cos(t),1.61*sin(t),.106),(.33,.28,rng.uniform(.115,.226)),dark,n=7)
    rock=len(parts)
    ell((2.69,.09,.851),(1.106,1.23,.89),bronze,(.27,-.27,.12),9)
    ell((2.29,.14,.787),(.78,.952,.719),bronze,(.31,-.54,.13),8)
    for vs,_,_,_ in parts[rock:]:
        for v in vs:v.z=max(z+.119,v.z+rng.uniform(-.127,.138))
    # Two pairs of workers brace against the same load. Author each pose in
    # a sagittal plane, then turn them towards the right end of the plinth.
    for j,(x,y,hip,lean,twist) in enumerate([(-2.42,-.58,.803,.91,.11),(-1.96,.59,.895,.65,-.04),
                                             (-.57,-.67,.67,1.152,.12),(-.031,.552,.74,.99,-.18)]):
        frame((x,y,z+.232),1.62,pi/2+twist)
        work=origin.copy()
        pelvis=V((0,0,hip))
        shoulder=pelvis+V((0,-.565*sin(lean),.565*cos(lean)))
        grip=V((0,-.952,hip+.57*cos(lean)-.347))
        start=len(parts)
        line(pelvis,shoulder,.149,end=.187)
        ell(pelvis,(.19,.159,.154))
        for s in (-1,1):
            knee=(.157*s,-.385 if s==-1 else .182,.404)
            leg((.102*s,0,hip),knee,(.185*s,-.38 if s==-1 else .494,.081))
            a=shoulder+V((s*.199,0,-.013))
            hand=grip+V((s*.136,.096*s,.024*s))
            elbow=(a+hand)*.5+V((s*.055,.054,.054 if j%2 else -.068))
            arm(a,elbow,hand)
            ell(a.lerp(pelvis,.2)+V((-s*.097,.076,.051)),(.11,.084,.148),rot=(lean,0,0))
        line(shoulder,shoulder+V((0,-.109,.103)),.089)
        weld(start,.024,.26)
        profile([(0,-.08,hip-.212,.21,.21),(0,-.037,hip-.164,.22,.22),
                 (0,0,hip,.212,.191),(0,-.034,hip+.091,.175,.171)],cloth,.091,40)
        if j<2:
            # Lever passes through the grips and down beneath the rock.
            a=work@(grip+V((0,.39,.077)))
            b=V((1.97,y*.68,z+.369))
            frame((0,0,0))
            line(a,b,.05,edge,.039)
        else:
            line(grip+V((-.208,-.114,-.04)),grip+V((.201,.152,.044)),.035,edge)
            line(grip,(0,-1.62,.111),.035,edge)
        origin=work@Matrix.Translation(shoulder+V((0,-.141,.017)))@Matrix.Rotation(lean*.62,4,'X')
        face()

def export(f,name):
    verts=[];normals=[];colors=[];indices=[]
    def point(v,n,c):
        verts.extend((v.x,v.z,v.y))
        normals.extend((n.x,n.z,n.y))
        colors.extend(c)
    for vs,fs,color,smooth in parts:
        rgb,kind=color.split(':')
        c=bytes.fromhex(rgb)+bytes([int(kind)])
        geo=bpy.data.meshes.new('Piece')
        geo.from_pydata(vs,[],fs)
        geo.update()
        geo.calc_loop_triangles()
        off=len(verts)//3
        if smooth:
            for v in geo.vertices:point(v.co,v.normal,c)
        for tri in geo.loop_triangles:
            for i in reversed(tri.vertices[:]):
                if smooth:indices.append(off+i)
                else:
                    indices.append(len(verts)//3)
                    point(geo.vertices[i].co,tri.normal,c)
        bpy.data.meshes.remove(geo)
    parts.clear()
    def write(fmt,*data):f.write(struct.pack('<'+fmt,*data))
    print(name,len(verts)//3,'vertices,',len(indices)//3,'triangles')
    write('ii',0,len(name));f.write(name.encode())
    write('3fi',0,0,0,len(verts)//3)
    for data in (verts,normals):write(str(len(data))+'f',*data)
    f.write(bytes(colors))
    write('i',len(indices));write(str(len(indices))+'i',*indices)

target=Path(__file__).resolve().parents[1]/'VroomUnity/Assets/StreamingAssets/Chennai/Marina.gz'
with gzip.GzipFile(str(target),'wb',mtime=0) as f:
    f.write(struct.pack('<i',2))
    gandhi();export(f,'Gandhi')
    labour();export(f,'Labour')
