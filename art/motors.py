"""Vroom model kit. Run in a fresh Blender session with --python or via MCP."""
import bpy, bmesh, math
from mathutils import Vector
from math import pi, sin, cos, sqrt
from pathlib import Path

root = Path(__file__).resolve().parent.parent
scene = bpy.data.scenes.new('Vroom | Sunset run')
bpy.context.window.scene = scene
scene.world = bpy.data.worlds.new('Studio')
scene.world.color = (.3,.34,.42)
materials = {}
def mat(name, tint, metal=0., rough=.48, power=0.):
    m = bpy.data.materials.new(name)
    rgb = tuple((v/255)**2.2 for v in bytes.fromhex(tint)) + (1.,)
    m.diffuse_color = rgb
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = rgb
    p.inputs['Metallic'].default_value = metal
    p.inputs['Roughness'].default_value = rough
    if power:
        p.inputs['Emission Color'].default_value = rgb
        p.inputs['Emission Strength'].default_value = power
    materials[name] = m
    return name

red = mat('Carmine','ce1226',.36,.22)
black = mat('Carbon','191d23',.18,.35)
glass = mat('Smoke','1a2631',.35,.13)
silver = mat('Titanium','c5bdb1',.58,.26)
alloy = mat('Graphite','52545b',.7,.29)
tire = mat('Rubber','18181b',0,.86)
lamp = mat('Tail','ff2612',0,.21,2.1)
beam = mat('Beam','fff5d4',0,.19,3.5)
gold = mat('Ceramic','ffac23',.35,.37)
def xyz(x,z,y):
    return Vector((x,-z,y))
def start():
    global verts, faces, slots, smooth
    verts, faces, slots, smooth = [],[],[],[]
def face(m,indices,soft=False):
    faces.append(indices)
    slots.append(m)
    smooth.append(soft)
def loft(m,rings,soft=False,closed=True):
    n=len(rings[0])
    a=len(verts)
    for i,ring in enumerate(rings):
        verts.extend(ring)
        b=a+i*n
        if not i: continue
        for j in range(n if closed else n-1):
            k=(j+1)%n
            face(m,[b-n+j,b-n+k,b+k,b+j],soft)
    if closed:
        face(m,list(range(a,a+n)))
        face(m,list(range(b,b+n)))
def box(m,x,z,y,w,l,h,bevel=0):
    w,l,h=w/2,l/2,h/2
    b=min(w*.8,l*.8,h*.8,bevel)
    def ring(d,r):
        u,v=w-r,l-r
        c=max(.0001,b-r*.5)
        points=[(-u,-v),(u,-v),(u,v),(-u,v)] if not b else [(-u+c,-v),(u-c,-v),(u,-v+c),(u,v-c),(u-c,v),(-u+c,v),(-u,v-c),(-u,-v+c)]
        return [xyz(x+i,z+j,y+d) for i,j in points]
    loft(m,[ring(-h,b),ring(-h+b,0),ring(h-b,0),ring(h,b)] if b else [ring(-h,0),ring(h,0)])
def tube(m,p,q,r,s=None,n=10):
    a,b=xyz(*p),xyz(*q)
    d=(b-a).normalized()
    u=d.orthogonal().normalized()
    v=d.cross(u)
    ring=[u*cos(2*pi*i/n)+v*sin(2*pi*i/n) for i in range(n)]
    loft(m,[[a+t*r for t in ring],[b+t*(r if s is None else s) for t in ring]],True)
def finish(name,offset=(0,0,0)):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    keys=list(dict.fromkeys(slots))
    for k in keys: data.materials.append(materials[k])
    for i,p in enumerate(data.polygons):
        p.material_index=keys.index(slots[i])
        p.use_smooth=smooth[i]
    bm=bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=xyz(*offset)
    return obj

# Longitudinal body sections. The lower lip follows the two wheel wells.
start()
sections=[(-2.23,.66,.57),(-2.19,.82,.625),(-2.09,.95,.71),(-1.91,1.01,.777),(-1.445,1.05,.85),(-1.06,1,.842),(-.8,.963,.851),(-.2,.97,.866),(.52,.994,.895),(1,1.035,.944),(1.445,1.072,.966),(1.85,1.055,.951),(2.06,1.006,.938),(2.156,.932,.909),(2.17,.878,.866)]
def section(z):
    for (a,w,h),(b,u,v) in zip(sections,sections[1:]):
        if a<=z<=b:
            t=(z-a)/(b-a)
            return (w+(u-w)*t,h+(v-h)*t)
