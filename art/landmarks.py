"""Chennai exteriors in metres, evaluated in chennai.py's mesh builder.
Local X follows the main elevation, -Y faces the visitor. See docs/Chennai-art.md.
"""
terra='af4932:24'
clay='9c4735:24'
sand='d18d64'
stone='ac947d'
umber='674338'
recess='342627'
tile='953c28'
plaster='f0e2c6'
slate='484649'
blue='35748d'
sides=(-1,1)

def row(n,step):
    return [(i-(n-1)/2)*step for i in range(n)]

def mould(x,y,z,w,d,c):
    for dz,lip in ((0,.16),(.18,.48),(.34,.29)):
        box(x,y,z+dz,w+lip,d+lip,.17,c)

def cap(x,y,z,r,h,c,trim=gold,bulb=False):
    # Curved dome with a turned lotus finial and a separate drum.
    pole(x,y,z-.15,r*1.05,.25,trim,24)
    profile=[(.0,.96),(.21,1.05),(.5,.93),(.7,.71),(.89,.29),(1,.05)] if bulb else [
        (0,1),(.25,.967),(.5,.866),(.707,.707),(.866,.5),(.966,.26),(1,.05)]
    def ring(t,k):
        return [(x+k*r*cos(a*tau/24),y+k*r*sin(a*tau/24),z+t*h) for a in range(24)]
    for a,b in zip(profile,profile[1:]):loft(ring(*a),ring(*b),c,False)
    for t,k,u in ((0,.14,.12),(.12,.08,.17),(.29,.075,.23)):
        pole(x,y,z+h+t*r,k*r,u*r,trim,10,.009 if t>.2 else k*r*.7)

def pavilion(x,y,z,r,c,paint,trim):
    pole(x,y,z,r,.28,trim,16)
    for j in range(8):
        a=tau*j/8
        pole(x+.8*r*cos(a),y+.8*r*sin(a),z+.2,.09*r,1.22*r,c,8)
    pole(x,y,z+1.22*r,r*1.09,.28,trim,16)
    cap(x,y,z+1.22*r+.26,r*.92,r,paint,trim,True)

def pediment(x,y,z,w,h,c,trim):
    face([(x-w,y,z),(x+w,y,z),(x,y,z+h)],c)
    for s in sides:rod((x+s*w,y-.08,z),(x,y-.08,z+h),.13,trim,6)
    box(x,y,z-.16,2*w+.38,.41,.23,trim)

def pitched(x,y,z,w,d,h,c=tile):
    for s in sides:
        face([(x-w/2,y+s*d/2,z),(x+w/2,y+s*d/2,z),(x+w/2,y,z+h),(x-w/2,y,z+h)][::(-s)],c)
        face([(x+s*w/2,y-d/2,z),(x+s*w/2,y+d/2,z),(x+s*w/2,y,z+h)][::s],c)
    box(x,y,z+h-.08,w+.3,.27,.23,c)

def opening(x,y,z,w,h,c,light=recess,rise=.95,th=.17):
    # A reveal with a curved soffit, spring blocks and a recessed fanlight.
    r=w/2
    base=z+h-r*rise
    def point(i,R,dy):
        a=pi*i/12
        return (x+R*cos(a),y+dy,base+R*sin(a)*rise)
    for i in range(12):
        a,b=point(i,r,0),point(i+1,r,0)
        face([a,point(i,r+th,0),point(i+1,r+th,0),b],c)
        face([a,b,point(i+1,r,.28),point(i,r,.28)],c)
        face([(x,y+.265,base),point(i,r,.265),point(i+1,r,.265)],light)
    box(x,y+.307,z,w,.095,base-z,light)
    for s in sides:
        X=x+s*(r+th/2)
        box(X,y+.15,z,th,.3,base-z,c)
        box(X,y+.11,base-.16,th+.19,.47,.16,c)
    box(x,y+.13,z-.16,w+th*3,.42,.16,c)
    box(x,y+.20,base-.06,w,.09,.095,c)
    box(x,y+.21,z,.08,.077,base-z,umber)

def hall(x,y,w,d,levels,step,wall,trim,pitch=4.6,light=recess):
    H=levels*step
    box(x,y,0,w,d,H,wall)
    for k in range(levels+1):mould(x,y,k*step,w,d,trim)
    for side in range(4):
        span,depth=(w,d) if side%2==0 else (d,w)
        start=len(V)
        n=max(1,round(span/pitch))
        for a in row(n,span/n):
            for k in range(levels):
                opening(x+a,y-depth/2-.4,k*step+.74,span/n*.59,step-1.62,trim,light)
        rotate_section(start,x,y,side*pi/2)

def belfry(x,y,z,w,h,wall,trim,lights=3):
    box(x,y,z,w,w,h,wall)
    mould(x,y,z+h,w,w,trim)
    for j in range(4):
        start=len(V)
        for a in row(lights,w*.73/lights):
            opening(x+a,y-w/2-.45,z+h*.15,w*.54/lights,h*.64,trim)
        for s in sides:box(x+s*w*.45,y-w/2,z,.32,.41,h,trim)
        rotate_section(start,x,y,j*pi/2)

# Victoria Public Hall, the square bell tower stands at the east end.
hall(0,1,49,22,2,6.25,clay,'ba7151',5.4)
pitched(0,2,12.9,49.5,21,5.1)
for x in (-12,10):
    box(x,-6,12.6,5,6,2.9,clay)
    pediment(x,-9.2,15.5,2.9,2.36,clay,umber)
    for s in sides:opening(x+s*.89,-9.45,13,.91,3.01,sand)
for x in (-7,0,7):
    box(x,-10,0,6.7,5,13,clay)
    mould(x,-10,6,6.7,5,sand)
    box(x,-10,13,7.2,5.35,2.54,tile,.35)
    opening(x,-13,.3,3.1,4.5,'c98968',cream if x else recess)
    for s in sides:opening(x+s*1.14,-13,6.84,1.86,4.32,'bf7756')
    if not x:
        belfry(0,-10,13,3.9,2.4,clay,sand)
        box(0,-10,15.9,4.51,4.51,2.16,tile,.05)
        rod((0,-12.8,12.14),(0,-13,12.14),.61,cream,20)
for x in (-23,23):
    for y in (-9,10):
        if x>0 and y<0:continue
        pole(x,y,0,1.48,14,clay,8)
        pavilion(x,y,14,1.46,clay,umber,sand)
for z,h,n in [(0,6.1,1),(6.5,7,1),(13.9,6.1,2),(20.4,7.6,3)]:
    belfry(20,-9,z,7.5,h,clay,'ac6044',n)
for i in range(3):
    box(20,-9,28.5+i*1.53,8.4-i*2.49,8.4-i*2.49,1.59,tile,.58)
pole(20,-9,33,.24,1,iron,8,.024)
finish('Victoria')

