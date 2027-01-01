"""Chennai road cars. Metres, +Y forward, Z up. See docs/Chennai-vehicles.md.

A full flank runs between recessed wheel openings. The t-coordinate continues over
the bonnet and around the bumpers, so the lamp lenses wrap the actual bodywork.
No image planes, external car assets or run-time body mesh edits are required.
"""
from math import cos, sin, pi, tau, sqrt, exp

paint = 'd62d28:5'
black = '0e131a:10'
rubber = '181b1d:17'
carbon = '242932:10'
bright = 'b2b9bf:11'
metal = '5d646b:11'
glass = '1c3343:6'
lamp = 'e1f6ff:4'
brake = 'fa111e:7'
lens = '800919:10'

# length, width, height, wheelbase, tyre radius, sill, beltline.
# Cabin stations are the C pillar, rear glass header, front header and A pillar.
DESIGNS = {
    'ApexGT':  (4.68, 1.98, 1.295, 2.805, .354, .112, .824, -1.89, -.98, -.095, .811),
    'Saloon':  (4.58, 1.83, 1.441, 2.86,  .335, .147, .892, -1.70, -.96, .195, 1.044),
    'Hatch':   (3.86, 1.735,1.520, 2.45,  .305, .163, .928, -1.73,-1.37, .276, 1.037),
    'Taxi':    (3.995,1.735,1.525, 2.45,  .306, .163, .930, -1.56, -.95, .274, 1.057),
    'SUV':     (4.33, 1.79, 1.620, 2.61,  .337, .192, 1.03, -1.94,-1.62, .304, 1.073),
    'Estate':  (4.52, 1.83, 1.468, 2.686, .324, .152, .913, -2.03,-1.63, .242, 1.146),
    'Compact': (3.53, 1.49, 1.520, 2.38,  .282, .159, .903, -1.59,-1.32, .266, 1.028),
}


def steps(a, b, n):
    return [a+(b-a)*i/n for i in range(n+1)]


def clamp(x):
    return min(max(x, 0.), 1.)


def bell(x):
    return exp(-x*x)


def interpolate(points, x):
    for (a, h), (b, k) in zip(points, points[1:]):
        if x <= b:
            return h + (k-h)*clamp((x-a)/(b-a))
    return points[-1][1]


