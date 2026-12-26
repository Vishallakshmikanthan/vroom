"""Port Meridian custom house.

blender --factory-startup -b art/PortMeridian.blend --python-exit-code 1 -P art/customs.py

To export manual Blender edits without regeneration, run the same command
with art/Customs.blend in place of art/PortMeridian.blend. Keep model IDs.

Uses the editable city as a read-only source. Authoring axes are +Y forward, Z up.
Every part is delivered as a single mesh with its original animation pivot.
"""
import bpy, bmesh, math, struct, gzip
import numpy as np
from pathlib import Path
from math import cos, sin, pi, sqrt
from mathutils import Matrix, Vector

root = Path(__file__).resolve().parent.parent
def export(models):
    # Keep the same evaluated mesh record layout and optical surface IDs as the city.
    target=root/'VroomUnity/Assets/Resources'
    target.mkdir(parents=True,exist_ok=True)
    def surface(m):
        if 'surface' in m:return m['surface']
        return {'Carmine':5,'Smoke':6,'Tail':7,'Beam':4,'BeaconBlue':8,'BeaconRed':9,
                'Obsidian':10,'Titanium':11,'Graphite':11}.get(m.name.split('.')[0],0)

    def array(items,key,dim=3,kind=np.float32):
        arr=np.empty(len(items)*dim,dtype=kind)
        items.foreach_get(key,arr)
        return arr.reshape(-1,dim)
    dg=bpy.context.evaluated_depsgraph_get()
    temp=root/'art/Customs.tmp'
    with temp.open('wb') as stream, gzip.GzipFile('',mode='wb',compresslevel=6,fileobj=stream,mtime=0) as f:
        def integer(n):f.write(struct.pack('<I',n))
        def string(s):
            b=s.encode()
            integer(len(b))
            f.write(b)
        integer(len(models))
        for name,ob in models.items():
            o=ob.evaluated_get(dg)
            mesh=o.to_mesh()
            mesh.calc_loop_triangles()
            string(ob.users_collection[0].name)
            string(name)
            pos=o.matrix_world.translation
            f.write(struct.pack('<fff',pos.x,pos.z,pos.y))
            n=len(mesh.loops)
            integer(n)
            p=array(mesh.vertices,'co')@np.array(o.matrix_world.to_3x3(),dtype=np.float32).T
            p=p[array(mesh.loops,'vertex_index',1,np.int32).ravel()]
            normal=array(mesh.corner_normals,'vector')@np.array(o.matrix_world.to_3x3().inverted(),dtype=np.float32)
            normal/=np.maximum(.00001,np.linalg.norm(normal,axis=1)[:,None])
            assert np.isfinite(p).all() and np.isfinite(normal).all()
            cols=np.array([(*[round(v**(1/2.2)*255) for v in m.diffuse_color[:3]],surface(m)) for m in mesh.materials],dtype=np.uint8)
            color=np.repeat(cols[array(mesh.polygons,'material_index',1,np.int32).ravel()],array(mesh.polygons,'loop_total',1,np.int32).ravel(),axis=0)
            f.write(p[:,[0,2,1]].tobytes())
            f.write(normal[:,[0,2,1]].tobytes())
            f.write(color.tobytes())
            triangles=array(mesh.loop_triangles,'loops',3,np.int32)
            integer(triangles.size)
            f.write(triangles[:,[0,2,1]].tobytes())
            print(name,n,'vertices,',len(triangles),'triangles')
            o.to_mesh_clear()
    temp.replace(target/'Customs.bytes')

source = bpy.context.scene
if source.name=='Vroom | Customs':
    entries=[o for o in source.objects if o.type=='MESH' and o.get('model')]
    models={o['model']:o for o in entries}
    assert len(models)==len(entries)==37, 'Check for missing or duplicate model identifiers'
    export(models)
    print('Wrote Customs.bytes from edited studio')
    raise SystemExit(0)

assert source.name.startswith("Vroom | Port Meridian")
donors = {ob.get("model", ob.name): ob for ob in source.objects}
S = bpy.data.scenes.new("Vroom | Customs")
bpy.context.window.scene = S
# Use the same palette, solid builders and profiles as the promenade and city.
library = (root / 'art/harbour.py').read_text(encoding='utf-8-sig')
exec(library[library.index('mats={}'):library.index('asphalt=')])
library = (root / 'art/promenade.py').read_text(encoding='utf-8-sig')
exec(library[library.index('def rounded'):library.index('collection("10')])

navy='10:182433'
carbon='151820'
steel='11:8793A1'
chrome='11:C4CBCB'
bronze='11:D58A39'
brass='D8A75D'
ice='4:ACE4FF'
red='7:F52010'
ivory='EAE6D4'
cloth='20:216662'
leather='242837'
indigo='303446'
black='0B0C10'
window='6:152634'
models={}