# Rajaji Salai. Surviving square tower tops, not the lost roof caps.
hall(0,0,106,46,3,7.1,brick,'cc8460',5.9)
for x in (-48,-19,19,48):
    tall=abs(x)==19
    w=12 if tall else 8
    h=36.8 if tall else 24
    box(x,-17,0,w,w+4,h,clay)
    f=-19-w/2
    opening(x,f-.45,.48,4,7.2,sand)
    for z in (10,16):
        for a in row(4,w/5):
            opening(x+a,f-.44,z,w/7.8,4.7,stone,glass)
            box(x+a,f-.4,z-.6,w/5,.89,.45,sand)
    for z in (8.8,21,h):mould(x,-17,z,w,w+4,sand)
    if tall:
        box(x,f-.54,21.7,10,1.55,3.1,roof,.72)
        for i in row(12,.96):box(x+i,f-.12,36.1,.41,.7,.81,sand)
        box(x,-17,37.28,12.91,16.91,.72,clay)
    else:box(x,-17,h+.42,w+.5,w+4.7,5,roof,.33)
for x in row(7,3.5):pediment(x,-23.45,21.8,1.78,2.3,brick,sand)
box(0,-25,6.13,24,5,.39,cream)
label('GENERAL POST OFFICE',0,-27.57,6.36,.52,ink)
for x in (-19,19):
    for j in range(12):
        box(x-5.5+j,-25.25,36,.42,.6,.96,sand,.71)
    for a in sides:
        for k in range(5):box(x+5.64*a,-25.2,23+k*2.53,.52,.33,.27,sand)
    box(x,-25.36,27,7,.5,4.1,brick)
    for a in row(6,1.07):box(x+a,-25.72,27,.23,.46,3.7,sand)
    pediment(x,-26,31,4.05,2.46,clay,sand)
    box(x,-25.59,26.67,7.66,1.42,.59,stone)
finish('PostOffice')

# University Senate House. Polychrome domes and alternating voussoirs.
hall(0,0,88,28,2,8.2,'bd6c47','dda77c',7.45)
pitched(0,0,16.71,87,28.7,4.4)
for s in sides:
    x=s*30
    for t in sides:
        y=t*11.4
        box(x,y,0,8.4,8.4,22.5,'bb6844')
        for j in range(4):
            start=len(V)
            for a in (-1.48,0,1.48):
                opening(x+a,y-4.67,17.5,.96,4.21,plaster,recess,1.55)
            for k in range(18):
                a,b=pi*k/18,pi*(k+1)/18
                def arc(u,r):return (x+r*cos(u),y-4.72,20.5+1.17*r*sin(u))
                face([arc(a,3),arc(a,3.64),arc(b,3.64),arc(b,3)],cream if k%2 else brick)
            rotate_section(start,x,y,j*pi/2)
        box(x,y,22.5,8.4,8.4,2.59,'b76646')
        cap(x,y,25,4.48,4.89,'c58458',gold,True)
        for z,r,c in [(25,4.51,blue),(25.6,4.72,cream),(26.2,4.71,blue),(27.5,4.21,cream)]:
            pole(x,y,z,r,.18,c,36)
        for j in range(24):
            a=tau*j/24
            pole(x+4.65*cos(a),y+4.65*sin(a),25.65,.15,.68,plaster if j%2 else blue,6,.018)
        pavilion(s*43,t*13,16.5,1.65,sand,tile,plaster)
    start=len(V)
    for a in (-8,0,8):
        opening(a,-44.56,6.63,6.36,8.54,sand,recess,1.4,.38)
        for k in range(7):
            for d in sides:box(a+d*3.45,-44.62,6.67+k*.63,.53,.24,.28,plaster)
    rotate_section(start,0,0,s*pi/2)
finish('Senate')

# High Court's cruciform main block, light tower and satellite cupolas.
hall(0,0,126,28,2,8.4,'a23423','cf795b',5.9)
for s in sides:
    hall(0,s*26,23,35,2,8.4,brick,'c46445',5.6)
    hall(0,s*51,54,26,2,8.4,terra,'cb7552',5.6)
    for x,y in [(s*56,-9),(s*56,9),(s*21,-54),(s*21,54)]:
        box(x,y,0,8,8,18,brick)
        mould(x,y,17.7,8,8,stone)
        pavilion(x,y,18.2,4.18,clay,stone,plaster)
        for t in sides:
            pole(x+t*3.6,y-3.7,0,.44,19.2,sand,8)
            cap(x+t*3.6,y-3.7,19.2,.65,.92,stone)
for k,(z,w,h) in enumerate([(0,18,19),(19.5,16,11.5),(31.5,14,7.6)]):
    belfry(0,-53,z,w,h,brick,'cf7553',3 if k else 1)
    for s in sides:
        for t in sides:
            pole(s*w*.45,-53+t*w*.45,z,.65,h+1.6,stone,8)
            cap(s*w*.45,-53+t*w*.45,z+h+1.6,.7,1,stone)
cap(0,-53,39.6,7.6,8,stone,umber,True)
pole(0,-53,47,2,2.8,iron,16)
pole(0,-53,49.8,1.64,1.53,glass,16)
cap(0,-53,51.33,1.87,1.04,stone)
for side in sides:
    for x in row(25,4.87):
        box(x,side*14.21,16.91,4.88,.42,.51,sand)
        for a in row(5,.92):pole(x+a,side*14.21,17.32,.22,.72,plaster,6,.07)
    for j in range(7):
        x=side*(10.35+2.23*j)
        box(x,-66.12,16.94,2.21,.42,.68,plaster)
        pole(x,-66.1,17.55,.41,1.36,brick,8,.13)
    pole(side*8.27,-62.13,0,.72,19.71,terra,12)
    pavilion(side*8.27,-62.13,19.71,1.36,clay,stone,plaster)
for j in range(16):
    a=j*tau/16
    for k in range(8):
        def rib_pt(t):
            r=7.63*(1.03-t**2.15)
            return (r*cos(a),-53+r*sin(a),39.86+7.95*t)
        rod(rib_pt(k/8),rib_pt((k+1)/8),.093,sand,6)
finish('HighCourt')
pole(0,0,0,4.3,2.1,stone,24)
pole(0,0,2,3.51,31.3,'be9b76',24,2.42)
for j in range(16):
    a=tau*j/16
    rod((3.44*cos(a),3.44*sin(a),2),(2.39*cos(a),2.39*sin(a),33),.102,sand,6)
for z,r in [(32.9,2.87),(33.4,3.1),(33.9,3.45),(34.4,3.83)]:pole(0,0,z,r,.52,stone,24)
pole(0,0,34.92,2.42,3.18,plaster,24)
for j in range(32):pole(3.71*sin(j*tau/32),3.71*cos(j*tau/32),34.87,.058,1.14,iron,6)
finish('OldLight')

# Museum Theatre and the red sandstone gallery portal.
hall(0,9,39,28,2,7.1,terra,sand,5.67)
pitched(0,9,14.5,40,28,4.2)
pole(0,-4,0,19.9,11.41,clay,48)
for z,r,c,h in [(1.3,20.4,stone,.56),(10,20.37,cream,.55),(11,20.45,sand,.48),(11.48,20,clay,1.14)]:
    pole(0,-4,z,r,h,c,48)
pole(0,-4,12.59,20.5,3.53,roof,48,8)
for i in range(-6,7):
    start=len(V)
    opening(0,-24.38,2.2,3.83,7.07,'db9372',recess,1,.32)
    for x in row(11,.32):pole(x,-24.25,2.1,.046,3.8-.42*abs(x),gold,6)
    for x in row(5,.95):box(x,-24.45,10,.22,.26,.64,cream)
    rotate_section(start,0,-4,i*pi/12)