zs=sorted(set([z for z,w,h in sections]+[round(f*1.445+.397*cos(i*pi/18),6) for f in (-1,1) for i in range(19)]))
hull=[]
for z in zs:
    w,h=section(z)
    d=abs(abs(z)-1.445)
    low=.168 if d>.397 else .355+sqrt(max(0,.397**2-d*d))
    lip=min(h-.025,low+.095)
    points=[(0,h-.04),(.53*w,h-.036),(.76*w,h-.018),(.867*w,h),(.943*w,h-.008),(.99*w,h-.032),(w,lip+.48*(h-lip)),(.999*w,lip),(.975*w,low),(.86*w,low-.005),(.69*w,.177),(0,.16)]
    hull.append([xyz(x,z,y) for x,y in points+[(-x,y) for x,y in reversed(points[1:-1])]])
loft(red,hull,True)
box(black,0,0,.156,1.75,4.18,.095,.032)
# Curved greenhouse and a painted roof with swept pillars.
def canopy(z,w,y,h):
    points=[(0,h),(.66*w,h-.011),(.86*w,h-.035),(.91*w,h-.07),(w,y),(.89*w,y-.062),(0,y-.062)]
    return [xyz(x,z,v) for x,v in points+[(-x,v) for x,v in reversed(points[1:-1])]]
loft(glass,[canopy(*row) for row in [(-1.19,.796,.774,.877),(-.46,.819,.784,1.287),(-.26,.812,.79,1.348),(.39,.806,.81,1.356),(.58,.81,.82,1.332),(1.54,.842,.876,.934)]],True)
roof=[]
for z,w,h in [(-.49,.682,1.298),(-.35,.727,1.35),(-.16,.746,1.39),(.33,.74,1.394),(.57,.732,1.365),(.695,.711,1.313)]:
    roof.append([xyz(w*x,z,h-d) for x,d in [(-1,.059),(-.945,.022),(-.8,.01),(0,0),(.8,.01),(.945,.022),(1,.059),(.87,.093),(0,.065),(-.87,.093)]])
loft(red,roof,True)
for s in (-1,1):
    loft(red,[[xyz(s*x,z,y) for x,y in [(u-.06,h),(u,h+.011),(w,h-.04),(.884,.875),(.655,.855)]] for z,u,w,h in [(.445,.717,.745,1.337),(.68,.651,.759,1.307),(1.23,.67,.839,1.097),(1.62,.692,.91,.956)]],True)
    tube(red,(s*.72,-.408,1.26),(s*.826,-1.16,.817),.046,.063)
    tube(black,(s*.752,.214,1.287),(s*.823,.272,.855),.044)
    tube(silver,(s*.605,.697,1.276),(-s*.603,1.444,.973),.024)
    tube(black,(s*.643,.68,1.286),(s*.676,1.501,.951),.029)
    box(black,s*.945,0,.183,.147,2.1,.122,.026)
    box(black,s*.974,.444,.774,.037,.186,.034,.01)
    tube(black,(s*.806,-.825,.906),(s*1.02,-.767,1.006),.032)
    box(red,s*1.028,-.767,1.031,.248,.179,.116,.052)
    box(glass,s*1.03,-.678,1.031,.197,.014,.072,.006)
    # Rear valance, LED blades, exhaust and wing mounts
    box(black,s*.661,2.157,.724,.54,.095,.176,.046)
    for i in range(5):
        x=s*(.473+i*.091)
        tube(lamp,(x,2.208,.681+i*.012),(x+s*.061,2.208,.749+i*.009),.015,n=6)
    tube(lamp,(s*.427,2.208,.77),(s*.882,2.208,.808),.012)
    box(black,s*.748,2.145,.356,.416,.114,.221,.048)
    for u in (.648,.82):
        tube(silver,(s*u,2.13,.349),(s*u,2.241,.349),.078,n=18)
        tube(black,(s*u,2.239,.349),(s*u,2.245,.349),.06,n=18)
    tube(black,(s*.591,1.8,.9),(s*.59,1.979,1.07),.045)
    box(black,s*.95,1.97,1.083,.027,.288,.123,.012)
    box(black,s*.715,-2.14,.579,.427,.156,.139,.045)
    for i in (0,1):
        tube(beam,(s*.532,-2.221,.587-i*.041),(s*.891,-2.211,.63-i*.041),.012)
    box(black,s*.706,-2.161,.319,.384,.154,.219,.046)
    for j in range(3):
        box(alloy,s*.707,-2.245,.26+.058*j,.31,.018,.012)
    for j in range(4):
        box(black,s*.555,-1.44+j*.084,.815+j*.001,.195,.052,.03,.01)
