"""Sunpier district and articulated player kit. Run on the editable Port Meridian scene."""
from pathlib import Path
import bpy,json,random,math
from math import sin,cos,pi
from mathutils import Vector
root=Path(__file__).resolve().parent.parent
S=bpy.context.scene
assert S.name.startswith("Vroom | Port Meridian")
helpers=(root/'art'/'harbour.py').read_text(encoding='utf-8-sig')
exec(helpers[helpers.index("mats={}"):helpers.index("asphalt=")])
rng=random.Random(884)
for existing in list(S.collection.children):
    if existing.get('sunpier_generated'):S.collection.children.unlink(existing)
def collection(name):
    layer(name)
    group['sunpier_generated']=True
def finish(name,origin=(0,0,0),placement=None):
    obj=flush(name)
    obj.data.transform(__import__('mathutils').Matrix.Translation(-Vector(origin)))
    obj.location=placement if placement is not None else origin
    return obj
def rounded(c,rows,n=16):
    rings=[]
    for z,w,d,x,y in rows:
        rings.append([(x+w*cos(j*2*pi/n),y+d*sin(j*2*pi/n),z) for j in range(n)])
    poly(c,*reversed(rings[0]))
    start=len(vertices)
    for row in rings:vertices.extend(row)
    for j in range(len(rings)-1):
        k=start+j*n
        for i in range(n):
            a=k+i;b=k+(i+1)%n
            faces.append((a,b,b+n,a+n));codes.append(c)
    poly(c,*rings[-1])
def bead(c,x,y,z,w,d,h,n=12):
    rounded(c,[(z+h*sin(a),w*cos(a),d*cos(a),x,y) for a in (-1.51,-1.07,-.5,0,.5,1.07,1.51)],n)
collection("10  /  Riverside rider")
skin='AD6646'; shade='82462F';dark='15181F';hair='221C1F'
cloth='20:216662'; jean='29313D';ink='191D28'; ivory='F2E8CF';gold='FFAB32'; sole='D7C6A5'
def part(name,pivot):
    ob=finish('Actor_'+name,pivot,Vector(pivot)+Vector((28,-15.4,-.04)))
    for f in ob.data.polygons:
        if len(f.vertices)==4:f.use_smooth=True
    return ob
rounded(jean,[(.84,.134,.091,0,0),(.886,.171,.12,0,-.008),(.973,.161,.114,0,0),(1,.15,.11,0,0)])
part('Hips',(0,0,.956))
rounded(cloth,[(.944,.15,.109,0,0),(.993,.184,.132,0,-.002),(1.05,.194,.143,0,0),(1.105,.178,.128,0,.006),(1.21,.193,.129,0,.006),(1.351,.228,.145,0,.011),(1.412,.239,.134,0,.005),(1.483,.216,.118,0,.003),(1.525,.118,.103,0,0)],24)
rounded(ink,[(.933,.157,.111,0,0),(.943,.172,.129,0,0),(.992,.177,.133,0,0),(1.002,.187,.14,0,0)])
rounded(ivory,[(.955,.175,.132,0,0),(.964,.177,.134,0,0)])
rounded(ink,[(1.473,.114,.112,0,0),(1.519,.115,.108,0,0),(1.559,.098,.101,0,0)])
rounded(gold,[(1.53,.114,.107,0,0),(1.537,.113,.107,0,0)])
rounded(skin,[(1.51,.076,.075,0,0),(1.64,.072,.069,0,.012)])
for side in (-1,1):
    rod(ivory,(side*.02,-.135,1.403),(side*.218,-.077,1.448),.012,8)
    rod(gold,(side*.029,-.134,1.427),(side*.218,-.071,1.47),.007,8)
    rod(ink,(side*.084,.113,1.041),(side*.156,.103,1.153),.011,8)
    rod(ivory,(side*.08,.116,1.041),(side*.154,.106,1.154),.004,6)
# Embroidered wing badges and central chevron on the back.
for side in (-1,1):
    for j in range(3):
        z=1.355-j*.031
        poly(ivory,(side*.037,-.138,z),(side*(.147-.018*j),-.134,z+.014),(side*(.132-.018*j),-.136,z-.009),(side*.033,-.14,z-.021))
    rod(gold,(side*.071,-.153,1.367),(0,-.145,1.223),.013,8)