def strip(col,r,points,n=6):
    for a,b in zip(points, points[1:]):
        rod(col,a,b,r,n)

def decal(word,x,y,z,size,col,rot=0):
    """Cut the factory Blender font directly into the shared vertex stream."""
    font=bpy.data.curves.new('Stamp','FONT')
    font.body=word
    font.size=size
    font.space_character=1.12
    font.align_x=font.align_y='CENTER'
    font.resolution_u=3
    o=bpy.data.objects.new('Stamp',font)
    group.objects.link(o)
    bpy.context.view_layer.update()
    m=o.to_mesh()
    orient=Matrix.Rotation(rot,3,'Z') @ Matrix.Rotation(pi/2,3,'X')
    start=len(vertices)
    vertices.extend(Vector((x,y,z)) + orient @ v.co for v in m.vertices)
    for f in m.polygons:
        faces.append(tuple(start+i for i in f.vertices))
        codes.append(col)
    o.to_mesh_clear()
    bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.curves.remove(font)

def part(name,pos,origin=(0,0,0),donor=None,smooth=False):
    """Join the added geometry without changing the donor's loop normals."""
    extra=flush(name)
    extra.data.transform(Matrix.Translation(-Vector(origin)))
    if smooth:
        for f in extra.data.polygons:
            f.use_smooth=len(f.vertices)==4
    if donor:
        base=donors[donor].data.copy()
        offset=len(base.materials)
        for m in extra.data.materials:base.materials.append(m)
        bm=bmesh.new()
        bm.from_mesh(base)
        n=len(bm.faces)
        bm.from_mesh(extra.data)
        bm.faces.ensure_lookup_table()
        for i in range(n,len(bm.faces)):
            bm.faces[i].material_index+=offset
        bm.to_mesh(base)
        bm.free()
        extra.data=base
    extra.location=pos
    extra.data.name=name
    models[name]=extra
    return extra

def blade(col,p,q,width,thick):
    """Tapered blades in the plane of a rim."""
    d=(Vector(q)-Vector(p)).normalized()
    normal=Vector((0,d.z,-d.y))
    right=Vector((thick,0,0))
    a,b=Vector(p),Vector(q)
    ring=[a+width*normal,b+width*.5*normal,b-width*.5*normal,a-width*normal]
    solid(col,ring,[v+right for v in ring])

def wheel(side,car):
    s=side
    def axle(col,a,b,r,n=36):
        rod(col,(a*s,0,0),(b*s,0,0),r,n)
    def pt(x,r,a):return (x*s,sin(a)*r,cos(a)*r)
    # Crown, two rain channels and thick sidewalls.
    axle('1D1E21',-.146,.146,.336,40)
    for a,b in [(-.129,-.054),(-.046,.046),(.054,.129)]:
        axle('17181A',a,b,.354,40)
    axle('131419',.146,.15,.319,40)
    axle('24252A',.15,.151,.309,40)
    axle('121419',.151,.153,.281,40)
    rim=(chrome,steel,leather)[car]
    spoke=(steel,chrome,'303947')[car]
    axle(rim,.153,.157,.26)
    axle(black,.157,.16,.247)
    axle('62646B',.16,.163,.208)
    axle('403F44',.163,.164,.128)
    box(('DC4925','486178',black)[car],s*.169,.165,-.071,.013,.051,.161)
    for j in range(16):
        a=2*pi*j/16
        axlePos=lambda x:pt(x,.189,a)
        rod('232328',axlePos(.164),axlePos(.165),.008,5)
    count=(5,7,10)[car]
    for i in range(count):
        a=i*2*pi/count
        if car==0:
            blade(spoke,pt(.186,.047,a),pt(.177,.246,a+.225),.025,.006*s)
            blade(chrome,pt(.189,.082,a+.092),pt(.18,.252,a-.073),.012,.005*s)
        elif car==1:
            blade(spoke,pt(.177,.041,a),pt(.173,.248,a+.083),.037,.012*s)
            blade(steel,pt(.191,.084,a),pt(.187,.247,a+.087),.014,.003*s)
        else:
            blade(spoke,pt(.175,.052,a),pt(.174,.25,a),.037,.008*s)
    axle(black,.165,.199,.068,20)
    axle(rim,.199,.201,.033,16)
    axle(bronze if car==0 else navy,.201,.204,.025,12)
    for j in range(5):
        a=2*pi*j/5
        rod(chrome,pt(.199,.05,a),pt(.204,.05,a),.008,6)

def plate(y,z,label):
    box(carbon,0,y,z-.085,.536,.034,.17)
    box('EDE7CD',0,y-.02,z-.069,.494,.009,.138)
    box('234A63',0,y-.027,z+.043,.494,.009,.026)
    decal(label,0,y-.029,z-.01,.112,black)
    for side in (-1,1):rod(steel,(side*.223,y-.029,z),(side*.223,y-.034,z),.009,6)