box(black,0,1.971,1.082,1.912,.254,.057,.026)
box(red,0,2.096,1.091,1.84,.033,.032,.012)
box(black,0,2.158,.258,1.16,.202,.162,.042)
for k in range(-3,4):
    box(black,k*.155,2.13,.197,.028,.291,.165,.009)
box(black,0,2.169,.524,.548,.048,.176,.014)
box(silver,0,2.191,.524,.496,.013,.139)
box(black,0,2.2,.524,.482,.009,.126)
box(black,0,-2.222,.375,.976,.074,.27,.028)
box(black,0,-2.16,.154,1.95,.247,.067,.032)
finish('ApexGT')
for s in (-1,1):
    start()
    def axial(m,a,b,r,n=32):
        tube(m,(s*a,0,0),(s*b,0,0),r,n=n)
    axial(tire,-.129,.129,.354,48)
    axial(tire,-.148,.148,.335,48)
    axial(silver,.147,.155,.26)
    axial(black,.154,.157,.247)
    axial(alloy,.157,.16,.201)
    box(gold,s*.166,-.139,0,.021,.073,.217,.01)
    for i in range(10):
        a=i*pi/5
        tube(alloy,(s*.189,.049*sin(a),.049*cos(a)),(s*.17,.249*sin(a+.17),.249*cos(a+.17)),.023,.012,6)
        tube(silver,(s*.193,.067*sin(a),.067*cos(a)),(s*.181,.245*sin(a-.046),.245*cos(a-.046)),.011,.007,5)
    axial(black,.163,.201,.062)
    axial(silver,.2,.203,.031)
    wheel=finish('Front'+('L' if s<0 else 'R'),(s*.9,-1.445,.354))
    back=wheel.copy()
    scene.collection.objects.link(back)
    back.name='Rear'+('L' if s<0 else 'R')
    back.location.y=-1.445

# Long-wheelbase police interceptor. Shares the GT wheels in the game.
blue=mat('BeaconBlue','1358ff',0,.23,3)
siren=mat('BeaconRed','fe1512',0,.23,3)
midnight=mat('Obsidian','18232e',.27,.25)
ivory=mat('Porcelain','f0efe8',.21,.35)
start()
line=[]
axle=4.79*.328
for z in sorted(set([-2.396,-2.36,-2.25,-2.08,-1.57,-1.18,-.92,0,.99,1.67,2.04,2.26,2.36,2.39]+[f*axle+.39*cos(i*pi/16) for f in (-1,1) for i in range(17)])):
    w=.964-.14*max(0,(abs(z)-2.1)/.30)**2
    y=1.009+.032*z-.112*max(0,(abs(z)-2.15)/.25)**2
    d=abs(abs(z)-axle)
    low=.189 if d>.390001 else .365+sqrt(max(0,.39**2-d*d))
    half=[(0,y),(.61*w,y-.007),(.845*w,y-.019),(.96*w,y-.052),(w,y-.12),(w,low+.041),(.972*w,low),(.75*w,low),(.68*w,.195),(0,.185)]
    line.append([xyz(x,z,h) for x,h in half+[(-x,h) for x,h in reversed(half[1:-1])]])
