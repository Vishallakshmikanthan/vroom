"""Chennai dealership, MTC and autorickshaw meshes. Blender axes +Y forward, Z up.
Run blender --background --factory-startup --python-exit-code 1 --python art/fleet.py
to replace only these records in an existing Models.gz. Also built by chennai.py.
"""
from math import cos, sin, pi, tau, copysign
from pathlib import Path
import runpy

here = Path(__file__).resolve().parent
# Dimensions and cabin stations in the same order as coachwork.DESIGNS.
cars = {
    'Show-BMW':   (4.823,1.827,1.441,2.961,.346,.14,.902,-1.73,-1.064,.144,.989),
    'Show-Audi':  (4.762,1.847,1.433,2.819,.329,.14,.877,-1.949,-.859,.279,1.204),
    'Show-MINI':  (3.876,1.727,1.414,2.495,.31,.14,.915,-1.747,-1.452,.481,1.033),
    'Show-Skoda': (4.541,1.752,1.507,2.651,.313,.178,.948,-1.711,-.944,.377,1.178),
    'Show-Maruti Suzuki': (3.86,1.735,1.52,2.45,.305,.163,.928,-1.73,-1.37,.276,1.037),
    'Show-Hyundai': (3.995,1.775,1.505,2.58,.304,.17,.91,-1.743,-1.198,.276,1.12),
    'Show-Mercedes-Benz': (4.751,1.82,1.437,2.865,.34,.149,.863,-1.829,-.841,.153,1.041),
    'Show-Tata': (3.995,1.804,1.62,2.498,.334,.208,1.011,-1.814,-1.197,.266,1.08),
    'Show-Nissan': (3.994,1.758,1.572,2.5,.325,.205,1.003,-1.838,-1.492,.391,1.032),
}
paint, black, trim, metal = '196cba:5','0e1218:10','3a414a:10','939ea9:11'
chrome, rubber, glass = 'd4d7db:11','1c1b1e','20344c:6'
lamp, red, amber = 'dfefff:4','f51a1d:7','ef8722:10'
sides = (-1, 1)