def coupe():
    plate(-2.21,.522,'GT  027')
    # Centre stop lamp, trunk badge and the stepped satin-carbon diffuser.
    box(carbon,0,-2.177,.677,.831,.041,.129)
    box(red,0,-2.201,.78,.834,.01,.012)
    decal('A P E X',0,-2.202,.729,.069,ivory)
    box('11:4D5055',0,-2.283,.117,1.71,.078,.028)
    for j in range(-3,4):
        box(steel,j*.155,-2.279,.134,.012,.061,.093)
    for j in range(7):
        box('343842',0,2.265,.271+.034*j,.884,.015,.009)
    for s in (-1,1):
        # Quarter-panel air extraction, sill mouldings and splitter tips.
        strip(black,.007,[(s*.964,.794,.808),(s*.973,.776,.436),(s*.988,.626,.243),
                           (s*1.013,-.66,.243),(s*1.014,-.72,.81)])
        strip(bronze,.009,[(s*1.015,1.03,.155),(s*1.023,-1.024,.155)])
        strip(bronze,.009,[(s*.504,2.279,.169),(s*.961,2.279,.169),(s*.989,2.022,.169)])
        for j in range(4):
            rod('23262E',(s*1.008,-.722-j*.05,.438),
                (s*1.018,-.797-j*.05,.682),.019,6)
        # Blade mirrors, projector rings and sequential side markers.
        box('4:F6A036',s*1.151,.754,1.01,.01,.111,.013)
        for i in (0,1):
            x=s*(.584+i*.211)
            rod(chrome,(x,2.211,.59),(x,2.227,.59),.043,14)
            rod(ice,(x,2.227,.59),(x,2.233,.59),.029,12)
        rod('4:EC9232',(s*.911,2.199,.552),(s*.911,2.199,.616),.008)
        box('252D3B',s*.945,-1.974,1.122,.043,.212,.016)
        rod(bronze,(s*.354,-2.119,1.094),(s*.889,-2.119,1.094),.006)
        for u in (.648,.82):
            rod('181920',(s*u,-2.247,.349),(s*u,-2.252,.349),.053,16)
    # Bonnet and canopy centreline pinstripe, following the donor sections.
    for curve in [[(1.221,.817),(1.445,.818),(1.91,.746),(2.09,.678),(2.19,.593),(2.23,.54)],
                  [(-.695,1.324),(-.57,1.375),(-.33,1.404),(.16,1.4),(.35,1.36),(.49,1.308)]]:
        for (y,z),(v,h) in zip(curve,curve[1:]):
            poly(carbon,(-.065,y,z),(.065,y,z),(.065,v,h),(-.065,v,h))
            for s in (-1,1):
                poly(bronze,(s*.074,y,z),(s*.081,y,z),(s*.081,v,h),(s*.074,v,h))

def sedan(patrol):
    plate(-2.431,.808,'PD  109' if patrol else 'M  518')
    box(steel,0,-2.44,.944,1.474,.017,.018)
    box(navy,0,-2.413,.952,.638,.063,.092)
    decal('MERIDIAN' if patrol else 'S A B L E',0,-2.446,1.001,.073,ivory)
    box(carbon,0,2.397,.209,1.549,.086,.177)
    box(chrome,0,2.44,.235,1.53,.01,.014)
    for j in range(-5,6):
        box('35373D',j*.086,2.443,.264,.009,.012,.095)
    for s in (-1,1):
        box(black,s*.678,2.418,.599,.445,.024,.168)
        for i in range(2):
            a=s*(.574+i*.19)
            rod(steel,(a,2.43,.682),(a,2.44,.682),.077,18)
            rod(ice,(a,2.44,.682),(a,2.448,.682),.047,14)
        rod('4:F59F32',(s*.521,2.446,.62),(s*.889,2.446,.62),.009,6)
        box(steel,s*.98,-.009,.896,.015,2.276,.018)
        box(chrome,s*.984,-.007,.36,.017,2.241,.012)
        box('743438',s*.663,-2.432,.455,.234,.018,.022)
        rod(steel,(s*.614,2.439,.314),(s*.614,2.449,.314),.049,12)
        rod('4:E7CC92',(s*.614,2.449,.314),(s*.614,2.453,.314),.032,12)
        for j in range(3):
            box(carbon,s*(.56+.112*j),-2.444,.724,.008,.005,.143)
        if patrol:
            box(navy,s*.982,0,.408,.011,2.27,.228)
            box(brass,s*.984,0,.645,.01,2.27,.022)
            decal('POLICE',s*.99,.421,.526,.218,ivory,s*pi/2)
            decal('109',s*.99,-.871,.521,.152,ivory,s*pi/2)
            for j in range(4):
                box(black,s*(.121+.144*j),-.034,1.587,.015,.347,.087)
            rod('8:245BFF' if s==1 else '9:FF2812',(s*.438,-1.467,1.184),
                (s*.223,-1.467,1.184),.022)
        else:
            # Slender roof rails and trunk lip separate the civilian silhouette.
            strip(steel,.011,[(s*.634,-.846,1.505),(s*.631,-.694,1.543),
                              (s*.631,.331,1.543),(s*.634,.427,1.502)])
            box('5:56707D',s*.435,-2.128,1.075,.865,.094,.041)
            box(chrome,s*.982,-.075,.731,.019,2.123,.008)
            for z in (-.052,-.988):
                box(chrome,s*.992,z,.816,.011,.141,.018)

