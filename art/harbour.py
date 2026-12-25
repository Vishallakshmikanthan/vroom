"""Port Meridian | Blender 5.2. Run in a fresh file, or via Blender MCP."""
import bpy, math, random, struct
from pathlib import Path
from math import sin, cos, pi
from mathutils import Vector
root=Path(__file__).resolve().parent.parent
src=root/'art'/'Vroom.blend'
out=root/'VroomUnity'/'Assets'/'Meridian'
out.mkdir(parents=True,exist_ok=True)
S=bpy.data.scenes.new('Vroom | Port Meridian')
bpy.context.window.scene=S
S.world=bpy.data.worlds.new('Meridian sky')
S.world.color=(.19,.28,.44)
rng=random.Random(506)
R=rng.uniform
pick=rng.choice
mats={}
import json
obstacles=[]
def block_obstacle(x,z,w,d,h=4):
    obstacles.append(dict(x=x,z=z,w=w,d=d,h=h))
def material(code):
    if code in mats:return mats[code]
    k,_,c=code.partition(':')
    if not c:c,k=k,'0'
    m=bpy.data.materials.new('PM '+code)
    m['surface']=int(k)
    col=tuple(((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(c))+(1.,)
    m.diffuse_color=col
    m.use_nodes=True
    node=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    node.inputs['Base Color'].default_value=col
    node.inputs['Roughness'].default_value=.2 if k in ('1','3') else .76
    if k=='4':
        node.inputs['Emission Color'].default_value=col
        node.inputs['Emission Strength'].default_value=2.
    mats[code]=m
    return m
def layer(name):
    global group
    group=bpy.data.collections.new(name)
    S.collection.children.link(group)
vertices=[];faces=[];codes=[]
def flush(name):
    if not vertices:return
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    keys=list(dict.fromkeys(codes))
    for c in keys:mesh.materials.append(material(c))
    ids={k:i for i,k in enumerate(keys)}
    mesh.polygons.foreach_set('material_index',[ids[c] for c in codes])
    mesh.update()
    o=bpy.data.objects.new(name,mesh)
    group.objects.link(o)
    o['model']=name
    vertices.clear();faces.clear();codes.clear()
    return o
def poly(c,*p):
    i=len(vertices)
    vertices.extend(p);faces.append(tuple(range(i,i+len(p))));codes.append(c)
def solid(c,a,b):
    i=len(vertices);n=len(a)
    vertices.extend(a);vertices.extend(b)
    faces.append(tuple(range(i+n-1,i-1,-1)));faces.append(tuple(range(i+n,i+2*n)))
    for k in range(n):
        j=(k+1)%n
        faces.append((i+k,i+j,i+j+n,i+k+n))
    codes.extend([c]*(n+2))
def box(c,x,y,z,w,d,h,a=0):
    u,v=w*.5,d*.5
    s,t=sin(a),cos(a)
    ring=[(x+i*t-j*s,y+i*s+j*t) for i,j in ((-u,-v),(u,-v),(u,v),(-u,v))]
    solid(c,[(i,j,z) for i,j in ring],[(i,j,z+h) for i,j in ring])
def rod(c,p,q,r,n=7,r2=None):
    a,b=Vector(p),Vector(q)
    d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
    ring=[u*cos(i*2*pi/n)+v*sin(i*2*pi/n) for i in range(n)]
    solid(c,[a+x*r for x in ring],[b+x*(r2 or r) for x in ring])
def text(label,x,y,z,size,c='4:FFE4AA',a=0):
    font=bpy.data.curves.new(label,'FONT');font.body=label;font.size=size;font.align_x='CENTER';font.align_y='CENTER'
    font.extrude=.015;font.space_character=1.18
    ob=bpy.data.objects.new(label,font);group.objects.link(ob)
    ob.location=(x,y,z);ob.rotation_euler=(pi/2,0,a)
    font.materials.append(material(c))
    return ob
asphalt='2:44474B'; ivory='EEE5CB'; ink='202930'; metal='44525B'; amber='F6B13A';concrete='B9B3A0';green='18655E'
# Slip road and street network, in metres. Blender +Y is game +Z.
layer('01  /  Public works')
box('3:1D6375',0,90,-5.35,3200,3100,.2)
flush('Tidal water')
box('847D6E',0,250,-6,674,565,5.94)
box(asphalt,0,250,-.059,622,522,.059)
box(asphalt,0,-166,-.61,21.6,332,.61)
box(concrete,0,-336,-5.2,68,42,5.08)
box(asphalt,0,-335,-.12,66,40,.12)
flush('Quays and roadbed')
for orientation in (0,1):
    def stripe(x,y,w,d,c=ivory,h=.016):
        if orientation:x,y,w,d=y,x,d,w
        box(c,x,y,.003,w,d,h)
    for lane in range(0 if orientation else -300,501 if orientation else 301,100):
        for a in range(-300 if orientation else 0,300 if orientation else 500,100):
            for s in (-1,1):
                stripe(lane+s*.185,a+50,.119,76,amber)
                stripe(lane+s*9.45,a+50,.14,77)
                for n in range(10):stripe(lane+s*4.79,a+14+n*8,.132,3.74)
                for n in range(9):
                    stripe(lane+s*(.85+n*.98),a+12,.46,3.2)
                stripe(lane+s*4.94,a+(15 if s<0 else 85),8.9,.34)
        flush(('Cross street ' if orientation else 'Avenue ')+str(lane))
for s in [-1,1]:
    box(amber,s*.19,-165,.006,.143,310,.012)
    box(ivory,s*9.37,-166,.006,.14,311,.012)
    for n in range(39):box(ivory,s*4.78,-315+8*n,.006,.145,3.54,.012)
    for y in range(-310,-13,5):
        box('ABA697',s*10.32,y,0,.76,4.98,.32)
        box('D4D0C1',s*10.32,y,.31,.43,4.98,.69)
        box(amber,s*10.088,y,.68,.048,.21,.125)
    for y in (-266,-74):
        box(concrete,s*11.8,y,-5.45,3.8,5,7)
        rod('D4CDB6',(s*11.8,y,1),(s*7.42,y,39),1.13,8,.72)
        for d in [-1,1]:
            for i in range(1,9):
                rod('879A9D',(s*(10.24-i*.29),y,17+2.48*i),(s*10.56,y+d*(5+6.91*i),.91),.076,5)
    for y in range(-300,-21,27):
        box('867C69',s*8,y,-5.7,2.5,4,5.3)
for y in (-266,-74):box('E7DBBE',0,y,32.8,16.3,1.49,1.15)
flush('South cable bridge')
# Visible signal heads and luminaires
def lamp(x,y,s):
    block_obstacle(x,y,.23,.23)
    rod(metal,(x,y,0),(x,y,8.85),.128,7,.072)
    rod(metal,(x,y,8.75),(x+s*2.6,y,9.42),.08)
    box(ink,x+s*2.84,y,9.29,1.12,.52,.18)
    box('4:FFE3AE',x+s*2.84,y,9.256,.91,.423,.059)
for s in (-1,1):
    for y in range(-300,0,36):lamp(s*10.52,y,-s)
flush('Bridge lighting')
def gantry(y,name,sub):
    for x in (-10.76,10.76):rod(metal,(x,y,-1),(x,y,7.4),.168)
    for z in (5.31,7.19):rod(metal,(-10.82,y,z),(10.82,y,z),.091)
    for x,title,route in [(-4.95,name,'02   /   WEST'),(4.95,sub,'01   /   CENTRAL')]:
        box(ivory,x,y,4.99,9.36,.24,2.63)
        box(green,x,y-.121,5.071,9.21,.035,2.46)
        text(title,x,y-.17,6.61,.778)
        text(route,x,y-.17,5.66,.397)
    flush('Overhead signs '+str(y))
gantry(-34,'West Quay','Meridian')
gantry(169,'Docklands','Grand Park')
def palm(x,y,h):
    dx=R(-1,1)
    block_obstacle(x,y,.35,.35)
    for i in range(7):
        t=i/7;u=(i+1)/7
        rod('15:84634C',(x+dx*t*t,y,t*h),(x+dx*u*u,y,u*h),.233-t*.072,8,.204-u*.074)
    for n in range(15):
        a=n*2.399
        span=R(2.13,4.2)
        def p(d,w,z):return (x+dx+cos(a)*d-sin(a)*w,y+sin(a)*d+cos(a)*w,h+z)
        rise=R(.24,1.77)
        col=['16:4A6931','16:52652E','16:869645','16:32552F'][n%4]
        sag=n*.128+.52
        def v(f,k):return p(f*span,k*.55*max(.014,sin(pi*f)**.62),rise*sin(f*pi)-f*f*sag-abs(k)*.31)
        for j in range(6):
            t=j/6
            for s in [-1,1]:
                poly(col,v(t,0),v(t+1/6,0),v(min(1,t+.22),s),v(t+.055,s))
        for j in range(8): pick([0,1,2,3])
def signal(x,y,s):
    block_obstacle(x,y,.28,.28)
    rod(metal,(x,y,0),(x,y,6.54),.106)
    rod(metal,(x,y,6.44),(x+s*6.87,y,6.44),.117)
    for u in [3,6.46]:
        box('16191A',x+s*u,y,5.11,.57,.48,1.35)
        for k in range(3):
            rod('4:60FF9C' if k==0 else '3A3028',(x+s*u,y-.25,5.36+k*.408),(x+s*u,y-.29,5.36+k*.408),.159,9)
            rod('4:FF7854' if k==2 else '3A3028',(x+s*u,y+.25,5.36+k*.408),(x+s*u,y+.29,5.36+k*.408),.159,9)
# Buildings use inset windows, stepped cores, louvres, roof machinery and arcades.
glass=['1:517684','1:415868','1:4A5F61','1:7490A1','1:586773','1:647A86','1:756956']
stone=['E1CCAC','CBBBA3','A6998C','D3CFC2','87888A','BE8565','DDDDCC']
def building(x,y,w,l,h,kind):
    c='17:'+pick(stone);g=pick(glass)
    box('343D42',x,y,.18,w,l,4.78)
    box(g,x,y,.52,w+.14,l+.14,3.17)
    for side in [-1,1]:
        for i in range(7):
            box(c,x+(i-3)*(w-.54)/6,y+side*l/2,.21,.51,.59,4.28)
            box(c,x+side*w/2,y+(i-3)*(l-.54)/6,.21,.59,.51,4.28)
    box(ink,x,y,3.91,w+1.32,l+1.39,.53)
    box(c,x,y,4.44,w+.91,l+.92,.72)
    if kind==4:
        for i in range(4):
            rod(g,(x,y,5+i*h*.25),(x,y,5+(i+1)*h*.25),w*.485-i*.39,24)
            rod(c,(x,y,5+(i+1)*h*.25),(x,y,5.36+(i+1)*h*.25),w*.5-i*.39,24)
    else:
        for t in range(2 if kind==3 else 1):
            z=5+t*h*.66
            H=h*(.34 if t else .66) if kind==3 else h
            W=w-.45-t*4.5;L=l-.45-t*4.5
            box(g,x,y,z,W,L,H)
            if kind in (0,2,3):
                for j in range(1,int(H/3.51)+1):
                    box(c if kind!=2 else '666862',x,y,z+3.5*j-.58,W+.43,L+.43,.55 if kind==0 else .239)
            for side in [-1,1]:
                count=[3,9,2,4][kind]
                for j in range(count):
                    s=j/(count-1)-.5
                    d=.29 if kind==1 else .81
                    box(c,x+s*W,y+side*L*.5,z,d,.79,H+.32)
                    box(c,x+side*W*.5,y+s*L,z,.79,d,H+.32)
            box(c,x,y,z+H,W+.78,L+.78,.87)
    box('696866',x,y,h+5.73,w*.47,l*.47,2.41)
    for i in range(3):
        box('BAB7A9',x+(i-1)*2.42,y,h+8.15,1.85,3.16,.74)
    if h>74:
        rod(metal,(x,y,h+7),(x,y,h+21),.17,6,.054)
        box('4:FF3728',x,y,h+21,.31,.31,.37)
    block_obstacle(x,y,w+.38,l+.38,h+5)
    # Vary frontages at pedestrian level. The bays, transoms and canopies
    # sit outside the lobby glazing and cast actual shadows on the pavement.
    for side in (-1,1):
        Y=y+side*(l*.5+.24)
        X=x+side*(w*.5+.24)
        for row in range(-3,3):
            u=x+(row+.5)*(w-.54)/6
            v=y+(row+.5)*(l-.54)/6
            box('233139',u,Y,.32,.084,.135,3.33)
            box('233139',X,v,.32,.135,.084,3.33)
        for height in (.26,2.74,3.57):
            box('4C5554',x,Y,height,w,.14,.083)
            box('4C5554',X,y,height,.14,l,.083)
        box('1:37434A',x+1.9,Y,.24,2.17,.14,2.5)
        for offset in (1,1.9,2.8):
            box('BDC1BB',x+offset,Y+side*.09,.25,.079,.1,2.47)
        box('38404A',x,Y+side*.81,3.07,w*.72,1.98,.14)
        box('4:FFCC87',x,Y+side*1.64,3.035,w*.66,.062,.06)
        if kind in (0,3):
            for floor in range(1,min(13,int(h/3.51)),2):
                level=5+3.5*floor-.24
                for end in (-1,1):
                    cx=x+w*.32*end
                    box(c,cx,Y+side*.48,level,w*.24,1.56,.19)
                    box('1:43616C',cx,Y+side*1.21,level+.2,w*.24,.081,.86)
                    box(metal,cx,Y+side*1.21,level+1.06,w*.24,.098,.078)
                    for corner in (-1,1):
                        box(metal,cx+corner*w*.117,Y+side*1.21,level,.07,.084,1.12)
        if kind==1:
            for j in range(1,5):
                box('394651',X+side*.19,y,5+j*h/5,.36,l,.42)
    for sign in (-1,1):
        box('455056',x+sign*(w*.5-.71),y,h+5.8,.32,l*.96,.51)
    if kind!=4:
        for i in range(4):
            box('39444B',x+(i-1.5)*2.7,y+3.8,h+5.8,2.23,1.95,1.72)
            rod('7F8784',(x+(i-1.5)*2.7,y+3.8,h+7.51),(x+(i-1.5)*2.7,y+3.8,h+7.77),.76,12)
shops=['MOTEL  07','STUDIO  18','NORTHBANK','SALT   &   SEA','ARCADE','MARKET','MERIDIAN','COFFEE','PARKING','TIDE HOTEL','GALLERY','CINEMA']

for j in range(5):
    layer(['02  /  Ocean Drive','03  /  Finance','04  /  Museum Mile','05  /  Warehouse district','06  /  North Point'][j])
    for i in range(-3,3):
        x=i*100+50;y=j*100+50
        block=chr(68+i)+str(j+1)
        box('C6C0B4',x,y,.001,79,79,.192)
        box('14:B1ADA5',x,y,.193,77.94,77.94,.024)
        for s in (-1,1):
            for u in (-24,0,24):
                lamp(x+s*38.4,y+u,-s)
            for t in (-31,-13,9,28):
                palm(x+t,y+s*37.4,R(6,12))
            signal(x+s*38,y+s*37,s)
            for n in range(5):
                box(metal,x+s*37,y-18+n*9,.22,.37,.37,1.07)
        flush(block+'  sidewalks')
        if (i,j) in [(1,1),(-2,2)]:
            box('18:506833',x,y,.22,66,66,.18)
            for s in [-1,1]:box('C6B995',x,y,.401,6,74,.07,s*.7854)
            for k in range(17):
                a=k*2*pi/17
                palm(x+26*cos(a),y+26*sin(a),R(7,13))
            for angle in range(0,360,15):
                a=math.radians(angle);block_obstacle(x+12.2*cos(a),y+12.2*sin(a),3.9,3.9)
            rod('B0AD9F',(x,y,.42),(x,y,.99),14,32)
            rod('3:419AAB',(x,y,.99),(x,y,1.1),13.44,32)
            for s in [-1,1]:rod('DB6731',(x+5*s,y,1.1),(x-5*s,y,20),1.26,5,.19)
            flush(block+'  sculpture garden')
            continue
        if i==-3 and j in (0,1):
            for col in range(4):
                for row in range(7):
                    block_obstacle(x-24+col*16,y+row*8-24,12,3.1,6)
                    for level in range(rng.randint(1,3)):
                        box(pick(['BE4E2C','466D73','733B2D','CDA14A','254153']),x-24+col*16,y+row*8-24,.23+2.81*level,12,3.1,2.77)
            for u in [-22,17]:
                rod(amber,(x+u,y,.23),(x+u,y,41),1,4)
                box(amber,x+u-7,y,34,4,66,3,.38)
                rod(ink,(x+u,y,41),(x+u+4,y-30,37),.123)
                rod(ink,(x+u,y,41),(x+u-18,y+27,37),.123)
            flush(block+'  freight docks')
            continue
        for u in [-1,1]:
            for v in [-1,1]:
                a=x+u*17.45;b=y+v*17.45
                kind=rng.choice([0,1,2,3,3,1,0,2])
                h=R(17,55)
                if j in (1,2) and -2<=i<=1:h=R(58,138)
                if j==0:h=R(13,47) if v<0 else R(32,72)
                if j>2:h=R(10,38)
                if i==0 and j==1 and u==1 and v==1:kind=4;h=167
                if i==-1 and j==1 and v<0 and u<0:h=146;kind=3
                w=R(23,31);l=R(24,31)
                building(a,b,w,l,h,kind)
                if v<0 and j<4:
                    box(pick(['88472F','202C36','234F49','242021']),a,b-l/2-.43,3.17,w*.78,.35,1.42)
                    text(pick(shops),a,b-l/2-.621,3.84,.97)
                flush(block+'  '+['Marble','Fin','Ribbon','Crown','Rotunda'][kind]+' '+str(u)+' '+str(v))
layer('07  /  Marina')
for side in [-1,1]:
    for i in range(5):
        x=(49+i*55)*side
        box('896B52',x,-62,-4.52,4,73,1.8)
        for n in range(5):
            y=-41-n*12
            box('A68464',x+7*side,y,-4.66,14,1.39,1.81)
            X=x+8*side;Y=y-5
            box('E2E0CB',X,Y,-5.24,10,4.6,1.51)
            box(ink,X,Y,-3.72,6,3,.75)
            box(ivory,X,Y,-2.97,6.3,3.29,.18)
            rod(ivory,(X,Y,-3),(X,Y,R(4,11)),.092,5)
            rod(metal,(X-4,Y,-3.66),(X,Y,4),.04,4)
        flush('Berth '+str(i*side)+' '+str(side))
layer('08  /  Coastal range')
for k in range(68):
    a=k*2*pi/68
    x=R(850,1300)*cos(a);y=150+R(850,1300)*sin(a)
    top=R(86,320)
    rim=[(x+R(170,280)*cos(j*pi/10),y+R(170,280)*sin(j*pi/10),-14) for j in range(20)]
    mid=[(x+(u-x)*.5,y+(v-y)*.5,R(.29,.73)*top) for u,v,_ in rim]
    for j in range(20):
        c=pick(['565951','656356','56594D','53564F'])
        poly(c,rim[j-1],rim[j],mid[j],mid[j-1])
        poly(c,mid[j-1],mid[j],(x+14,y,top))
flush('Sierra')
layer('09  /  Motor pool')
car_names=['ApexGT','Interceptor']+[p+a for p in ('','Unit') for a in ('FrontL','RearL','FrontR','RearR')]
with bpy.data.libraries.load(str(src),link=False) as (a,b):
    b.objects=car_names.copy()
cars={}
for key,ob in zip(car_names,b.objects):
    group.objects.link(ob)
    cars[key]=ob
    ob['model']=key
    if key.startswith('Unit') or key=='Interceptor':ob.location.x+=9.8
    else:ob.location.x+=2.44
    ob.location.y-=191
    ob.location.z+=.032

def detail_gt(ob):
    import bmesh
    # Dark brushed metal cross-braces behind the backlight.
    ob.data.materials.append(material('11:383E43'))
    for face in ob.data.polygons:
        if ob.data.materials[face.material_index].name.startswith('Titanium') and face.center.z>.9:
            face.material_index=len(ob.data.materials)-1
    # Model the raised type directly in the car mesh so it follows the car in Unity.
    ob.data.materials.append(material('4:FFCF5C'))
    font=bpy.data.curves.new('Meridian plate','FONT')
    font.body='V R O O M';font.size=.098;font.align_x='CENTER';font.align_y='CENTER';font.extrude=.001
    label=bpy.data.objects.new('Plate lettering',font);ob.users_collection[0].objects.link(label)
    bpy.context.view_layer.update()
    glyph=label.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m=glyph.to_mesh()
    bm=bmesh.new();bm.from_mesh(ob.data)
    verts=[bm.verts.new((v.co.x,-2.212+v.co.z,.524+v.co.y)) for v in m.vertices]
    for poly in m.polygons:
        face=bm.faces.new([verts[i] for i in poly.vertices])
        face.material_index=len(ob.data.materials)-1
    bm.to_mesh(ob.data);bm.free();glyph.to_mesh_clear()
    bpy.data.objects.remove(label,do_unlink=True)
    bpy.data.curves.remove(font)
detail_gt(cars['ApexGT'])
def coachwork(ob):
    import bmesh
    bm=bmesh.new();bm.from_mesh(ob.data)
    # Subdivide curved body islands while keeping the trim and lamp housings sharp.
    edges=[e for e in bm.edges if e.link_faces and all(f.smooth and f.material_index in {0,2} for f in e.link_faces)]
    if edges:bmesh.ops.subdivide_edges(bm,edges=edges,cuts=1,use_grid_fill=True,smooth=.24)
    bm.normal_update();bm.to_mesh(ob.data);bm.free()
    ob.data.update()
    # Inset grille, carbon sill, panel breaks, trim, brake strip and rear valance.
    for s in (-1,1):
        for j in range(19):
            box('11:303337',s*(.36+j*.029),-2.194,.483,.012,.023,.114)
        box('11:272A2D',s*.652,-2.193,.557,.585,.018,.016)
        box('11:242329',s*.652,-2.193,.469,.585,.018,.016)
        box('7:9D100C',s*.898,-2.198,.451,.127,.017,.018)
        for j in range(4):
            box('11:181C20',s*.725,-1.219+j*.082,.982+j*.037,.135,.041,.024)
        for yy,ww in ((-.74,1.04),(.83,.965)):
            rod('17191A',(s*ww,yy,.24),(s*ww,yy,.785),.008,6)
        rod('11:50565B',(s*1.008,-1.06,.232),(s*.989,1.032,.232),.021,8)
        for j in range(7):
            box('11:383B3C',s*(.18+j*.04),-2.187,.676,.015,.02,.064)
    box('11:101216',0,-2.18,.719,.811,.026,.073)
    box('7:CD0B04',0,-2.196,.726,.72,.011,.018)
    box('11:3F4447',0,-2.187,.804,.834,.015,.012)
    box('11:3D4044',0,-2.232,.245,1.002,.05,.019)
    extra=flush('Rear detailing')
    if extra:
        bm=bmesh.new();bm.from_mesh(ob.data)
        new=bmesh.new();new.from_mesh(extra.data)
        # Append the trim in the car's local space so Unity keeps one moving body.
        offset=len(ob.data.materials)
        for m in extra.data.materials:ob.data.materials.append(m)
        for f in new.faces:f.material_index+=offset
        new.to_mesh(extra.data);new.free()
        bm.from_mesh(extra.data);bm.to_mesh(ob.data);bm.free()
        bpy.data.objects.remove(extra,do_unlink=True)
coachwork(cars['ApexGT'])

(root/'VroomUnity'/'SourceArt'/'Obstacles.json').write_text(json.dumps({'boxes':obstacles}),encoding='utf8')
# Keep photographed materials packed with the editable scene.
from mathutils import Matrix
folder=out/'Surfaces'
env=S.world.node_tree if S.world.use_nodes else None
S.world.use_nodes=True
env=S.world.node_tree
sky=env.nodes.new('ShaderNodeTexEnvironment')
sky.image=bpy.data.images.load(str(folder/'Daylight.hdr'),check_existing=True)
sky.image.pack()
env.links.new(sky.outputs[0],env.nodes.get('Background').inputs[0])
for code,m in mats.items():
    k=m['surface']
    name={2:'Asphalt',14:'Paving',17:'Stone',18:'Meadow'}.get(k)
    if not name:continue
    nt=m.node_tree
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(folder/(name+'.jpg')),check_existing=True)
    tex.image.pack()
    tex.projection='BOX';tex.projection_blend=.12
    coord=nt.nodes.new('ShaderNodeTexCoord');scale=nt.nodes.new('ShaderNodeVectorMath');scale.operation='SCALE';scale.inputs['Scale'].default_value={2:.17,14:.23,17:.19,18:.08}[k]
    nt.links.new(coord.outputs['Object'],scale.inputs[0]);nt.links.new(scale.outputs[0],tex.inputs[0])
    nt.links.new(tex.outputs['Color'],nt.nodes.get('Principled BSDF').inputs['Base Color'])
exec((root/'art'/'plantings.py').read_text(encoding='utf-8-sig'),{'__file__':str(root/'art'/'plantings.py')})
exec((root/'art'/'saloon.py').read_text(encoding='utf-8-sig'),{'__file__':str(root/'art'/'saloon.py')})
exec((root/'art'/'promenade.py').read_text(encoding='utf-8-sig'),{'__file__':str(root/'art'/'promenade.py')})
def camera(name,pos,aim,lens):
    o=bpy.data.objects.new(name,bpy.data.cameras.new(name))
    group.objects.link(o);o.location=pos
    o.rotation_euler=(Vector(aim)-o.location).to_track_quat('-Z','Y').to_euler()
    o.data.lens=lens;o.data.clip_end=3000
    return o
S.camera=camera('Port aerial',(359,-609,349),(0,141,24),38)
camera('Grid',(2.44,-197,2.8),(2.44,-176,.3),24)
light=bpy.data.lights.new('West sun','SUN');light.energy=3.6;light.color=(1,.79,.51)
sun=bpy.data.objects.new('West sun',light);group.objects.link(sun);sun.rotation_euler=(.85,-.6,-.45)
bpy.context.view_layer.update()
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        view=area.spaces.active
        view.clip_end=3500;view.overlay.show_overlays=False
        view.shading.color_type='MATERIAL'
        view.region_3d.view_perspective='CAMERA'
        view.region_3d.view_distance=495
        view.region_3d.view_location=(0,140,0)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art'/'PortMeridian.blend'),compress=True)
print('City:',len(S.objects),'objects',sum(len(o.data.polygons) for o in S.objects if o.type=='MESH'),'faces')