def build(face,rod,box,loft,finish):
    def tube(points,r,c,n=6):
        for a,b in zip(points,points[1:]):
            rod(a,b,r,c,n)

    def oval(x,y,z,w,d,e=.72,n=24):
        def f(t):
            return copysign(abs(t)**e,t)
        return [(x+w*f(cos(i*tau/n)),y+d*f(sin(i*tau/n)),z) for i in range(n)]

    def shell(c,rows,x=0,e=.72,n=24):
        # Horizontal cross-sections: elevation, longitudinal centre and half-extents.
        rings=[oval(x,y,z,w,d,e,n) for z,y,w,d in rows]
        face(rings[0][::-1],c)
        for a,b in zip(rings,rings[1:]):
            loft(a,b,c,False)
        face(rings[-1],c)

    def fascia(name,s,tip,band,line):
        # Wrap the grille, running lights and badges along each shoulder of the nose.
        def front(profile,depth=.03):
            def point(t,v):
                x,y,z=tip(1,abs(t),v,depth)
                return (-x if t<0 else x,y,z)
            return [point(t,v) for t,v in profile]
        def ell(t,v,w,h,n=28):
            return [(t+w*cos(a*tau/n),v+h*sin(a*tau/n)) for a in range(n+1)]
        def outline(points,fill,edge,width=.009):
            face(front(points[:-1],.019)[::-s],fill)
            tube(front(points,.033),width,edge)
        def louver(t,lo,hi):
            tube(front([(t,lo),(t,(lo+hi)*.5),(t,hi)],.023),.006,metal)
        def led(points):
            tube(front(points,.041),.011,lamp)
        band(1,[(0,.056,.244),(.44,.053,.248),(.68,.058,.141),(.89,.077,.106)],black,.013)
        if name=='Show-MINI':
            # Round running lights, black perimeter on an elongated six-sided grille.
            band(1,[(0,.16,.747),(.351,.16,.742),(.494,.322,.582),(.507,.434,.47)],black,.02)
            tube(front([(0,.16),(.351,.16),(.494,.322),(.506,.47),(.494,.582),(.351,.742),(0,.747)]),.015,chrome)
            for v in (.32,.44,.56,.67):
                line(1,[(0,v),(.395,v)],.013,trim,.033)
            outline(ell(.766,.666,.181,.308),black,chrome)
            led(ell(.766,.667,.147,.247))
            line(1,[(.67,.66),(.851,.66)],.044,lamp,.042)
            for k in range(3):
                line(1,[(.034,.832+k*.031),(.126+k*.016,.832+k*.031)],.013,chrome,.03)
            if s>0:
                outline(ell(0,.866,.057,.071),black,chrome,.006)
            band(-1,[(.681,.428,.859),(.808,.408,.921),(.942,.49,.891),(.966,.651,.822)],black,.018)
            for pts in [[(.711,.516),(.909,.843)],[(.711,.84),(.909,.511)],[(.709,.669),(.932,.671)],[(.717,.484),(.717,.817)]]:
                line(-1,pts,.035,red,.028)
        elif name=='Show-Maruti Suzuki':
            band(1,[(0,.225,.716),(.357,.225,.703),(.48,.28,.589),(.511,.406,.517)],black,.027)
            tube(front([(0,.225),(.357,.225),(.48,.28),(.511,.406),(.51,.517),(.48,.589),
                        (.357,.703),(0,.716)],.039),.014,trim)
            for i in range(4):
                line(1,[(0,.313+.089*i),(.432,.315+.089*i)],.014,trim,.044)
            if s>0:
                tube(front([(.073,.858),(.009,.909),(-.064,.847),(.057,.77),(-.017,.713),(-.071,.766)],.056),.015,chrome)
            band(1,[(.469,.631,.718),(.609,.548,.845),(.873,.571,.986),(.953,.804,.957)],black,.019)
            led([(.533,.679),(.709,.617),(.853,.817),(.901,.928)])
            outline(ell(.712,.755,.068,.097,18),metal,chrome)
            band(1,[(.649,.11,.171),(.819,.128,.394),(.917,.219,.36)],black,.021)
            band(-1,[(.566,.536,.907),(.751,.49,.94),(.932,.536,.944),(.97,.776,.888)],'620c16:10',.017)
            line(-1,[(.599,.878),(.799,.867),(.901,.795)],.048,red,.039)
            line(-1,[(.599,.593),(.797,.565),(.901,.621)],.048,red,.037)
            band(-1,[(.882,.588,.812),(.928,.613,.777)],red,.036)
        elif name=='Show-Hyundai':
            band(1,[(0,.257,.697),(.299,.254,.709),(.512,.47,.772),(.661,.804,.82)],black,.019)
            for i in range(4):
                for k in range(4+i):
                    t=.026+k*.079
                    v=.313+i*.103
                    tube(front([(t,v+.023),(t+.031,v-.014),(t+.071,v+.026)]),.007,trim)
            band(1,[(.497,.648,.812),(.764,.623,.874),(.931,.78,.955),(.993,.915,.923)],black,.021)
            led([(.535,.707),(.753,.712),(.911,.89)])
            band(1,[(.511,.125,.17),(.844,.171,.569),(.951,.182,.442)],trim,.014)
            led([(.816,.352),(.857,.433)])
            if s>0:
                tube(front(ell(0,.826,.102,.079,20),.035),.007,chrome)
                for t in (-.049,.049):
                    tube(front([(t-.022,.772),(t+.022,.881)],.036),.009,chrome)
                tube(front([(-.043,.829),(.046,.829)],.036),.009,chrome)
            band(-1,[(0,.715,.782),(.453,.663,.787),(.607,.533,.908),(.956,.679,.922)],black,.022)
            for points in [[(0,.759),(.477,.751),(.764,.866),(.921,.871)],
                           [(.608,.581),(.804,.641),(.895,.702)],[(.61,.58),(.764,.856)]]:
                line(-1,points,.048,red,.037)
        elif name=='Show-Mercedes-Benz':
            band(1,[(0,.22,.843),(.316,.237,.829),(.484,.312,.771),(.559,.61,.715)],black,.022)
            tube(front([(0,.22),(.316,.237),(.484,.312),(.559,.61),(.559,.715),
                        (.484,.771),(.316,.829),(0,.843)],.04),.011,chrome)
            for i in range(4):
                for k in range(5):
                    t=.183+.061*k+.022*(i%2)
                    v=.359+.114*i
                    tube(front([(t-.012,v),(t+.012,v)],.033),.006,metal,5)
            line(1,[(.099,.569),(.523,.574)],.043,chrome,.049)
            if s>0:
                tube(front(ell(0,.558,.133,.227,28),.064),.011,chrome)
                for i in range(3):
                    a=tau*i/3
                    tube(front([(0,.558),(.132*sin(a),.558+.222*cos(a))],.064),.012,chrome)
            band(1,[(.49,.762,.848),(.706,.634,.943),(.916,.734,.956),(.995,.909,.927)],black,.023)
            led([(.548,.821),(.69,.895),(.879,.916),(.937,.838),(.833,.778)])
            band(1,[(.588,.138,.211),(.748,.135,.467),(.918,.178,.589),(.962,.214,.462)],black,.026)
            for i in range(3):
                line(1,[(.719,.211+.062*i),(.917,.276+.081*i)],.018,metal,.042)
            band(-1,[(.196,.701,.731),(.764,.566,.881),(.954,.681,.856)],'630718:10',.024)
            line(-1,[(.257,.717),(.794,.827),(.935,.812)],.036,red,.033)
            line(-1,[(.309,.718),(.791,.645),(.933,.732)],.052,red,.035)
        elif name=='Show-Tata':
            band(1,[(0,.767,.942),(.799,.711,.922),(.981,.758,.932)],black,.019)
            led([(.432,.821),(.779,.834),(.921,.751)])
            band(1,[(.626,.247,.696),(.869,.231,.71),(.961,.379,.622)],black,.019)
            for v in (.391,.596):
                outline(ell(.77,v,.072,.083,16),metal,chrome)
            band(1,[(0,.162,.587),(.366,.17,.55),(.572,.231,.421)],black,.016)
            for v in (.257,.349,.44):
                line(1,[(0,v),(.432,v)],.022,trim,.035)
            line(1,[(0,.126),(.465,.131),(.713,.197)],.038,metal,.032)
            if s>0:
                tube(front(ell(0,.853,.087,.069),.059),.008,chrome)
                tube(front([(-.071,.879),(0,.851),(.071,.879)],.06),.008,chrome)
                tube(front([(0,.854),(0,.797)],.06),.009,chrome)
            band(-1,[(0,.752,.843),(.569,.639,.892),(.884,.441,.873),(.976,.562,.825)],black,.019)
            line(-1,[(0,.799),(.619,.802),(.897,.572)],.043,red,.036)
            line(-1,[(.707,.691),(.947,.821)],.045,red,.038)
        elif name=='Show-Nissan':
            band(1,[(0,.196,.904),(.391,.196,.91),(.594,.417,.911),(.621,.713,.845)],black,.026)
            tube(front([(0,.196),(.391,.196),(.594,.417),(.621,.713),(.621,.845),(.544,.912),(0,.904)],.051),.018,chrome)
            for i in range(6):
                line(1,[(0,.31+i*.095),(.447,.312+i*.095)],.016,metal,.036)
            if s>0:
                tube(front(ell(0,.605,.108,.137),.059),.011,chrome)
                tube(front([(-.122,.604),(.122,.604)],.061),.016,chrome)
            band(1,[(.594,.691,.876),(.775,.662,.912),(.966,.778,.952)],black,.024)
            for t in (.681,.818):
                outline(ell(t,.787,.053,.062,16),metal,chrome)
            band(1,[(.621,.181,.262),(.854,.159,.616),(.952,.266,.54)],black,.018)
            led([(.689,.241),(.859,.244),(.914,.555)])
            line(1,[(0,.105),(.482,.124),(.69,.152)],.072,metal,.032)
            band(-1,[(.374,.695,.773),(.664,.543,.868),(.925,.671,.932),(.995,.838,.862)],'7c111a:10',.021)
            line(-1,[(.405,.749),(.703,.819),(.945,.884)],.057,red,.037)
            line(-1,[(.561,.688),(.713,.62),(.913,.776)],.055,red,.038)
        else:
            band(1,[(.593,.142,.287),(.768,.137,.437),(.909,.214,.443),(.965,.32,.379)],black,.018)
            for v in (.251,.342):
                line(1,[(.693,v),(.868,v+.023)],.017,metal,.026)
            band(-1,[(.324,.691,.824),(.71,.536,.88),(.91,.678,.92),(.98,.824,.894)],'750e1b:10',.018)
            if name=='Show-BMW':
                band(1,[(.464,.655,.829),(.691,.587,.856),(.938,.669,.926),(.987,.882,.914)],black,.018)
                outline([(.032,.473),(.306,.442),(.41,.483),(.49,.722),(.452,.848),(.203,.883),
                         (.049,.838),(.019,.749),(.032,.473)],black,chrome,.014)
                for k in range(8):
                    louver(.058+.05*k,.484 if k<7 else .542,.821)
                for t in (.556,.755):
                    led([(t,.67),(t+.082,.812),(t+.155,.836)])
                    tube(front([(t+.094,.672),(t+.14,.697)],.042),.018,metal)
                line(-1,[(.362,.785),(.697,.735),(.832,.768),(.955,.873)],.063,red,.032)
                line(-1,[(.612,.67),(.755,.606),(.903,.721)],.039,red,.031)
                if s>0:
                    outline(ell(0,.94,.054,.072),black,chrome,.004)
                    for i in range(4):
                        a=i*pi/2
                        face(front([(0,.94)]+[(.038*cos(a+k*pi/16),.94+.055*sin(a+k*pi/16)) for k in range(9)],.043)[::-1],
                             '1f96eb:10' if i%2 else chrome)
            elif name=='Show-Audi':
                band(1,[(.48,.791,.896),(.609,.58,.938),(.893,.616,.926),(.99,.823,.832)],black,.018)
                band(1,[(0,.15,.843),(.39,.15,.843),(.525,.15,.663),(.618,.559,.563)],black,.022)
                tube(front([(0,.15),(.525,.15),(.621,.562),(.39,.843),(0,.843)],.035),.012,chrome)
                for k in range(6):
                    v=.219+k*.103
                    line(1,[(0,v),(.448 if k==5 else .527,v)],.015,metal,.036)
                for x in (.039,.117):
                    tube(front(ell(x,.643,.052,.079,20),.06),.007,chrome)
                led([(.522,.807),(.641,.88),(.866,.88),(.927,.801)])
                for t in (.656,.722,.788,.854):
                    led([(t,.679),(t+.023,.797)])
                line(-1,[(0,.791),(.423,.768),(.739,.789)],.026,chrome,.029)
                for t in (.48,.56,.64,.72,.80,.88):
                    line(-1,[(t,.689),(t+.027,.806)],.043,red,.034)
            else:
                # Slavia's notched chrome surround, paired vertical fins and crystal cuts.
                band(1,[(.487,.656,.803),(.681,.557,.828),(.926,.732,.944),(.992,.894,.948)],black,.018)
                band(1,[(0,.429,.799),(.284,.436,.877),(.444,.492,.884),(.541,.783,.83)],black,.019)
                tube(front([(0,.429),(.284,.436),(.444,.492),(.541,.813),(.444,.884),(.11,.855),(0,.799)]),.013,chrome)
                for k in range(8):
                    for d in (0,.019):
                        louver(.028+.055*k+d,.47 if k<5 else .51,.777)
                led([(.54,.711),(.715,.615),(.866,.706),(.943,.87)])
                line(1,[(.513,.812),(.706,.827),(.848,.91),(.962,.933)],.032,chrome,.039)
                band(1,[(.571,.718,.749),(.659,.687,.778),(.771,.703,.779)],metal,.034)
                line(-1,[(.339,.798),(.71,.846),(.931,.87)],.037,red,.031)
                line(-1,[(.534,.706),(.752,.625),(.918,.753)],.037,red,.029)
                if s==1:
                    outline(ell(0,.907,.055,.078),black,chrome,.006)
                    tube(front([(-.022,.921),(.019,.889),(-.022,.885)],.042),.006,chrome)
        # Rear diffuser, twin tips and a recessed plate.
        line(-1,[(.153,.313),(.528,.351),(.829,.363)],.016,metal,.025)
        line(-1,[(.556,.261),(.854,.283)],.038,red,.025)
        if s>0:
            L=cars[name][0]/2
            box(0,-L-.019,.478,.421,.025,.096,'f2eee4')
            outlets={'Show-MINI':(-.059,.059),'Show-Maruti Suzuki':(.454,),
                     'Show-Hyundai':(.455,),'Show-Skoda':(.421,),
                     'Show-Tata':(),'Show-Nissan':()}.get(name,(-.503,.503))
            for x in outlets:
                if name in ('Show-Audi','Show-Mercedes-Benz'):
                    box(x,-L+.034,.224,.206,.097,.073,chrome,.86)
                    box(x,-L-.018,.233,.162,.012,.056,black,.86)
                else:
                    rod((x,-L+.119,.26),(x,-L-.013,.26),.049,metal,16)
                    rod((x,-L-.01,.26),(x,-L-.016,.26),.042,black,16)

    runpy.run_path(str(here/'coachwork.py'))['build_fleet'](face,rod,box,finish,cars,fascia)

    def wheel(x,y,r,w,alloy=metal,count=6,solid=False,wire=False):
        # Revolve a tyre cross section around the axle. The hub, brake disc and
        # spokes are separate surfaces so one can see the fork through the rim.
        def ring(a,b):
            return [(x+a*w,y+r*b*cos(i*tau/24),r+r*b*sin(i*tau/24)) for i in range(24)]
        profile=[(-.96,.68,rubber),(-1,.8,rubber),(-.75,.96,rubber),(-.34,1,rubber),
                 (.34,1,rubber),(.75,.96,rubber),(1,.8,rubber),(.96,.68,rubber),
                 (.93,.644,alloy),(.78,.616,alloy),(-.78,.616,trim),(-.96,.68,alloy)]
        for a,b in zip(profile,profile[1:]):
            loft(ring(*a[:2]),ring(*b[:2]),b[2],False)
        def shaft(diameter,width,c):
            rod((x-width*w,y,r),(x+width*w,y,r),diameter*r,c,20)
        if solid:
            shaft(.64,.77,metal)
            shaft(.43,.82,trim)
        else:
            shaft(.40,.15,metal)
            shaft(.32,.17,black)
        shaft(.185,1.01,alloy)
        shaft(.092,1.09,chrome)
        for i in range(count):
            a=tau*i/count
            for s in sides:
                def p(t,v,d=0):
                    return (x+w*s*t,y+r*v*cos(a+d),r+r*v*sin(a+d))
                if solid:
                    rod(p(.77,.49),p(.802,.49),.092*r,black,8)
                    rod(p(.82,.25),p(.918,.25),.038*r,chrome,6)
                elif wire:
                    rod(p(.7,.174),p(.17,.64,.24*s),.004,chrome,4)
                else:
                    rod(p(.51,.14),p(.48,.638,.214),.035*r,alloy,6,.061*r)
                    rod(p(.51,.36,.14),p(.48,.638,-.16),.027*r,alloy,6)

    def fender(x,y,r,w,c,sweep=.37):
        for k in range(16):
            def row(j):
                a=pi*(.5+sweep*(j/8-1))
                return [(x+t*w,y+(r+dr)*cos(a),r+(r+dr)*sin(a)) for t,dr in
                        ((-1,.003),(-.91,.026),(-.68,.036),(.68,.036),(.91,.026),(1,.003))]
            a,b=row(k),row(k+1)
            for i in range(5):
                face([a[i],a[i+1],b[i+1],b[i]],c)
            for i in (0,-1):
                rod(a[i],b[i],.006,metal,5)

    for brand,half,r in [('Royal Enfield',.695,.333),('Honda',.63,.236),('TVS',.637,.243),
                         ('Yamaha',.663,.297),('KTM',.679,.303),('BMW Motorrad',.687,.306)]:
        classic=brand=='Royal Enfield'
        tvs=brand=='TVS'
        scooter=tvs or brand=='Honda'
        duke=brand=='KTM'
        bmw=brand=='BMW Motorrad'
        mt=brand=='Yamaha'
        accent='ff5814:10' if duke else 'c21d27:10' if bmw else '2638bb:10' if mt else chrome
        alloy=trim if tvs else metal if scooter else accent
        fork=chrome if classic or scooter else 'e8ae43:11'
        wheel(0,half,r,.048 if scooter else .057,alloy,20 if classic else 5,wire=classic)
        wheel(0,-half,r,.05 if scooter else .066 if classic else .078,alloy,20 if classic else 5,wire=classic)
        fender(0,half,r,.086,paint if classic or scooter else black,.46 if classic else .33)
        if classic or scooter:
            fender(0,-half,r,.095,paint if classic else black,.5)
        for s in sides:
            # Lower sliders, stanchions, levers, grips and mirrors.
            x=s*.102
            rod((x,half,r),(x,half-.088,.56),.026,trim)
            rod((x,half-.088,.56),(x,.418,.97),.024,fork)
            rod((x,.436,.914),(x,.423,.955),.035,black)
            rod((x,.405,.958),(s*.26,.31,1.032),.015,chrome)
            rod((s*.26,.31,1.032),(s*.376,.294,1.031),.022,rubber)
            rod((s*.262,.33,1.018),(s*.378,.366,1.027),.009,metal)
            tube([(s*.254,.33,1.04),(s*.284,.36,1.16),(s*.368,.34,1.21)],.009,metal)
            mirror=chrome if classic else black
            rod((s*.37,.33,1.21),(s*.37,.371,1.21),.055,mirror,16,.041)
            rod((s*.37,.327,1.21),(s*.37,.332,1.21),.047,glass,16)
            rod((x,-half,r),(s*.126,-.1,.352),.035,trim)
            rod((s*.11,-.131,.312),(s*.22,-.131,.308),.013,rubber)
            rod((s*.07,-.21,.257),(s*.131,-.27,.013),.012,black)
            if not scooter:
                for j,y,h in ((1,.544,.842),(-1,-.779,.793)):
                    rod((0,y,h),(s*.201,y+j*.023,h),.011,black)
                    rod((s*.199,y+j*.02,h),(s*.199,y+j*.066,h),.023,amber,9)
        rod((-.104,.436,.906),(.104,.436,.906),.041,black)
        if scooter:
            # Step-through floor, knee shield, handlebar fairing, underseat bin.
            shell(trim,[(.159,.043,.194,.431),(.219,.04,.231,.452),(.25,.04,.214,.411)],e=.41)
            shell(paint,[(.215,.341,.206,.101),(.415,.433,.236,.145),(.701,.446,.263,.162),
                         (.797,.411,.229,.169),(.877,.389,.126,.097)],e=.46 if tvs else .72,n=12 if tvs else 24)
            shell(black if tvs else paint,[(.85,.405,.099,.079),(.953,.399,.236,.13),(1.043,.393,.229,.134),
                         (1.078,.388,.145,.112)],e=.45 if tvs else .72)
            shell(paint,[(.237,-.206,.164,.248),(.436,-.393,.228,.443),(.585,-.425,.254,.469),
                         (.684,-.4,.236,.463),(.727,-.399,.18,.418)],e=.47 if tvs else .72)
            shell(rubber,[(.673,-.399,.204,.427),(.737,-.401,.206,.43),(.793,-.417,.181,.365)])
            for s in sides:
                face([(0,.546,.929),(0,.541,1.029),(s*.166,.523,1.022),(s*.126,.532,.943)][::s],lamp)
                if tvs:
                    tube([(0,.608,.785),(s*.139,.593,.789),(s*.226,.544,.731)],.027,black)
                    tube([(0,.629,.785),(s*.139,.614,.789),(s*.226,.563,.731)],.012,lamp)
                    tube([(s*.226,.566,.73),(s*.251,.525,.68)],.012,amber)
                    tube([(s*.256,-.168,.55),(s*.262,-.528,.534),(s*.248,-.736,.623)],.013,metal)
                    tube([(0,-.908,.658),(s*.179,-.871,.658),(s*.221,-.792,.689)],.011,red)
                else:
                    tube([(s*.09,.616,.731),(s*.165,.599,.69),(s*.214,.564,.612)],.017,chrome)
                    tube([(s*.181,.591,.689),(s*.235,.548,.598)],.016,amber)
                tube([(s*.178,-.618,.721),(s*.205,-.833,.754),(0,-.892,.754)],.015,metal)
                tube([(s*.19,-.787,.641),(s*.123,-.866,.631),(0,-.892,.623)],.034,red)
                tube([(s*.23,-.714,.62),(s*.15,-.838,.571)],.025,amber)
                rod((s*.139,-.301,.24),(s*.139,-.789,.267),.071,trim)
        else:
            frame=accent if bmw or duke else trim
            # Engine cases, cooling fins, intake, downpipe and silencer.
            rod((-.159,-.014,.366),(.159,-.014,.366),.128,metal if classic else trim,20)
            rod((-.171,-.025,.351),(.171,-.025,.351),.093,chrome if classic else black,20)
            rod((0,.079,.41),(0,.156,.682),.127,black,12)
            for k in range(8):
                rod((0,.101+k*.007,.462+k*.025),(0,.105+k*.007,.474+k*.025),.145,metal,12)
            tube([(0,.209,.514),(.087,.31,.32),(.104,.225,.184),(.118,-.144,.179),(.174,-.348,.238)],.027,chrome)
            end=(.174,-.91 if classic else -.691,.274 if classic else .432)
            rod((.174,-.348,.238),end,.055,chrome if classic else metal,12,.064)
            rod(end,(.174,end[1]-.028,end[2]+.01),.044,black,12,.036)
            for s in sides:
                def framebar(points,radius=.022):
                    tube([(s*.139,y,z) for y,z in points],radius,frame)
                framebar([(.401,.832),(-.18,.74),(-.324,.424),(-.162,.251)])
                if bmw or duke:
                    framebar([(-.274,.534),(-.045,.692),(.042,.538),(.238,.731),(.271,.601)],.014)
                framebar([(-.273,.544),(-.711,.773 if classic else .869),(-.13,.724)])
                if classic:
                    rod((s*.124,-half,r),(s*.124,-.497,.718),.032,chrome)
                    for k in range(9):
                        y=-half+.018*k
                        rod((s*.124,y,.352+k*.035),(s*.124,y+.011,.372+k*.035),.041,trim)
            if classic:
                shell(paint,[(.659,.109,.121,.243),(.701,.129,.178,.282),(.808,.165,.218,.292),
                             (.914,.203,.185,.238),(.957,.214,.111,.124)],e=.97)
                for s in sides:
                    rod((s*.198,.16,.813),(s*.224,.16,.813),.074,'eac175:11',24)
                    rod((s*.222,.16,.813),(s*.227,.16,.813),.061,'9a1821:10',24)
                    rod((s*.226,.118,.812),(s*.226,.204,.812),.011,chrome)
                for y,h in ((-.316,.799),(-.69,.842)):
                    shell('412c25',[(h-.093,y,.166,.168),(h-.04,y,.179,.191),(h,y,.146,.158)])
                rod((0,.413,.923),(0,.611,.923),.134,paint,24,.116)
                rod((0,.606,.923),(0,.635,.923),.12,chrome,24)
                rod((0,.633,.923),(0,.654,.923),.099,lamp,24,.088)
            else:
                shell(paint,[(.666,.125,.137,.236),(.744,.126,.206,.257),(.859,.17,.233,.286),
                             (.962,.189,.191,.239),(1.006,.195,.096,.141)],e=.93 if mt else .56,n=16 if mt else 12)
                for s in sides:
                    x=s*.226
                    if mt:
                        # Flared intakes below the sculpted shoulder.
                        shell(black,[(.658,.232,.027,.061),(.768,.217,.053,.172),
                                     (.859,.227,.041,.13)],s*.188,e=.55,n=12)
                        for k in range(3):
                            tube([(s*.242,.148+k*.056,.706),(s*.241,.178+k*.056,.816)],.009,metal)
                    else:
                        cheek=[(x,-.09,.792),(s*.249,.349,.544 if duke else .655),
                               (s*.246,.418,.858),(s*.215,.164,.94)]
                        loft([(s*.151,y,z) for _,y,z in cheek][::s],cheek[::s],paint if duke else metal)
                        face([(s*.249,.026,.794),(s*.254,.247,.713),(s*.251,.399,.855)][::s],
                             accent if bmw else black)
                    if bmw:
                        rod((x,.22,.833),(s*.255,.22,.833),.045,chrome,16)
                        rod((s*.255,.22,.833),(s*.259,.22,.833),.036,'125ebb:10',16)
                shell(rubber,[(.707,-.306,.15,.289),(.77,-.316,.185,.32),(.804,-.367,.143,.249)])
                shell(paint if duke else black,[(.762,-.559,.146,.216),(.851,-.595,.17,.253),
                                                 (.914 if duke else .895,-.601,.131,.206)])
                shell(trim,[(.713,.538,.041,.052),(.872,.543,.129,.106),(.998,.487,.128,.079)],n=10)
                for s in sides:
                    if duke:
                        tube([(s*.029,.614,.742),(s*.14,.644,.91),(s*.087,.61,.974)],.013,lamp)
                    elif mt:
                        tube([(s*.033,.66,.901),(s*.126,.618,.934)],.012,lamp)
                    else:
                        tube([(0,.644,.801),(s*.117,.655,.921),(s*.027,.654,.912)],.018,lamp)
                if mt:
                    rod((0,.613,.829),(0,.665,.829),.049,lamp,18)
            rod((0,.189,.93 if classic else .978),(0,.189,.969 if classic else 1.019),.046,metal,12)
            rod((0,-.788,.804),(0,-.874,.817),.048,red,12)
        finish('Show-'+brand)

    # The auto is built around three wheel centres. The two rear wheels sit below
    # the passenger bench, leaving an open step between it and the driver's seat.
    yellow='ffb41b:10'
    seat='312523'
    canvas='25242a'
    wheel(0,1.024,.242,.068,count=6,solid=True)
    fender(0,1.024,.242,.104,yellow,.415)
    shell(yellow,[(.234,-.102,.56,1.08),(.292,-.123,.654,1.099),
                  (.374,-.123,.692,1.094),(.427,-.119,.69,1.073)],e=.36)
    shell(rubber,[(.428,-.119,.671,1.04),(.448,-.119,.662,1.037)],e=.37)
    shell(yellow,[(.334,-.852,.61,.364),(.526,-.861,.718,.397),(.586,-.85,.711,.406),
                  (.651,-1.011,.695,.25),(.934,-1.088,.682,.17)],e=.43)
    shell(yellow,[(.437,.841,.548,.193),(.599,.914,.616,.278),(.803,.921,.643,.323),
                  (.918,.935,.642,.299),(1.011,.94,.628,.263)],e=.668)
    # A curved, raked windscreen, with a single wiper and rubber weather seals.
    def wind(t,v,d=0):
        return ((.602-.068*v)*t,1.204-.139*v-.218*t*t+d,.984+v*.545)
    for i in range(-10,10):
        l=i/10;h=l+.1
        pane=[wind(l,0),wind(l,1),wind(h,1),wind(h,0)]
        face(pane,glass)
        face(pane[::-1],glass)
        for v in (0,1):
            rod(wind(l,v,.004),wind(h,v,.004),.024,black,8)
    tube([wind(-.12,.01,.023),wind(.23,.437,.034)],.011,metal)
    tube([wind(.106,.19,.043),wind(.374,.726,.046)],.013,black)
    shell(canvas,[(1.459,-.063,.689,1.201),(1.494,-.065,.731,1.237),
                  (1.588,-.077,.719,1.226),(1.701,-.11,.656,1.17),
                  (1.777,-.121,.542,1.025),(1.806,-.118,.217,.693)],e=.49,n=32)
    shell(rubber,[(1.47,-.068,.73,1.232),(1.502,-.067,.739,1.239)],e=.49,n=32)
    # Convex rear fabric curtain with an inset rear window and stitched corners.
    def back(t,v,d=0):
        return ((.689-v*.046)*t,-1.258-.016*v+.236*t**6-d,.877+v*.728)
    for i in range(-10,10):
        l=i/10;h=l+.1
        for a,b in zip([0,.276,.312,.701,.737],[.276,.312,.701,.737,1]):
            col=canvas
            if i in range(-7,7) and a>=.276 and b<=.737:
                col=glass if i in range(-6,6) and a==.312 else rubber
            curtain=[back(l,a),back(h,a),back(h,b),back(l,b)]
            face(curtain,col)
            face(curtain[::-1],col)
    shell(seat,[(.559,-.742,.564,.257),(.657,-.746,.582,.246),(.707,-.778,.554,.202)])
    shell(seat,[(.64,-1.011,.561,.11),(.98,-1.045,.549,.123),(1.048,-1.074,.501,.076)])
    shell(seat,[(.45,.171,.193,.183),(.635,.173,.26,.214),(.688,.168,.234,.181)])
    shell(seat,[(.618,-.029,.232,.059),(.868,-.088,.219,.068),(.924,-.1,.184,.043)])
    rod((0,1.154,.747),(0,1.276,.759),.134,chrome,24,.123)
    rod((0,1.273,.759),(0,1.306,.766),.103,lamp,24,.093)
    rod((0,.878,.452),(0,.686,.957),.041,trim)
    rod((-.321,.684,.942),(.321,.684,.942),.018,metal)
    # Analog fare meter and driver's khaki uniform.
    box(.392,.697,.886,.166,.116,.159,black,.88)
    box(.392,.635,.931,.122,.014,.068,'e8c64c')
    shell('aa8350',[(.644,.164,.163,.155),(.796,.147,.169,.142),
                     (1.066,.146,.21,.128),(1.143,.158,.118,.094)])
    shell('8b4f32',[(1.095,.164,.067,.063),(1.176,.194,.077,.104),
                     (1.297,.184,.098,.111),(1.351,.167,.081,.097)])
    shell('291c19',[(1.279,.156,.098,.102),(1.346,.169,.098,.113),(1.393,.161,.066,.068)])
    for s in sides:
        wheel(s*.628,-.762,.237,.072,count=6,solid=True)
        fender(s*.653,-.762,.237,.097,yellow,.499)
        rod((s*.098,1.024,.242),(s*.098,.966,.543),.023,chrome)
        rod(wind(s,0),wind(s,1),.043,yellow,10)
        rod((s*.653,-.097,.394),(s*.658,-.123,1.542),.022,chrome)
        tube([(s*.677,-.92,.881),(s*.65,-.717,1.142),(s*.657,-.674,1.516)],.023,chrome)
        flap=[back(s,0),back(s,1),(s*.657,-.674,1.516),(s*.677,-.92,.881)]
        face(flap,canvas)
        face(flap[::-1],canvas)
        box(s*.663,.11,.268,.163,1.16,.042,metal)
        tube([(s*.546,.981,1.074),(s*.731,1.025,1.203)],.013,chrome)
        rod((s*.734,1.01,1.226),(s*.734,1.054,1.226),.074,black,16,.059)
        rod((s*.734,1.005,1.226),(s*.734,1.012,1.226),.065,glass,16)
        rod((s*.502,1.064,.824),(s*.502,1.182,.824),.063,chrome,12)
        rod((s*.502,1.181,.824),(s*.502,1.205,.824),.048,amber,12)
        rod((s*.497,-1.163,.626),(s*.497,-1.259,.626),.064,red,12)
        rod((s*.497,-1.163,.759),(s*.497,-1.259,.759),.048,amber,12)
        tube([(s*.136,.253,.713),(s*.173,.477,.714),(s*.163,.592,.475)],.068,'64533f')
        rod((s*.154,.179,1.065),(s*.224,.369,.873),.061,'aa8350',10,.045)
        rod((s*.224,.369,.873),(s*.267,.678,.953),.039,'8b4f32',10,.032)
        rod((s*.243,.677,.941),(s*.296,.677,.941),.037,'8b4f32')
    for k in range(6):
        box(0,-1.267,.561+.049*k,.589,.037,.023,black)
    for j in sides:
        box(0,1.197 if j==1 else -1.258,.887 if j==1 else .39,.337,.072,.108,'ffc31d')
        for i in range(-4,5):
            box(i*.031,1.239 if j==1 else -1.299,.912 if j==1 else .415,.016,.017,.052,black)
    finish('Auto')

    # MTC low-floor body. The four flat display pockets match the world-space
    # route boards in ChennaiTransit.cs. The glass and roof curve behind them.
    scarlet, ivory='ba2031:10','ffe7c5:10'
    def coach(z,w,d):
        # Rolled A-pillars with a broad radius above the front axle.
        ring=[]
        for i in range(4):
            for k in range(9):
                a=pi*(i/2+k/16)
                ring.append((copysign(w-.36,cos((i+.5)*pi/2))+.36*cos(a),
                             copysign(d-.425,sin((i+.5)*pi/2))+.425*sin(a),z))
        return ring
    profile=[(.328,1.219,5.235,trim),(.393,1.302,5.356,trim),(.467,1.336,5.401,black),
             (.594,1.355,5.417,scarlet),(.816,1.377,5.412,scarlet),(1.014,1.389,5.394,scarlet),
             (1.094,1.391,5.389,ivory),(1.168,1.391,5.387,scarlet),(1.211,1.392,5.38,ivory),
             (1.317,1.392,5.375,scarlet),(1.41,1.391,5.367,black),
             (2.542,1.373,5.269,glass),(2.61,1.372,5.259,black),(3.171,1.341,5.171,black),
             (3.241,1.319,5.147,scarlet),(3.36,1.271,5.082,scarlet),(3.436,1.136,4.995,ivory),
             (3.492,.719,4.827,ivory)]
    rings=[coach(z,w,d) for z,w,d,_ in profile]
    face(rings[0][::-1],trim)
    for a,b,row in zip(rings,rings[1:],profile[1:]):
        loft(a,b,row[3],False)
    face(rings[-1],ivory)
    for y in (-2.491,.172,2.377):
        shell(metal,[(3.437,y,.648,.66),(3.534,y,.569,.575)],e=.37)
        for i in range(-3,4):
            box(0,y+.128*i,3.535,.938,.046,.017,trim)
    for s in sides:
        # Slanted windscreen seals, wipers and sculpted projector pods.
        box(0,s*5.307,2.61,2.416,.34,.637,black)
        box(s*1.388,0,2.584,.089,4.533,.557,black)
        rod((0,s*5.374,1.336),(0,s*5.251,2.674),.032,trim)
        for j in sides:
            rod((j*1.156,s*5.332,1.319),(j*1.123,s*5.25,2.623),.053,black)
            rod((j*.735,s*5.405,1.354),(j*.426,s*5.377,1.965),.021,trim)
            rod((j*.573,s*5.427,1.513),(j*.261,s*5.333,2.28),.016,black)
            shell(black,[(.539,s*5.306,.154,.096),(.626,s*5.331,.277,.133),
                         (.874,s*5.313,.271,.132),(.948,s*5.28,.166,.132)],j*1.009,.53)
            for u in (.894,1.085):
                rod((j*u,s*5.341,.763),(j*u,s*5.473,.763),.089,chrome,16)
                rod((j*u,s*5.466,.763),(j*u,s*5.493,.763),.066,lamp if s>0 else red,16)
            tube([(j*.842,s*5.467,.61),(j*1.128,s*5.46,.61),(j*1.217,s*5.41,.881)],.021,ivory)
            rod((j*1.213,s*5.362,.893),(j*1.213,s*5.419,.893),.053,amber)
            # Black inset wheel wells, scalloped opening with bright edging.
            y=j*2.943
            x=s*1.403
            rod((s*1.259,y,.558),(x,y,.558),.557,black,32)
            for k in range(18):
                def lip(i,r):
                    a=i*pi/18
                    return (x,y+r*cos(a),.544+r*sin(a))
                face([lip(k,.564),lip(k,.647),lip(k+1,.647),lip(k+1,.564)][::s],scarlet)
                rod(lip(k,.578),lip(k+1,.578),.014,metal,5)
            wheel(s*1.311,y,.492,.151,metal,10,solid=True)
        # Front grille and rear cooling shutters with painted surrounds.
        for k in range(6):
            box(0,s*(5.412-k*.005),.702+.065*k,1.293,.051,.043,black)
        rod((0,s*5.394,.977),(0,s*5.447,.977),.114,chrome,20)
        rod((0,s*5.444,.977),(0,s*5.456,.977),.081,trim,20)
        box(0,s*5.403,.489,.484,.073,.139,'fcc31b')
        for k in range(-4,5):
            box(k*.047,s*5.445,.528,.019,.024,.072,black)
        # Passenger entry and exit on the kerb side only (left-hand traffic).
        if s<0:
            for y in (-1.43,4.149):
                box(-1.387,y,.347,.064,1.438,2.761,black)
                for u in (-.35,.35):
                    box(-1.42,y+u,.482,.041,.613,2.072,glass)
                    rod((-1.45,y+u,.581),(-1.45,y+u,2.508),.014,metal,6)
                box(-1.41,y,.335,.176,1.398,.051,amber)
        for k in range(10):
            y=-4.854+k*1.064
            if s<0 and (-2.17<y<-.674 or y>3.4):
                continue
            rod((s*1.391,y,1.314),(s*1.344,y,3.157),.044,black,8)
            if abs(y)>2.307:
                box(s*1.365,y,2.644,.071,.103,.483,scarlet)
        for y in (-4.362,-2.455,-.094,2.357,4.408):
            if s>0 or y<3:
                box(s*1.389,y,.597,.027,.127,.048,amber)
        # Swept mirrors and matching reflective backing.
        tube([(s*1.227,4.976,2.953),(s*1.516,5.061,2.99),(s*1.613,5.234,2.932),(s*1.613,5.261,2.616)],.037,black)
        shell(black,[(2.076,5.24,.062,.052),(2.134,5.24,.119,.091),
                     (2.617,5.24,.119,.091),(2.683,5.24,.063,.047)],s*1.606,.52)
        box(s*1.606,5.151,2.155,.173,.014,.438,glass)
    finish('Bus')