for index,(name,prefix) in enumerate([('ApexGT',''),('Sable','Sable'),('Interceptor','Unit')]):
    layer(f'{index+1:02}  /  {name}')
    pos=Vector(((index-1)*3.6,0,0))
    if index==0:coupe()
    else:sedan(index==2)
    part(name,pos,donor=name)
    for s in (-1,1):
        for end in ('Front','Rear'):
            wheel(s,index)
            key=prefix+end+('L' if s<0 else 'R')
            wheel_pos=pos+donors[key].location-donors[name].location
            ob=part(key,wheel_pos)
            ob.scale=donors[key].scale

# Clothes are made in the assembled rest pose, then split around the real pivots.
layer('04  /  Rider')
base=Vector((-1.83,-1.72,0))
def garment(label,origin):
    key='Actor_'+label
    part(key,base+Vector(origin),origin,key,True)

for s in (-1,1):
    strip('5B6172',.0025,[(s*.128,-.081,.96),(s*.111,-.103,.897),(s*.051,-.087,.875)])
    box(leather,s*.088,-.104,.941,.021,.016,.033)
garment('Hips',(0,0,.956))

# Bomber jacket: welted seams, ribbed knit edges, leather gussets, shoulder patches.
for side in (-1,1):
    s=side
    strip(leather,.0045,[(s*.061,-.121,1.022),(s*.102,-.126,1.065),
          (s*.114,-.101,1.141),(s*.119,-.099,1.203),(s*.146,-.096,1.311),
          (s*.18,-.096,1.414),(s*.191,-.074,1.467)])
    strip('27706A',.0025,[(s*.075,-.121,1.022),(s*.115,-.121,1.065),
          (s*.127,-.095,1.141),(s*.132,-.094,1.203),(s*.159,-.089,1.311)])
    strip(leather,.006,[(s*.104,-.034,1.529),(s*.143,-.064,1.507),(s*.212,-.051,1.472)])
    strip(leather,.005,[(s*.101,.038,1.525),(s*.145,.081,1.499),(s*.202,.078,1.456)])
    # Welt pocket snaps, epaulette and brand pin.
    for x,y,z in ((.155,.106,1.147),(.088,.12,1.055),(.129,-.064,1.504)):
        bead(bronze,s*x,y,z,.006,.006,.006,6)
    for j in range(9):
        a=s*(.13+j*.297)
        rod('323840',(.172*sin(a),-.132*cos(a),.948),(.179*sin(a),-.136*cos(a),.993),.0025,5)
    for i in range(3):
        x=s*(.017+i*.018)
        rod(bronze,(x,-.108,1.49),(x,-.108,1.501),.003,5)
for i in range(14):
    z=1.034+i*.023
    y=.155+.014*max(0,(z-1.217)/.137)
    box(steel,0,y,z,.012,.004,.005)
box(black,0,-.131,1.144,.164,.031,.042)
decal('MERIDIAN',0,-.149,1.165,.026,brass)
strip(black,.003,[(-.082,-.141,1.185),(-.076,-.111,1.193)])
strip(black,.003,[(.082,-.141,1.185),(.076,-.111,1.193)])
garment('Jacket',(0,0,.976))