for i in range(12):box(0,-29+i*.48,i*.18,13,.91,.19,stone)
label('MUSEUM THEATRE',0,-24.64,10.87,.78,plaster)
finish('Museum')
rose='995748';carve='c58066'
hall(0,2,18,37,1,13,rose,carve,5.1)
box(0,-16,0,24,8,18,rose)
for r in range(4):
    opening(0,-20.68+.11*r,.7,12.3-r*.83,15.3-r*.61,carve if r%2==0 else rose,rose if r<3 else recess,1.3,.34)
for x in row(3,2.75):opening(x,-20.52,.9,1.91,6.3,carve,glass,1.55)
for x in row(15,1.49):pole(x,-19.78,18,.7,1.34,carve,8,.03)
for s in sides:
    x=s*10
    box(x,-17,0,4.68,7.2,18.6,rose)
    for a in (-2,2):
        pole(x+a,-20.54,0,.39,19.1,carve,8)
    for h in (1,6,12,17):mould(x,-17,h,4.71,7.24,carve)
    for z in (2.4,7.32,13.1):opening(x,-21.1,z,1.68,3.2,carve,glass,1.7)
    pavilion(x,-17,18.57,2.72,rose,rose,stone)
    for y in (-9,0,9,18):pavilion(s*8,y,13.33,1.26,rose,rose,carve)
for i in range(5):box(0,-22.8+i*.41,i*.16,22,.77,.18,stone)
# Recessed, scalloped screen and two storeys of carved jambs.
opening(0,-21.26,.86,8.54,12.99,carve,umber,1.34,.48)
for x in row(3,2.43):
    for z in (1,6.61):opening(x,-21.35,z,1.73,4.28,sand,ink,1.67)
for x in sides:
    for j in range(11):
        box(5.48*x,-21.13,1+j*.86,.67,.31,.7,carve)
        box(5.48*x,-21.33,1.12+j*.86,.42,.14,.46,rose)
for i in range(21):
    a=pi*i/20
    rod((4.44*cos(a),-21.21,8.12+5.86*sin(a)),(4.44*cos(a),-21.45,8.12+5.86*sin(a)),.22,plaster,8)
finish('Gallery')

# Victoria-era stations and Southern Railway's granite headquarters.
hall(0,1,120,16,2,6.61,brick,cream,4.6)
for x in row(24,4.95):
    for dx in (-1.37,0,1.37):opening(x+dx,-7.62,7.5,1.07,4.38,cream,ink,1.46,.13)
    box(x,-10,5.2,4.96,7,.29,red)
    pole(x+2.35,-12.56,0,.13,5.26,iron,8)
for x in (-24,24):
    belfry(x,-8,0,8,14.6,brick,cream,1)
    cap(x,-8,15.1,3.76,3.74,white,plaster)
    pediment(x,-12.51,9.2,3.4,2.2,brick,cream)
    box(x,-13,5.1,9,4.5,.56,red)
    for s in sides:
        for a in (-2.49,2.49):pole(x+a,-14.7,0,.18,5.2,cream,8)
        pole(x+s*3.63,-11.6,14.6,.16,1.52,cream)
box(0,-8,0,15,8,14.2,brick)
opening(0,-12.52,1,11,13.3,white,glass,1.1,.6)
cap(0,-8,14.2,7.29,5.25,white,cream)
box(0,-13,5.35,17,8,.59,red)
for x in row(5,3.65):pole(x,-16,0,.21,5.39,cream)
label('CHENNAI EGMORE',0,-17.09,5.64,.72,cream)
finish('Egmore')
granite='847568';lintel='b5a38c'
hall(0,0,136,48,3,6.1,granite,lintel,4.32,ink)
for x in row(31,4.32):
    box(x,-24.53,6.9,.22,.45,10.35,stone)
    for z in (5.95,16.79):box(x,-24.6,z,.74,.71,.55,lintel)
for s in sides:
    for x in (9*s,58*s):
        belfry(x,-22,0,7,21,granite,lintel,2)
        if abs(x)<10:pavilion(x,-22,21.48,3.45,granite,stone,lintel)
        else:cap(x,-22,21.48,3.72,3.8,cream)
    cap(s*47,0,18.75,7.5,6.21,cream)
opening(0,-24.54,1.4,10.35,19.1,lintel,ink,1.15,.48)
box(0,-27,5.55,17,8,.63,white)
for x in row(6,3.1):pole(x,-30,0,.29,5.6,white)
finish('RailHQ')
hall(0,1,65,10,1,8.47,terra,white,6.35,terra)
for x in (-23,0,23):
    box(x,-3.8,0,11.5,6,9,terra)
    opening(x,-7.24,.16,5.63,7.4,sand,recess)
    for a in (-4.77,-3.87,3.87,4.77):
        pole(x+a,-6.95,0,.42,8.73,white,12,.34)
        for z in (0,7.92,8.32):box(x+a,-6.91,z,1.06,1.16,.41,cream)
    mould(x,-3.8,8.79,11.7,6.43,white)
    rail(x,-6.89,9.26,11,cream)
finish('Royapuram')

# Granite chariot. Two large and two small wheels per side, stepped
# carved courses and an indented, textile-patterned canopy.
rock='94795c';hi='b69873';shade='73573f'
def plan(r,z):
    return [(x*r,y*r,z) for x,y in [(-.52,-1),(.52,-1),(.52,-.78),(.78,-.78),
        (.78,-.52),(1,-.52),(1,.52),(.78,.52),(.78,.78),(.52,.78),(.52,1),
        (-.52,1),(-.52,.78),(-.78,.78),(-.78,.52),(-1,.52),(-1,-.52),(-.78,-.52),(-.78,-.78),(-.52,-.78)]]
def course(r,z,R,Z,c):
    loft(plan(r,z),plan(R,Z),c,False)
box(0,0,0,10,14,5.8,rock)
for s in sides:
    for y,r in [(-6.4,3.01),(-1.76,1.39),(1.76,1.39),(6.4,3.01)]:
        for d,t,c in [(0,1,rock),(1,.96,hi),(1.12,.88,shade),(1.16,.8,hi),(1.27,.56,rock),(1.39,.31,hi),(1.54,.16,shade),(1.7,.1,hi)]:
            rod((s*4.94,y,r),(s*(5.08+d),y,r),r*t,c,36)
        for j in range(36):
            a=j*tau/36
            rod((s*6.17,y+.84*r*cos(a),r+.84*r*sin(a)),(s*6.28,y+.84*r*cos(a),r+.84*r*sin(a)),r*.037,hi,6)
for z,r,R,h in [(5.74,5.8,6.1,2.16),(7.9,6.1,7.6,1.79),(9.69,7.6,7.61,2.39),(12.08,7.61,8.41,1.2)]:
    course(r,z,R,z+h,rock)
    for a in (0,.24,.85):course(r+(R-r)*a+.24,z+h*a,r+(R-r)*a+.27,z+h*a+.18,hi)
    for j in range(4):
        start=len(V)
        for x in row(11,r*.088):box(x,-r-.16,z+.41,.31,.51,h*.66,hi,.57)
        rotate_section(start,0,0,j*pi/2)
