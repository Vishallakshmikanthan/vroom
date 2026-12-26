"""Author the Port Meridian interior and storefront kit in Blender 5.2.
blender --background --factory-startup --python-exit-code 1 --python art/venues.py
Coordinates are metres. Blender +Y is game +Z. Materials use the city surface codes.
"""
from pathlib import Path
import bpy, gzip, math, random, struct
from math import sin,cos,pi
from mathutils import Vector
import numpy as np

root=Path(__file__).resolve().parent.parent
resources=root/'VroomUnity'/'Assets'/'Resources'
resources.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
S=bpy.context.scene
S.name='Port Meridian | Enterable venues'
S.world=bpy.data.worlds.new('Gallery light')
S.world.color=(.22,.28,.32)
# Reuse exactly the same primitive geometry, materials and object batching as the city.
src=(root/'art'/'harbour.py').read_text(encoding='utf-8-sig')
exec(src[src.index('mats={}'):src.index('asphalt=')])
R=random.Random(789)
B=box
cream='F9EBD5'; paper='E9E3D9'; ink='18202A'; black='10181F'; gold='C99759'
slate='435362'; steel='89969D'; chrome='11:9AABB2'; glass='6:253E53'; wood='975034'
light='4:FFF2CE'; teal='18675D'; mint='4:83FFE2'; red='CC352E'; white='4:ECFFFF'
names=['SUNPIER MARKET','MOTEL 07','WATERFRONT GARAGE','TIDE HOTEL','SUNPIER CLINIC','MERIDIAN POLICE']
titles=['FRESH FOOD    /    COLD DRINKS','VACANCY    /    RECEPTION','REPAIRS    /    BODYWORK','LOBBY    /    SKY DECK','WALK-IN    /    URGENT CARE','PUBLIC ENTRANCE    /    24 H']
desk=['CHECKOUT','RECEPTION','SERVICE','CONCIERGE','ADMISSIONS','FRONT DESK']
acc=['C33827','17888B','DA5123','937039','188E92','21518A']
base=['1B4843','442639','263647','173A40','165877','1B3049']
lamps=['4:FFBF5D','4:FF805F','4:FFC04A','4:FFE5B0',mint,'4:C0E4FF']
names+=['RESIDENCES'];titles+=['PORT MERIDIAN    /    LOBBY'];desk+=['RESIDENTS']
acc+=['AB6A41'];base+=['303744'];lamps+=[light]
fontpath=root/'VroomUnity'/'Assets'/'Meridian'/'Resources'
fonts=[bpy.data.fonts.load(str(fontpath/(name+'.ttf'))) for name in ('Display','Label')]
cache={}
def label(s,x,y,z,w,h,c=cream,a=0,f=0):
    """Convert the game's typefaces to solid letterforms at authoring time."""
    key=(s,f)
    if key not in cache:
        t=bpy.data.curves.new('lettering','FONT')
        t.body=s;t.font=fonts[f];t.align_x='CENTER';t.align_y='CENTER'
        t.resolution_u=4;t.extrude=0;t.space_character=1.07
        ob=bpy.data.objects.new('lettering',t)
        group.objects.link(ob)
        obj=ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        mesh=obj.to_mesh()
        p=np.array([tuple(v.co) for v in mesh.vertices])
        ext=np.ptp(p,axis=0)
        p-=(np.max(p,axis=0)+np.min(p,axis=0))*.5
        cache[key]=(p,ext,[tuple(q.vertices) for q in mesh.polygons])
        obj.to_mesh_clear()
        bpy.data.objects.remove(ob,do_unlink=True);bpy.data.curves.remove(t)
    p,ext,quads=cache[key]
    t=min(w/ext[0],h/ext[1])
    k=len(vertices)
    vertices.extend((p@np.array([[t*cos(a),t*sin(a),0],[0,0,t],[sin(a),-cos(a),0]])+[x,y,z]).tolist())
    faces.extend([tuple(j+k for j in q) for q in quads]);codes.extend([c]*len(quads))
def cushion(c,x,y,z,w,d,h,r=.055):
    """Moulded cushion with rounded plan and rolled top edge."""
    r=min(r,w*.22,d*.22,h*.45)
    rings=[]
    for height,radius in [(0,r*.6),(.68*r,r),(h-r,r),(h-r*.32,.83*r),(h,.27*r)]:
        ring=[]
        for i,(u,v) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
            for j in range(4):
                a=(i+j/3)*pi*.5
                ring.append((x+u*(w/2-r)+radius*cos(a),y+v*(d/2-r)+radius*sin(a),z+height))
        rings.append(ring)
    for a,b in zip(rings,rings[1:]):
        for j in range(16):poly(c,a[j-1],a[j],b[j],b[j-1])
    poly(c,*rings[-1]);poly(c,*reversed(rings[0]))
def pipe(c,x,y,z,h,r,r2=None,n=16):
    rod(c,(x,y,z),(x,y,z+h),r,n,r2)
def block(x,y,w,d,h):
    obstacles.append(dict(x=x,z=y,w=w,d=d,h=h))
