"""Blender components for the Chennai street scene. +Y is forward for vehicles."""
def build_components():
    wood='713e26';chrome='bbbcb4:11';slate='363536';ivory='ded7bd'
    cloth=['d45935','bf313e','178886','7088ac','e0ae38','daa1a3','6a4b85','436848']
    def lathe(x,y,z,profile,c,sides=10):
        rows=[[(x+r*cos(tau*j/sides),y+r*sin(tau*j/sides),z+h) for j in range(sides)] for h,r in profile]
        for a,b in zip(rows,rows[1:]):loft(a,b,c,False)
        face(rows[-1],c)
    def planter(x,y,z):
        lathe(x,y,z,[(0,.092),(.21,.133),(.24,.14)],'a95034')
        for i in range(14):
            a=i*2.4;d=.12+i*.009
            p=Vector((x,y,z+.21));q=p+Vector((cos(a)*d,sin(a)*d,.17+.15*sin(i*5)))
            tip=q+Vector((cos(a)*.066,sin(a)*.066,-.09))
            off=Vector((-sin(a),cos(a),0))*.041
            face([p,q-off,tip,q+off],['486329','446638','769536'][i%3])
    # Six shop fit-outs, two layouts per trade. Units are 5 m wide.
    for shop in range(12):
        trade=shop%6
        side=1 if shop<6 else -1
        box(0,-.038,.02,4.95,.05,2.65,['5b4132','433628','413127','335359','44232a','47332a'][trade])
        box(0,-.285,2.58,4.96,.54,.12,ivory)
        for x in (-1.52,1.52):
            rod((x-.59,-.39,2.49),(x+.59,-.39,2.49),.034,'ffe5b3:4',8)
        for i in (-1,1):
            box(i*2.42,-.27,.02,.112,.5,2.54,wood)
            box(i*2.34,-.46,.02,.091,.11,2.58,chrome)
        door=side*1.68
        box(door,-.074,.12,1.12,.036,2.2,ink)
        for d in (-.58,.58):box(door+d,-.26,.09,.084,.34,2.23,chrome)
        box(door,-.29,2.28,1.22,.4,.12,wood)
        for z in (.11,.19):box(door,-.31,z,1.06,.49,.073,'8a8077')
        if trade in (3,4,5):
            box(door,-.14,.23,1.04,.07,1.99,glass)
            box(door+.36,-.21,1,.037,.068,.42,chrome)
        ax=-side*.68
        for post in (-1.55,0,1.55):box(ax+post,-.2,.18,.047,.3,2.17,wood)
        for j in range(4):
            z=.89+j*.36
            box(ax,-.203,z,3.16,.274,.053,ivory)
            for k in range(12):
                x=ax+(k-5.5)*.25
                c=rng.choice(cloth)
                if trade in (0,5):
                    lathe(x,-.2,z+.035,[(0,.087),(.16,.096),(.183,.071)],rng.choice([chrome,'a36c39:11','886342:11','cdc1a3:11']),10)
                    pole(x,-.2,z+.098,.098,.039,ivory,10)
                    pole(x,-.2,z+.224,.082,.033,ivory,8)
                elif trade==4:
                    for l in range(3):box(x,-.24,z+.04+.083*l,.234,.28,.069,rng.choice(cloth))
                else:
                    h=rng.uniform(.16,.28)
                    if trade==3 and (k+2*j+shop)%4==0:
                        lathe(x,-.238,z+.035,[(0,.076),(.128,.079),(.149,.046)],'76452c',9)
                        pole(x,-.238,z+.088,.081,.043,ivory,9)
                        pole(x,-.238,z+.186,.053,.047,c,9)
                    else:
                        h*=.8+.16*sin(j+k)
                        box(x,-.215,z+.031,.209,.209,h,rng.choice([ivory,white,'cadacf','bbd5df']) if trade==3 else c)
                        box(x,-.325,z+.055,.204,.019,h*.23,c if trade==3 else ivory)
                        box(x-.055,-.326,z+.051+h*.39,.072,.014,.018,ink)
                        box(x+.031,-.326,z+.051+h*.39,.058,.014,.011,wood)
        if trade==2:
            for j in range(2):
                for k in range(4):
                    x=ax+(k-1.5)*.78;z=.12+.47*j
                    box(x,-.319,z,.76,.47,.27,'355846' if j else wood)
                    for n in range(3):box(x,-.565,z+.02+n*.095,.74,.027,.046,'90663f')
                    for l in range(8):
                        px=x+(l%4-1.5)*.164;py=-.458+(l//4)*.155
                        lathe(px,py,z+.34,[(0,.043),(.053,.079),(.1,.065),(.135,.022)],['e29b21','a9bf45','dc4520','f3c14b'][(j+k)%4],7)
        else:
            box(ax,-.41,.07,3.23,.283,.736,[wood,'265554',wood,'e3e1cd','892542','925322'][trade])
            box(ax,-.415,.81,3.29,.324,.066,chrome)
            for j in range(3):box(ax+(j-1)*1.053,-.56,.18,1.009,.026,.521,slate if trade in (0,5) else wood)
            if trade==0:
                for i in range(3):
                    x=ax+(i-1)*.61
                    lathe(x,-.407,.89,[(0,.137),(.38,.153),(.42,.162),(.46,.052)],'cc883c:11' if i==1 else chrome,16)
                    pole(x,-.407,1.35,.031,.06,black,8)
                    box(x,-.548,.979,.031,.113,.046,iron)
            elif trade==5:
                for j in range(2):
                    box(ax,-.412,.89+j*.17,2.68,.31,.04,ivory)
                    for n in range(13):lathe(ax-1.2+.2*n,-.416,.93+j*.17,[(0,.08),(.04,.098),(.095,.031)],'c68540',7)
            elif trade==1:
                for j in range(5):
                    for k in range(6):
                        x=side*(.39-j*.17)
                        box(x,-.431,2.31-k*.18,.144,.076,.167,cloth[(j+k//3)%8],.9)
            else:
                box(ax+.7,-.435,.91,.43,.115,.31,ink)
                box(ax+.7,-.5,.96,.382,.019,.23,glass)
        if shop>=6:planter(-side*2.167,-.374,.88)
        finish('Shop'+str(shop))
    for part in range(12):
        frame=[ivory,wood,'4b514d','a99d88','723522','52716b'][part%6]
        count=1 if part%3==0 else 2
        for j in range(count):
            x=(j-(count-1)*.5)*2.11
            w=1.29 if count==1 else .71+part%3*.054
            bottom=.22 if part in (3,7,10) else .87
            top=2.56
            box(x,-.057,bottom,2*w,.101,top-bottom,glass)
            for d in (-1,0,1):box(x+w*d,-.159,bottom,.069,.16,top-bottom,frame)
            for z in (bottom,top,top-.34):box(x,-.15,z,w*2+.13,.14,.083,frame)
            if part%4==0:
                for d in (-1,1):
                    for b in range(11):box(x+w*.5*d,-.183,bottom+.09+b*.114,w-.064,.047,.092,wood)
            else:
                for b in range(9):box(x+w*(b/5-.8),-.242,bottom,.018,.02,top-bottom,iron)
                for b in range(4):box(x,-.246,bottom+.18+.394*b,w*2,.023,.023,iron)
            box(x,-.223,bottom-.083,2*w+.32,.435,.094,ivory)
            if part%4==2:arch(x,-.29,top-.11,w,.02,frame,ink,.14,.46)
            else:
                box(x,-.283,top+.127,2*w+.37,.558,.097,ivory)
                for d in (-1,1):rod((x+d*w,-.1,top-.19),(x+d*w,-.495,top+.13),.029,iron,5)
            if part%3==1:planter(x-.31,-.308,bottom+.018)
        if part%3==0:
            for s in (-1,1):
                pole(s*1.89,-.284,.08,.138,3.17,ivory,10)
                for h in (.18,.41,2.87,3.05):box(s*1.89,-.284,h,.369,.369,.14,frame)
        if part%4==3:
            for j in range(5):box(1.88+.115*j,-.19,.26,.054,.3,2.78,wood)
        finish('Home'+str(part))
    # Cars with shaped body sections, inset glass, pillars, grille and hubs.
    def wheels(x,y,r):
        for s in (-1,1):
            for w,d,c in [(r,0,'19191c'),(r*.733,.016,'2d2e30'),(r*.618,.025,chrome),(r*.511,.029,ink),(r*.23,.042,steel)]:
                rod((s*(x-.17),y,r),(s*(x+d),y,r),w,c,24)
            for j in range(8):
                a=tau*j/8
                rod((s*(x+.038),y,r),(s*(x+.038),y+r*.563*cos(a),r+r*.563*sin(a)),.019,chrome,6)
    # The saloon takes the steerable wheels from the Unity rig. Other cars are
    # single meshes with their own tyres and alloys for dense ambient traffic.
    for model,L,w,h,tail,screen,axle,r in [
            ('Hatch',1.91,.853,1.48,-1.64,1.13,1.24,.303),
            ('Taxi',2.19,.88,1.49,-1.54,1.15,1.39,.318),
            ('SUV',2.248,.944,1.74,-1.96,1.07,1.46,.358),
            ('Estate',2.19,.894,1.56,-1.96,1.19,1.39,.325),
            ('Compact',1.72,.79,1.53,-1.48,1.09,1.09,.285),
            ('Saloon',2.236,.929,1.418,-1.79,1.22,1.43,.335)]:
        body='ffce66:5'
        suv=model=='SUV'
        sport=model=='Saloon'
        small=model=='Compact'
        boot=model in ('Saloon','Taxi')
        sill=1.063 if suv else .908 if sport else .96
        arch_radius=r+.042
        def tube(points,radius,material):
            for a,b in zip(points,points[1:]):rod(a,b,radius,material,7)
        def section(y):
            tip=max(0,(abs(y)-L+.43)/.43)
            flared=math.exp(-((abs(y)-axle)/.39)**2)
            width=w-.172*tip**2+.036*flared
            bonnet=max(0,(y-screen)/(L-screen))
            z=sill-.058-(.09 if suv else .156)*bonnet**2-.064*tip**2+.05*flared
            t=abs(y)-axle
            low=r+math.sqrt(max(0,arch_radius**2-t*t)) if abs(t)<=arch_radius+.00001 else (.234 if suv else .16)+.052*tip
            # Tucked rocker, convex door, sharp shoulder and two raised bonnet creases.
            return [(x,y,k) for x,k in [(width-.052,low),(width-.008,low+.029),
                    (width+.005,low*.7+z*.3),(width-.009,low*.21+z*.79),
                    (width+.006,z-.028),(width-.017,z),(width-.088,z+.052),
                    (.75*width,z+.083),(.61*width,z+.069),(0,z+.1)]]
        positions=[-L,-L+.07,-L+.18,-L+.3,L-.3,L-.18,L-.07,L,0,screen,-.45,tail,.52,-.8]
        for sign in (-1,1):
            cy=sign*axle
            positions.extend(cy+arch_radius*cos(i*pi/16) for i in range(17))
            positions.extend((cy-arch_radius-.04,cy+arch_radius+.04))
            if model!='Saloon':wheels(w+.003,cy,r)
        positions=sorted(set(positions))
        for sign in (-1,1):
            def side(y):return [(x*sign,v,z) for x,v,z in section(y)]
            for a,b in zip(positions,positions[1:]):
                p,q=side(a),side(b)
                for i in range(len(p)-1):
                    row=[p[i],q[i],q[i+1],p[i+1]]
                    face(row if sign>0 else row[::-1],ink if suv and i==0 else body)
                if abs(abs((a+b)/2)-axle)<arch_radius+.04:
                    rod(p[1],q[1],.026 if suv else .015,black if suv else body,6)
                    face([p[0],q[0],(sign*(w-.22),b,q[0][2]),(sign*(w-.22),a,p[0][2])],black)
            cap=section(sign*L)
            ring=cap+[(-x,y,z) for x,y,z in cap[-2::-1]]
            face(ring if sign<0 else ring[::-1],body)
        box(0,0,.186,2*w-.43,2*L-.1,.26,ink)
        # Tumblehome and roof crown. All window trims follow the same cross
        # sections as the glazing so the pillars stay flush on sloping ends.
        def profile(z,front,back,width):
            pts=[]
            for i,j,theta in [(1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,pi*1.5)]:
                for k in range(7):
                    a=theta+k*pi/12
                    pts.append((i*(width-.292)+.292*cos(a),(front-.37 if j==1 else back+.37)+.37*sin(a),z))
            return pts
        retreat=.73 if sport else .54 if boot else .19 if suv else .28
        crown=.35 if suv else .16 if sport else .233
        layers=[(sill-.067,screen+.06,tail-.075,w-.018,body),
                (sill+.012,screen,tail,w-.044,body),
                (sill+.043,screen-.035,tail+.023,w-.05,black),
                (h-.213,crown+.144,tail+retreat*.79,w-.133,glass),
                (h-.131,crown,tail+retreat,w-.171,glass),
                (h-.103,crown-.039,tail+retreat+.026,w-.19,black),
                (h-.054,crown-.145,tail+retreat+.113,w-.23,body),
                (h-.015,crown-.305,tail+retreat+.249,w-.316,body)]
        rings=[profile(*layer[:4]) for layer in layers]
        for a,b,layer in zip(rings,rings[1:],layers[1:]):loft(a,b,layer[4],False)
        face(rings[-1],body)
        for s in (-1,1):
            for i in (1,2,3,4):
                a,b=rings[i:i+2]
                # Side pillars are swept patches over the rounded glass corners.
                for j in ([0,1,25,26] if s==1 else [11,12,14,15]):
                    def outer(p):return (p[0]+s*.008,p[1],p[2])
                    face([outer(a[j]),outer(a[(j+1)%28]),outer(b[(j+1)%28]),outer(b[j])],body)
            for y,slant in [(-.23,-.089)]+([(tail+.62,.114)] if suv or model=='Estate' else []):
                tube([(s*(width+.003),y+slant*(k-1)/4,z) for k,(z,_,_,width,_) in enumerate(layers) if 1<=k<=5],.042,black)
            tube([(s*(w-.041),tail+.36,sill+.01),(s*(w-.041),screen-.36,sill+.01)],.015,chrome)
            for y in (-.206,max(tail+.51,-axle+.35)):
                rod((s*(w+.016),y,sill-.155),(s*(w+.017),y+.174,sill-.16),.019,chrome)
            for y in (-.216,axle-r-.116):
                tube([(s*(w+.008),y,.25),(s*(w+.013),y,.49),(s*w,y+.028,sill-.154),(s*(w+.006),y+.028,sill-.085)],.005,iron)
            rod((s*(w-.044),.686,sill+.051),(s*(w+.14),.59,sill+.101),.032,ink,7)
            rod((s*(w+.054),.597,sill+.11),(s*(w+.209),.597,sill+.113),.078,body,12,.059)
            rod((s*(w+.127),.568,sill+.113),(s*(w+.127),.518,sill+.113),.056,chrome,12)
            rod((s*(w-.017),-axle+r+.085,.224),(s*(w-.017),axle-r-.085,.224),.043,ink if suv else body,7)
            if suv or model=='Estate':
                tube([(s*.55,tail+.29,h-.092),(s*.55,tail+.49,h+.039),(s*.55,-.076,h+.039),(s*.55,.112,h-.076)],.029,chrome)
            if not boot:
                rod((s*(w-.236),tail+retreat+.058,h-.082),(0,tail+retreat-.104,h-.052),.048,black)
            # Wrap the lamp pods around each front wing and rear quarter.
            for j in (-1,1):
                light=lamp if j>0 else 'd52022:7'
                z=sill-(.323 if j>0 else .19)
                edge=w-.178
                if small and j>0:
                    for radius,offset,col in [(.128,.005,ink),(.104,.043,chrome),(.078,.057,lamp)]:
                        rod((s*.459,L,z-.042),(s*.459,L+offset,z-.042),radius,col,20)
                    continue
                inner=.426 if suv else .336 if j>0 else .299
                a=(s*inner,j*(L+.021),z-.037)
                b=(s*edge,j*(L+.018),z)
                c=(s*(w-.013),j*(L-.229),z+.081)
                tube([a,b,c],.076 if suv else .066,black)
                tube([(x+s*.023,y+j*.071,k+.026) for x,y,k in [a,b,c]],.019 if sport else .026,light)
                if j>0:
                    for x in (inner+.073,inner+.176):
                        rod((s*x,L+.067,z-.035),(s*x,L+.111,z-.035),.038,lamp,12)
                else:
                    tube([a,(a[0],a[1]-.061,a[2]-.044),(b[0],b[1]-.061,b[2]-.034)],.019,light)
                    if model in ('Hatch','Estate'):
                        tube([c,(s*(w-.133),tail+.012,sill+.108),(s*(w-.191),tail+retreat,h-.191)],.045,light)
            # Corner air scoops with inset fog lamps, and a rolled exhaust tip.
            if not small:
                box(s*(w-.317),L+.061,.304,.173,.04,.156,black,.78)
                rod((s*(w-.317),L+.08,.366),(s*(w-.317),L+.092,.366),.041,chrome,12)
            if s==1 or sport:
                rod((s*.53,-L+.1,.229),(s*.53,-L-.074,.229),.062,chrome,14)
                rod((s*.53,-L-.075,.229),(s*.53,-L-.078,.229),.049,black,14)
        # Lower valance, intake and trimmed grille differ by body style.
        for j in (-1,1):
            # Bumper corners sweep back into the wheel arches. A narrow
            # shoulder above the rear valance carries two flush reflectors.
            def bumper(z,extent,reach):
                return [(extent*math.copysign(abs(cos(a))**.49,cos(a)),
                         j*(L-.234)+reach*math.copysign(abs(sin(a))**.57,sin(a)),z)
                        for a in [tau*k/32 for k in range(32)]]
            rings=[bumper(z,w-trim,reach) for z,trim,reach in [
                (.169,.176,.217),(.217,.091,.28),(.281,.058,.305),
                (.345,.046,.319),(.409 if j>0 else .468,.07,.289),(.424 if j>0 else .488,.12,.234)]]
            for index,(a,b) in enumerate(zip(rings,rings[1:])):
                loft(a,b,black if index<(2 if suv or j<0 else 1) else body,False)
            if j<0:
                for s in (-1,1):
                    rod((s*.49,-L-.059,.392),(s*(w-.214),-L-.009,.392),.021,'a21619:7')
            y=L+(.112 if j>0 else .061)
            z=.306 if j>0 else .521
            box(0,j*(y-.031),z-.013,.52,.063,.143,ink)
            box(0,j*y,z,.484,.016,.117,'ffc536' if model=='Taxi' else ivory)
            for k in range(8):box((k-3.5)*.052,j*(y+.012),z+.027,.017,.009,.057,iron)
        width=.847 if suv else .514 if small else .685
        box(0,L+.013,.422,width,.042,sill-.71,black,1.04 if sport else .91)
        if suv:
            for j in range(-4,5):box(j*.083,L+.041,.456,.022,.022,.259,steel)
        else:
            for i in range(3):box(0,L+.041,.463+.058*i,width-.056-.011*i,.024,.014,steel)
        for j,z in [(1,sill-.395),(-1,sill-.205)]:
            rod((0,j*(L+.048),z),(0,j*(L+.087),z),.061,chrome,16)
            rod((0,j*(L+.087),z),(0,j*(L+.091),z),.039,ink,16)
        if sport or suv:box(0,-L-.041,sill-.17,1.15,.021,.017,'a91824:7')
        box(0,tail+retreat-.095,h-.134,.397,.042,.032,'cc1818:7')
        if model=='Taxi':
            box(0,-.18,h-.02,.399,.211,.147,'ffbf22',.74)
            for s in (-1,1):box(s*(w+.016),0,.705,.011,2.28,.047,'dea325')
        finish(model)
    # Rounded canvas auto with open sides, seats, meter, chrome rails and fenders.
    yellow='f5ab11:10'
    def oval(z,x,y,lon):
        return [(x*math.copysign(abs(cos(a))**.61,cos(a)),y+lon*math.copysign(abs(sin(a))**.61,sin(a)),z) for a in [tau*i/28 for i in range(28)]]
    for layers,c in [([(.29,.64,-.11,1.08),(.49,.736,-.11,1.117),(.614,.734,-.11,1.12)],yellow),
                    ([(1.574,.76,-.078,1.28),(1.778,.723,-.083,1.229),(1.88,.651,-.091,1.117),(1.925,.44,-.12,.91)],black),
                    ([(.578,.619,.833,.462),(.997,.676,.781,.505),(1.122,.647,.795,.452)],yellow)]:
        for a,b in zip(layers,layers[1:]):loft(oval(*a),oval(*b),c)
    # Rolled tail and fabric rear curtain taper into the canopy.
    for a,b,c in [((.51,.702,-1,.214),(.853,.743,-1,.239),yellow),
                  ((.853,.743,-1,.239),(1.142,.729,-1,.216),yellow),
                  ((1.142,.729,-1,.216),(1.72,.663,-1,.204),black)]:
        loft(oval(*a),oval(*b),c,False)
    box(0,-1.224,1.277,.947,.035,.322,glass)
    box(0,-.72,.61,1.12,.41,.191,slate)
    box(0,-.909,.755,1.13,.126,.418,slate)
    box(0,.237,.611,.526,.389,.26,ink)
    box(0,.031,.817,.509,.135,.397,black)
    for s in (-1,1):
        face([(0,1.257,1.08),(s*.599,1.048,1.08),(s*.543,.942,1.673),(0,1.13,1.673)],glass)
        for y in (-.87,.011,.961):rod((s*.664,y,.574),(s*.607,y-.022,1.686),.033,chrome,8)
        rod((s*.66,1.047,1.109),(s*.547,.895,1.723),.058,yellow)
        rod((s*.645,1.027,1.178),(s*.842,1.035,1.366),.018,steel,6)
        box(s*.849,1.027,1.324,.093,.067,.162,ink)
        box(s*.68,-.116,.432,.127,1.48,.068,steel)
        rod((s*.579,1.182,.938),(s*.59,1.218,.938),.059,'ed7b19:4',12)
    # Curved front fender, sprung fork, rear wheel guards and bright trim.
    for y,r,x,width in [(1.025,.269,0,.121),(-.729,.262,-.664,.136),(-.729,.262,.664,.136)]:
        for i in range(14):
            def arch_pt(j,s):
                a=.13*pi+.74*pi*j/14
                return (x+width*s,y+(r+.047)*cos(a),r+(r+.047)*sin(a))
            face([arch_pt(i,1),arch_pt(i+1,1),arch_pt(i+1,-1),arch_pt(i,-1)],yellow)
            for s in (-1,1):
                rod(arch_pt(i,s),arch_pt(i+1,s),.013,chrome,6)
        if x==0:
            for s in (-1,1):rod((s*.107,y,r),(s*.107,.936,.754),.027,steel,8)
    wheels(.753,-.729,.262)
    wheels(.094,1.025,.269)
    rod((0,1.245,.86),(0,1.33,.86),.142,chrome,16)
    rod((0,1.32,.86),(0,1.36,.86),.108,lamp,16)
    for j in range(5):box(0,-1.244,.68+.062*j,.531,.038,.021,ink)
    for s in (-1,1):
        box(s*.538,-1.187,.694,.108,.067,.22,'b5110a:7')
        box(s*.538,-1.196,.91,.108,.039,.069,'ff9e30:4')
    box(0,-1.246,.54,.307,.03,.103,'ffc73b')
    # Khaki-clad driver, hands reaching the handlebar.
    box(0,.281,.857,.41,.248,.474,'a37e4d',.84)
    lathe(0,.269,1.27,[(0,.078),(.086,.124),(.219,.108)],'874a31')
    lathe(0,.259,1.442,[(0,.12),(.087,.084),(.101,.024)],black)
    rod((-.341,.726,1.041),(.341,.726,1.041),.024,black)
    for s in (-1,1):
        rod((s*.171,.27,1.26),(s*.23,.43,1.032),.069,'a37e4d')
        rod((s*.23,.43,1.032),(s*.286,.728,1.05),.041,'874a31')
    finish('Auto')
    # Commuter scooter. Model each wheel, fork, mudguard and seated rider.
    def shell(rows,c,sides=16):
        def oval(row):
            x,y,z,w,d=row
            return [(x+w*cos(a*tau/sides),y+d*sin(a*tau/sides),z) for a in range(sides)]
        for a,b in zip(rows,rows[1:]):loft(oval(a),oval(b),c,False)
        face(oval(rows[-1]),c)
    scooter='915e44:5'
    for y in (-.611,.611):
        wheels(.074,y,.232)
        for s in (-1,1):
            rod((s*.091,y,.23),(s*.087,y-.124,.548),.029,chrome,9)
        for i in range(10):
            a=.07*pi+i*.086*pi;b=a+.087*pi
            def pt(t,s):return (s*.102,y+.27*cos(t),.236+.27*sin(t))
            face([pt(a,-1),pt(a,1),pt(b,1),pt(b,-1)],scooter)
    box(0,0,.179,.415,.898,.078,black)
    shell([(0,-.367,.276,.142,.34),(0,-.39,.504,.243,.458),(0,-.363,.658,.237,.44),(0,-.338,.695,.191,.417)],scooter)
    shell([(0,-.331,.679,.212,.438),(0,-.318,.744,.199,.423),(0,-.319,.773,.164,.38)],ink)
    shell([(0,.376,.247,.142,.148),(0,.512,.496,.198,.144),(0,.44,.73,.216,.154),(0,.371,.925,.136,.089)],scooter)
    rod((0,.44,.622),(0,.346,1.061),.063,iron)
    rod((-.381,.361,1.052),(.381,.361,1.052),.026,ink)
    rod((0,.36,1.058),(0,.485,1.058),.109,chrome,18,.098)
    rod((0,.485,1.058),(0,.493,1.058),.091,lamp,16)
    box(0,-.84,.575,.254,.038,.083,'d92916:7')
    box(0,-.823,.449,.223,.039,.108,white)
    rod((.226,-.329,.18),(.253,-.807,.254),.067,chrome,11)
    skin='8a5236';jean='263847';cotton='c5dbe5'
    for s in (-1,1):
        rod((s*.218,.36,1.049),(s*.343,.419,1.229),.009,steel,6)
        rod((s*.343,.419,1.229),(s*.343,.442,1.229),.046,ink,12)
        rod((s*.119,-.187,.824),(s*.171,.181,.638),.114,jean,12,.087)
        rod((s*.171,.181,.638),(s*.144,.109,.327),.089,jean,12,.061)
        shell([(s*.14,.175,.249,.067,.137),(s*.14,.172,.304,.068,.141),(s*.14,.136,.349,.053,.098)],black)
        rod((s*.17,-.095,1.229),(s*.243,.033,1.013),.077,cotton,10,.061)
        rod((s*.243,.033,1.013),(s*.304,.351,1.061),.056,skin,10,.039)
        rod((s*.304,.341,1.057),(s*.304,.391,1.035),.049,skin)
    shell([(0,-.16,.748,.185,.146),(0,-.161,.897,.211,.14),(0,-.11,1.176,.236,.153),(0,-.09,1.286,.192,.12),(0,-.085,1.324,.092,.091)],cotton)
    pole(0,-.085,1.294,.064,.118,skin)
    shell([(0,-.066,1.352,.117,.121),(0,-.068,1.454,.143,.169),(0,-.078,1.558,.136,.149),(0,-.082,1.621,.102,.122),(0,-.082,1.651,.03,.037)],'25292b:10')
    shell([(0,.041,1.384,.092,.067),(0,.037,1.483,.137,.077),(0,.036,1.538,.121,.069)],glass)
    finish('Scooter')
build_components()