def build_fleet(face, rod, box, finish, displays=None, fascia=None):
    def panel(a, b, mat, direction):
        for i in range(1, len(a)):
            row = [a[i-1], a[i], b[i], b[i-1]]
            face(row if direction > 0 else row[::-1], mat)

    def wheel(s, x, y, z, radius, half, detailed, design=''):
        count = 48 if detailed else 20
        spokes={'Show-Audi':7, 'Show-MINI':9, 'Show-Skoda':8, 'Show-Maruti Suzuki':6,
                'Show-Mercedes-Benz':10, 'Show-Nissan':6}.get(design,5)
        split=spokes<7
        finish_colour=carbon if design in ('Show-MINI','Show-Tata') else bright
        def point(distance, scale, angle):
            return (s*(x+distance*half), y+radius*scale*cos(angle), z+radius*scale*sin(angle))
        def ring(distance, scale):
            return [point(distance, scale, a) for a in steps(0, tau, count)]

        # Rounded tyre shoulders, machined outer lip, rotor and hollow hub.
        profile = [(-1, .67, rubber), (-.98,.904,rubber), (-.81,.986,rubber)]
        if detailed:
            for groove in (-.51,-.18,.18,.51):
                profile.extend([(groove-.035,1,rubber),(groove,.975,black),(groove+.035,1,rubber)])
        profile += [(.81,.986,rubber),(.99,.921,rubber),(1.025,.843,rubber),
                    (.992,.759,rubber),(1.014,.747,metal),(1.045,.719,bright),
                    (1.017,.69,bright),(.805,.674,carbon),(.798,.574,black),
                    (.819,.554,metal),(.819,.251,metal),(.995,.205,carbon),
                    (1.03,.186,bright),(1.03,.121,metal),(1.05,.105,bright)]
        for (u, v, _), (m, n, mat) in zip(profile, profile[1:]):
            panel(ring(u,v),ring(m,n),mat,s)
        face(ring(-1,.67)[:-1][::-s],rubber)
        face(ring(1.05,.105)[:-1][::s],carbon)
        for i in range(spokes):
            a = tau*i/spokes
            if detailed:
                rod(point(1.01,.155,a),point(1.07,.155,a),.011,black,8)
                for j in range(6):
                    h = a+j*.19
                    p = point(.822,.492,h)
                    rod(p,point(.826,.492,h),.004,rubber,5)
            for branch in ((-1,1) if split else (1,)):
                def spoke(depth):
                    return [point(d+depth,r,a+angle*branch) for d,r,angle in (
                        (1.06,.174,-.12),(1.013,.4,.066),(1.035,.70,.122),
                        (1.035,.707,.21),(1.01,.413,.194),(1.06,.17,.228))]
                top, base = spoke(0), spoke(-.149)
                face(top[::s*branch],finish_colour)
                panel(top+[top[0]],base+[base[0]],metal,-s*branch)
                if design in ('Show-Tata','Show-Nissan','Show-Hyundai'):
                    rod(point(1.036,.36,a+branch*.124),point(1.051,.692,a+branch*.163),
                        .014 if design!='Show-Nissan' else .009,bright,5)
        if detailed:
            for ha,hb in zip(steps(-.5,.5,5),steps(-.3,.7,5)):
                face([point(.91,r,t) for r,t in ((.41,ha),(.608,ha),(.608,hb),(.41,hb))][::s],
                     'd33419:10')

    for s, suffix in (() if displays else ((-1,'L'), (1,'R'))):
        wheel(s,0,0,0,.354,.138,True)
        finish('Alloy'+suffix)

    for name, spec in (displays or DESIGNS).items():
        length,width,height,span,r,sill,belt,tail,rear,front,screen = spec
        L, w, axle = length*.5, width*.5, span*.5
        gt, sport = name=='ApexGT', name in ('ApexGT','Saloon')
        suv, mini, cab = name in ('SUV','Show-Tata','Show-Nissan'), name=='Compact', name=='Taxi'
        wagon = name in ('SUV','Estate')
        cooper = name=='Show-MINI'
        hatch = name in ('Hatch','Compact','Show-Maruti Suzuki','Show-Hyundai') or wagon or cooper or suv
        bmw, audi, slavia = name=='Show-BMW', name=='Show-Audi', name=='Show-Skoda'
        arch = r+(.055 if suv else .043)
        reach = L-axle-arch
        sweep = min(.285,.635*reach)
        # Full quarters and a narrower waist. The GT's short cabin sits aft.
        def flare(y):
            return bell((abs(y)-axle)/(.45 if gt else .51))
        def beam(y):
            waist = (.078 if gt else .052 if bmw else .022 if audi else .034)*(1-flare(y))
            return w-waist-.091*clamp((abs(y)-axle)/(L-axle))**4
        def shoulder(y):
            hood = clamp((y-screen)/(L-screen))
            return (belt+(.078 if gt else .066 if bmw else .023 if audi else .04)*flare(y)-.026*y
                    -(.114 if suv else .15)*hood**2
                    +.024*clamp((-y-axle)/(L-axle))**5)
        def centre(y):
            return belt+.055-.025*y-(.178 if gt else .213)*clamp((y-screen)/(L-screen))**2
        def plan(y,t):
            corner = clamp((abs(y)-axle-arch)/reach)
            return y-(1 if y>0 else -1)*sweep*corner**1.22*(.56*t*t+.44*t**6)
        def deck(y,t):
            # Slightly hollow valleys between the bonnet ribs and wing crowns.
            top = centre(y)+(shoulder(y)-centre(y))*t**1.9
            top += .026*bell((t-.875)/.16)-.014*t**14
            top += (.017*bell((t-.55)/.095)-.007*bell((t-.639)/.05))*clamp(y-screen+.5)
            return top if t<1 else shoulder(y)
        def floor(y):
            d = abs(abs(y)-axle)
            if d <= arch+.00001:
                return r+sqrt(max(0,arch*arch-d*d))
            return sill+(r-sill)*clamp(1-(d-arch)/.029)+.03*clamp((abs(y)-axle-arch)/reach)
        # Horizontal sweeps of the bumper and the door undercut.
        sculpt = [(0,-.055),(.067,-.035),(.128,-.025),(.156,-.023),
                  (.254,-.037),(.48,-.026),(.695,-.006),(.814,-.005),
                  (.866,.006),(.946,.001),(1,-.013)]
        bumper = [(0,-.103),(.067,-.037),(.128,-.021),(.156,-.015),
                  (.254,-.022),(.48,0),(.695,-.013),(.814,-.012),
                  (.866,-.004),(.946,-.011),(1,-.031)]
        levels = [v for v,_ in sculpt]
        def ridge(y,v):
            blend = clamp((abs(y)-axle-arch)/reach)
            arc = clamp((floor(y)-sill-.04)/(r-sill-.04))
            return (interpolate(sculpt,v)*(1-arc)-.013*v*arc,
                    interpolate(bumper,v)*blend*(1 if y>0 else -1))
        def side(y,v,offset=0):
            dx,dy = ridge(y,v)
            h = floor(y)
            return (s*(beam(y)+dx+offset),plan(y,1)+dy,h+(shoulder(y)-h)*v)
        def top(y,t,offset=0):
            dx,dy = ridge(y,1)
            return (s*(beam(y)+dx)*t,plan(y,t)+dy,deck(y,t)+offset)
        def tip(j,t,v,offset=0):
            y=j*L
            dx,dy=ridge(y,v)
            return (s*(beam(y)+dx)*t,plan(y,t)+dy+j*offset,
                    floor(y)*(1-v)+deck(y,t)*v)
        positions = [-L, L, -axle-arch-.029, axle+arch+.029]
        positions += steps(-axle+arch+.029,axle-arch-.029,19 if sport else 12)
        for j in (-1,1):
            positions += [j*(axle+arch*cos(a)) for a in steps(0,pi,24 if sport else 14)]
            positions += steps(j*(axle+arch+.029),j*L,8)[1:-1]
        positions = sorted(set(positions))
        sections = [0,.13,.25,.38,.45,.5,.55,.59,.637,.704,.78,.84,.878,.917,.95,.977,.992,1]
        box(0,0,sill+.025,2*w-.606,length-.756,.205,black)
        for s in (-1,1):
            if not sport:
                for j in (-1,1):
                    wheel(s,w-.109,j*axle,r,r,.094,False,name)
            for a,b in zip(positions,positions[1:]):
                for u,v in zip(levels,levels[1:]):
                    trim = v<=.067 or (suv and v<=.156) or (b < -axle-arch and v<=.254)
                    face([side(a,u),side(b,u),side(b,v),side(a,v)][::s],carbon if trim else paint)
                panel([top(a,t) for t in sections],[top(b,t) for t in sections],paint,s)
                # Return metal into the wheel well. Stop daylight leaking through the opposite side.
                inner = [(.0,plan(y,1),floor(y)) for y in (a,b)]
                face([side(a,0),inner[0],inner[1],side(b,0)][::s],rubber)
            for j in (-1,1):
                for u,v in zip(levels,levels[1:]):
                    trim = v<=.067 or (j<0 and v<=.254) or (suv and v<=.156)
                    panel([tip(j,t,u) for t in sections],[tip(j,t,v) for t in sections],
                          carbon if trim else paint,-s*j)
                # Rolled wheel lip, with thicker black cladding on the crossover.
                angles = steps(0,pi,24 if sport else 14)
                edge = [side(j*axle+arch*cos(a),0,.002) for a in angles]
                rim = []
                for a in angles:
                    y = j*axle+(arch+(.036 if suv else .017))*cos(a)
                    rim.append((s*(beam(y)+.003),plan(y,1),r+(arch+(.036 if suv else .017))*sin(a)))
                panel(edge,rim,carbon if suv or cooper else paint,-s)
                face([(s*(w-.302),p[1],p[2]) for p in edge][::s],rubber)

            # Arched glasshouse. Every side pane widens towards the sill. The headers
            # and base of both screens bow out at the centre of the car.
            rear_gap, front_gap = rear-tail, screen-front
            def ceiling(y):
                if y<=rear:
                    t=clamp((y-tail)/rear_gap)
                    return height-.068-(height-.068-belt-.063)*(1-t)*(1+.43*t)
                if y>=front:
                    t=clamp((y-front)/front_gap)
                    return height-.057-(height-.057-belt-.014)*t*(.459+.541*t)
                t=(y-rear)/(front-rear)
                return height-.068*(1-t)**2-.057*t*t+(.114 if audi else .157 if slavia else .123)*t*(1-t)
            def waist(y):
                return belt-.025*y+.048*clamp((-.48-y)/(-tail-.48))**2-.061*clamp((rear-y)/rear_gap)**2
            def base(y):
                return w-(.112 if gt else .07)-.045*clamp((abs(y)-.84)/.9)**2
            def cabin(y,v):
                z0, z1 = waist(y), ceiling(y)-.059
                h=max(.015,z1-z0)
                rake=.242 if bmw else .159 if slavia else .205
                return (s*(base(y)-h*(rake*v+.189*v*v)),y,z0+h*v)
            def roof(y,t):
                x,_,z=cabin(y,1)
                bow=.137*clamp((y-front+.37)/.6)-.092*clamp((rear+.35-y)/.56)
                return (x*t,y+bow*(1-t*t),z+.059-.039*t*t-.02*t**14)
            def sweep_rows(xs, fn, shade, sign):
                for a,b in zip(xs,xs[1:]):
                    panel(fn(a),fn(b),shade,sign)
            # Enamel and metal borders meet the painted A and C pillars.
            a_pillar=screen-.117
            c_pillar=tail+(.196 if hatch else .316)
            post=-.49 if gt or cooper else -.264 if bmw else -.065 if slavia else -.158
            pillars=[(post-.046,post+.046)]
            if wagon:
                pillars.append((-1.24,-1.17))
            elif audi or slavia:
                pillars.append((-1.276,-1.221) if audi else (-1.108,-1.056))
            cuts = [tail,tail+.043,rear-.032,rear,rear+.032,front-.032,front,front+.032,
                    screen-.046,screen,a_pillar,a_pillar-.022,c_pillar,c_pillar+.024]
            cuts+=steps(tail,rear,8)[1:-1]+steps(rear,front,8)[1:-1]+steps(front,screen,9)[1:-1]
            for lo, hi in pillars:
                cuts.extend((lo,hi))
            cuts=sorted(set(cuts))
            vs=[-.31,0,.032,.099,.4,.72,.90,.955,1]
            ts=[0,.17,.34,.5,.64,.756,.83,.873,.915,.944,.966,.984,1]
            for a,b in zip(cuts,cuts[1:]):
                y=(a+b)/2
                pillar=any(lo<=y<=hi for lo,hi in pillars)
                for u,v in zip(vs,vs[1:]):
                    # Low extra return below the belt avoids any transparent
                    # gap between the rear quarters and side glass.
                    mat=glass
                    if pillar or v<=.099 or v>.90 or y<c_pillar+.024 or y>a_pillar-.022:
                        mat=black
                    if v<=.032 and (sport or audi or bmw or name=='Show-Mercedes-Benz'):
                        mat=bright
                    if audi and v>.90:
                        mat=bright
                    if v> .955 or v<=0 or y<c_pillar or y>a_pillar:
                        mat=black if v>0 and (cooper or name in ('Show-Maruti Suzuki','Show-Tata')) else paint
                    face([cabin(a,u),cabin(b,u),cabin(b,v),cabin(a,v)][::s],mat)
                for u,v in zip(ts,ts[1:]):
                    limit=.915 if y>front else .83
                    mat='ebe6d9:10' if cooper else paint
                    if name=='Show-Tata' or name=='Show-Hyundai' and rear<y<front:
                        mat=black
                    if (y<rear or y>front) and v<=limit+.003:
                        mat=glass
                        if y<tail+.043 or y>screen-.046 or rear-.032<y<front+.032 or v>limit-.035:
                            mat=black
                    face([roof(a,u),roof(a,v),roof(b,v),roof(b,u)][::s],mat)
            for y,j in ((screen,1),(tail,-1)):
                sweep_rows(ts,lambda t:[roof(y,t),(roof(y,t)[0],roof(y,t)[1],waist(y)-.094)],paint,s*j)
            def wiper(t):
                x,y,z=roof(screen-.082-t*.071,t)
                return x,y,z+.009
            blade=steps(.067,.806,6)
            for a,b in zip(blade,blade[1:]):
                rod(wiper(a),wiper(b),.008,black,6)
            # Bonnet and boot shut lines lie just above the body surface.
            sweep_rows([y for y in positions if y>screen],lambda y:[
                top(y,.63+k+.086*(L-y)/(L-screen),.005) for k in (0,.005)],carbon,s)
            sweep_rows([y for y in positions if y<tail],lambda y:[
                top(y,.675+k,.004) for k in (0,.006)],carbon,s)

            # Door press lines curve with the panels. Handles sit on the waist crease.
            jamb=axle-arch-.078
            for y0 in ([-jamb,jamb] if gt else [post,jamb] if cooper else [-jamb,post,jamb]):
                def shut(v,adjust):
                    return side(y0+adjust+.023*sin(pi*v),v,.003)
                sweep_rows(levels[1:],lambda v:[shut(v,-.004),shut(v,.004)],black,s)
                if y0<jamb:
                    y=y0+.064
                    rod(side(y,.847,.003),side(y+.159,.847,.003),.016,bright if not gt else carbon,8)
            strip=steps(-jamb,jamb,18)
            sweep_rows(strip,lambda y:[side(y,.126,.003),side(y,.137,.004)],carbon if gt else metal,s)
            if bmw:
                # Rear side glass turns back into the C-pillar at the belt line.
                pts=[cabin(y,v) for y,v in ((-1.32,.034),(-1.414,.29),(-1.389,.58),(-1.329,.915))]
                for a,b in zip(pts,pts[1:]):
                    rod(a,b,.011,bright,6)
                sweep_rows(strip,lambda y:[side(y,.804,.004),side(y,.817,.005)],metal,s)
            elif audi:
                sweep_rows(strip,lambda y:[side(y,.089,.008),side(y,.121,.009)],bright,s)
            elif slavia:
                sweep_rows(strip,lambda y:[side(y,.301+y*.095,.007),side(y,.323+y*.095,.007)],metal,s)
                rod(side(.693,.689,.01),side(.818,.697,.011),.024,bright,6)
            if cab:
                sweep_rows(strip,lambda y:[side(y,.683,.003),side(y,.727,.004)],'e6a220:10',s)
            if wagon or name=='Show-Nissan':
                pts=[(s*w*.651,y,ceiling(y)+h) for y,h in
                     ((rear,-.047),(rear+.157,.039),((rear+front)/2,.049),(front-.165,.036),(front,-.039))]
                for a,b in zip(pts,pts[1:]):
                    rod(a,b,.024,metal,8)
            if hatch:
                pts=[roof(rear+.024,q) for q in steps(0,.924,8)]
                panel(pts,[(x,y-.154,z+.025) for x,y,z in pts],carbon if suv or cooper else paint,-s)
                panel([(x,y-.154,z+.025) for x,y,z in pts],[(x,y-.145,z-.007) for x,y,z in pts],black,-s)
            if gt:
                # Side outlet tucked behind the front tyre.
                sweep_rows(steps(.494,.802,7),lambda v:[side(jamb-.024+v*.069,v,.009),
                            side(jamb-.129+v*.103,v,.009)],carbon,-s)
                for v in (.572,.687,.801):
                    rod(side(jamb-.069,v,.017),side(jamb+.019,v,.017),.007,bright,5)

            # Rounded mirror nacelle with a split painted cap and outboard repeater.
            m=screen-.234
            z0=waist(m)+.097
            rod(cabin(m,.185),(s*(w+.092),m-.092,z0-.028),.024,carbon,9)
            def mirror(d,k):
                return [(s*(w+(.033 if displays else .086)+(.084 if displays else .127)*k*cos(a)),m+d,z0+.062*k*sin(a)+.018*cos(a))
                        for a in steps(0,tau,18)]
            for (d,k),(f,g),col in zip([(-.141,.82),(-.128,.964),(-.081,1),(-.036,.781)],
                                       [(-.128,.964),(-.081,1),(-.036,.781),(-.008,.235)],
                                       [carbon,black,paint,paint]):
                panel(mirror(d,k),mirror(f,g),col,-s)
            face(mirror(-.141,.82)[:-1][::s],metal)
            face(mirror(-.008,.235)[:-1][::-s],paint)
            rod((s*(w+(.06 if displays else .163)),m-.04,z0+.011),(s*(w+(.114 if displays else .21)),m-.091,z0+.014),.008,'e8bc70:11',6)

            # Lens relief follows the rolled end panel, including the far corners.
            def band(j, points, material, depth):
                def row(t):
                    lo=interpolate([(a,b) for a,b,_ in points],t)
                    hi=interpolate([(a,c) for a,_,c in points],t)
                    return [tip(j,t,lo,depth),tip(j,t,hi,depth)]
                samples=sorted(set([a for a,_,_ in points]+[t for t in sections if points[0][0]<t<points[-1][0]]))
                sweep_rows(samples,row,material,s*j)
            def line(j, points, height, color, depth):
                band(j,[(t,v-height*.5,v+height*.5) for t,v in points],color,depth)
            if displays:
                fascia(name,s,tip,band,line)
                continue
            # Front mesh aperture and the two flanking intakes.
            throat = .653 if gt or suv else .49 if mini else .52
            top_edge = .664 if gt or mini else .751
            def grille(v):
                return throat*(.855+.162*sin(pi*v*.727)) if gt else throat*(1-.171*v+.061*sin(v*pi))
            def grill_row(v):
                return [tip(1,t*grille(v),.135+(top_edge-.135)*v,.016) for t in steps(0,1,12)]
            sweep_rows(steps(0,1,10),grill_row,black,-s)
            sweep_rows(steps(0,1,10),lambda v:[tip(1,grille(v)+d,.135+(top_edge-.135)*v,.023)
                                             for d in (-.012,.009)],metal if gt else bright,-s)
            line(1,[(0,top_edge),(grille(1),top_edge)],.024,bright,.024)
            if suv:
                for t in steps(.052,.536,6):
                    sweep_rows(steps(.199,.728,5),lambda v:[tip(1,t+d,v,.026) for d in (-.014,.014)],metal,-s)
            elif name=='Saloon':
                for t in steps(.055,.423,9):
                    sweep_rows(steps(.19,.73,6),lambda v:[tip(1,t+d,v,.029) for d in (-.009,.009)],metal,-s)
                band(1,[(0,.502,.753),(.027,.502,.751)],bright,.032)
            else:
                for v in steps(.139,.911,6 if gt else 4):
                    line(1,[(0,.135+(top_edge-.135)*v),(grille(v)-.024,.135+(top_edge-.135)*v)],
                         .013,metal,.026)
            if not mini:
                band(1,[(.672,.165,.208),(.758,.167,.428),(.897,.187,.505),(.93,.287,.446)],carbon,.013)
                for v in (.245,.307,.372):
                    line(1,[(.764,v),(.824,v+.017),(.885,v+.039)],.014,metal,.033)
            # A folded split lip tucks into the bottom of the wing.
            band(1,[(0,.055,.14),(.542,.059,.144),(.736,.061,.127),(.923,.069,.089)],carbon,.017)
            if sport:
                line(1,[(0,.094),(.51,.098),(.858,.087)],.009,bright,.027)
            # Projector bezels sit behind a swept daytime running light.
            if suv:
                band(1,[(0,.798,.896),(.832,.767,.926),(.961,.709,.895)],black,.013)
                line(1,[(0,.856),(.746,.854),(.794,.792),(.937,.822)],.038,lamp,.023)
                band(1,[(.678,.52,.738),(.885,.487,.722),(.933,.565,.651)],black,.013)
            elif mini:
                band(1,[(.473,.595,.709),(.604,.511,.874),(.772,.535,.931),(.934,.735,.879)],carbon,.016)
                line(1,[(.52,.71),(.635,.85),(.787,.889),(.907,.861)],.039,lamp,.03)
            else:
                inset=.556 if gt else .433
                band(1,[(inset,.696,.767),(.662,.603,.889),(.819,.607,.934),
                        (.946,.736,.916),(.995,.883,.893)],black,.014)
                line(1,[(inset+.03,.753),(.673,.844),(.878,.886),(.974,.878)],.034,lamp,.023)
                if gt or name=='Hatch':
                    line(1,[(.644,.667),(.75,.624),(.846,.668),(.93,.833)],.022,lamp,.028)
            for t in ([.68] if mini else [.707,.802]):
                v=.611 if suv else .718
                a=tip(1,t,v,.013)
                for radius,extra,material in ((.059 if mini else .038,.026,metal),(.041 if mini else .023,.03,lamp)):
                    rod(a,tip(1,t+.006,v,extra),radius,material,16 if sport else 9)

            # Rear: swept C-shaped lamp signatures and a narrow third stop light.
            if gt:
                band(-1,[(0,.772,.909),(.501,.697,.894),(.711,.657,.942),(.944,.752,.962),(.998,.872,.902)],black,.016)
                band(-1,[(.301,.772,.816),(.642,.686,.917),(.945,.792,.954),(.986,.881,.914)],lens,.022)
                line(-1,[(.228,.807),(.504,.826),(.794,.908),(.957,.91),(.986,.89)],.031,brake,.036)
                line(-1,[(.537,.791),(.671,.728),(.804,.749),(.943,.841)],.026,brake,.036)
                line(-1,[(0,.969),(.446,.949),(.77,.966),(.927,.981)],.012,carbon,.018)
            elif suv:
                band(-1,[(0,.772,.89),(.627,.743,.885),(.756,.486,.914),(.944,.55,.886)],black,.016)
                line(-1,[(0,.822),(.578,.82),(.686,.764),(.868,.799),(.948,.817)],.043,brake,.026)
                band(-1,[(.771,.559,.811),(.87,.559,.851)],brake,.027)
            else:
                inner=.597 if hatch and name!='Estate' else .345
                band(-1,[(inner,.639,.806),(.706,.572,.869),(.884,.626,.932),(.984,.777,.896)],lens,.017)
                line(-1,[(inner+.017,.766),(.651,.801),(.877,.866),(.963,.856)],.043,brake,.028)
                line(-1,[(inner+.12,.681),(.762,.656),(.902,.755)],.036,brake,.03)
                band(-1,[(.752,.684,.778),(.834,.701,.815)],metal,.031)
                if name=='Estate' or cab:
                    line(-1,[(0,.749),(.361,.735)],.024,bright,.016)
            # Body-coloured liftgate surrounds the tag recess and curved handle.
            line(-1,[(0,.313),(.266,.323),(.496,.341),(.56,.391)],.009,carbon,.016)
            line(-1,[(0,.611),(.155,.608),(.308,.591)],.012,metal,.012)
            line(-1,[(.565,.282),(.825,.302),(.9,.318)],.028,lens,.019)
            line(-1,[(0,.919),(.165,.92)],.019,brake,.022)
            if gt:
                band(-1,[(0,.051,.241),(.42,.048,.251),(.603,.047,.232),(.943,.052,.195)],black,.019)
                for x in (.094,.319,.502):
                    box(s*x,-L+.115,.102,.017,.219,.109,carbon,.86)
            if sport or s==1:
                for x in ((.507,.631) if gt else (.466,)):
                    a=(s*x,-L+.23,.238 if gt else .257)
                    b=(a[0],-L+(.043 if x>.58 else .013),a[2])
                    rod(a,b,.056 if gt else .046,metal,20)
                    rod(b,(b[0],b[1]-.01,b[2]),.056 if gt else .046,bright,20)
                    rod(b,(b[0],b[1]-.012,b[2]),.049 if gt else .04,black,20)

        if displays:
            finish(name)
            continue
        # Small stamped number plates, including the coloured commercial plates.
        for j in (-1,1):
            z=sill+(.19 if j==1 else .322)
            y=j*(L+.034)
            box(0,y,z-.011,.482,.023,.13,black)
            box(0,y+j*.014,z,.456,.008,.108,'ffbc19' if cab else 'e7e7dc')
            box(j*.201,y+j*.02,z,.031,.006,.106,'244488')
            # A simple segment stencil, legible on close approach.
            for n,glyph in enumerate(['aH','efbcI','abcdef','bc','bc','abdeg','abc','acdfg','bcfg']):
                x=-j*(n-4.22)*.044
                for letter,a,b,dx,dz in [('a',0,.087,.03,.006),('b',.013,.071,.006,.033),
                        ('c',.013,.037,.006,.033),('d',0,.02,.03,.006),('e',-.013,.037,.006,.033),
                        ('f',-.013,.071,.006,.033),('g',0,.055,.03,.006),('H',0,.055,.006,.066)]:
                    if letter in glyph:
                        box(x-j*a,y+j*.022,z+b-dz*.5,dx,.005,dz,rubber)
                if 'I' in glyph:
                    rod((x+j*.013,y+j*.022,z+.085),(x-j*.013,y+j*.022,z+.024),.003,rubber,4)
        if cab:
            box(0,-.198,height-.018,.419,.16,.139,'fbbd21:10',.73)
            box(0,-.198,height-.018,.433,.176,.027,rubber)
        finish(name)