loft(midnight,line,True)
box(black,0,0,.19,1.53,4.52,.105,.021)
loft(glass,[canopy(*v) for v in [(-1.273,.823,.917,.986),(-.486,.834,.93,1.442),(-.242,.833,.935,1.494),(.731,.822,.95,1.484),(.93,.814,.976,1.428),(1.675,.823,.994,1.064)]],True)
box(midnight,0,.201,1.462,1.451,1.323,.111,.051)
for s in (-1,1):
    tube(midnight,(s*.703,-.427,1.437),(s*.85,-1.251,.921),.043,.065)
    tube(midnight,(s*.742,.216,1.44),(s*.842,.207,.922),.055)
    loft(midnight,[[xyz(s*x,z,h) for x,h in row] for z,row in [
        (.73,[(.65,1.48),(.722,1.47),(.837,1.006),(.62,1.01)]),
        (.96,[(.641,1.408),(.744,1.41),(.875,1.012),(.611,1.019)]),
        (1.665,[(.692,1.075),(.775,1.084),(.906,1.01),(.633,1.04)])
    ]],True)
    box(ivory,s*.96,.008,.562,.035,2.288,.662,.017)
    box(midnight,s*.98,.234,.574,.009,.022,.682)
    box(midnight,s*.98,.007,.331,.014,2.273,.051)
    for z in (.052,.988):box(black,s*.981,z,.816,.019,.185,.043,.007)
    box(black,s*.947,.006,.203,.113,2.381,.087,.031)
    tube(midnight,(s*.754,-.889,1.013),(s*1.056,-.888,1.078),.044)
    box(midnight,s*1.029,-.877,1.097,.264,.152,.142,.05)
    box(alloy,s*1.038,-.796,1.098,.205,.016,.096)
    box(black,s*.392,.027,1.546,.104,.208,.079)
    box(siren if s<0 else blue,s*.334,.027,1.629,.643,.281,.088,.039)
    for i in range(5):
        box(beam,s*(.089+i*.113),.167,1.636,.047,.01,.029)
    box(black,s*.673,2.353,.81,.503,.14,.237,.057)
    for i in range(2):
        box(lamp,s*.67,2.427,.745+i*.099,.455,.029,.045,.011)
    box(beam,s*.683,-2.352,.681,.402,.132,.158,.05)
    box(siren if s<0 else blue,s*.318,-2.437,.673,.177,.029,.055)
    box(black,s*.486,-2.46,.495,.081,.146,.638,.021)
    tube(silver,(s*.703,2.218,.235),(s*.703,2.438,.235),.077,n=18)
    tube(black,(s*.703,2.435,.235),(s*.703,2.442,.235),.061,n=18)
box(black,0,.027,1.584,1.391,.305,.052,.018)
box(black,0,.027,1.677,1.338,.264,.026,.012)
tube(black,(.543,1.946,1.062),(.56,2.228,1.825),.018,.004,6)
box(black,0,-2.393,.637,.974,.078,.326,.035)
for i in range(5):
    box(alloy,0,-2.434,.515+.056*i,.945,.018,.014)
box(black,0,-2.528,.494,1.338,.082,.075,.023)
box(black,0,-2.528,.734,1.338,.082,.052,.017)
box(alloy,0,2.385,.962,1.525,.052,.035,.01)
box(black,0,2.391,.491,1.622,.074,.292,.035)
box(black,0,2.383,.812,.604,.059,.179,.022)
box(lamp,0,1.584,1.122,.571,.051,.043)
finish('Interceptor',(-4,0,0))
for source in ('FrontL','RearL','FrontR','RearR'):
    wheel=bpy.data.objects[source].copy()
    scene.collection.objects.link(wheel)
    wheel.name='Unit'+source
    wheel.location.x=math.copysign(.864,wheel.location.x)-4
    wheel.location.y=math.copysign(axle,wheel.location.y)
    wheel.location.z=.365
    wheel.scale=(1.,1.031,1.031)

# Roadside modules are laid out separately from the vehicle in the studio.
concrete=mat('Precast','b4a992')
post=mat('Zinc','64686a',.43)
bark=mat('PalmTrunk','795337')
leaves=[mat('Palm'+str(i),color) for i,color in enumerate(['45542a','607234','97a34f'])]
start()
for z in (-1,1):
    box(gold,0,z,.726,.246,.088,.082)
loft(concrete,[[xyz(x,z,y) for x,y in [(-.325,-.3),(.325,-.3),(.325,.19),(.134,.55),(.112,.86),(.087,.9),(-.087,.9),(-.112,.86),(-.134,.55),(-.325,.19)]] for z in (-1.995,1.995)])
finish('Barrier',(4,0,0))
start()
tube(post,(0,0,-.5),(0,0,8),.119,.066)
tube(black,(0,0,-.32),(0,0,.64),.204,.139)
tube(post,(0,0,7.96),(-.435,0,8.54),.07)
tube(post,(-.435,0,8.54),(-2.9,0,8.79),.07,.044)
tube(post,(0,0,7.64),(-1.37,0,8.64),.035)
box(post,-2.97,0,8.78,1.036,.413,.179,.065)
box(beam,-2.97,0,8.689,.89,.348,.035,.013)
box(black,0,0,4.67,.129,.886,2.206)
for i in range(6):
    box(gold,.071,-.33+i*.13,4.71,.018,.058,1.87)