def rebuild():
    """Preserve every other compiled mesh byte-for-byte in a partial vehicle bake."""
    import bpy
    import gzip
    import io
    import struct
    import tempfile
    from mathutils import Vector

    def records(path):
        data=gzip.decompress(path.read_bytes())
        stream=io.BytesIO(data)
        def integer():
            return struct.unpack('<I',stream.read(4))[0]
        for _ in range(integer()):
            start=stream.tell()
            stream.read(integer())
            name=stream.read(integer()).decode()
            stream.seek(12,1)
            stream.seek(integer()*28,1)
            stream.seek(integer()*4,1)
            yield name,data[start:stream.tell()]
        assert stream.tell()==len(data)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.name='Chennai Fleet'
    helpers=runpy.run_path(str(here/'chennai_mesh.py'),init_globals={
        'bpy':bpy,'scene':scene,'Vector':Vector,'pi':pi,'tau':tau,'sin':sin,'cos':cos})
    build(*(helpers[key] for key in ('face','rod','box','loft','finish')))
    target=here.parent/'VroomUnity/Assets/StreamingAssets/Chennai/Models.gz'
    with tempfile.TemporaryDirectory() as folder:
        runpy.run_path(str(here/'transfer.py'),init_globals={'scene_prefix':'Chennai Fleet',
            'export_folder':Path(folder),'export_name':'fleet.gz'})
        meshes=dict(records(target))
        updates=dict(records(Path(folder)/'fleet.gz'))
        meshes.update(updates)
        print('Replacing',list(updates))
        tmp=target.with_suffix('.tmp')
        with tmp.open('wb') as raw, gzip.GzipFile(filename='',fileobj=raw,mode='wb',compresslevel=3,mtime=0) as f:
            f.write(struct.pack('<I',len(meshes)))
            for obj in meshes.values():
                f.write(obj)
        assert dict(records(tmp))==meshes
        tmp.replace(target)

if __name__=='__main__':
    rebuild()