def portal(i):
    service=i==7
    trim=slate if service else acc[i]
    brand=ink if service else base[i]
    glow=white if service else lamps[i]
    w=1.65 if service else 2.88
    B(brand,0,-.13,0,2*w,.34,3.35)
    B(brand,0,1.106,0,2*w,2.25,4.35)
    B(trim,0,1.106,4.34,2*w,2.25,.1)
    for s in [-1,1]:
        B(glass,.59*s,-.327,.08,1.08,.052,2.61)
        B(chrome,.59*s,-.376,.16,1.08,.032,.21)
        B(trim,.59*s,-.38,1.4,1.09,.023,.12)
        B(brand,.59*s,-.399,1.43,1.09,.018,.055)
        for k in range(3):B(glow,s*(.36+k*.22),-.416,1.447,.075,.012,.02)
        for end in [1,1.35]:rod(chrome,(s*.14,-.37,end),(s*.14,-.54,end),.025)
        pipe(gold if i==3 else chrome,.14*s,-.54,.94,.49,.027)
        B(trim,(w-.18)*s,-.34,0,.33,.15,3.49)
        B(glow,(w-.18)*s,-.429,.12,.058,.018,3.16)
        B(chrome,s*1.21,-.36,0,.105,.077,2.78)
        if not service:
            for j in range(8):B(ink if j%2 else trim,(1.32+j*.156)*s,-.334,0,.101,.11,2.76)
            B(brand,1.85*s,-.43,1.38,.71,.07,.85)
            B(gold,1.85*s,-.473,1.38,.71,.023,.044)
            label('0'+str(i+1) if s==-1 else 'IN',1.85*s,-.49,1.86,.56,.42,cream)
    B(ink,0,-.42,2.7,2.47,.2,.11)
    B(glow,0,-.476,2.82,2.36,.094,.047)
    B(brand,0,-.27,3.05,2*w,.55,1.37)
    B(trim,0,-.3,4.35,2*w,.59,.09)
    B(glow,0,-.61,4.37,2*w,.03,.028)
    label('SERVICE' if service else names[i],0,-.59,3.89,2*w-.32,.58,glow)
    label('STAFF  EXIT' if service else titles[i],0,-.584,3.36,2*w-.58,.16,cream,0,1)
    B(ink,0,-.33,2.97,2*w,.77,.14)
    B(glow,0,-.72,3.01,2*w,.015,.035)
    flush('BackDoor' if service else 'Door'+str(i)).location=(i*16,-12,0)
def exit_door(s):
    a=pi if s<0 else 0
    B(ink,0,s*7.96,0,2.43,.18,2.88)
    for k in (-1,1):
        x=k*.56
        B(dark,x,s*7.84,.05,1.08,.094,2.67)
        B(glass,x,s*7.775,1.24,.77,.056,1.23)
        B(chrome,x,s*7.757,.106,.92,.055,.29)
        B(chrome,x,s*7.68,.98,.94,.09,.108)
        B(steel,x,s*7.765,.96,.21,.128,.16)
        B(ac,k*1.25,s*7.845,0,.08,.16,2.86)
    B(teal,0,s*7.857,2.94,1.76,.13,.45)
    label('EXIT' if s<0 else 'REAR EXIT',0,s*7.76,3.16,1.43,.235,white,a)
def wall_art(x,i):
    # Wayfinding and business-specific posters, readable on approach to the desk.
    header=['LUNCH   $8','ROOMS   $18','PAINT SHOP','SKY DECK','WALK IN','IMPOUND','PARCELS']
    body=['TALK TO US ABOUT DELIVERY','CHECK IN AT RECEPTION','ASK FOR OUR COLOR CARD','ASK AT THE CONCIERGE DESK','TREATMENT   /   $15','RELEASE FEE   /   $30','NORTHBANK COURIER']
    if x>0:
        B(dark,x,7.909,1.45,4.05,.18,1.96)
        label(header[i],x,7.79,2.67,3.55,.48,glow)
        label(body[i],x,7.791,2.02,3.65,.148,cream,0,1)
        B(ac,x,7.786,1.63,3.65,.037,.089)
        if i==2:
            for k,c in enumerate(['C33720','FAAB25','2D876E','59C2C2','31729E','704E81','ECEBE3','6D787D','202328']):
                B(c,x-1.59+.395*k,7.754,1.554,.31,.04,.231)
        return
    if i==0 or i==6:
        B(dark,x,7.892,.172,4.11,.235,2.937)
        for j in range(7):
            for k in range(5):
                a=x-1.65+j*.55;z=.28+k*.545
                B(steel if i==6 else wood,a,7.747,z,.518,.086,.509)
                B(cream,a-.088,7.692,z+.284,.209,.024,.091)
                B(ink,a+.142,7.681,z+.157,.075,.039,.039)
        return
    if i==2:
        for k in range(17):
            B(slate,x,7.884,.192+k*.188,4.12,.17,.179)
        for s in (-1,1):B(ac,x+s*2.11,7.814,.05,.156,.25,3.5)
        label('BAY   02',x,7.752,2.57,2.29,.44,cream)
        return
    # Recessed, partially blinded windows.
    B(ink,x,7.884,1.15,4.07,.193,2.31)
    B(glass,x,7.789,1.24,3.87,.068,2.12)
    for j in range(9):
        a=x-1.692+j*.422
        levels=2+j*17%5
        B('354559',a,7.735,1.248,.412,.04,.264*levels)
        for k in range(levels):
            for m in [-1,1]:
                B('4:94624A' if (j*31+k*79+m)%5==0 else '455E72',a+.087*m,7.702,1.3+k*.264,.137,.037,.145)
    for k in range(7):B(cream,x,7.674,2.73+k*.094,3.88,.09,.047)
    for k in (-1,0,1):B(dark,x+k*1.914,7.64,1.21,.069,.11,2.21)
    B(cream,x,7.613,1.16,4.184,.251,.115)