for j in range(4):
    start=len(V)
    rail(0,-8.23,13.31,8.64,hi)
    opening(0,-4.47,14,3.4,5.81,hi,recess,1.54,.35)
    for a in (-3.62,-2.35,2.35,3.62):
        box(a,-4.24,13.32,.68,.72,8.2,rock)
        for z in (14,18.48,19.09,20.3):box(a,-4.24,z,.91,.91,.38,hi)
    for x,y in [(-4.64,-9),(4.64,-9),(7.14,-7.14)]:
        for k in range(21):
            z=14+k*.55
            pole(x,y,z,.49,.56,[red,blue,'be8427','155880','961c36'][k%5],12)
            pole(x,y,z,.51,.086,cream,12)
            pole(x,y,z+.22,.505,.076,gold,12)
        pole(x,y,12.91,.46,1.1,plaster,12,.51)
    rotate_section(start,0,0,j*pi/2)
box(0,0,13.2,8,8,10.8,rock)
for z in (20,20.73,21.46,22.19,22.92,23.65,24.38):
    course(5+(z-20),z,5.73+(z-20),z+.74,shade)
face(plan(10,25)[::-1],shade)
for i in range(41):
    def canopy(t):return 10.4-8.98*(t**2.22)
    a=i/41;b=(i+1)/41
    c=blue if i in (2,19,35) else cream if i in (1,3,18,20,36) else 'dd9231' if i%2 else 'bf652b'
    course(canopy(a),25+a*12,canopy(b),25+b*12,c)
    for p,q in zip(plan(canopy(a),25+a*12),plan(canopy(b),25+b*12)):rod(p,q,.058,plaster,4)
for j in range(4):
    start=len(V)
    for x in row(15,.68):
        for i in range(19):
            a=i/20;b=(i+1)/20
            rod(((x-.24)*canopy(a)/10,-canopy(a)-.025,25+a*12),((x+.24)*canopy(b)/10,-canopy(b)-.025,25+b*12),.042,cream,4)
    rotate_section(start,0,0,j*pi/2)
cap(0,0,37,1.65,1.14,red)
# Kural auditorium to the south, joined to the terrace by the raised walkway.
hall(-74,0,76,39,1,7.8,plaster,stone,4.21)
box(-74,0,8.18,77,40,.32,hi)
for y in sides:
    rail(-74,y*19.51,8.5,76,stone)
    rail(-21,y*3,12.97,28,hi)
box(-21,0,12.54,29,6.18,.48,rock)
for j in range(16):
    box(-36-j*.51,0,12.25-j*.25,.56,6.17,.31,stone)
for x in (-34,-23,-13):
    for y in sides:pole(x,y*2.45,0,.37,12.62,stone,8)
finish('Kottam')

# Visvesvaraya Tower. Continuous helical ramp between exposed ribs.
pole(0,0,0,2.43,30.7,plaster,24)
for j in range(8):
    a=j*pi/4
    def rib(t):return ((6.1-1.6*t)*cos(a),(6.1-1.6*t)*sin(a),30*t)
    rod(rib(0),rib(1),.28,terra,8)
    for k in range(12):
        def crown(t):return (5.77*cos(t)*cos(a),5.77*cos(t)*sin(a),30.51+10.49*sin(t))
        rod(crown(pi*k/24),crown(pi*(k+1)/24),.16,terra,8)
for i in range(384):
    def ramp(j,r,h):
        a=j*tau/32
        return ((r-j/240)*cos(a),(r-j/240)*sin(a),j*30/384+h)
    def run(j):return [ramp(j,2.3,0),ramp(j,5.85,0),ramp(j,5.85,.21),ramp(j,2.3,.21)]
    loft(run(i),run(i+1),stone,False)
    rod(ramp(i,5.85,1.05),ramp(i+1,5.85,1.05),.045,iron,5)
    rod(ramp(i,5.85,0),ramp(i,5.85,1.05),.038,iron,5)
pole(0,0,29.81,6.95,.72,terra,36)
cap(0,0,30.54,2.63,3.41,tile)
finish('AnnaTower')

# Chepauk Palace, distinct Humayun Mahal and Khalsa Mahal wings.
for north in (False,True):
    W,D=(62,51) if north else (96,34)
    hall(0,0,W,D,2,7.15,terra,'db9269',5.46)
    for x in row(19,W/19):
        for z in (7.22,14.37):box(x,-D/2-.39,z,.59,.81,.45,plaster)
        pole(x,-D/2,14.79,.21,1.38,plaster,8,.025)
    for x in (-W*.41,0,W*.41):
        box(x,-D/2+2,0,12,9,15,terra)
        opening(x,-D/2-2.98,.6,7.12,11.4,sand,recess,1.37,.36)
        for a in (-5.51,5.51):
            pole(x+a,-D/2-2.55,0,.54,17.2,brick)
            cap(x+a,-D/2-2.55,17.2,.79,1.52,plaster)
        if not north or x:cap(x,1-D/2,15,4.8,4.79,plaster)
    if north:
        for z,w,h in [(14.6,11,6),(21,9,5),(26.5,7,4)]:belfry(0,0,z,w,h,terra,cream)
        cap(0,0,31,4.41,4.1,plaster)
    finish('Humayun' if north else 'Khalsa')

# Chennai's pale stucco and classical street elevations.
def cross(x,y,z,h):
    box(x,y,z,h*.09,.16,h,iron)
    box(x,y,z+h*.63,h*.67,.18,h*.09,iron)
hall(0,0,10,25,1,6.2,plaster,cream)
pitched(0,0,6.52,10.22,25,2.3)
box(0,-10.54,0,14,5,9.21,plaster)
for z in (0,5.56,8.82):mould(0,-10.54,z,14,5,cream)
opening(0,-13.56,.17,3.2,4.73,white,recess,1,.39)
for s in sides:
    for a in (2.47,4.94,6.45):
        box(s*a,-13.22,.1,.64,.44,8.91,white)
        for z in (.27,5.21,7.98):box(s*a,-13.34,z,.83,.61,.49,cream)
    for x,z in [(6,9.27),(2.45,12)]:
        box(s*x,-12.72,z,1.12,.92,1.23,plaster)
        pole(s*x,-12.72,z+1.23,.52,1.64,cream,6,.024)
    for x,z,r in [(3.76,10.51,1.85),(1.21,11.81,1.09)]:
        rod((s*x,-12.51,z),(s*x,-13,z),r,plaster,32)
        def curl(t):
            return (s*(x+r*t*cos(t*9)),-13.12,z+r*t*sin(t*9))
        for k in range(28):rod(curl(k/28),curl((k+1)/28),.064,sand,5)
pediment(0,-13.01,9.31,4.3,4.48,'c5794e',plaster)
cross(0,-12.81,13.22,2.38)
label('1516',0,-13.19,6.48,.47,umber)
finish('Luz')
hall(0,2,16.5,40,1,8.41,plaster,white,5)
for z,w,h in [(0,8,13.5),(14,6.7,5.6)]:
    belfry(0,-18,z,w,h,plaster,cream,1)
pole(0,-18,20,3.54,2.81,plaster,8)
pole(0,-18,22.81,3.59,10.61,white,8,.29)
for i in range(8):
    a=tau*i/8
    rod((3.55*cos(a),-18+3.55*sin(a),22.86),(.28*cos(a),-18+.28*sin(a),33.35),.112,cream,6)
