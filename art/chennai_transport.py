"""Passenger aircraft, station spans and terminal furnishings. Y is forward."""
def transport_kit():
    marine='1a5175';light='daf2ec';blue='256395';brass='cb9645:11'
    gap='162332';charcoal='353c46';mint='498582';aluminium='caced3:11'
    def stations(metro):
        # A ten-metre repeat of the barrel vault with open sides and structural ribs.
        r=9.6 if metro else 7.4
        rise=3.6 if metro else 1.35
        def pt(i,y):
            a=pi*i/24
            return r*cos(a),y,6.6+rise*sin(a)
        for i in range(24):
            face([pt(i,-5),pt(i+1,-5),pt(i+1,5),pt(i,5)],blue if metro and i in (1,2,21,22) else light)
            rod(pt(i,-4.88),pt(i+1,-4.88),.125,steel,6)
            if i%3==0:rod(pt(i,-5),pt(i,5),.078,aluminium,6)
        for sign in (-1,1):
            x=sign*(r-1.43)
            box(x,0,.72,3.15,10,.49,'cfc9bb')
            box(x-sign*1.24,0,1.21,.31,10,.04,'efb635')
            box(x+sign*1.35,0,1.21,.16,10,.74,blue if metro else brick)
            for h in (2,2.34):box(x+sign*1.36,0,h,.065,10,.055,steel)
            for y in (-4.1,1):
                pole(x+sign*1.03,y,1.19,.146,5.52,white,10)
                rod((x+sign*1.03,y,5),(x-sign*1.82,y,7.16),.117,white)
            for i in range(6):
                y=-2+i*.54
                box(x+.41*sign,y,1.59,.46,.49,.084,marine)
                box(x+.63*sign,y,1.59,.069,.48,.49,marine)
            box(x,0,6.2,.16,8.6,.084,lamp)
            box(sign*(r-.07),0,5.97,.25,10,.64,marine if metro else 'b04732')
            if metro:
                for k in range(5):box(sign*(r-.06),0,4.26+k*.32,.24,10,.132,aluminium)
                box(x,0,.24,3.52,10,.52,white)
        finish('MetroVault' if metro else 'RailVault')
    brick='933f34'
    stations(True);stations(False)
    for mode in ('RailDoor','MetroDoor'):
        colour=marine if mode=='MetroDoor' else brick
        for sign in (-1,1):
            box(2.65*sign,0,0,.34,4.34,3.62,colour)
            for y in (-2,2):pole(2.34*sign,y,0,.106,3.58,steel)
            for j in range(4):box(sign*2.85,0,.5+j*.76,.09,4.2,.065,white)
        box(0,0,3.41,6.06,5.18,.22,white)
        box(0,0,3.65,6.06,5.23,.54,colour)
        for j in range(8):box(0,-1.84+j*.48,.016+j*.12,4.51,.5,.16,aluminium)
        for x in (-1.96,0,1.96):
            rod((x,-2,1),(x,1.98,2.02),.048,steel)
            for y in (-1.86,.05,1.86):pole(x,y,.61+y*.24,.042,1,steel)
        for side in (-1,1):
            box(side*1.2,0,3.32,.15,3.71,.075,lamp)
        finish(mode)
    # Short-haul twinjet, rounded pressure cabin and swept wings.
    def ring(y,r,h):
        return [(r*cos(i*tau/28),y,h+r*sin(i*tau/28)) for i in range(28)]
    sections=[(-18,.22,4.88),(-14,1.21,4.31),(-10,1.83,3.8),(11,1.86,3.8),(14,1.65,3.71),(16,1.13,3.42),(17.5,.38,3.23),(17.76,.03,3.2)]
    for a,b in zip(sections,sections[1:]):loft(ring(*a),ring(*b),white,False)
    for sign in (-1,1):
        for j in range(31):
            y=-9.67+j*.66
            box(sign*1.847,y,3.93,.05,.33,.43,glass)
        box(sign*1.83,0,3.39,.077,20.6,.16,mint)
        face([(0,16.7,3.95),(sign*1.12,15,4.24),(sign*1.31,14,4.63),(0,15.64,4.57)],ink)
        for y in (-11.2,12.1):box(sign*1.79,y,2.99,.04,1.19,1.68,aluminium)
        for y,w in [(0,17.3),(-14,6.58)]:
            chord=w*.35
            pts=[(sign*1.4,y+chord*.56,3),(sign*w,y-chord*.64,3.96),(sign*w,y-chord*.93,3.9),(sign*1.36,y-chord*.55,3)]
            loft(pts,[(x,Y,z+.27) for x,Y,z in pts],'c3cdd1')
            rod(pts[1],(w*sign,y-chord*.8,5.49),.36,mint,6,.12)
        x=6.22*sign
        rod((x,-1.2,2.06),(x,2.68,2.06),1.19,marine,26,1.34)
        rod((x,2.68,2.06),(x,2.8,2.06),1.36,aluminium,26)
        rod((x,2.81,2.06),(x,2.84,2.06),1.17,ink,26)
        for i in range(18):
            a=i*tau/18
            rod((x,2.88,2.06),(x+1.14*cos(a),2.88,2.06+1.14*sin(a)),.048,steel,6)
        for y in (-2,12):
            x=sign*(3.01 if y<0 else .31)
            pole(x,y,.46,.13,2.74,iron)
            rod((x-.23,y,.52),(x+.23,y,.52),.52,ink,18)
    fin=[(-.18,-17,4),(-.18,-18.1,11.9),(-.18,-15.88,11.9),(-.18,-9.56,4.64)]
    loft(fin,[(.18,y,z) for x,y,z in fin],mint)
    finish('Airliner')
transport_kit()