finish('LampPost',(6,-5,0))
start()
for i in range(13):
    a=i/13
    b=(i+1)/13
    tube(bark,(.65*a*a,0,8*a-.35),(.65*b*b,0,8*b-.35),.24-a*.11,.211-a*.11,8)
for j in range(18):
    a=j*2.39996
    length=2.4+(j%5)*.346
    rise=.7+(j%3)*.57
    def leaf(t,k=0,h=0):
        return xyz(.65+length*t*cos(a)-k*sin(a),length*t*sin(a)+k*cos(a),7.64+t*(rise*2.4-(rise+1.83)*t)+h)
    for i in range(7):
        t=i/7
        w=.12+.4*sin(pi*t)
        for s in (-1,1):
            b=len(verts)
            verts.extend([leaf(t),leaf(t+.15),leaf(t+.23,w*s*.74,-.33),leaf(t+.086,w*s,-.22)])
            face(leaves[(j+i//5)%3],[b,b+1,b+2,b+3])
finish('Palm',(9,1,0))
# Tower cladding and mechanical penthouses. Unit scales are applied per block.
for k in range(2):
    start()
    box(concrete,0,0,36.22,12.06,10.38,.48)
    box(post,0,0,37.3,7.34,6.2,2.21)
    for s in (-1,1):
        for i in range(4):
            box(alloy,i*1.56-2.28,s*2,38.73,1.26,1.47,.72)
    if k:
        for i in range(13):
            box(concrete,0,0,3*i,12.08,10.37,.237)
        for s in (-1,1):
            for x in (-5.86,0,5.86):
                box(concrete,x,0,18,.236,10.44,36)
    else:
        for n in range(9):
            box(concrete,n*1.465-5.86,0,18,.247,10.41,36)
        for n in range(7):
            box(concrete,0,n*1.665-5,18,12.24,.247,36)
        tube(post,(1.4,0,38),(1.4,0,47),.123,.046,6)
    finish('Spire' if not k else 'Terrace',(-13,0 if k else -16,0))

bpy.context.view_layer.update()
output = root/'public'/'models'
output.mkdir(parents=True,exist_ok=True)
result=bpy.ops.export_scene.gltf(filepath=str(output/'sunset.glb'),use_active_scene=True,export_animations=False,export_cameras=False,export_lights=False)
print(result)
# Presentation floor is added after export, outside the runtime asset.
scene.objects['Spire'].location.x=-33
scene.objects['Terrace'].location.x=-33
start()
slate=mat('Stage','2f3945',.08,.65)
linepaint=mat('Inlay','d4ceaf',0,.36)
box(slate,-2,0,-.081,44,42,.16)
for x in (-6,-2,2):
    box(linepaint,x,0,.0004,.062,6.02,.001)
for x in (-4,0):
    box(linepaint,x,-3,.0004,3.94,.066,.001)
finish('Studio floor')
# Studio camera frames the rear quarter. Studio lighting stays out of the game.
def studio(name,data,loc):
    o=bpy.data.objects.new(name,data)
    scene.collection.objects.link(o)
    o.location=loc
    o.rotation_euler=(Vector((0,0,.63))-o.location).to_track_quat('-Z','Y').to_euler()
    return o
scene.camera=studio('Chase',bpy.data.cameras.new('Chase'),(4.32,-7.06,3.06))
scene.camera.location=(3.9,-10.9,4)
scene.camera.rotation_euler=(Vector((-1.85,0,.7))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.lens=46
for i,loc in enumerate([(-4,-4,6),(3,1,4),(0,6,3)]):
    key=studio('Softbox',bpy.data.lights.new('Strip','AREA'),loc)
    key.data.energy=[830,540,530][i]
    key.data.size=4
for window in bpy.context.screen.areas:
    if window.type=='VIEW_3D':
        space=window.spaces.active
        space.shading.color_type='MATERIAL'
        space.region_3d.view_perspective='CAMERA'
        space.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art'/'Vroom.blend'),copy=True,compress=True)