cross(0,-18,33.32,1.65)
finish('FortChurch')
hall(0,1,19,37,1,10.46,plaster,white)
box(0,-17,0,23,6,8.3,white)
for x in (-7,0,7):
    opening(x,-20.47,.16,4.26,5.51,iron,recess,1,.27)
    for a in (-2.89,2.89):box(x+a,-20.24,0,.41,.56,7.33,ink)
box(0,-20.23,7.53,23.6,.75,.61,ink)
rail(0,-20,8.33,22,iron)
box(0,-19,8,9,3,4.1,cream)
opening(0,-21,8,2.7,4.93,iron,stone)
cross(0,-19,12.76,2.22)
for z,w,h in [(0,5.5,12),(12.5,4.75,4),(17,3.71,3.6)]:belfry(-11,-12,z,w,h,white,cream,2)
cap(-11,-12,21,1.96,2.43,white,iron)
cross(-11,-12,23.48,1.67)
finish('Cathedral')

hall(0,0,31,15,2,4.49,white,cream,4.5,glass)
pitched(0,0,9.42,31,15,3.14,slate)
for x in (-12.6,0,12.6):
    rod((x,-7,9),(x,-7.67,9),2.54,white,24)
    for t in sides:pole(x+t*2.41,-7.64,0,.21,9.35,cream)
box(0,-6,8,5.6,4,4.82,white)
pediment(0,-8.2,12.82,2.93,1.34,white,cream)
opening(0,-8.5,9.3,1.86,3.11,cream,glass)
for x,t in [(0,"HIGGINBOTHAMS"),(-10,"PRINTERS AND PUBLISHERS"),(10,"BOOKSELLERS AND STATIONERS")]:
    box(x,-8.2,4.21,10.02,.31,.79,white)
    rail(x,-8.13,5,9.96,white)
    label(t,x,-8.4,4.62,.51 if x else .79,ink)
finish('Books')

for fort in (False,True):
    w,d=(116,74) if fort else (37,24)
    hall(0,0,w,d,2,6.67,plaster,white,5.15)
    front=-d/2
    for x in ([-41,0,41] if fort else [0]):
        box(x,front,0,19,7,6.3,cream)
        mould(x,front,6.14,20,8,white)
        for a in row(5,3.73):
            pole(x+a,front-3,6.54,.57,7.63,ink if fort else white,16,.47)
            for z in (6.54,13.39):box(x+a,front-3,z,1.44,1.42,.59,white)
            opening(x+a,front-3.98,.23,2.84,4.68,white,recess)
        mould(x,front,14,20,8,white)
        pediment(x,front-4.4,14.5,9.9,3.83,white,cream)
    rail(0,front,13.71,w,white)
    finish('Secretariat' if fort else 'FortMuseum')

# White lobed skyline at Thousand Lights and the granite prayer hall in Triplicane.
for lights in (True,False):
    wall=white if lights else '66554e'
    w,d=(16,15) if lights else (26,17)
    hall(0,0,w,d,1,8.34,wall,plaster if lights else stone,5.27)
    if lights:
        cap(0,0,8.83,5.9,6.6,white,cream,True)
        for s in sides:
            for t in sides:cap(s*5.6,t*5.04,8.77,2.84,3.47,white,cream,True)
    else:
        for x in row(30,.84):pole(x,-8.49,8.62,.21,1.16,white,8,.034)
        mould(0,0,8.71,26,17,cream)
    for s in sides:
        x=s*(w/2-1);y=5.94 if lights else -7.41
        for j in range(4):
            z=5.1*j;r=1.17-j*.12
            pole(x,y,z,r,5.16,white,12,r-.12)
            for dz in (4.63,4.91):pole(x,y,z+dz,r+.15,.18,stone,12)
        pavilion(x,y,20.34,1.16,white,white,gold)
        if lights:pole(x,y,22.83,.24,2.6,white,8,.012)
    finish('Thousand' if lights else 'Wallajah')


# Taramani. The narrower rear wing has two banks of four offices.
enamel='d4d5d1';ocean='224970:6';sky='376884:6'
def curtain(x,y,w,d,n,c,band):
    h=n*3.82
    box(x,y,0,w,d,h,c)
    for j in range(4):
        start=len(V)
        span,depth=(w,d) if j%2==0 else (d,w)
        Y=y-depth/2
        for i in range(n):
            box(x,Y,i*3.82,span,.19,band,enamel if band>.38 else '39556b')
        for a in row(int(span/1.7),1.7):box(x+a,Y-.06,0,.061,.091,h,'62839a')
        for s in sides:box(x+s*(span/2-1),Y,0,2.1,.83,h,enamel)
        rotate_section(start,x,y,j*pi/2)
    mould(x,y,h,w,d,enamel)
for s in sides:
    for j in range(4):
        y=-34+j*28.6
        curtain(16*s,y,26,27.6,13,ocean,1.16)
        box(16*s,y,49.9,6,12,2.42,steel)
    box(s*30,-47,9,2,36,38,enamel)
curtain(0,-46,81,39,13,ocean,.18)
for x in (-29,29):
    box(x,-66.1,0,2,1.2,49.68,enamel)
    box(x,-66.83,0,.21,.2,50,white)
for z in (37.6,49.1):box(0,-66.3,z,60,2,1.76,enamel)
for z in (7,15,23):
    for s in sides:rod((-5*s,-66.79,z),(5*s,-66.79,z+8),.6,enamel,6)
    box(0,-66.48,z,11,1,.71,enamel)
for s in sides:box(5.53*s,-66.48,7,1,1,24.6,enamel)
box(0,-67,5.61,26,7,.71,enamel)
label('TIDEL PARK',0,-70.62,6.08,1.07,ink)
finish('Tidel')

# Library. Diagonal curtain wall under an open square roof grid.
curtain(0,23,65,34,9,sky,1.16)
curtain(18,0,30,54,9,ocean,.72)
start=len(V)
curtain(0,0,46,10,9,sky,1.17)
rotate_section(start,0,0,-pi/4)
for h in (10.86,34.61):
    for j in range(2):
        start=len(V)
        box(0,-32,h,66,2,1.92,enamel)
        if h>20:label('ANNA CENTENARY LIBRARY',0,-33.05,h+.91,1.89,ink)
        rotate_section(start,0,0,-j*pi/2)
for a in row(14,4.8):
    box(a,0,34.44,.46,64,.65,steel)
    box(0,a,34.55,64,.46,.65,enamel)
for x,y in [(-30,-30),(-30,25),(29,-29)]:box(x,y,0,2,2,35,steel)
for x in row(7,5):pole(x,-31,0,.24,10.91,enamel,8)
box(0,-2,10.6,64,60,.67,enamel)
pole(0,61,0,25,15.1,enamel,40)
for z in range(3,16,4):pole(0,61,z,25.27,.68,sky,40)
finish('Library')

hall(0,0,146,43,2,6.6,terra,cream,5.96)
for x in (-67,0,67):
    belfry(x,-23,0,15,15.4,brick,plaster,3)
    for a in (-6.8,6.8):
        pole(x+a,-29.9,0,.81,16.32,terra,8)
        pavilion(x+a,-29.9,16.32,1.46,brick,cream,plaster)
    if not x:
        belfry(0,-23,15.9,10,5.5,brick,cream,3)
        cap(0,-23,21.91,5.47,5.8,cream)
    else:pitched(x,-23,15.83,15.5,15.5,3.91)