for s,side in ((-1,'L'),(1,'R')):
    strip(leather,.004,[(s*.26,-.044,1.477),(s*.276,-.074,1.433),
                       (s*.28,-.082,1.398),(s*.282,-.08,1.326),
                       (s*.283,-.079,1.28),(s*.29,-.074,1.216)])
    # Stacked cloth chevrons on both sleeves.
    for j,c in enumerate((ivory,bronze)):
        strip(c,.004,[(s*.313,-.056,1.256-j*.019),(s*.336,0,1.288-j*.019),
                      (s*.313,.054,1.256-j*.019)])
    garment('Arm'+side,(s*.223,0,1.423))
    strip(leather,.006,[(s*.279,-.069,1.145),(s*.279,-.053,1.071),
                         (s*.279,-.016,1.009),(s*.28,-.011,.928)])
    strip(leather,.004,[(s*.335,-.018,1.108),(s*.355,.028,1.054),
                         (s*.339,.072,.963),(s*.331,.083,.917)])
    if s<0:
        rod(black,(-.332,.08,.834),(-.338,.08,.834),.019,14)
        rod(brass,(-.34,.08,.834),(-.34,.065,.837),.0015)
        rod(ivory,(-.34,.08,.834),(-.34,.086,.848),.0014)
    garment('Elbow'+side,(s*.273,0,1.15))
    # Articulated denim back pockets with a rivet at each corner.
    patch=[(s*.045,-.117,.837),(s*.143,-.115,.835),(s*.139,-.106,.745),
           (s*.097,-.116,.72),(s*.05,-.109,.743)]
    poly('343F51',*patch)
    strip('726851',.002,patch+[patch[0]],4)
    for p in patch[:2]:bead(bronze,*p,.004,.004,.004,5)
    strip('5E5C55',.003,[(s*.18,-.061,.83),(s*.187,-.022,.703),
                         (s*.182,-.009,.572),(s*.187,.001,.531)])
    garment('Thigh'+side,(s*.088,0,.921))
    strip('595B5A',.003,[(s*.182,.001,.512),(s*.177,-.021,.372),
                         (s*.169,-.018,.271),(s*.166,-.003,.189)])
    for i in range(2):
        strip('202839',.004,[(s*.055,-.042,.255+i*.036),(s*.117,-.078,.231+i*.035),
                              (s*.161,-.041,.278+i*.032)])
    garment('Shin'+side,(s*.111,.014,.529))
    # Leather heel tabs, articulated soles, crossed laces and contrast panels.
    box('C0502D',s*.112,-.084,.054,.054,.009,.052)
    box(ivory,s*.112,-.089,.075,.037,.009,.009)
    for i in range(4):
        box('39363A',s*.112,-.035+i*.068,.006,.121,.043,.01)
    strip('C0502D',.007,[(s*.174,-.036,.076),(s*.18,.055,.057),(s*.169,.141,.088)])
    for j in range(2):
        rod(leather,(s*.074,.084+j*.022,.133-j*.009),(s*.154,.104+j*.022,.121-j*.009),.0035)
    garment('Shoe'+side,(s*.11,0,.103))

skin='AD6646'
hair='221C1F'
def head(style):
    # Rebuild around the original neck pivot. Ring profiles let the cheek and
    # jaw taper independently from the forehead. Skin color maps to Outfit().
    rounded(skin,[(1.58,.041,.052,0,.056),(1.59,.051,.069,0,.046),
        (1.613,.072,.09,0,.032),(1.645,.081,.101,0,.023),
        (1.678,.093,.115,0,.015),(1.71,.097,.111,0,.009),
        (1.734,.098,.117,0,.007),(1.784,.092,.109,0,.004),
        (1.812,.085,.103,0,-.004),(1.847,.055,.079,0,-.011),
        (1.86,.023,.028,0,-.013)],24)
    rounded(hair,[(1.623,.06,.032,0,-.072),(1.68,.092,.065,0,-.049),
        (1.742,.101,.091,0,-.024),(1.778,.103,.12,0,-.004),
        (1.816,.099,.118,0,.004),(1.853,.077,.098,0,.002),
        (1.881,.034,.039,0,0)],20)
    for s in (-1,1):
        bead(skin,.094*s,.004,1.679,.015,.022,.032,10)
        bead('89442F',.102*s,.014,1.679,.008,.011,.017,8)
        rod(hair,(s*.092,.015,1.747),(s*.095,.026,1.687),.009,7,.004)
        strip(hair,.005,[(s*.012,.126,1.73),(s*.049,.113,1.739),(s*.072,.086,1.732)])
        if style==0:
            bead(black,s*.046,.116,1.708,.046,.014,.026,14)
            bead(window,s*.046,.12,1.709,.042,.013,.023,14)
            rod(bronze,(s*.081,.118,1.717),(s*.103,.006,1.699),.003)
            rod(bronze,(s*.014,.129,1.726),(s*.081,.12,1.726),.002)
            bead(bronze,s*.104,.015,1.654,.005,.005,.005,7)
        else:
            # Eyes beneath shaped upper lids, irises, pupils and pin highlights.
            bead('DFD2BF',s*.038,.109,1.706,.021,.008,.0095,12)
            bead('493025',s*.036,.116,1.706,.007,.003,.008,9)
            bead(black,s*.036,.118,1.706,.004,.002,.005,8)
            bead('EEDFC3',s*.034,.12,1.708,.0016,.001,.0016,6)
            strip(hair,.002,[(s*.017,.117,1.707),(s*.032,.118,1.715),
                              (s*.052,.112,1.713),(s*.062,.102,1.707)])
        bead(skin,s*.013,.128,1.67,.009,.009,.008,8)
        bead('70382D',s*.01,.137,1.665,.004,.004,.0028,6)
    rounded(skin,[(1.661,.008,.011,0,.133),(1.673,.017,.019,0,.135),
                  (1.686,.012,.014,0,.126),(1.716,.009,.008,0,.117)],12)
    strip('783D32',.0032,[(-.025,.122,1.639),(-.009,.127,1.641),(0,.127,1.639),
                        (.009,.127,1.641),(.025,.122,1.639)])
    bead('AD5745',0,.124,1.634,.021,.005,.004,10)
    if style==0:
        rod(black,(-.016,.131,1.716),(.016,.131,1.716),.004)
        for j in range(8):
            x=(j-3.5)*.022
            h=1.898-.058*(x/.09)**2
            rounded('30242A' if j%3==0 else hair,
                    [(h-.062,.023,.094,x,.011),(h-.038,.021,.111,x+.004,.015),
                     (h-.012,.019,.097,x+.009,.022),(h,.011,.052,x+.016,.034)],10)
        for s in (-1,1):
            strip('30242A',.003,[(s*.089,.046,1.731),(s*.104,-.005,1.745),
                           (s*.091,-.058,1.731),(s*.061,-.09,1.717)])
    elif style==1:
        rounded(leather,[(1.75,.108,.121,0,0),(1.779,.109,.125,0,.005),
                (1.819,.127,.143,0,.004),(1.862,.128,.151,0,.009),
                (1.883,.105,.123,0,.01),(1.887,.04,.052,0,.01)],24)
        rounded(brass,[(1.768,.112,.129,0,.005),(1.778,.112,.129,0,.005)],24)
        bead(navy,0,.117,1.75,.106,.079,.009,20)
        rod(bronze,(0,.139,1.82),(0,.162,1.82),.024,6)
        rod(navy,(0,.162,1.82),(0,.164,1.82),.014,6)
    else:
        # Tied-back style with a narrow band, bun and two swept locks.
        bead(hair,0,-.099,1.823,.085,.074,.083)
        rod(brass,(0,-.109,1.815),(0,-.114,1.82),.083,16)
        for i in range(8):
            a=(i-3.5)*.017
            strip('38282A' if i%2==0 else hair,.013,
                  [(a-.014,.092,1.774),(a+.015,.081,1.832),
                   (a+.019,.019,1.867),(a,-.096,1.842)])
        for s in (-1,1):
            rod(bronze,(s*.104,.017,1.657),(s*.104,.017,1.63),.003)
    key=['Actor_Head','Actor_HeadPatrol','Actor_HeadLocal'][style]
    part(key,base+Vector((style*.35,0,1.556)),(0,0,1.556),smooth=True)