def shell(i,apartment=False):
    B('4F5453',0,0,-.15,12.3,16.3,.146)
    tilecolors=[['E5DCBE','DAD5BC'],['9C6044','A9674B','AD7957'],['69727B','6C747A'],['D6CCC0','CFC2AE'],['DAE8E3','CADFDF'],['9EA9AA','A1A8A6'],['CAC0B3','C6B8A7']][i]
    for u in range(12):
        for v in range(16):
            if i==1:
                for j in range(4):
                    B(R.choice(tilecolors),u-5.875+j*.25,v-7.5,-.009,.245,.993,.009)
            else:
                c=tilecolors[(u+v)%2] if i==0 else R.choice(tilecolors)
                B(c,u-5.5,v-7.5,-.01,.992,.992,.01)
    wall=['F6EBD1','E7C4A4','9AABAF','C7A880','DFEDEE','DBD2C2','E2D4BD'][i]
    for s in [-1,1]:
        for z,h,c,inset in [(0,4.24,wall,0),(0,1.07,dark,.05),(.05,.13,ink,.092),(1,.047,ac,.097),(3.73,.47,dark,.077),(3.69,.04,glow,.09)]:
            B(c,s*(6.08-inset),0,z,.16,16.1,h)
            B(c,0,s*(8.08-inset),z,12.08,.16,h)
        exit_door(s)
    B('585650',0,0,4.2,12.16,16.16,.21)
    for x in (-5,-3,-1,1,3,5):
        for y in (-7,-5,-3,-1,1,3,5,7):
            B('EEE9DD' if i!=2 else '475560',x,y,4.155,1.978,1.977,.055)
    for x in (-3,0,3):
        for y in (-6,-3,0,3,6):
            if i in (1,3):
                pipe(ink,x,y,3.42,.76,.02)
                pipe(gold,x,y,3.37,.24,.31,.067,24)
                pipe(light,x,y,3.354,.016,.27)
            else:
                B(slate,x,y,4.028,1.82,.38,.134)
                B(white,x,y,4.01,1.69,.29,.022)
    # carpet runner and brass inlays
    if i in (1,3,5):
        for w,z,c in [(2.2,.003,dark),(2.08,.006,gold),(2.02,.009,dark)]:
            B(c,0,0,z,w,15.42,.003)
        for j in range(-8,9):
            B(gold,0,j*.87,.013,.228,.228,.004,pi/4)
            B(dark,0,j*.87,.017,.17,.17,.004,pi/4)
    if not apartment:
        for s in [-1,1]:wall_art(s*3.67,i)
def counter(i):
    block(2.62,0,1.03,3.75,1.12)
    block(3.69,0,.53,.53,1.72)
    B(black,2.62,0,0,.84,3.59,.17)
    B(dark,2.62,0,.16,.9,3.65,.78)
    for j in range(27):
        B(ac,2.147,j*.132-1.72,.17,.069,.066,.727)
    B(glow,2.123,0,.13,.091,3.56,.035)
    cushion(cream,2.62,0,.93,1.06,3.75,.114,.045)
    B(black,2.63,-.71,1.05,.46,.54,.123)
    B(chrome,2.61,-.7,1.165,.12,.18,.24)
    B(ink,2.598,-.7,1.32,.086,.533,.369)
    B('4:717E9F',2.55,-.7,1.357,.015,.488,.295)
    for j in range(4):
        B(white,2.54,-.72,1.397+.062*j,.01,.364-j*.043,.01)
    B(black,2.43,.15,1.056,.28,.26,.068)
    B('4:62BDAD',2.432,.15,1.13,.219,.193,.008)
    for j in range(4):
        B('D8DDD1' if j%2 else slate,2.54,.73,1.05+.04*j,.39,.31,.039,.055*j)
    for s in [-1,1]:pipe(black,2.52,1.11*s,3.3,.9,.015)
    B(dark,2.52,0,2.81,.19,2.77,.55)
    B(ac,2.52,0,2.75,.22,2.79,.06)
    label(desk[i],2.404,0,3.095,2.48,.299,glow,-pi/2)
    label(desk[i],2.637,0,3.095,2.48,.299,glow,pi/2)
    B(dark,5.892,0,1.55,.17,4.75,1.92)
    label(names[i],5.742,0,2.75,4.26,.49,glow,-pi/2)
    label(titles[i],5.743,0,2.074,4.19,.156,cream,-pi/2,1)
    B(ac,5.744,0,1.76,.04,4.14,.08)

def fern(x,y):
    block(x,y,.67,.67,.92)
    pipe(ink,x,y,.02,.57,.233,.34)
    pipe(gold,x,y,.51,.035,.344)
    pipe('483529',x,y,.589,.014,.308)
    for j in range(17):
        a=j*2.39996;u,v=cos(a),sin(a)
        reach=R.uniform(.34,.67);height=R.uniform(1.09,1.89)
        spine=[]
        for t in [0,.4,.75,1]:
            p=Vector((x+u*reach*t*t,y+v*reach*t*t,.58+(height-.58)*sin(t*2)))
            side=Vector((-v,u,0))*.099*sin(pi*t)
            spine.append((p-side,p+Vector((0,0,.048)),p+side))
        c=R.choice(['306D50','285D48','539B53','598F49','54894C'])
        for m,n in zip(spine,spine[1:]):
            for t in [0,1]:
                poly(c,m[t],n[t],n[t+1],m[t+1])
                poly('367052',m[t+1],n[t+1],n[t],m[t])
def sofa(x,y,n=3):
    side=1 if x>0 else -1
    length=.78*n
    block(x,y,1.01,length+.38,1.02)
    B(black,x,y,.06,.86,length+.15,.19)
    cushion(dark,x,y,.21,1,length+.36,.16)
    for j in range(n):
        b=y+.78*(j+.5-n/2)
        cushion(ac,x-.085*side,b,.353,.82,.764,.169)
        cushion(ac,x+.35*side,b,.35,.249,.764,.668,.119)
        for t in [-1,1]:
            rod(dark,(x+.196*side,b+.17*t,.76),(x+.23*side,b+.17*t,.76),.032)
    for s in [-1,1]:
        cushion(dark,x,y+s*(length+.17)/2,.29,1.02,.166,.485)