finish('Guindy')
hall(0,0,37,21,2,5.41,terra,sand,4.5)
pitched(0,0,11.3,37.6,21.6,4.09)
for x in (-14,14):
    belfry(x,-7,0,8,12,clay,sand,2)
    pediment(x,-11.51,12.51,4.32,3.76,terra,plaster)
    box(x,-7,12.4,8.38,8.38,4.11,tile,.35)
finish('FineArts')

# Dravidian gateways. Vary the tier count, ornament, vimana and precinct.
def shrine(x,y,w,h,paint):
    box(x,y,0,w,w,h,stone)
    for j in range(3):
        z=h+j*1.21;span=w*(1-j*.17)
        box(x,y,z,span+.81,span+.81,.27,paint)
        box(x,y,z+.27,span,span,.94,paint,.8)
        for s in sides:
            for t in sides:pole(x+s*span*.43,y+t*span*.43,z+.24,.58,1.31,paint,8,.06)
    cap(x,y,h+3.6,w*.26,w*.28,paint)
    for j in range(4):
        start=len(V)
        for a in row(5,w/5.3):box(x+a,y-w*.51,0,.44,.54,h,hi)
        opening(x,y-w/2-.66,.22,w*.21,h*.76,hi,recess,1.31)
        for k in range(3):
            span=w*(1-k*.17)
            for a in row(7,span/7.5):
                pole(x+a,y-span/2,h+.28+k*1.21,.32,.97,paint,6,.09)
        rotate_section(start,x,y,j*pi/2)
def gateway(x,y,n,w,palette,mark=False):
    for sign in sides:
        X=x+sign*w*.324
        box(X,y,0,w*.34,w*.57,5.36,umber)
        for h in (0,.7,1.14,4.1,4.67):box(X,y,h,w*.36,w*.6,.26,stone)
        for a in row(3,w*.113):pole(X+a,y-w*.29,0,.28,5.4,stone,8)
    box(x,y,5.32,w,w*.61,.81,stone)
    for k in range(n):
        z=6.1+2.49*k
        span=w*(1-.47*k/n)
        d=span*.55
        box(x,y,z,span,d,2.53,palette[k%len(palette)],.93)
        for t in (0,.29,2.29):
            box(x,y,z+t,span+.68-t*.15,d+.57-t*.14,.22,palette[(k+1)%len(palette)])
        for j in range(4):
            start=len(V)
            length,depth=(span,d) if j%2==0 else (d,span)
            Y=y-depth/2-.21
            for i,a in enumerate(row(round(length),length/round(length))):
                col=palette[(k+i+j)%len(palette)]
                pole(x+a,Y,z+.49,.33,.77,col,6,.19)
                pole(x+a,Y,z+1.26,.21,.38,plaster if mark else 'c28564',7)
                pole(x+a,Y,z+1.64,.31,.46,gold if not mark else white,6,.045)
                for s in sides:
                    rod((x+a,Y,z+1.31),(x+a+.29*s,Y-.16,z+.91),.084,col,5)
            box(x,Y,z+.48,1.26,.41,1.59,umber)
            pediment(x,Y-.26,z+1.91,1,.59,col,cream)
            rotate_section(start,x,y,j*pi/2)
    z=6.1+2.49*n
    rod((x-w*.29,y,z+.61),(x+w*.29,y,z+.61),1.42,palette[0],12)
    for a in row(n+2,.76):pole(x+a,y,z+1.97,.25,.85,gold,8,.043)
    if mark:
        Y=y-w*.24
        box(x,Y,z-3.21,2.62,.33,2.91,slate)
        for a in sides:box(x+a*.8,Y-.2,z-3,.39,.19,2.61,white)
        box(x,Y-.19,z-3.04,1.97,.19,.45,white)
        box(x,Y-.21,z-2.6,.39,.19,2.2,red)

def mandapa(x,y,w,d,paint):
    for a in row(max(2,round(w/3)),2.89):
        for s in sides:
            pole(x+a,y+s*(d/2-.46),0,.31,4,stone,8)
            box(x+a,y+s*(d/2-.46),3.52,.92,.92,.56,stone)
    box(x,y,4,w,d,.52,paint)
    box(x,y,4.49,w+.53,d+.53,.28,plaster)
    for a in row(int(w),1):box(x+a,y-d/2,4,.46,.13,.54,brick)

def precinct(name,w,d,n,gw,palette,paint):
    front=3-d/2
    gateway(0,front,n,gw,palette,name=='Triplicane')
    for s in sides:
        for a in row(int(d),1):box(s*w*.5,a,0,.4,1.01,2.7,cream if int(a+d/2)%2 else terra)
        for j in range(int((w-gw)/2)):
            box(s*(gw/2+j+.5),front,0,1,.41,2.7,cream if j%2 else terra)
        if w>27:mandapa(s*(w*.5-4.2),2,7,d*.69,palette[1])
    shrine(0,d*.27,min(12,w*.39),5.45,paint)
    mandapa(0,1,min(15,w*.64),d*.26,palette[0])
    pole(0,front+d*.19,0,.17,12,gold)
    for z in (1,3,8,11.5):pole(0,front+d*.19,z,.31,.35,gold)
    finish(name)
pale=[white,'ced7d7','e8e5dc']
peach=['c86b52','57948a','dbad69','757ba8','ae5970']
aqua=['60988c','6189ac','d29c71','bd5854']
precinct('Triplicane',36,113,5,14,pale,white)
precinct('Marundeeswarar',27,32,7,13,peach,gold)
precinct('Thyagaraja',69,101,7,17,['ddd2c2','bdb7ad','ccc3b4'],stone)
precinct('Padi',51,70,3,12,aqua,plaster)
precinct('Masilamani',61,50,5,14,peach,stone)
precinct('Kalikambal',18,44,5,10,aqua,gold)
precinct('Velveeswarar',27,32,3,10,peach,cream)
precinct('Porur',16,18,3,9,aqua,plaster)
# Western gopuram, pillared halls, flagstaff and shrines behind the existing eastern gate.
gateway(0,39,4,11,aqua)
for s in sides:
    mandapa(33*s,0,8,71,'a38056')
    for j in row(78,1):box(38*s,j,0,.6,1.01,3.18,red if int(j+.5)%2 else white)
    for a in row(30,1):box((22+a)*s,-39,0,1.01,.51,3,red if int(a+.5)%2 else white)
shrine(0,4,17,6.2,'be9361')
shrine(19,13,10,5,'5b817c')
shrine(-19,15,11,4.8,'cc9161')
mandapa(0,-15,22,12,stone)
pole(0,-25,0,.24,15,gold)
for k in range(28):pole(0,-25,k*.53,.31,.096,gold)
finish('Mylapore')
for x in row(4,2.7):
    for y in row(4,2.7):pole(x,y,0,.25,4,stone,8)
box(0,0,4,10.7,10.7,.6,red)
for j in range(4):
    start=len(V)
    for a in row(11,.95):box(a,-5.39,4,.5,.12,.6,white)
    rotate_section(start,0,0,j*pi/2)
cap(0,0,4.61,3.91,3.6,plaster)
finish('TankHall')