for style in range(3):head(style)

layer('05  /  Air patrol')
base=Vector((9.2,1.25,0))
# Scout cabin, panoramic glazing, two turbines, strobes and a shrouded tail.
rounded(navy,[(.34,.36,.69,0,.17),(.46,.69,1.36,0,.16),(.62,.81,1.87,0,.21),
              (.96,.86,1.92,0,.21),(1.43,.842,1.72,0,.11),
              (1.88,.74,1.21,0,.03),(2.1,.559,.949,0,-.24)],28)
rounded(ivory,[(.84,.87,1.94,0,.21),(.975,.87,1.941,0,.21),
               (1.18,.864,1.91,0,.181)],28)
rounded(window,[(1.165,.858,1.902,0,.183),(1.45,.857,1.807,0,.152),
               (1.742,.813,1.514,0,.126),(1.894,.746,1.282,0,.075),
               (1.937,.716,1.159,0,.053)],28)
for s in (-1,1):
    rod(navy,(s*.696,-1.426,.075),(s*.696,1.484,.075),.06,10)
    rod(navy,(s*.696,1.484,.075),(s*.696,1.779,.181),.06,10)
    for y in (-.661,1.001):
        rod(navy,(s*.698,y,.078),(s*.462,y,.57),.043)
    strip(ivory,.031,[(s*.69,1.379,1.084),(s*.656,1.258,1.544),
                      (s*.614,.912,1.837),(s*.55,.739,1.964)])
    strip(navy,.037,[(s*.869,.191,1.064),(s*.858,.173,1.526),(s*.731,.123,1.97)])
    strip(navy,.04,[(s*.751,-.79,1.157),(s*.721,-.783,1.69),(s*.631,-.71,1.947)])
    decal('POLICE',s*.89,.125,1.017,.215,navy,s*pi/2)
    rod(steel,(s*.317,-1.402,2),(s*.317,.482,2),.209,20)
    rod(black,(s*.317,-1.415,2),(s*.317,.493,2),.181,20)
    rod(navy,(s*.317,-1.224,2),(s*.317,.344,2),.243,20)
    bead('8:0A57FF' if s<0 else '9:F32614',s*.832,.355,.804,.09,.139,.072,10)