def decoration(x,y):
    # Framed abstract coastal landscape in warm inks.
    s=1 if x>0 else -1
    B(gold,x,y,1.5,.089,3.48,1.92)
    B(cream,x-s*.05,y,1.55,.052,3.38,1.82)
    B('F5B959',x-s*.09,y,1.63,.036,3.22,1.66)
    rod('F0D692',(x-s*.098,y+.65,2.78),(x-s*.126,y+.65,2.78),.328,32)
    for j,c in enumerate(('BD533F','234A55','2B777E','27404B')):
        side=x-s*(.134+j*.006)
        for k in range(16):
            def v(t):return (side,y-1.61+t*.20125,2.47-j*.197+.15*cos(.62*t+j))
            a,b=v(k),v(k+1)
            poly(c,a,b,(side,b[1],1.63),(side,a[1],1.63))
            poly(c,b,a,(side,a[1],1.63),(side,b[1],1.63))
def shop():
    # Cross-aisles with different boxed goods, shelf-edge prices and a cooler bank.
    colors=['EE6430','F4C443','7C3040','1E697D','548F4D','DC6857','BB2C24']
    for idx,y in enumerate([-4.55,-1.57,1.38]):
        x=-3.25
        block(x,y,3.44,.88,1.65)
        B(ink,x,y,0,3.36,.77,.19)
        B(paper,x,y,.15,3.38,.085,1.56)
        for s in [-1,1]:B(dark,x+s*1.682,y,.08,.047,.88,1.66)
        for j in range(4):
            z=.19+j*.38
            B(cream,x,y,z,3.37,.895,.07)
            for q in range(12):
                a=x-1.501+q*.273
                color=colors[(idx*2+j+q//3)%7]
                h=R.uniform(.194,.293)
                for s in (-1,1):
                    if R.random()<.08:continue
                    B(color,a,y+s*.245,z+.073,.247,.315,h)
                    B(paper,a,y+s*.406,z+.104,.187,.019,.047)
                    B(cream if j%2 else gold,a,y+s*.406,z+.08+h*.7,.206,.018,.048)
                    B(ac,a,y+s*.453,z+.011,.093,.018,.044)
    for y in (-4.8,4.97):
        block(5.408,y,1.339,2.48,2.52)
        B(ink,5.408,y,.014,.989,2.45,2.53)
        B(teal,4.899,y,.17,.055,2.25,1.92)
        for s in (-1,1):B(white,4.848,y+s*1.067,.196,.04,.024,1.84)
        for u in range(5):
            z=.196+.35*u
            B(steel,4.727,y,z,.31,2.11,.037)
            for v in range(10):
                a=y-.92+v*.204
                pipe(colors[(u+v//4)%7],4.716,a,z+.048,.238,.077,n=9)
                pipe(paper,4.716,a,z+.077,.088,.079,n=9)
                pipe(chrome,4.716,a,z+.283,.013,.075,n=9)
        label('COLD DRINKS',4.872,y,2.298,2.05,.222,white,-pi/2)
    # Stockroom has a clear opening on its right next to the rear corridor.
    B(dark,-4.515,3.75,0,2.97,.13,3.13)
    B(dark,-1.34,3.75,0,.43,.13,3.13)
    B(dark,-2.89,3.75,2.5,3.25,.146,.63)
    block(-4.515,3.75,2.97,.13,3.13);block(-1.34,3.75,.43,.13,3.13)
    label('STOCKROOM',-2.14,3.652,2.795,1.64,.225,light)
    block(-4.47,6.23,2.5,2.58,1.75)
    for j in range(14):
        a=-5.184+j%3*.691;b=5.37+j//3%3*.681;z=.017+j//9*.629
        B('AB7347',a,b,z,.66,.66,.607)
        B('D2985B',a,b,z+.599,.104,.652,.016)
        B(cream,a+.18,b-.338,z+.3,.184,.016,.142)
    for y in (-4.67,-1.66,1.39):
        sign=['PANTRY','SNACKS','BAKERY'][round((y+4.7)/3)]
        for x in (-4.07,-2.43):pipe(ink,x,y,3.28,.91,.015)
        B(ac,-3.25,y,2.87,2.41,.079,.49)
        label(sign,-3.25,y-.07,3.12,2.17,.256,cream)
def bed():
    block(-4.04,-1,3.08,2.52,1.08)
    B(wood,-5.52,-1,.16,.173,2.57,1.42)
    cushion(ink,-4.04,-1,.06,2.88,2.39,.284)
    cushion(paper,-4.04,-1,.34,2.92,2.42,.298)
    cushion(cream,-3.69,-1,.59,2.31,2.45,.163)
    for s in [-1,1]:
        cushion(cream,-5.01,-1+s*.593,.626,.63,1.05,.228,.101)
        y=-1+s*1.81
        block(-5.29,y,1,.85,1.24)
        B(wood,-5.29,y,0,.986,.829,.617)
        pipe(gold,-5.29,y,.63,.36,.033)
        pipe(light,-5.29,y,.936,.31,.233,.174)
    cushion(ac,-3.11,-1,.748,.64,2.457,.038)
    decoration(-5.87,-1)
def workshop():
    for x in (-4.42,-1.95):
        block(x,0,.41,1.57,3.7)
        B(black,x,0,.035,.41,1.48,.118)
        B('C83C25',x,0,.11,.376,.311,3.56)
        B(ink,x,0,1.34,.389,.323,.57)
        for k in range(6):B(gold,x,.002,1.37+k*.086,.41,.332,.034)
    B(ac,-3.185,0,3.57,2.86,.32,.21)
    B(white,-3.185,0,3.54,1.96,.29,.033)
    for s in (-1,1):
        B(gold,-3.18+s*1.63,0,.005,.083,9.04,.006)
        for j in range(8):
            B(gold,-3.18+(j-3.5)*.394,s*4.52,.007,.223,.464,.005,.67)
        block(-4.95,s*5.87,1.52,1.47,1.45)
        for j in range(5):
            z=j*.255+.013
            pipe(ink,-4.95,s*5.87,z,.245,.558,n=28)
            for t in (.07,.16):pipe(black,-4.95,s*5.87,z+t,.021,.569,n=28)
            pipe(chrome,-4.95,s*5.87,z+.226,.025,.29,n=24)
            pipe(black,-4.95,s*5.87,z+.229,.026,.237)
        block(5.31,s*4.75,1,2.89,1.2)
        B('B22723',5.31,s*4.75,.032,1,2.89,1.053)
        B(ink,5.31,s*4.75,1.06,1.05,2.94,.117)
        for j in range(6):
            B(chrome,4.792,s*4.75,.135+j*.15,.048,2.71,.034)
        B(slate,5.85,s*4.75,1.21,.11,2.9,1.76)
        for j in range(9):
            a=s*4.75+(j-4)*.291
            pipe(chrome,5.717,a,1.78,.533+.05*j,.04)
            pipe(red,5.717,a,1.64,.37,.073)
        B(white,5.685,s*4.75,2.96,.22,2.65,.04)
def clinic():
    for s in [-1,1]:
        y=4.56*s
        block(-4,y,2.93,1.39,1.3)
        for a in (-1,1):
            for b in (-1,1):
                x=-4+1.2*a;v=y+.462*b
                pipe(chrome,x,v,.157,.514,.043)
                rod(ink,(x,v-.048,.107),(x,v+.048,.107),.098,16)
        cushion(steel,-4,y,.615,2.83,1.27,.103)
        cushion('6BB4AF',-4,y,.704,2.77,1.25,.179)
        cushion(cream,-4.91,y,.88,.63,1.176,.157)
        for j in range(13):B('B8E3DC' if j%2 else '7CAEAF',-5.67+j*.212,y+s*1.21,.261,.242,.105,2.81,.31*(-1)**j)
        block(-4.39,y+s*1.21,2.83,.19,3.2)
        rod(chrome,(-5.86,y+s*1.21,3.09),(-3,y+s*1.21,3.09),.032)
        B(mint,5.893,y,1.73,.12,.47,1.51)
        B(mint,5.892,y,2.25,.122,1.51,.47)
    sofa(-5.07,0,4)
    decoration(-5.87,0)
def reception(i):
    if i==1:bed()
    if i in (3,6):
        sofa(-4.85,-2.2,3);sofa(-4.85,2.2,3)
        for y in (-2.2,2.2):
            decoration(-5.87,y)
            block(-3.21,y,.95,1.83,.55)
            B(wood,-3.21,y,.071,.62,1.37,.387)
            cushion(cream,-3.21,y,.424,.944,1.83,.075)
            for j in range(3):B([dark,ac,cream][j],-3.23,y-.39,.507+j*.044,.32,.45,.044,j*.17)
            pipe(gold,-3.21,y+.41,.51,.314,.177,.085)
        fern(-4.9,0)
    for s in [-1,1]:
        fern(-4.88,s*6.684)
        fern(4.88,s*6.684)
        if i==5:
            sofa(-4.85,3.43*s)
            decoration(-5.87,3.43*s)
            # Lockers and barred security window.
            for j in range(4):
                y=4.58*s+(j-1.5)*.49
                B(slate,5.571,y,.038,.677,.475,2.17)
                B(ink,5.213,y,.931,.048,.09,.19)
                for t in range(5):B(ink,5.225,y,1.797+t*.044,.036,.32,.019)
            block(5.571,s*4.58,.682,1.98,2.2)
            for j in range(7):pipe(chrome,-5.73,s*(.02+j*.194),1.06,1.71,.026)
            B(ink,-5.83,s*.62,1.06,.12,1.27,1.69)
        if i in (3,6):
            for k in (-1,1):
                x=3.43*k
                pipe(dark,x,5.12*s,.04,3.98,.26,n=20)
                block(x,5.12*s,.641,.641,4.2)
                for z in (.05,.31,3.59,3.97):pipe(gold,x,5.12*s,z,.081,.32,n=20)
                pipe(glow,x,5.12*s,3.71,.061,.31,n=20)
        if i==1:sofa(4.62,s*4.51,2)
    if i==1:
        B(dark,-3.344,2.35,0,5.285,.16,3.55)
        block(-3.344,2.35,5.285,.16,3.55)
        label('07',-1.62,2.222,2.34,1.22,.57,glow)
        sofa(-4.75,4.526,2)
    if i==6:
        for k in range(3):
            x=3.83+k*.592
            B('BD895C',x,-1.176,.021,.549,.58,.491)
            B('EAD0A2',x,-1.176,.513,.116,.581,.018)
            B(cream,x+.081,-1.477,.217,.201,.024,.149)
        block(4.416,-1.176,1.91,.67,.59)
        B(ink,2.6,1.287,1.07,.298,.464,.53)
        B(mint,2.439,1.287,1.15,.03,.41,.39)
        for k in range(4):
            B(teal,2.418,1.284,1.19+.082*k,.013,.277,.023)
def roof():
    for j in range(48):
        B(R.choice(['AA734C','9C6541','BA855D']),j*.25-5.875,0,-.16,.244,16,.16)
    for s in (-1,1):
        for z in (.08,1.09):
            B(ink,0,7.918*s,z,12,.11,.067)
            B(ink,5.916*s,0,z,.11,15.9,.067)
        for j in range(33):pipe(chrome,5.91*s,-7.89+j*.493,.004,1.131,.018,n=7)
        for j in range(25):pipe(chrome,-5.91+j*.492,7.89*s,.004,1.131,.018,n=7)
        for t in (-1,1):
            fern(5.21*s,t*5.39)
            sofa(5.24*s,t*2.49,2)
    B(dark,0,-7.94,0,4.27,.33,3.63)
    exit_door(-1)
    B(dark,0,-7.748,2.898,2.42,.21,.628)
    label('LOBBY',0,-7.6,3.2,1.96,.312,light,pi)
    B(gold,0,-7.628,3.458,4.28,.59,.162)

def cabin_window(x,y,s,across):
    def pane(c,u,v,z,w,d,h):
        if across:B(c,x+v*s,y+u,z,d,w,h)
        else:B(c,x+u,y+v*s,z,w,d,h)
    pane('493324',0,.033,.76,2.66,.23,2.15)
    pane('DABB85',0,.14,.86,2.48,.094,1.94)
    for u in [-.57,.57]:
        for k in range(2):
            pane('4:CE8646' if k else '4:886739',u,.195,1.01+k*.84,1.065,.079,.764)
        for k in range(8):
            pane('8F6037',u,.236,2.122+k*.063,1.07,.027,.021)
    pane('523520',0,.182,.72,2.83,.346,.139)
    pane('493324',0,.146,2.88,2.77,.33,.12)
    for u in [-1.52,1.52]:
        pane('283D38',u,.084,.82,.396,.113,2.082)
        for k in range(20):
            pane('36554D',u,.155,.9+k*.094,.348,.041,.063)
def cabin():
    # Deep piers let the structure sit against an uneven procedural hillside.
    cedar='8B5236';stain='4B2F24';pine='C68B54';roof='24413A';stone='625B51'
    B(stone,0,0,-3.53,11.96,15.96,3.58)
    B(stain,0,0,.03,11.86,15.86,3.52)
    for k in range(17):
        hue=R.choice(['955734','915337','834C2D','9E623B','8F5430'])
        for s in [-1,1]:
            B(hue,0,7.936*s,.032+.209*k,11.96,.141,.198)
            B(hue,5.936*s,0,.032+.209*k,.141,15.96,.198)
    # Cedar gables, sloping standing seams and structural rafters.
    for j in range(15):
        for s in [-1,1]:
            B(cedar,0,7.91*s,3.55+j*.192,11.86-j*.784,.193,.193)
    for s in [-1,1]:
        for t in [-1,1]:
            B(stain,5.9*s,7.89*t,0,.291,.3,3.59)
            B(stain,5.271*s,7.971*t,.05,.163,.24,3.28)
        a=[(0,-9.8,6.31),(s*6.63,-9.8,3.056),(s*6.63,9.8,3.056),(0,9.8,6.31)]
        if s<0:a.reverse()
        solid(roof,a,[(x,y,z+.165) for x,y,z in a])
        for k in range(34):
            y=-9.78+k*19.56/33
            rod('172C2B',(0,y,6.476),(s*6.63,y,3.221),.032,5)
        for t in [-1,1]:
            rod(stain,(0,t*9.733,6.311),(6.62*s,t*9.733,3.058),.147,4)
            rod(pine,(0,t*9.85,6.395),(6.62*s,t*9.85,3.146),.057,5)
            B(stain,s*4.94,t*9.03,-1.48,.266,.262,5.24)
            rod(stain,(s*4.94,9.03*t,2.608),(s*3.742,9.03*t,3.47),.119,4)
            B(pine,s*4.94,t*9.03,.142,.28,.283,.134)
            B(stone,s*4.94,t*9.03,-1.55,.364,.342,1.706)
    rod('142A27',(0,-9.8,6.47),(0,9.8,6.47),.087,10)
    for s in [-1,1]:
        # Two narrow timber porches, with hanging bronze lanterns on both sides.
        B(stain,0,s*9.13,3.26,12.13,.292,.24)
        B(pine,0,s*9.28,3.31,12.13,.035,.069)
        B(stain,0,s*9.057,3.42,.19,.182,2.839)
        for q in (-1,1):
            rod(stain,(0,9.06*s,3.38),(3.039*q,9.06*s,4.72),.103,4)
            B(stain,q*2.05,9.063*s,3.36,.117,.135,1.856)
        B(stain,0,s*8.82,-.86,10.14,1.74,.82)
        for k in range(10):
            B('9C6746',0,s*(8.056+.17*k),-.056,10.14,.159,.084)
        B(stain,0,8.041*s,0,2.22,.148,2.87)
        for q in (-1,1):
            B(pine,q*1.126,s*8.101,.023,.101,.155,2.81)
            for k in range(5):
                B('24433A',q*(.102+k*.193),8.14*s,.1,.185,.087,2.52)
            B(stain,.504*q,8.189*s,1.32,.835,.038,1.123)
            B('4:BC7B41',.504*q,8.213*s,1.38,.711,.022,.989)
            B(stain,.504*q,8.234*s,1.835,.733,.014,.066)
            pipe(gold,.144*q,s*8.24,.795,.345,.034)
            cabin_window(3.244*q,8*s,s,False)
            x=1.487*q
            pipe(stain,x,s*8.31,2.135,.92,.027)
            pipe(ink,x,s*8.31,2.16,.187,.209,.048,8)
            pipe('4:FFAD46',x,s*8.31,1.854,.331,.144,.167,8)
            pipe(ink,x,s*8.31,1.814,.049,.169,n=8)
            for k in range(4):
                pipe(ink,x+.144*cos(pi*k/2),s*8.31+.144*sin(pi*k/2),1.833,.36,.013)
        B('1F3C34',0,s*8.195,2.687,2.77,.21,.621)
        label('SIERRA  LODGE' if s==-1 else 'REAR  ENTRY',0,s*8.334,2.988,2.44,.262,light,0 if s<0 else pi)
        for y in (-4.96,-.41,4.14):cabin_window(s*6,y,s,True)
    # Chimney masonry and rain cap.
    B(stone,3,3.05,3.73,1.16,1.25,2.384)
    for j in range(7):
        for k in [-1,1]:
            B(R.choice(['847A6C','827569','948674']),3+.29*k,3.05,4.771+j*.179,.558,1.317,.163)
    B(stain,3,3.05,6.051,1.377,1.488,.142)
    B(ink,3,3.05,6.21,.871,.927,.147)
    B(ink,3,3.05,6.349,1.17,1.17,.113)
def console():
    # Open wardrobe, knitted coats and matching brass pulls.
    x,y=2.69,0
    block(x,y,1.053,3.133,2.56)
    B('4F3329',x,y,.024,1.013,3.083,.933)
    B('43312A',3.146,y,.912,.141,3.057,1.59)
    for s in (-1,1):
        B(wood,x,1.497*s,.09,1.046,.108,2.47)
        for k in range(3):
            B('B47952',2.173,.704*s,.121+k*.264,.079,1.368,.251)
            B(gold,2.104,.704*s,.223+k*.264,.082,.311,.042)
    B(wood,x,y,.919,1.084,3.13,.093)
    B(wood,x,y,2.439,1.11,3.17,.119)
    B('4:FBCD81',2.33,y,2.397,.072,2.903,.049)
    rod(gold,(x,-1.426,2.288),(x,1.426,2.288),.024,12)
    for k,c in enumerate(('164047','BA4633','CBA967','4A859A','604351','D9B799','1D2530')):
        y=-1.243+.24*k
        pipe(gold,x,y,2.143,.158,.013)
        rod(gold,(x-.37,y,2),(x,y,2.165),.022)
        rod(gold,(x+.37,y,2),(x,y,2.165),.022)
        cushion(c,x,y,1.261,.578,.176,.807,.072)
        for s in (-1,1):
            rod(c,(x+.30*s,y,2.023),(x+.36*s,y,1.382),.105,10,.071)
            rod(cream,(x+.34*s,y,1.623),(x+.344*s,y,1.589),.094,10)
    for j,c in enumerate([cream,ac,dark,cream]):cushion(c,x,.941,1.013+j*.119,.633,.569,.124)
def lounge():
    # Open hearth, firewood, reading chair and slatted divider.
    block(-3.477,7.406,3.168,1.06,3.858)
    B('7E6F62',-3.477,7.506,.01,2.871,.9,4.16)
    for k in range(12):
        for j in range(5):
            B(R.choice(['87796E','A89D89','8A8178']),-4.617+.57*j,7.081,.072+.331*k,.549,.159,.31)
    B(ink,-3.477,6.961,.267,1.984,.142,1.568)
    B('331E1A',-3.477,6.875,.397,1.76,.136,1.313)
    B('624230',-3.477,6.977,1.9,3.238,.636,.2)
    for k in range(9):
        x=-4.147+k*.169
        pipe('4:FF7734',x,6.778,.561,R.uniform(.337,.815),.128,.005,7)
        pipe('4:FFC93A',x,6.708,.548,R.uniform(.17,.467),.073,.006,7)
    for j in [-1,1]:
        rod('4A2C1D',(-4.263,6.694,.513+j*.166),(-2.79,6.694,.513-j*.166),.116,11)
    for j in range(15):
        B(wood,-5.74+j*.209,1.562,.017,.08,.161,4.08)
    block(-4.277,1.562,3.08,.161,4.08)
    sofa(-5.017,4.385,3)
    fern(-2.055,2.142)
    for i,c in enumerate([dark,gold,dark,ac,dark]):
        B(c,-3.435,4.161,.006+i*.003,3.972-.19*i,3.517-.18*i,.003)
    for s in (-1,1):
        for k in range(9):
            B(gold,-3.43+(k-4)*.287,4.161+s*1.095,.022,.152,.152,.004,pi/4)
    pipe(wood,-3.27,4.16,.023,.419,.237,.36)
    pipe('DFBA8B',-3.27,4.16,.441,.089,.612,n=36)
    pipe(cream,-3.27,4.16,.531,.161,.073,.094)
    pipe('372215',-3.27,4.16,.693,.008,.087)
    block(-3.27,4.16,1.18,1.18,.537)
def kitchen():
    block(5.197,5.449,1.379,4.17,2.046)
    for k in range(4):
        y=4.697+.819*k
        B(teal,5.369,y,.031,1.186,.801,.9)
        B(gold,4.761,y,.731,.051,.315,.036)
        B('28433D',5.673,y,1.751,.544,.808,.857)
        B(gold,5.347,y+.228,1.889,.08,.03,.197)
        B(light,5.61,y,1.694,.343,.782,.044)
    B(cream,5.347,5.935,.94,1.27,3.344,.097)
    B('63777A',5.281,5.088,1.04,.722,.912,.028)
    B('364852',5.281,5.088,1.07,.584,.788,.014)
    pipe(chrome,5.701,5.12,1.034,.317,.036)
    rod(chrome,(5.701,5.12,1.352),(5.357,5.12,1.352),.036)
    for k in (1,-1):pipe(ink,5.21,6.772+k*.281,1.045,.024,.233,n=24)
    cushion(paper,5.257,3.727,.05,1.19,.982,2.03,.09)
    B(ink,4.654,3.727,1.34,.041,.928,.034)
    pipe(chrome,4.621,3.979,.791,.439,.037)
    pipe(chrome,4.621,3.979,1.462,.433,.037)
    pipe(dark,2.984,5.132,.013,.822,.376,.129)
    pipe(wood,2.984,5.132,.841,.075,.81,n=36)
    block(2.984,5.132,1.57,1.63,.904)
    for s in (-1,1):
        y=5.132+s*1.097
        pipe(black,2.984,y,.01,.524,.142,.068)
        pipe(dark,2.984,y,.537,.069,.321)
        block(2.984,y,.624,.624,.615)
        pipe(cream,2.984,5.132+s*.455,.918,.024,.19,n=24)
def apartment():
    shell(1,True)
    bed();console();lounge();kitchen()
    for y in (-5,-2,1,4,7):B('604033',0,y,3.951,12,.169,.193)
    fern(-5.025,-4.826);fern(4.845,-6.441)
    sofa(4.75,-4.142,3)
    decoration(5.86,-4.164)
    B('432F26',3.3,7.882,.93,3.14,.22,2.38)
    for k in range(4):
        x=2.25+.707*k
        B('26425E',x,7.739,1.04,.664,.069,2.17)
        B('344D61',x,7.686,1.095,.654,.044,.996+.194*sin(k*4))
        for j in range(7):
            B('C99969',x,7.641,2.696+j*.081,.695,.065,.044)
    for s in (-1,1):
        for j in range(4):
            B('A85C43' if j%2 else 'D27B52',3.3+s*(1.34+j*.087),7.617,.534,.143,.146,2.852)
    # Matching travel cases and leather handles at the door.
    for k,c in enumerate((dark,wood)):
        x=-3.18+.741*k
        cushion(c,x,-6.793,.082,.686,.486,.847-.143*k,.079)
        block(x,-6.793,.686,.486,.922)
        for s in [-1,1]:
            B('BF985B',x+s*.211,-6.793,.092,.045,.491,.833-.143*k)
            pipe(ink,x+s*.133,-6.793,.824-.143*k,.223,.019)
        B(ink,x,-6.793,1.031-.143*k,.324,.079,.042)

rooms=[]
for i in range(8):
    layer('Street   /   '+(names[i] if i<7 else 'Service'))
    portal(i)
for i in range(8):
    layer('Room   /   '+(names[i] if i<7 else 'Sky deck'))
    ac,dark,glow=acc[i if i<7 else 3],base[i if i<7 else 3],lamps[i if i<7 else 3]
    obstacles=[]
    if i==7:roof()
    else:
        shell(i)
        counter(i)
        if i==0:shop()
        elif i==2:workshop()
        elif i==4:clinic()
        else:reception(i)
    rooms.append(dict(clerkX=3.69,clerkZ=0,clerkYaw=270,actionX=1.36,actionZ=0,boxes=obstacles))
    flush('Roof' if i==7 else 'Room'+str(i)).location=(i*16,0,0)
layer('Sierra Pass   /   Lodge')
cabin()
flush('Cabin').location=(128,-24,0)
layer('Room   /   Private suite')
ac,dark,glow='B85835','1F4740','4:FFD890'
obstacles=[]
apartment()
rooms.append(dict(clerkX=12,clerkZ=0,clerkYaw=270,actionX=1.36,actionZ=0,boxes=obstacles))
flush('Room7').location=(128,0,0)

def bake(name,p,n,cols):
    """Bake contact falloff under furniture, at cornices and along floor edges."""
    if not name.startswith('Room'):return
    room=rooms[8 if name=='Room7' else int(name[-1])]
    x,y,z=p.T
    floor=(z<.05)&(n[:,2]>.94)
    X=x[floor];Y=y[floor]
    dist=np.minimum(6-np.abs(x),8-np.abs(y))
    shade=(1-.215*np.exp(-4*np.maximum(dist,0)))*(1-.19*np.exp(-3*np.maximum(z,0)))
    nearest=dist[floor]
    for b in room['boxes']:
        a=np.abs(X-b['x'])-b['w']/2
        d=np.abs(Y-b['z'])-b['d']/2
        nearest=np.minimum(nearest,np.hypot(np.maximum(a,0),np.maximum(d,0)))
    shade[floor]=(1-.33*np.exp(-2.3*np.maximum(0,nearest)))
    shade[cols[:,3]==4]=1
    cols[:,:3]=np.rint(cols[:,:3]*shade[:,None]).astype(np.uint8)
def export():
    entries=sorted([o for o in S.objects if o.type=='MESH'],key=lambda o:o.name)
    # Same binary stream as transfer.py, using the kit pieces' local coordinates.
    with gzip.GzipFile(str(resources/'Venues.bytes'),'wb',compresslevel=4,mtime=0) as f:
        def integer(n):f.write(struct.pack('<I',n))
        def string(s):
            b=s.encode();integer(len(b));f.write(b)
        integer(len(entries))
        for ob in entries:
            m=ob.data
            m.calc_loop_triangles()
            string(ob.users_collection[0].name);string(ob.name)
            f.write(struct.pack('<fff',0,0,0))
            def get(items,key,dim=3,kind=np.float32):
                a=np.empty(len(items)*dim,dtype=kind)
                items.foreach_get(key,a)
                return a.reshape(-1,dim)
            p=get(m.vertices,'co')[get(m.loops,'vertex_index',1,np.int32).ravel()]
            n=get(m.corner_normals,'vector')
            cols=np.array([(*[round(v**(1/2.2)*255) for v in mat.diffuse_color[:3]],mat['surface']) for mat in m.materials],dtype=np.uint8)
            cols=np.repeat(cols[get(m.polygons,'material_index',1,np.int32).ravel()],get(m.polygons,'loop_total',1,np.int32).ravel(),axis=0)
            bake(ob.name,p,n,cols)
            tris=get(m.loop_triangles,'loops',3,np.int32)
            # Weld coplanar edges while preserving hard normals and emissive masks.
            key=np.concatenate((p,n,cols.astype(np.float32)),axis=1)
            _,idx,remap=np.unique(key,axis=0,return_index=True,return_inverse=True)
            tris=remap.ravel()[tris].astype(np.int32)
            print(ob.name,len(idx),'vertices',len(tris),'triangles',flush=True)
            integer(len(idx))
            f.write(p[idx][:,[0,2,1]].tobytes());f.write(n[idx][:,[0,2,1]].tobytes());f.write(cols[idx].tobytes())
            integer(tris.size);f.write(tris[:,[0,2,1]].tobytes())
    (resources/'VenueLayout.json').write_text(json.dumps({'rooms':rooms},indent=2)+'\n',encoding='utf8')
export()
# Opening the file shows the kit in two rows, exteriors and rooms.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type!='VIEW_3D':continue
        v=area.spaces.active
        v.shading.color_type='MATERIAL';v.shading.show_cavity=True;v.shading.show_shadows=True
        v.overlay.show_overlays=False
        v.region_3d.view_location=(8,-9,2)
        v.region_3d.view_distance=25
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art'/'Venues.blend'),compress=True)