# Chepauk and Nehru Stadium. Open bowls with raked seating and clear playing fields.
def stadium(cricket):
    N=96
    def pt(i,r,z):
        a=tau*i/N
        return (r*cos(a),r*sin(a) if cricket else r*sin(a)+32*max(-1,min(1,5*sin(a))),z)
    def strip(i,r,h,R,H,c):
        face([pt(i,r,h),pt(i,R,H),pt(i+1,R,H),pt(i+1,r,h)],c)
    edge=104 if cricket else 86
    for i in range(N):
        face([(0,0,.04),pt(i,edge,.04),pt(i+1,edge,.04)],'568137')
        if not cricket:
            strip(i,46,.08,58,.08,'b85b4d')
            for k in range(9):strip(i,46+k*1.48,.1,46.08+k*1.48,.1,cream)
        base=edge-30
        team=('dfab29' if i//8 not in (2,3,4) else '30618b') if cricket else '258483'
        if cricket and i%8==7:continue
        for j in range(2):
            z=1+j*10
            for k in range(13):
                r=base+j*14+k
                strip(i,r,z+.54*k,r+1,z+.54*k+.55,stone if i%8==0 else team)
                strip(i,r,z+.54*k,r+.12,z+.54*k+.08,ink if i%8 else cream)
            strip(i,base+j*14+13,z+7,base+j*14+13,z+10,'3a4453')
            strip(i,base+j*14+13,z+10,base+j*14+14,z+10,plaster)
            strip(i,edge,z+9,edge,z-1,glass if j else stone)
            strip(i,edge,z+8,edge+.5,z+8.84,cream)
        rod(pt(i,edge+.25,0),pt(i,edge+.25,21),.53,plaster,6)
        peak=5.6 if cricket and i%2==1 else 0
        rise=5.6 if cricket and (i+1)%2==1 else 0
        # Alternating ridge points on the tensioned fabric canopy.
        def canopy(j,h):return [pt(j,edge+1,21),pt(j,edge-9,23+h),pt(j,edge-19,24)]
        a,b=canopy(i,peak),canopy(i+1,rise)
        for k in (0,1):
            face([a[k],b[k],b[k+1],a[k+1]],white if cricket else steel)
        rod(a[0],a[2],.15,steel,6)
        if peak:rod(a[1],pt(i,edge-9,31),.11,steel,6)
    if cricket:
        box(0,0,.08,12,25,.03,'bb9d60')
        for s in sides:box(0,s*9,.12,4,.14,.04,white)
    else:
        for x in row(12,5.67):box(x,0,.14,5.68,105,.05,'64953d' if x<0 else '578b3a')
        for s in sides:
            box(34*s,0,.2,.18,105,.04,white)
            box(0,s*52.4,.2,68,.19,.04,white)
            for x in (-3.66,3.66):pole(x,s*52.4,.2,.088,2.44,white)
            box(0,s*52.4,2.64,7.48,.16,.1,white)
        box(0,0,.2,68,.18,.04,white)
    for j in (9,39,57,87):
        x,y,_=pt(j,edge+1,0)
        pole(x,y,0,.9,46,steel,12,.44)
        start=len(V)
        box(x,y,45,9,.41,6.6,iron)
        for a in row(9,.95):
            for k in range(7):box(x+a,y-.24,45.22+.88*k,.73,.28,.68,lamp)
        rotate_section(start,x,y,j*tau/N-pi/2)
    finish('Chepauk' if cricket else 'Nehru')
stadium(True)
stadium(False)

# Marina waterfront.
pole(0,0,0,11,11.6,plaster,48)
hall(0,7,20,16,2,5.56,plaster,cream,4.1)
for z in (.46,5.42,11.24):
    pole(0,0,z,11.45,.47,cream,48)
for j in range(-6,7):
    start=len(V)
    opening(0,-11.5,.91,2.93,4.03,white,glass)
    for a in (-.86,.86):opening(a,-11.51,6.32,1.46,3.81,white,ink)
    rail(0,-11.27,11.78,3.56,cream)
    for s in sides:box(s*.71,-11.34,1,.058,.05,3.62,plaster)
    rotate_section(start,0,0,j*pi/10)
pole(0,0,11.72,6.42,3.51,plaster,36)
pole(0,0,15.22,6.89,.44,white,36)
cap(0,0,15.65,6.36,1.03,plaster)
finish('IceHouse')

for i in range(6):pole(0,0,i*.19,8-i*.37,.19,stone,24)
box(0,0,1.14,5.66,5.66,2,stone)
mould(0,0,3,5.9,5.9,hi)
box(0,0,3.5,4.91,4.91,10.8,'b9a683',.71)
mould(0,0,14.3,4.51,4.51,stone)
box(0,0,14.78,4.95,4.95,1.31,umber,.11)
cap(0,0,16,.46,.51,gold)
for i in range(4):
    start=len(V)
    for z,year in [(5,'1939'),(10,'1914')]:
        y=-2.51+(z-5)*.29
        box(0,y,z,2.42,.43,3.31,stone)
        label('VICTORY',0,y-.23,z+2.14,.41,ink)
        label(year,0,y-.23,z+.51,.39,umber)
    rotate_section(start,0,0,pi*i/2)
finish('Victory')
for j in range(4):box(0,0,j*.27,5.4-j*.36,5.4-j*.36,.28,stone)
box(0,0,1,3.68,3.68,3.47,plaster)
box(0,-1.87,1.37,1.96,.14,2.57,ink)
mould(0,0,4.47,3.84,3.84,stone)
box(0,0,4.98,2.74,2.74,10.62,plaster,.41)
box(0,0,15.6,1.13,1.13,1.72,stone,.01)
finish('Obelisk')

def tomb():
    for j in range(3):box(0,0,.15*j,7-j,11-j,.16,slate)
    box(0,0,.47,3.36,6,.69,ink)
    box(0,0,1.16,3.49,6.18,.12,stone)
    pole(0,4,.51,.52,1.49,iron)
    pole(0,4,2,.44,.75,'f99936:4',9,.01)
tomb()
for s in sides:
    for t in sides:
        for i in range(18):
            def arch_pt(j):
                a=j*pi/36
                return (s*11*cos(a),t*15*cos(a),14.1*sin(a))
            rod(arch_pt(i),arch_pt(i+1),.68,white,10)
pole(0,0,14,.91,1.16,plaster,12,.05)
finish('Anna')
tomb()
for j in range(12):
    a=tau*j/12
    for k in range(10):
        def petal(i,sign):
            t=i/10
            r=6.4+7*t
            u=a+sign*.34*sin(pi*t)**.69
            return (r*cos(u),r*sin(u),.11+2.69*t*t)
        face([petal(k,-1),petal(k+1,-1),petal(k+1,1),petal(k,1)],'e5b398' if j%2 else cream)
finish('MGR')
tomb()
for s in sides:
    for j in range(10):
        def feather(k):
            t=k/20
            return (s*(3+16*t-4*t*t-j*.21),8-j*1.78-6.8*t,16*(1-(1-t)**3)-j*.21)
        for k in range(20):
            a=feather(k);b=feather(k+1)
            rod(a,b,.67-k*.023,white,8,.64-k*.023)
    for k in range(16):
        def neck(t):return (s*(4.1-3.92*t*t),-10+8*t,16*t)
        rod(neck(k/16),neck((k+1)/16),.61,cream,10)
finish('Amma')
tomb()
for j in range(16):
    start=len(V)
    box(0,-14,.22,.42,8,1.46,stone,.53)
    rotate_section(start,0,0,j*pi/15-pi/2)
for s in sides:
    for i in range(9):
        x=s*(7+i)
        box(x,3,.06,.42,14,1.98+i*.31,stone)
finish('Kalaignar')

# George Town.
hall(0,0,30,13,1,6.25,white,cream,5,roof)
box(0,-6,0,11,4,8,plaster)
rod((0,-7.8,8),(0,-8.13,8),4.13,white,32)
for a in (-4.71,-1.74,1.74,4.71):
    pole(a,-8.17,.29,.32,7.12,white,10)
    box(a,-8.24,7,.95,.91,.56,cream)
for a in (-3.31,3.31):box(a,-8.15,2,1.64,.15,3.4,ink)
mould(0,-6,7.46,11.25,4.5,cream)
box(0,-8.21,.22,2.42,.11,4.1,umber)
label('1712',0,-8.32,6.68,.38,ink)
pole(0,0,6.71,2.81,4.6,white,8)
cap(0,0,11.31,2.94,2.41,white,iron)
cross(0,0,14.14,1.46)
finish('Armenian')
for x,y,w,d in [(-20,0,15,53),(0,21,51,13),(19,9,14,27),(-6,-21,21,12)]:
    hall(x,y,w,d,2,5.71,terra,sand,4.83)
    rail(x,y-d/2-.56,5.74,w,cream)
    pavilion(x+w*.39,y-d*.38,11.92,2.61,brick,tile,cream)
finish('LawCollege')
hall(0,0,98,54,3,5.67,brick,cream,6.12)
box(0,-28,0,28,4,19,terra)
for x in row(5,5.2):
    opening(x,-30.43,.4,4.04,8,cream,glass)
    opening(x,-30.43,9.64,3.71,6.65,cream,ink)
box(0,-30.28,16.94,29,.86,1.77,cream)
label('MOORE MARKET COMPLEX',0,-30.78,17.84,1.1,brick)
finish('Moore')
def office(x,y,w,d,h):
    box(x,y,0,w,d,h,plaster)
    for j in range(4):
        start=len(V)
        span,depth=(w,d) if j%2==0 else (d,w)
        Y=y-depth/2
        for a in row(round(span/3.6),span/round(span/3.6)):
            box(x+a-1.47,Y,0,.29,.66,h,white)
            for k in range(6):
                box(x+a,Y-.04,k*3.5+1.05,1.81,.21,2.11,glass)
                box(x+a,Y-.18,k*3.5+3.15,2.56,.52,.13,stone)
        rotate_section(start,x,y,j*pi/2)
    mould(x,y,h,w,d,white)
office(-10,-28,36,22,22)
office(10,3,12,69,22)
for z in range(0,22,4):
    pole(9,-31,z,7,3.21,glass,32)
    pole(9,-31,z+3.21,7.19,.8,cream,32)
for a in (-26,4):
    box(a,-39,0,3.71,1.16,24,white)
    box(a,-39.65,2,.88,.24,21,glass)
box(-11,-40,0,10,3,5,stone)
box(-11,-41.6,0,4,.38,3.58,ink)
label('DARE HOUSE',-11,-41.78,4.44,.65,ink)
finish('Dare')
office(0,-30,72,16,22)
office(-29,7,14,59,22)
finish('Ezhilagam')


# The paired sanctuaries on Devaraja Mudali Street share a temple tank.
for s in sides:
    x=s*7.42
    shrine(x,10,10.1,4.59,'80a691' if s<0 else plaster)
    mandapa(x,0,11,12,stone)
    pole(x+2,-9,0,.13,11,gold)
    for z in (7.9,8.8,9.7,10.6):box(x+2,-9,z,1.36,.22,.21,umber)
    for t in sides:
        box(x+4.42*t,-17,0,5.76,8,5.5,plaster)
        for a in (-1.54,1.54):
            pole(x+4.42*t+a,-21.42,0,.38,5.47,stone,8)
    box(x,-17,5.4,14.7,9,1.32,stone,.88)
    for j in range(3):box(x,-17,6.72+j*.44,14-j,7.5-j,.21,[aqua[0],sand,peach[1]][j])
    cap(x,-17,7.8,3,1.54,plaster)
    for a in row(7,1.76):pole(x+a,-20.1,7.7,.24,.73,gold,8,.04)
    for k in range(3):box(x,-22.4+k*.41,k*.13,3.51,.51,.14,stone)
    if s<0:
        for a in (-2.02,2.02):
            box(x+a,-21.35,2.42,1.19,.2,1.62,ink)
            for t in (-.35,.35):box(x+a+t,-21.48,2.61,.16,.12,1.28,white)
            box(x+a,-21.48,2.56,.84,.11,.23,white)
            box(x+a,-21.48,2.94,.14,.12,.96,red)
finish('TwinTemples')

# Kilambakkam. Local north is the apron. The six radial piers, two side
# shelters and D-shaped hall have separate ground envelopes.
terminal_parts=[]
def terminal_part():
    terminal_parts.append(len(V))
terminal_part()
def terminal_ring(z,r):
    return [(r*cos(a*pi/40),r*.68*sin(a*pi/40),z) for a in range(41)]
for z in (0,5.71,11.42):
    loft(terminal_ring(z,82),terminal_ring(z+5.72,82),sky)
    loft(terminal_ring(z+4.37,83),terminal_ring(z+5.74,83),enamel)
    box(0,-27,z,164,54,5.71,ocean)
    box(0,-27,z+4.37,166,55,1.35,enamel)
    for x in row(39,4.25):box(x,-54.15,z,.29,.61,5.7,steel)
for x in row(19,8.8):
    pole(x,-56,0,.47,18.1,enamel)
    box(x,-48,17.14,8.82,25,.67,white)
for i in range(41):
    a=pi*i/40
    pole(82*cos(a),55.76*sin(a),0,.42,17.44,white)
for x in row(15,10.68):box(x,-14,17.27,9.89,56,.29,steel)
box(0,-56.51,12.44,122,1.24,3.56,'284474')
label('KALAIGNAR CENTENARY BUS TERMINUS',0,-57.19,14.18,3.1,white)
for x,y,angle in [(-31,114,78.2),(32,116,104),(92,88,128.7),(132,36,154.8),
                  (-90,86,50.9),(-131,35,25.8),(-147,-24,.4),(139,-25,-.3)]:
    terminal_part()
    start=len(V)
    side=abs(x)>135
    length=100 if side else 114
    width=8 if side else 14
    box(x,y,0,length,width*.78,.33,stone)
    box(x,y,5.1,length,width,.37,enamel)
    for t in sides:
        box(x,y+t*width/2,4.61,length,.22,.73,blue)
        for a in row(12,length/12.4):
            pole(x+a,y+t*2.01,.3,.27,4.9,steel)
            rod((x+a,y+t*2,3.4),(x+a,y+t*width*.45,5.19),.15,steel)
    for a in row(11,length/11.2):box(x+a,y,.33,2.8,.83,.59,slate)
    rotate_section(start,x,y,-math.radians(angle))
terminal_parts.append(len(V))
finish('Kilambakkam')