strip(navy,.031,[(0,2.117,1.145),(0,1.982,1.473),(0,1.659,1.739),(0,1.22,1.946)])
rod(navy,(0,-.686,1.426),(0,-4.627,1.749),.477,16,.117)
rod(steel,(0,0,2.062),(0,0,2.65),.075,12)
rod(carbon,(0,0,2.27),(0,0,2.49),.117,16)
bead(black,0,1.361,.456,.187,.202,.194)
rod('4:FFE7AB',(0,1.532,.469),(0,1.561,.427),.132,14)
box(navy,0,-3.73,1.672,1.741,.351,.061)
fin=[(-4.411,1.277),(-4.924,1.209),(-4.921,2.719),(-4.582,2.724),(-4.211,1.59)]
solid(navy,[(-.042,y,z) for y,z in fin],[(.042,y,z) for y,z in fin])
bead('9:D42219',0,-4.737,2.73,.074,.125,.062)
for j in range(20):
    a=j*2*pi/20
    def arc(a):return (.085,-4.449+.477*cos(a),1.924+.477*sin(a))
    rod(ivory,arc(a),arc(a+pi/10),.052,6)
    if j%2==0:rod(black,(.085,-4.449,1.924),arc(a),.026,5)
rod(steel,(.049,-4.449,1.924),(.145,-4.449,1.924),.085,12)
part('Scout',base,smooth=True)
rod(steel,(0,0,-.113),(0,0,.064),.151,12)
for j in range(4):
    a=pi*j/2
    def run(p,q):
        def point(x,y,z):return (x*cos(a)-y*sin(a),x*sin(a)+y*cos(a),z)
        pts=[(p,-.111),(q,-.122),(q,.063),(p,.08)]
        solid(brass if p>=3 else carbon,[point(x,y,-.022) for x,y in pts],[point(x,y,.022) for x,y in pts])
    run(.113,3.11)
    run(3.11,3.27)
part('Rotor',base+Vector((0,0,2.65)))

# Stylised handheld arcade prop with a luminous energy cell and capped emitter.
# The grip centre is local zero, aligned along the character's palm.
layer('06  /  Pulse')
rounded(carbon,[(-.062,.022,.032,0,-.013),(-.055,.024,.036,0,-.013),
                (.038,.021,.031,0,.009),(.072,.024,.038,0,.01)],12)
for i in range(3):
    y=-.01+i*.007
    rounded('323640',[(-.044+.03*i,.025,.034,0,y),(-.038+.03*i,.025,.034,0,y)],12)
rod(navy,(0,-.045,.072),(0,.159,.072),.039,8)
rod(bronze,(0,.16,.072),(0,.171,.072),.035,10)
rod(carbon,(0,.171,.072),(0,.175,.072),.029,10)
rod(ice,(0,.175,.072),(0,.177,.072),.016,10)
box(steel,0,.05,.105,.043,.153,.009)
box(ice,0,-.032,.108,.023,.026,.012)
for s in (-1,1):
    box('C55224',s*.035,.048,.053,.009,.171,.038)
    box(carbon,s*.041,.043,.066,.004,.122,.02)
    for j in range(4):
        box(ice,s*.044,.007+j*.021,.07,.003,.013,.011)
part('Pulse',base+Vector((-2.04,0,.21)))

layer('07  /  Waterfront dispatch')
taxi='F6AC2B'
amber='4:F8A329'
enamel='10:12474D'
paper='F8E7CF'
# Roof mounts use the centreline of the roof plane for both wheelbases.
box(carbon,0,0,.004,.788,.292,.036)
box(taxi,0,0,.04,.749,.247,.196)
box(amber,0,0,.237,.735,.211,.014)
for side in (-1,1):
    box(carbon,side*.271,0,-.031,.077,.242,.054)
    decal('TAXI',0,.126*side,.143,.188,black,pi if side>0 else 0)
    for i in range(3):
        box(black,side*(.262+.04*i),0,.059+.04*(i%2),.04,.258,.04)
        box(black,side*(.262+.04*i),0,.139+.04*(i%2),.04,.258,.04)
    box(amber,side*.376,0,.123,.012,.113,.046)
part('FareTop',(-1.62,-3.35,0))

# Luggage rack and taped parcels. Put labels on each side visible above the roof.
for s in (-1,1):
    box(carbon,0,s*.248,.009,1.308,.066,.059)
    box('424754',s*.594,0,.059,.047,.789,.044)
    for d in (-1,1):
        box(carbon,s*.444,d*.248,-.044,.094,.071,.073)
        rod(steel,(s*.592,d*.338,.087),(s*.592,d*.338,.171),.016)
    rod('5E656F',(s*.592,-.342,.172),(s*.592,.342,.172),.019)