rod(ink,(0,.143,1.002),(0,.163,1.356),.009)
rod(ink,(0,.163,1.356),(0,.103,1.521),.009)
rod(gold,(0,.165,1.311),(0,.165,1.346),.006)
part('Jacket',(0,0,.976))
# Profile, cheekbones, ears and swept textured hair.
rounded(skin,[(1.581,.052,.066,0,.044),(1.607,.074,.093,0,.029),(1.668,.094,.111,0,.017),(1.728,.098,.118,0,.009),(1.792,.093,.104,0,.004),(1.835,.063,.068,0,0)],24)
rounded(hair,[(1.635,.064,.035,0,-.069),(1.67,.089,.069,0,-.045),(1.743,.101,.107,0,-.018),(1.79,.106,.117,0,0),(1.83,.09,.106,0,.009),(1.857,.047,.061,0,.012)],20)
for j in range(35):
    a=j*2.399963;r=.087*math.sqrt(j/35)
    bead('30242A' if j%4==0 else hair,r*cos(a),.016+r*sin(a),1.841-r*.37,.029,.036,.021+rng.random()*.023,8)
for s in (-1,1):
    bead(skin,.095*s,.002,1.677,.016,.019,.033)
    bead(shade,.101*s,.011,1.678,.011,.01,.02,8)
    bead(dark,s*.047,.116,1.71,.045,.016,.026)
    rod(dark,(s*.083,.117,1.717),(s*.102,.001,1.698),.005)
    rod(hair,(s*.081,.087,1.745),(s*.018,.124,1.742),.006)
    bead(gold,s*.104,.015,1.654,.005,.005,.005,7)
rod(ink,(-.026,.127,1.717),(.026,.127,1.717),.005)
bead(skin,0,.127,1.674,.019,.021,.023)
rod(shade,(-.025,.124,1.637),(.025,.124,1.637),.004)
part('Head',(0,0,1.556))
for s,label in [(-1,'L'),(1,'R')]:
    def tube(c,profile,n=14):
        rounded(c,[(z,w,d,s*x,y) for z,x,y,w,d in profile],n)
    tube(cloth,[(1.103,.274,.002,.059,.067),(1.155,.273,-.002,.078,.077),(1.204,.26,-.002,.07,.075),(1.32,.248,0,.083,.087),(1.415,.23,0,.09,.091),(1.477,.215,0,.074,.077),(1.498,.204,0,.044,.052)])
    tube(ivory,[(1.319,.248,0,.085,.091),(1.34,.244,0,.088,.093)])
    tube(gold,[(1.35,.241,0,.087,.092),(1.385,.235,0,.091,.093)])
    part('Arm'+label,(.223*s,0,1.423))
    tube(cloth,[(.869,.279,.066,.049,.048),(.926,.28,.053,.062,.057),(.962,.28,.055,.058,.063),(1.074,.277,.024,.074,.073),(1.154,.273,0,.069,.066),(1.185,.268,-.001,.046,.053)])
    tube(ink,[(.839,.279,.071,.046,.044),(.896,.279,.061,.053,.056)])
    tube(ivory,[(.856,.279,.071,.049,.049),(.865,.279,.07,.049,.052)])
    bead(skin,.281*s,.084,.795,.038,.05,.081)
    for j in range(4):
        bead(skin,s*.274,.055+j*.019,.744,.026,.011,.036+(.008 if j==1 else 0),8)
    bead(skin,.259*s,.123,.792,.019,.023,.049,8)
    if s<0:
        tube(dark,[(.818,.279,.078,.046,.052),(.842,.279,.077,.045,.053)])
        bead('11:9B9E9F',s*.324,.08,.834,.01,.025,.023)
    part('Elbow'+label,(.273*s,0,1.15))
    tube(jean,[(.485,.111,.014,.069,.079),(.547,.111,.014,.078,.089),(.596,.11,.006,.073,.081),(.695,.103,-.006,.086,.098),(.837,.089,-.012,.096,.114),(.923,.085,-.01,.091,.111),(.956,.085,.003,.08,.08)])
    box('353F49',s*.181,-.01,.69,.035,.127,.134,.03*s)
    box(ink,s*.188,-.01,.798,.031,.137,.031)
    box(gold,s*.204,-.047,.78,.004,.026,.013)
    part('Thigh'+label,(s*.088,0,.921))
    tube(jean,[(.132,.11,0,.055,.061),(.204,.11,0,.057,.066),(.236,.11,-.003,.051,.058),(.37,.112,-.01,.07,.082),(.448,.112,.001,.065,.077),(.507,.111,.012,.075,.08),(.557,.111,.014,.068,.076)])
    tube(ink,[(.129,.11,0,.053,.063),(.184,.11,0,.059,.065)])
    part('Shin'+label,(s*.111,.014,.529))
    tube(sole,[(.009,.112,.058,.064,.135),(.029,.112,.068,.07,.151),(.048,.112,.068,.072,.151)])
    tube(ivory,[(.046,.112,.068,.071,.15),(.086,.112,.065,.071,.146),(.107,.112,.033,.067,.117),(.14,.111,.003,.063,.079),(.155,.11,.002,.057,.067)])
    tube(ink,[(.051,.112,-.032,.064,.053),(.095,.112,-.028,.066,.058)])
    for j in range(3):rod(ink,(s*.071,.081+j*.022,.128-j*.008),(s*.151,.083+j*.022,.128-j*.008),.004)
    part('Shoe'+label,(s*.11,0,.103))