def parcel(x,y,z,w,d,h,col,label):
    box(col,x,y,z,w,d,h)
    box('CB9359',x,y,z+.001,.06,d+.008,h+.004)
    box('DBAE75',x,y,z+h+.002,w+.003,.051,.004)
    for s in (-1,1):
        v=y+s*(d/2+.006)
        box(paper,x,v,z+h*.39,w*.62,.004,h*.4)
        decal(label,x,v+s*.003,z+h*.627,.051,carbon,pi if s==1 else 0)
        for j in range(11):
            box(black,x+(j-5)*.011,v+s*.003,z+h*.426,.003+.003*(j%3),.003,h*.085)
parcel(-.263,0,.068,.514,.677,.467,'A66539','NORTH')
parcel(.261,0,.068,.497,.68,.373,'BC8151','QUAY')
parcel(.219,0,.446,.45,.656,.195,'E4BF81','PM  09')
for x,z in [(-.433,.542),(.411,.649)]:
    box(enamel,x,0,z,.044,.744,.011)
    for s in (-1,1):
        box(enamel,x,s*.368,.049,.044,.012,z-.04)
        box(steel,x,s*.373,.113,.056,.016,.047)
part('Cargo',(0,-3.35,0))

# Low steel two-wheel dolly. Axle and chocks line up with the Sable front tires.
axle=-3.88
box('303640',0,-2.389,.147,.092,.83,.076)
rod(chrome,(0,-2.654,.203),(0,-2.654,.302),.044,10)
box(taxi,0,-2.701,.25,.174,.296,.076)
rod(black,(-1.091,axle,.201),(1.091,axle,.201),.064,12)
for s in (-1,1):
    rod(taxi,(s*.056,-2.785,.277),(s*.841,axle,.115),.065,6)
    box(steel,s*.822,axle,.034,.452,.935,.04)
    box(black,s*.832,axle,.074,.318,.886,.01)
    for d in (-1,1):
        box(taxi,s*.832,axle+d*.396,.07,.381,.047,.095)
    def towAxle(color,a,b,r):
        rod(color,(s*a,axle,.237),(s*b,axle,.237),r,24)
    towAxle(black,1.077,1.244,.24)
    towAxle('282A2F',1.235,1.256,.218)
    towAxle(steel,1.256,1.26,.152)
    towAxle(carbon,1.26,1.264,.13)
    towAxle(taxi,1.264,1.272,.07)
    for i in range(6):
        a=i*pi/3
        rod(chrome,(s*1.266,axle,.236),(s*1.268,axle+.134*sin(a),.236+.134*cos(a)),.015,6)
    box(taxi,s*1.162,axle,.509,.24,.517,.029)
    box(carbon,s*1.162,axle-.302,.196,.226,.065,.298)
    box(red,s*1.162,axle-.341,.387,.198,.014,.073)
    rod(taxi,(s*1.162,axle+.281,.276),(s*1.162,axle+.309,.709),.025,6)
    rod(amber,(s*1.162,axle+.309,.71),(s*1.162,axle+.309,.799),.046,10)
part('Dolly',(-3.61,-.52,0))

# Fitted over the double doors of a Meridian storefront in local coordinates.
box('23343C',0,-.601,.005,2.433,.091,2.761)
for j in range(26):
    z=.07+j*.101
    box('9F5940' if j%2==0 else 'AE6141',0,-.668,z,2.331,.053,.092)
    box('D2845A',0,-.696,z+.074,2.33,.012,.012)
for s in (-1,1):
    box(enamel,s*1.214,-.558,.003,.136,.337,2.722)
    box(amber,s*1.213,-.732,.22,.032,.012,2.285)
    for j in range(4):
        rod(chrome,(s*1.169,-.727,.235+j*.701),(s*1.169,-.737,.235+j*.701),.013,8)
box(black,0,-.687,0,2.395,.083,.093)
box(enamel,0,-.718,1.176,1.797,.054,.559)
box(taxi,0,-.748,1.252,1.805,.014,.008)
box(taxi,0,-.748,1.655,1.805,.014,.008)
decal('C L O S E D',0,-.751,1.461,.281,'4:FFC174')
part('Shutter',(3.651,-3.35,0))

# Only keep authored objects. The source file never receives a save operation.
for old in list(bpy.data.scenes):
    if old!=S:bpy.data.scenes.remove(old)
bpy.data.orphans_purge(do_recursive=True)
assert len(models)==37
for name,o in models.items():
    o.name=name
    o.data.name=name
    assert len(o.data.polygons)>0
    assert max(p.material_index for p in o.data.polygons)<len(o.data.materials)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.shading.color_type='MATERIAL'
        area.spaces.active.region_3d.view_location=(.5,0,1.)
        area.spaces.active.region_3d.view_distance=12
        area.spaces.active.region_3d.view_perspective='PERSP'
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art/Customs.blend'),copy=True,compress=True)
export(models)