collection("11  /  Sunpier")
navy='163344';cream='F5E4BE';orange='E34D37';aqua='25847B';brass='C79D57'
warm='4:FFBA52';lights=['4:FF6853','4:FFAB4A','4:8DF9E3','4:FADCC6']
X,Y,H=76,-28,23
def ring(radius,y,a):return (X+radius*sin(a),y,H-radius*cos(a))
for side in [-1,1]:
    y=Y+side*1.23
    for i in range(96):
        a=2*pi*i/96;b=2*pi*(i+1)/96
        for r in (18.45,20):
            rod(cream,ring(r,y,a),ring(r,y,b),.145,8)
            rod(lights[(i//6)%4],ring(r,y+side*.145,a),ring(r,y+side*.145,b),.049,6)
        rod(aqua,ring(18.45 if i%2 else 20,y,a),ring(20 if i%2 else 18.45,y,b),.075,6)
        if i%4==0:
            rod(cream,ring(1.36,y,a),ring(20,y,a),.086,6)
            rod(brass,ring(2.04,y,a),ring(18.45,y,b+.16),.037,5)
            rod(brass,ring(2.04,y,a),ring(18.45,y,a-.24),.037,5)
            rod(navy,ring(20,Y-1.64,a),ring(20,Y+1.64,a),.167,8)
            for k in range(6):
                pos=ring(4+k*2.23,y+side*.085,a)
                bead(lights[(i//4+k)%4],*pos,.098,.082,.098,6)
rod(navy,(X,Y-2,H),(X,Y+2,H),2.78,48)
for side in (-1,1):
    for n in range(12):
        a=pi*n/6
        rod(warm,ring(.6,Y+2.04*side,a),ring(2.39,Y+2.04*side,a),.102,8)
finish('Orbit rim',(X,Y,H))
for i in range(24):
    x,y,z=ring(20,Y,2*pi*i/24)
    color=[orange,aqua,navy,'F0A226'][i%4]
    box(color,x,y,z-2.44,1.89,1.71,.81)
    box(cream,x,y,z-1.73,1.94,1.74,.111)
    box('1:406074',x,y,z-1.595,1.78,1.58,1.002)
    box(color,x,y,z-.61,2.05,1.89,.218)
    box(lights[i%4],x,y,z-.676,1.98,1.86,.05)
    for a in [-1,1]:
        for b in [-1,1]:
            rod(cream,(x+.905*a,y+b*.799,z-1.7),(x+.905*a,y+b*.799,z-.54),.053,6)
        rod(navy,(x,y,z),(x+.696*a,y,z-.44),.072,7)
    finish('Gondola '+str(i),(x,y,z))
for side in (-1,1):
    for d in (-1,1):
        px=X+10.3*side;py=Y+d*3.21
        box(navy,px,py,-.12,2.94,2.05,1.39)
        rod(cream,(px,py,.55),(X,Y+d*2.24,H),.61,10,.377)
        rod(warm,(px,py+d*.62,1.35),(X,Y+d*2.61,H),.068,8)
        block_obstacle(px,py,3.2,2.17,4)
box(navy,X,Y,-.17,15.8,5,.73)
box(aqua,X,Y+2.47,.26,16,.17,.39)
block_obstacle(X,Y,15.8,5,2.65)
for i in range(4):
    box('AD8767',X,Y+2.7+i*.43,-.09,5,.46,.62-.155*i)
for px in (X-4.2,X+4.2):
    rod(navy,(px,Y+3.24,-.1),(px,Y+3.24,4.18),.131,9)
    block_obstacle(px,Y+3.24,.33,.33)
box(navy,X,Y+3.22,3.53,9.2,.29,1.44)
box(warm,X,Y+3.23,3.49,9.4,.33,.078)
text('S U N P I E R',X,Y+3.41,4.21,1.01,'4:FFBB61',pi)
flush('Sunpier station')
# Market stalls face north toward the quay and the bridge approach.
for i,px in enumerate((38,48,57,95,105,115)):
    py=-27.6
    accent=[orange,navy,aqua,'C45036','CB8E26','2D6050'][i]
    box(navy,px,py,-.13,6.1,3.6,.39)
    box('785344',px,py-1.41,.22,5.92,.22,2.62)
    box(accent,px,py+1.36,.22,5.87,.61,.89)
    box(cream,px,py+1.37,1.083,6,.76,.133)
    for s in (-1,1):
        for k in (-1,1):
            box(navy,px+s*2.893,py+k*1.51,.17,.139,.141,2.94)
    for n in range(14):
        c=cream if n%2 else accent
        left=px-3.25+n*.465
        for sign in (-1,1):
            poly(c,(left,py,3.63),(left+.465,py,3.63),(left+.465,py+2.49*sign,2.89),(left,py+2.49*sign,2.89))
        box(c,left+.232,py+2.48,2.53,.463,.047,.363)
    box(navy,px,py+2.53,2.95,5.92,.15,1.02)
    text(['GELATO','SURF CLUB','SUNSET FM','TACOS','LEMONADE','MARKET'][i],px,py+2.63,3.435,.633,'4:FFE2B2',pi)
    for j in range(11):
        x=px-2.47+j*.48
        rod(warm,(x,py+2.39,2.36),(x,py+2.39,2.53),.07,6)
        for k in range(2):
            bead([gold,orange,'7CA452','F9CE73'][rng.randrange(4)],x,py+1.35+k*.238,1.322,.166,.132,.129,7)
    block_obstacle(px,py,6,3.65,3)
    flush('Kiosk '+str(i))
for left,right in ((30,63),(89,123)):
    for px in (left,right):
        rod(navy,(px,-24,-.1),(px,-24,5.78),.107)
        block_obstacle(px,-24,.25,.25)
    def rope(t):return (left+(right-left)*t,-24,5.73-1.02*sin(t*pi))
    for n in range(32):
        rod(ink,rope(n/32),rope((n+1)/32),.029,5)
        bead(warm if n%3 else '4:FF7649',*rope(n/32),.092,.092,.123,7)
flush('Garland lights')
# Sides of a pressed gold record with a vermilion label, used for the city hunt.
for radius,depth,color in [(.46,.049,'11:CC7820'),(.428,.054,'4:F19429'),(.406,.061,'11:BB781E'),(.181,.071,'EA3C29'),(.045,.08,'FFE7A3')]:
    rod(color,(0,-depth,0),(0,depth,0),radius,48)
for j in range(3):
    for i in range(40):
        a=i*pi/20;b=a+pi/20;r=.241+j*.054
        for d in (-.063,.063):
            rod('FEC64D',(r*cos(a),d,r*sin(a)),(r*cos(b),d,r*sin(b)),.005,4)
finish('Gold vinyl',(0,0,0),(57,-22,1.44))
(root/'VroomUnity'/'SourceArt'/'Sunpier.json').write_text(json.dumps(dict(boxes=obstacles)))
bpy.context.view_layer.update()

