"""Multi-plane head, built from the supplied turn sheet. Coordinates are in
source pixels. Every turn uses the body bearing. The pupils have a separate aim. Relative yaw for a
paired feature is positive on the visible flank and negative beyond it.
"""
from common import *

@lru_cache(maxsize=None)
def view(a):
    a=signed(a)
    return a,abs(a),1 if a>=0 else -1

# Measured half-width of the front jaw at each level and the tangent to
# the visible side. The landmarks between the two curves travel over a
# faceted cheek rather than following a compressed frontal rectangle.
cheek=[(74,15),(82,28),(99,38.7),(112,40.6),(120,39.9),
       (126,39.1),(133,37),(138,35.2),(143,33.3),
       (148.65,31.55),(154,28.27),(157,25.51),(160,21.54),
       (163,16.9),(166,12.18),(169,6.59),(172.4,0)]
tangent=[(74,34),(85,39),(98,39.3),(109,38.65),(120,37.9),(127,37.26),
         (130,37.98),(134,39.55),(136.3,40.53),(139,45.3),
         (140.6,46.43),(142.3,45.2),(146,41.47),(148.55,40.38),
         (151.14,39.8),(153.27,38.0),(155.3,35.51),(158.16,34.75),
         (160.4,32.24),(163.0,30.42),(166,29.15),(168.1,28.59),(169.3,26.7)]

@lru_cache(maxsize=None)
def profile(y,q):
    tilt=e(q,8,91)
    y0=y-(1.82*e(y,153,164)+1.43*e(y,165,173))*tilt
    Jaw=curve(y,cheek)
    # The nasal ridge appears towards the end of the arc only, as it
    # crosses in front of the far cheek.
    ridge=curve(y0,tangent)
    bridge=(1-e(abs(y0-140.5),0,12.9))
    ridge-=6.1*bridge*(1-e(q,46,81))
    f=e(q,0,90)
    width=at(q,1,.965,.867,.732,.545)
    x=mix(0, ridge-Jaw*width,f)
    x+=sin(radians(q*2))*2.2
    return x,width,y0

# Angles are specified in feature-local space. More anchors are used near
# a silhouette than in regions where the surface turns at constant speed.
def flank(d,lo,hi,extra=()):
    angles=set(range(lo,hi+1,5))|set(extra)|{lo,hi}
    return {'Spin':sorted({0,360}|{(a*d)%360 for a in angles})}

def both(hi,extra=()):
    angles=set(range(0,hi+1,5))|set(extra)|{hi}
    return {'Spin':sorted({0,360}|{(a*d)%360 for a in angles for d in (-1,1)})}

BROW_KEYS=both(90,[22,34,42,48,53,57,62,68,72,78,83,87])
JAW_KEYS=both(135,[32,39,43,47,52,72,87,93,97,102,107,111,114,118,122,126,131])
LOCK_KNOTS=(-48,-44,-41,-38,-33,-28,-24,-18,-8,8,18,28,38,48,58,68,78,86,94,98,103,108,112,117,122,127,133,138,143,148,153,158,163)

@lru_cache(maxsize=None)
def jawSection(y,q):
    # Front is described by the cheek and nose curves above. For the
    # reverse three-quarter the upper cheek travels out to the temple,
    # the mandibular angle moves up and the ridge turns out of sight.
    x,w,v=profile(y,min(90,q))
    lower=e(y,144,172)
    if q<=90:
        return x,w,v
    c=curve(q,[(90,0),(94,1.77),(99,4.1),(104,6.3),(109,8.7),
        (114,10.8),(119,12.3),(125,13.4),(134,14.3)])
    # Preserve the tangent of the cheek as the front surface recedes.
    rim=x+w*curve(y,cheek)+c*(.53+.47*lower)
    rim-=8.1*(1-e(abs(v-140.6),0,11.9))*e(q,96,118)
    rim=mix(rim,42.7-1.05*lower,e(q,113,132))
    w=curve(q,[(90,.732),(96,.651),(102,.531),(108,.391),
        (114,.254),(119,.157),(125,.061),(131,.008),(135,.006)])
    x=rim-w*curve(y,cheek)-4.55*e(q,101,120)-3.7*e(q,102,117)
    v+=e(q,93,124)*(31*e(y,136,72)-19*e(y,128,175))
    v-=2.4*e(q,104,119)*lower
    v=mix(v,128+(v-113)*.08,e(q,111,130))
    return x,w,v

def skin(x,y,k):
    _,q,d=view(k['Spin'])
    u,w,v=jawSection(y,q)
    rx=(x-277)*d
    u+=w*(rx-.4*min(rx,0)*e(q,20,64)*e(y,160,104))+2*d*(1-e(q,0,90))
    return d*u,v

@lru_cache(maxsize=None)
def fringeSection(y,a):
    _,q,d=view(a)
    part=e(y,49,128)
    center=mix(269,277,part)
    base=mix(at(q,-6*d,11-5*d,23-2.65*d,31.4),
             at(q,2*d,20.7+1.27*d,32.34,40.73),part)
    # This is the same front fringe down to its split tips. As the
    # part turns, its two wings project unequal distances around it.
    wn=curve(q,[(0,1),(16,.989),(30,.964),(40,.894),(50,.741),
        (60,.52),(70,.286),(78,.108),(84,.041),(88,.006),(90,.005)])
    wf=curve(q,[(0,1),(16,.858),(30,.69),(40,.522),(50,.383),
        (60,.25),(70,.142),(78,.062),(84,.032),(88,.006),(90,.005)])
    rolling=e(q,17,74)
    wind=sin(pi*sat((y-43)/97))
    base+=rolling*(1-e(q,73,90))*(1.6+2*wind)
    y1=y+7.9*e(q,12,62)*e(y,93,38)-18.1*e(q,32,77)*e(y,73,142)

    return center,base,wn,wf,y1

def fringe(x,y,k):
    a=k['Spin'];_,q,d=view(a)
    center,base,wn,wf,v=fringeSection(y,a)
    uv=d*(x-center)
    u=base+uv*mix(wn,wf,e(uv,-18,19))
    v-=9.1*e(q,14,44)*e(-uv,9,36)*e(y,75,129)
    v-=6.32*e(q,40,61)*e(y,85,133)*e(-uv,4,28)
    ch=e(q,46,79)
    u=mix(u,27.3+uv*.023,ch)
    v=mix(v,53+(y-67)*.026,ch)
    return d*u,v

@lru_cache(maxsize=None)
def templeSection(y):
    # Part centre, width and normal measured at each lock height on the
    # model sheet. Keep one material from the scalp down to the clavicle.
    front=curve(y,[(54,250),(74,236),(90,230),(110,226),(126,225.9),(140,227.58),
                (153,232.4),(162,238.1),(170,241.86),(180,244.22),(191,242.9),
                (202,238.7),(214,232.53),(224,224.4),(233,219.6),(239,219.99),(244,222.59)])
    side=curve(y,[(54,18.8),(74,5.5),(90,-1.7),(110,-4.3),(126,-4.6),(140,-5),
                (153,-4.5),(162,-4.3),(170,-3.4),(180,-.52),(191,2.88),(202,7.3),
                (214,13.52),(224,18.57),(233,19.63),(239,17.32),(244,10.4)])
    width=curve(y,[(54,1.23),(80,1.33),(110,1.34),(138,1.18),(158,1.02),(180,1.24),
                (211,1.13),(226,1.12),(242,1.26)])
    return front,side,width

@lru_cache(maxsize=None)
def lockPlane(y,a,d):
    center,edge,width=templeSection(y)
    origin=center-275+((-2.7+2.2*e(y,114,163)) if d<0 else 0)
    crest=e(y,61,133)
    shoulder=e(y,136,244)
    if a<0:
        q=-a
        rim=curve(q,[(0,0),(10,.165),(20,.392),(30,.65),(40,.871),(48,.978),(55,1)])
        # The distant lock lifts along the jaw and recedes into the
        # visible perimeter of the fringe. Keep a single surface and a
        # full contour at all legible widths.
        side=mix(-28,-43,crest)+4.2*shoulder
        anchor=mix(origin,side,rim)-sin(pi*rim)*(4.6-4*shoulder)
        scale=curve(q,[(0,1),(10,.883),(20,.702),(30,.49),(37,.328),
            (43,.182),(48,.064),(52,.006),(55,.004)])
        v=y-2.17*crest*e(q,35,87)-88*e(q,5,50)*e(y,88,249)
        v=mix(v,107+(y-135)*.083,e(q,38,53))
    elif a<=90:
        arc=curve(a,[(0,0),(15,.238),(30,.396),(45,.544),(60,.708),(75,.883),(90,1)])
        anchor=mix(origin,edge,mix(arc,e(a,0,90),.28*shoulder))
        scale=mix(1,width,sin(radians(a)))
        v=y-2.17*crest*e(a,35,87)
    else:
        # Root, cheek and clavicle follow individual tracks. The end of
        # the lock turns behind the collar only after the face leaves.
        root=curve(a,[(90,0),(102,4.8),(115,10),(128,16.8),(141,22.6),(158,31.4),(165,33)])
        cheek=curve(a,[(90,0),(95,4.14),(100,9.68),(105,15.8),(110,22.2),
            (115,28.56),(120,34.12),(126,40.2),(132,45.3),(139,49.3),(145,52.5),
            (153,55.4),(160,57.4),(165,58)])
        end=curve(a,[(90,0),(98,6.6),(105,12.7),(113,19.55),(120,24.2),
            (127,30),(135,35.31),(146,38.6),(155,40.31),(165,42.3)])
        anchor=edge+mix(mix(root,cheek,crest),end,shoulder)
        anchor=mix(anchor,34.6+17.4*crest+(y-153)*.058,e(a,117,157))
        anchor-=6.6*e(a,116,138)*(1-e(a,149,163))*e(y,79,112)*(1-e(y,129,173))
        anchor-=e(a,107,131)*(1-e(a,141,158))*15.9*e(y,164,243)
        scale=width*curve(a,[(90,1),(102,1.068),(113,1.16),(125,1.03),
            (135,.754),(145,.482),(154,.243),(160,.088),(164,.009),(165,.006)])
        shorten=curve(a,[(90,0),(98,2.7),(106,10.8),(114,22.4),(122,37.7),
            (132,55.7),(142,73.5),(152,87.3),(165,97)])
        v=y-2.17*crest-shorten*e(y,86,255)
        v=mix(v,113+(y-144)*.145,e(a,141,164))
    return center,anchor,scale,v

def lock(x,y,k,d):
    a=d*signed(k['Spin'])
    center,anchor,scale,v=lockPlane(y,a,d)
    return d*(anchor+(x-center)*scale),v

def bones(r):
    # Each lock moves about its own attachment, while the inner and outer
    # tips sweep different lengths. The drop is suspended from the pin.
    def spring(name,apply,cols=7,rows=24):
        return r.warp(name,{'HairFront':SPAN},lambda x,y,k:apply(x,y,k['HairFront']),
                      r.head,cols,rows,box=(-126,-20,126,285))
    locks=spring('Lily',lambda x,y,t:(x+t*(2.2*e(y,67,151)+13.9*e(y,150,241)),
                y+.37*t*e(y,80,159)*x/44-(.8*t*t-1.2*t*x/45)*e(y,147,245)))
    leaf=spring('Edge',lambda x,y,t:(x+3.56*t*e(y,48,133),
                y+1.22*t*x/54*e(y,59,148)-.4*t*t*e(y,43,132)))
    pendant=spring('Pendant',lambda x,y,t:(x+.182*t*max(0,y-116),y-.017*t*t*max(0,y-116)))
    plume=spring('Whorl',lambda x,y,t:rot(x,y,x+13*e(y,48,21),51,16.38*t*e(y,59,47)))
    return locks,leaf,pendant,plume

def eye(near,a):
    # Positive a is the local visible side. At the poles the two eyes
    # share a single projected optical axis. The distant eye leaves the
    # visible hemisphere behind the bridge of the nose.
    d=near
    mid=-20 if d==1 else -22.2
    high=132 if d==1 else 128.4
    sc=1 if d==1 else .983
    turn=.04 if d==1 else -.192
    u=curve(a,[(-180,-40),(-65,-38),(-51,-34.8),(-40,-32.4),(-28,-29.75),
        (-15,-25.9+(mid+20)*.56),(0,mid),(15,-9.1+(mid+20)*.77),
        (30,2+(mid+20)*.48),(45,10.5),(60,15.6),(75,18.99),(90,21),
        (102,26.65),(109,30.1),(180,40)])
    # Upper lid slants by about 3.5 px on one side of the supplied sheet.
    v=mix(high,125.6,e(abs(a),5,87))
    width=curve(a,[(-180,.036),(-59,.041),(-53,.154),(-44,.31),(-30,.598),
        (-15,.86),(0,sc),(21,1.01),(39,.982),(58,.857),(76,.866),
        (90,.835),(103,.394),(111,.08),(180,.034)])
    height=curve(a,[(-180,.4),(-55,.66),(-32,.91),(0,1),(72,.99),(90,.93),
        (107,.78),(115,.53),(180,.46)])
    slope=mix(turn,.082,e(abs(a),6,81))*(1-e(abs(a),91,110))
    alpha=e(a,-52,-46)*(1-e(a,105,111))
    return d*u,v,width,height,d*slope,alpha

def sockets(r):
    for d,side in [(1,'L'),(-1,'R')]:
        # The local frame is centred on the iris. It is never mirrored
        # after the gaze offset, so both irises react to the same target.
        keys=sorted(set(ANG)|{(i*d)%360 for i in (-52,-48,-46,106,109,111)})
        coords={i:eye(d,d*signed(i)) for i in keys}
        def place(x,y,k):
            a=k['Spin'];cx,cy,w,h,slope,_=coords[a]
            oblique=e(d*signed(a),13,80)
            u=cx+x*w*(1-oblique*d*x*.0049)-.0094*y*y*d*oblique*w
            v=cy+y*h*(1-oblique*d*x*.0068)+x*slope
            return u,v+1.83*oblique*e(y,-8,-19)
        socket=r.warp('Orbit'+side,{'Spin':keys},place,r.head,12,12,
            lambda k:coords[k['Spin']][5],box=(-28,-32,28,29))
        # Upper and lower lids rise slightly with an upward glance,
        # without changing the pupil's horizontal range or the blink.
        def lidTravel(x,y,k):
            pitch=k['EyeBallY']
            return x,y-(.54 if pitch>0 else .32)*pitch
        eyelids=r.warp('Lids'+side,{'EyeBallY':SPAN},lidTravel,socket,2,2,
            box=(-27,-32,27,27))
        openKey='Eye'+side+'Open'
        openAxis={openKey:[0,.27,.66,1,1.15]}
        def slit(x,y,k):
            u=(x-255)*d;v=y-132
            p=k[openKey]
            return u,2.14+(v-2.14)*max(.011,p)
        def visible(k):return e(k[openKey],.03,.29)
        z=84 if d>0 else 85
        white=r.piece('Sclera'+side,'Sclera',z,slit,openAxis,visible,eyelids,3,d<0)
        def iris(x,y,k):
            s=1+.151*k['Pupil']
            pitch=k['EyeBallY']
            height=s*(1+.062*max(pitch,0))
            # Keep the centre of the iris on the visible arc at the
            # corners of the eye, where the upper lashes dip.
            dx=k['EyeBallX']
            limit=2.29-.52*abs(dx)+.22*min(k['Pupil'],0)
            return (x-255)*s+5.53*dx,(y-132)*height-pitch*(limit if pitch>0 else 3.54)
        def lens(x,y,k):
            oblique=e(d*signed(k['Spin']),25,91)
            return x*(1-.35*oblique)+d*2.26*oblique,y*(1-.028*oblique)
        lensNode=r.warp('Glass'+side,{'Spin':keys},lens,socket,2,2,
            box=(-22,-22,22,22))
        r.piece('Iris'+side,'Iris',z,iris,
            {'EyeBallX':SPAN,'EyeBallY':SPAN,'Pupil':SPAN,openKey:[0,.17,1.15]},
            lambda k:e(k[openKey],.02,.17),lensNode,3.9,False,white)
        r.piece('LowerLash'+side,'LidLower',z,slit,openAxis,visible,eyelids,4,d<0)
        def lid(x,y,k):
            u=(x-255)*d
            close=1-k[openKey]
            arc=1-e(abs(u),1,15)
            smile=1.9*k['EyeSmile']
            return u,(y-128)*(.83+.17*k[openKey])-4+close*(4.48+(4.16-1.57*smile)*arc)-.325*smile
        r.piece('Lash'+side,'Lash',z,lid,{**openAxis,'EyeSmile':[0,1]},None,eyelids,2,d<0)
        def brow(x,y,k):
            return (x-255)*d,y-132+.76*(1-k[openKey])-2.3*k['EyeSmile']
        r.piece('Brow'+side,'BrowStroke',z,brow,{openKey:[0,1.15],'EyeSmile':[0,1]},None,eyelids,3.8,d<0)

def lips(r):
    def mouth(x,y,k):
        a,q,d=view(k['Spin'])
        mid=at(q,2*d,20.1+1.17*d,29.07,34.3,34.95)
        w=at(q,1,.867,.643,.331,.115)
        return d*mid+x*w,y+155.9-1.82*e(q,4,89)+.1*d*x*e(q,23,85)
    mouthNode=r.warp('Muzzle',SPIN,mouth,r.head,4,4,lambda k:1-e(abs(signed(k['Spin'])),94,107),
                     box=(-18,-15,18,15))
    express={'MouthOpenY':[0,.12,.3,.65,1],'MouthForm':[-1,0,1]}
    def moving(x,y,k):
        s=k['MouthForm'];p=k['MouthOpenY']
        width=.72+.18*p+.2*s
        return (x-277)*width, (y-155.61)*max(.035,p)-s*.039*(x-277)**2+(.41-1.18*s)*p
    r.piece("Smile","SmileMark",83,moving,express,
        lambda k:(1-e(k['MouthOpenY'],.09,.36))*e(k['MouthForm'],.02,.72),mouthNode,2)
    r.piece("Mouth","Voice",83,moving,express,
        lambda k:e(k['MouthOpenY'],.03,.17),mouthNode,1.37)
    r.piece("Quiet","Quiet",83,lambda x,y,k:(x-277,y-156),express,
        lambda k:(1-e(k['MouthOpenY'],.02,.14))*(1-e(k['MouthForm'],.13,.7)),mouthNode,2.9)

def facial(r,locks,leaf):
    # Skin acts as a receiver for the cast fringe shadow. Complete all
    # clipped elements before beginning either iris mask.
    skinNode=r.piece('Head','FacePearl',82,skin,JAW_KEYS,
        lambda k:1-e(abs(signed(k['Spin'])),126,130),r.head,(5.8,1.75))
    def bridge(x,y,k):
        a,q,d=view(k['Spin'])
        return at(q,.38*d,25.16,37.55,43.43,43.1)*d+(x-275.4)*(1-.48*e(q,20,91)),y
    r.piece('Bridge','Bridge',82,bridge,SPIN,
       lambda k:1-e(abs(signed(k['Spin'])),89,104),r.head,4,False,skinNode)
    def cast(x,y,k):
        u,v=fringe(x,y,k)
        return u-1.27*sin(radians(k['Spin'])),v+3.4
    r.piece('ShadeBrow','FringeShade',82,cast,BROW_KEYS,
        lambda k:.71*(1-e(abs(signed(k['Spin'])),43,61)),leaf,7,False,skinNode)
    for d,side in [(1,'L'),(-1,'R')]:
        def shade(x,y,k):
            u,v=lock(x,y,k,d)
            return u+d*2.72,v+1.83
        r.piece('ShadeCheek'+side,'JawShade',82,shade,SPIN,
            lambda k:e(signed(k['Spin'])*d,-35,-21)*(1-e(signed(k['Spin'])*d,63,87)),
            locks,9,d<0,skinNode)
        def blush(x,y,k):
            a=d*signed(k['Spin'])
            center=at(a,-21.5,0,12.4,16.4,26) if a>=0 else at(-a,-21.5,-33,-39,-41)
            width=at(a,1,.98,.91,.78,.2) if a>=0 else at(-a,1,.53,.07,.01)
            return d*(center+(x-254)*width),y-2.5*e(abs(a),15,84)
        r.piece('Cheek'+side,'Flushed',82,blush,{'Spin':list(range(0,361,10)),'Cheek':[0,1]},
            lambda k:k['Cheek']*.92*e(d*signed(k['Spin']),-43,-28)*(1-e(d*signed(k['Spin']),92,106)),
            r.head,8,d<0,skinNode)
    lips(r)
    sockets(r)

@lru_cache(maxsize=None)
def spirePlane(y,a,d):
    # Measured longitudinal midline and front-view axis of the spire.
    # Both layers use the same orbital path. Only the part of the root
    # in front of the hair belongs to the upper layer.
    q=abs(a)
    t=e(y,9,88)
    w=at(q,.79,.91,.987,1,.974,.878,.79) if a>=0 else at(q,.79,.748,.642,.59,.648,.74,.79)
    p=curve(y,[(6,49),(11,42),(16,36),(21,31),(26,29),(31,28),(36,29),
        (41,31),(46,34),(51,36),(56,40),(62,39),(68,33),
        (72,31),(77,29),(83,29),(88,27),(94,27),(99,27)])
    f=curve(y,[(7,55),(20,46.9),(29,43.7),(38,45.4),(47,49.8),(55,56.7),
        (65,59.9),(76,56.9),(86,58.9),(98,58.3)])
    axis=-cos(radians(a))*f-sin(radians(a))*p+6.5*sin(2*radians(a))*t
    axis-=7.1*e(-a,108,144)*(1-e(-a,152,178))
    axis+=(1-t)*e(q,49,81)*(1-e(q,96,119))*(1 if a<0 else 0)*1.91
    v=y+(1-t)*((4.7 if d>0 else .2)*(1-e(q,4,81)+e(q,97,178))+
        (4.2*e(-a,57,81)*(1-e(-a,98,127))))
    return p,w,axis,v

@lru_cache(maxsize=None)
def hornRim(y,front):
    # The outer tangent of the plated horn on each side of the orbit.
    if front:
        return curve(y,[(8,49),(14,42),(20,39),(31,36.9),(36,38.9),(40,41.8),
            (44,46.6),(49,47.8),(53,50.6),(55,53.6),(64,53.2),(69,57.8),
            (75,53.2),(83,50.1),(87,43.3),(94,37.9),(96,32.4),(98,26)])
    return curve(y,[(8,49),(14,31),(20,23.5),(25,22),(30,19),(34,19.9),
        (42,18.8),(48,21.4),(56,26.2),(63,24.7),(70,11.6),(76,10.6),
        (92,14.8),(94,17.7),(96,20.2),(98,25)])

def spires(r):
    for d,side in [(1,'L'),(-1,'R')]:
        def spire(x,y,k,front):
            a=signed(k['Spin'])*d
            p,w,axis,v=spirePlane(y,a,d)
            col=x-700
            if front:
                # The outer rim remains coincident with the far surface.
                # Compress only the advancing inner margin of each row.
                near=abs(a)<90
                h=1-e(a,-24,0) if near else e(a,151,178)
                t=e(y,19,67)
                squeeze=e(h+.56*t-.49,0,.91) if t else 0
                h=min(1,h*1.6)*squeeze
                rim=hornRim(y,near)+(-1.48 if near else 1.48)
                col=mix(col,rim,.897*h)
            return d*(axis-(col-p)*w),v
        keys=both(180,[2,4,7,9,12,14,17,19,21,38,46,65,72,78,82,86,88,92,
            96,102,108,116,129,143,154,157,159,162,164,166,168,171,173,176,178,179])
        r.piece('SpireRear'+side,'ArgentSpire',79.5,lambda x,y,k:spire(x,y,k,False),keys,
            lambda k:1-e(signed(k['Spin'])*d,4,9)+e(signed(k['Spin'])*d,150,154),
            r.head,(6.4,3),d>0)
        r.piece('SpireNear'+side,'ArgentSpire',90.5,lambda x,y,k:spire(x,y,k,True),keys,
            lambda k:e(signed(k['Spin'])*d,-22,-16)*(1-e(signed(k['Spin'])*d,170,178)),
            r.head,(6.4,3),d>0)

@lru_cache(maxsize=None)
def pinFrame(angle):
    a=signed(angle)
    if a<=0:
        cx=curve(-a,[(0,58.3),(12,60.7),(23,61.3),(33,59.27),(47,53.8),
            (60,46.5),(75,34.4),(90,21),(104,6.4),(120,-10.75),(134,-24.6),
            (150,-38),(163,-50.3),(173,-57.6),(180,-61)])
        width=at(-a,.898,.94,.976,1,.98,.948,.898)
    else:
        cx=curve(a,[(0,58.3),(6,57.78),(14,55.66),(22,52.9),(31,48.2),
            (46,42.8),(96,1),(135,-41),(146,-48.1),(155,-53.2),(167,-57.9),(180,-61)])
        width=curve(a,[(0,.898),(7,.769),(14,.547),(20,.315),(25,.132),(29,.013),
            (32,.006),(142,.006),(146,.012),(152,.124),(158,.316),(164,.515),
            (172,.762),(180,.898)])
    return cx,width,1.32*(1-e(abs(a),0,83))+1.48*e(abs(a),96,171)

def ornament(r,pendant):
    def pin(x,y,k):
        a=k['Spin']
        cx,width,lift=pinFrame(a)
        # The hanging drop slips under the hairline as the brooch
        # turns edge-on. Its suspension point does not drift off the ear.
        sink=1-e(width,.006,.345)
        v=y+lift-sink*51.2*e(y,83,179)
        v=mix(103.1+(y-103.1)*.047,v,e(width,.011,.162))
        return cx+(x-721.5)*width,v
    def show(k):
        a=k['Spin']
        return 1-e(a,27,29)+e(a,146,149)
    keys={'Spin':sorted(set(ANG)|{7,12,17,21,23,27,29,31,144,146,149,152,156,159,163,167,173,177})}
    r.piece("Tassel","SilverDrop",95,pin,keys,show,pendant,3.6)
    r.piece("Rosette","SilverKnot",96,pin,keys,show,r.head,4.8)

def ears(r):
    # The ornamented ear has two visible sides. They meet at a single
    # hinge on the reverse three-quarter. The free ear on the other
    # side is uncovered as its temple crosses the eye.
    def bare(x,y,k):
        a=signed(k['Spin'])
        cx=curve(a,[(0,-48.2),(12,-47.75),(24,-45.1),(42,-38.4),(60,-29.1),
            (78,-21.1),(90,-16.5),(100,-7.66),(112,5.58),(124,18.23),(138,31)])
        width=curve(a,[(0,.006),(8,.013),(13,.175),(20,.447),(28,.781),
            (38,1.013),(57,1.048),(79,1.027),(90,1),(103,.881),(114,.619),
            (123,.372),(132,.134),(137,.011),(140,.007)])
        return cx-(x-716.5)*width,128+(y-128)*(.44+.56*e(width,.01,.56))+1.55*(1-e(a,19,84))
    r.piece('EarL','Petal',86,bare,flank(1,0,140,(7,8,11,13,17,21,26,33,38,72,96,103,109,114,118,123,127,132,134,137)),
        lambda k:e(signed(k['Spin']),5,8)*(1-e(signed(k['Spin']),137,140)),r.head,5.2,True)
    def pinned(x,y,k,reverse):
        a=signed(k['Spin'])
        cx,_,_=pinFrame(k['Spin'])
        if a<=0:
            root=cx+curve(-a,[(0,-5),(18,-9.2),(31,-12.45),(48,-13.81),
                (65,-12.97),(79,-9.36),(90,-4.5),(101,-.71),(114,3.13),
                (127,3.71),(138,3.99),(150,5.83),(166,6.76),(180,7.9)])
            w=curve(-a,[(0,.819),(16,.92),(32,.98),(59,1.04),(76,1.03),(90,1),
                (102,.817),(111,.598),(119,.327),(125,.108),(128,.009),
                (131,.079),(139,.252),(150,.457),(166,.702),(180,.819)])
        else:
            root=cx+curve(a,[(0,-5),(18,-3.1),(29,-2.2),(88,2.2),(146,3.3),(180,7.9)])
            w=curve(a,[(0,.819),(9,.714),(16,.531),(22,.319),(27,.124),(31,.006),
                (140,.005),(146,.008),(152,.127),(160,.335),(170,.61),(180,.819)])
        u=root+(x-716.5)*w*(-1 if reverse else 1)
        return u,128+(y-128)*(.49+.51*e(w,.01,.35))+1.55*(1-e(abs(a),19,84))+1.62*e(abs(a),109,172)
    r.piece('EarR','Petal',86,lambda x,y,k:pinned(x,y,k,False),
        flank(1,-130,35,(-129,-128,-126,-123,-119,-114,-109,-103,-98,-93,-87,9,16,21,24,27,29,31,33)),
        lambda k:e(signed(k['Spin']),-129,-128)*(1-e(signed(k['Spin']),31,33)),r.head,5.2)
    keys={'Spin':sorted({0,360,143,146,148,151,154,158,163,167,172,177,183,188,193,198,203,209,214,218,222,226,228,231,232,233}|set(range(140,236,5)))}
    r.piece('EarBehind','Petal',86,lambda x,y,k:pinned(x,y,k,True),keys,
        lambda k:e(k['Spin'],143,146)*(1-e(k['Spin'],232,233)),r.head,5.2,True)

@lru_cache(maxsize=None)
def plumeSection(angle,row,panel):
    # Measure the two sides and their common arch separately. Each row
    # travels over a cylinder while retaining the width of the lock, so
    # its tip can cross its stem without a texture flip or a second curl.
    a,q,d=view(angle)
    s=-1.245*sin(radians(a-39))
    sp=mix(.471+.39*s*s,abs(s),e(abs(s),.08,.69))
    rise=e(q,88,111)*(1-e(q,143,168))
    part=d*(at(q,-5*d,13-3.1*d,24-1.15*d,29.5,24.9,15.8,1*d)-3.1*rise)
    if panel=='Stem':
        core=curve(row,[(20,272.4),(21,271.2),(23,269.06),(25,267.5),(28,266.31),
            (31,265.94),(35,265.73),(38,266.2),(41,266.86),(43,267.43),
            (46,268.8),(49,269.64)])
        width=sp
    elif panel=='Curl':
        core=curve(row,[(20,286.18),(21,287.6),(22,288.4),(24,289.03),(26,289.55)])
        width=sp
    else:
        core=curve(row,[(14,278.9),(15,278.46),(16,278.12),(17,277.8),(18,277.73),
            (19,277.49),(20,277.62)])
        width=mix(.26+.83*s*s,abs(s),e(abs(s),.05,.49))
    center=part+s*(core-269.8)
    center-=d*1.94*e(row,36,21)*e(q,88,112)*(1-e(q,124,158))
    v=row+(13*e(q,91,108)*(1-e(q,121,147))+5.3*rise)*e(row,16,49)
    v+=1.8*e(row,33,51)+4.25*sin(radians(a))**2*e(row,49,15)
    v-=2.65*(1-min(1.,sp))*e(row,49,15)
    return core,center,width,v

def tuft(r,plume):
    # Two lobes meet the cap at the apex. At the two edge-on
    # bearings, the lobe centre lines align and the surface reverses
    # without teleporting the tip to the opposite side of the stem.
    knots=(8,19,27,32,36,38,39,40,41,43,46,52,62,78,87,94,98,102,108,
        113,117,126,136,141,143,152,162,172)
    full=both(180,knots+tuple(range(128,155,2)))['Spin']
    for panel,x0,y0,x1,y1,dx,dy in (
            ('Stem',257,19.95,281.2,54,9,2.63),
            ('Curl',280.96,19.95,294,30,12,5.8),
            ('Peak',257,11,294,20.55,9,5.44)):
        def source(x,y):
            return mix(x0,x1,(x-253)/45),mix(y0,y1,(y-8)/50)
        def pos(x,y,k):
            u,row=source(x,y)
            core,center,width,v=plumeSection(k['Spin'],row,panel)
            return center+orientation*width*(u-core),v
        for orientation,side in ((1,'A'),(-1,'B')):
            def facing(key):
                t=orientation*sin(radians(39-key))
                return e(t,-.044,.001)
            for name,z in (('Whorl',98),('WhorlRear',79.75)):
                def show(k):
                    q=abs(signed(k['Spin']))
                    return facing(k['Spin'])*(1-e(q,101,112) if z>90 else e(q,94,100))
                ids=[i for i,key in enumerate(full) if show({'Spin':key})>0]
                knots=sorted({0,360}|{full[min(len(full)-1,max(0,i+j))] for i in ids for j in (-1,0,1)})
                r.piece(name+panel+side,'Fountain',z,pos,{'Spin':knots},show,plume,(dx,dy),orientation<0,uv=source)

@lru_cache(maxsize=None)
def bannerPlane(y,a):
    # Each profile is an independent sector of the hair, growing out
    # from under the rotating front rather than trading its opacity.
    corner=curve(a,[(5,6),(18,14),(28,19),(36,22.6),(44,25.6),
        (53,28.94),(64,31.7),(78,33.4),(90,33.65),(99,36.26),(108,40.8),
        (118,44.72),(129,43.5),(140,43.2),(147,43.1)])
    rear=curve(a,[(5,5.75),(18,3.3),(28,-5.1),(36,-21.3),(44,-30.5),
        (53,-34.5),(64,-33.6),(78,-30.1),(90,-25.71),(99,-14.4),(108,-2.2),
        (118,12.75),(129,32.4),(140,42.92),(147,43)])
    tip=curve(a,[(5,6.08),(18,18.5),(28,32.4),(36,39.1),(44,45.44),
        (53,50.88),(64,54.59),(78,56.7),(90,56.9),(99,56.54),(108,55.28),
        (118,54.01),(129,48.9),(140,43.5),(147,43.19)])
    # The lower edge slowly descends out of the front locks, tracing
    # the socket. Its root sinks under the crown on the return arc.
    v=79+(y-79)*(.26+.74*e(a,19,61))
    v-=6.1*(1-e(a,48,68))*e(y,72,133)
    v+=e(a,94,127)*(14*e(y,117,43)-12.6*e(y,91,159))
    v=mix(v,111.7+(y-96)*.073,e(a,108,133))
    return rear,corner,tip,v

def lateral(r,leaf):
    for d,side in [(1,'L'),(-1,'R')]:
        def banner(x,y,k):
            a=signed(k['Spin'])*d
            rear,corner,tip,v=bannerPlane(y,a)
            u=700-x
            if u<33.65:
                u=mix(rear,corner,(u+25.71)/59.36)
            else:
                u=mix(corner,tip,(u-33.65)/23.25)
            u-=6*e(a,26,49)*(1-e(a,61,86))*e(y,91,146)*e(700-x,-27,6)*(1-e(700-x,14,30))
            # The distal side of the forelock rolls inside the temple.
            u=mix(u,31.8+.039*(700-x)+.61*(a-122),e(a,109,133))
            return d*u,v
        keys=flank(d,5,150,(13,23,33,38,43,47,52,57,62,69,93,98,103,108,113,118,123,128,132,137,142,147))
        r.piece('ProfileFringe'+side,'LateralFringe',88.8,banner,keys,
            lambda k:e(d*signed(k['Spin']),5,10)*(1-e(d*signed(k['Spin']),147,150)),leaf,4,d>0)
        # A lip at the top of the same material passes over the front
        # panel as it recedes. No additional contour is interpolated.
        def lip(x,y,k):
            a=signed(k['Spin'])*d
            u,v=banner(x,y,k)
            reach=e(a,39,59)
            return mix(d*21.3,u,.017+.983*reach),mix(56,v,.025+.975*reach)
        r.piece('Crest'+side,'ProfileCrest',89.22,lip,
            flank(d,35,150,(36,38,42,44,47,49,52,54,57,59,62,66,69,
                            93,98,103,108,113,118,123,128,132,137,142,147)),
            lambda k:e(d*signed(k['Spin']),38,40)*(1-e(d*signed(k['Spin']),147,150)),leaf,4,d>0)

def build(r):
    locks,leaf,pendant,plume=bones(r)
    def cap(x,y,k):
        a,q,d=view(k['Spin'])
        t=e(q,6,83)*(1-e(q,97,153))
        near=d*(x-1261)
        scalp=e(near,-38,53)
        lip=e(y,75,153)
        u=near-t*(12.5+scalp*(4.6+30.8*lip*(1-e(q,94,125))))
        # The margin near the ear slides behind the visible lock,
        # remaining inside the long-hair silhouette through the turn.
        u-=at(q,0,2.8,3.41,5.23,24.1,8.19,0)*e(y,103,154)*e(near,-12,61)
        return d*u,y+lip*3.1*t
    r.piece('CrownBack','PearlCap',80,cap,SPIN,None,r.head,7.7)
    for d,side in [(1,'L'),(-1,'R')]:
        # The inner row is seated under the cap. Its lower edge descends
        # behind the jaw, then rolls inward again as the nape turns away.
        def underside(x,y,k):
            a=d*signed(k['Spin'])
            tide=e(y,120,202)
            exposure=e(a,86,113)*(1-e(a,126,163))
            u=(x-1261)*at(a,.71,.71,.71,.72,.85,.96,1)+at(a,0,0,0,-8,-3,9,16)+2.2*tide
            return d*(u*(.53+.47*exposure)),120+(y-120)*(.12+.88*exposure)-4*tide
        r.piece("Velvet"+side,"BackNape",79.82,underside,
            flank(d,80,170,(86,93,98,102,107,113,117,126,133,142,158,163)),
            lambda k:e(d*signed(k['Spin']),81,85)*(1-e(d*signed(k['Spin']),163,167)),locks,6,d<0)
        def around(x,y,k):
            a=d*signed(k['Spin'])
            root=curve(a,[(74,-6),(90,-3.1),(102,8.6),(113,17.5),(124,23.5),
                (137,28.3),(151,35.7),(166,42.4),(180,48)])
            shoulder=e(y,122,206)
            mid=curve(y,[(60,1281.4),(83,1293),(99,1301.24),(117,1306.63),
                (133,1310.28),(153,1316.17),(170,1325),(180,1331.78),(197,1346.81),(211,1361)])
            w=curve(a,[(80,.008),(85,.01),(90,.21),(102,.69),(115,.925),
                (132,.812),(145,.695),(153,.465),(162,.168),(170,.009)])
            scale=curve(a,[(80,.07),(90,.48),(99,.81),(111,1),(132,.962),
                (145,.83),(155,.63),(164,.36),(170,.056)])
            anchor=root+5.1*e(y,64,119)*(1-e(y,116,179))
            anchor+=shoulder*at(a,0,0,-2.2,-12.6,-5.27,3.17,10.31)
            return d*(anchor+(x-mid)*w),102+scale*(y-102-.12*shoulder*(x-mid)*e(w,.20,.69))
        r.piece("UnderEar"+side,"AroundEar",81.33,around,
            flank(d,80,175,(84,88,93,98,102,106,112,118,124,130,136,142,148,153,157,162,166,171)),
            lambda k:e(d*signed(k['Spin']),80,84)*(1-e(d*signed(k['Spin']),170,173)),
            locks,(7.5,7),d<0)

        # The distant curl travels behind the cheek. The leading edge
        # and a single flyaway trace the profile from under the fringe.
        def behind(x,y,k):
            a=d*signed(k['Spin'])
            under=e(a,48,81)*(1-e(a,90,106))
            u=700-x-(18.3*(1-under)+.85+3.46*e(y,124,169)+7.3*e(y,134,172))
            v=y-e(y,120,178)*(7.1+10.2*(1-under))
            return d*u,129+(v-129)*(.59+.41*under)
        r.piece("FarTemple"+side,"BridgeLock",81,behind,flank(d,40,115,(47,53,58,64,71,77,88,94,98,102,107)),
            lambda k:e(d*signed(k['Spin']),42,47)*(1-e(d*signed(k['Spin']),106,111)),locks,6,d>0)
        def nape(x,y,k):
            a=d*signed(k['Spin'])
            release=curve(a,[(20,.04),(29,.095),(39,.26),(48,.48),(57,.681),(68,.87),
                (81,.977),(90,1),(99,.941),(106,.716),(113,.364),(121,.126),(128,.022)])
            w=at(a,.22,.63,.84,1,.72)*(.075+.925*release)
            mid=at(a,3,6,12,20.65,26.21)
            return d*(mid+(679.35-x)*w),143.34+(y-143.34)*release
        r.piece("Beneath"+side,"SoftNape",76,nape,flank(d,20,130,(29,34,39,43,48,53,57,63,68,74,81,88,93,98,103,108,113,118,123,128)),
            lambda k:e(d*signed(k['Spin']),20,25)*(1-e(d*signed(k['Spin']),124,129)),locks,5,d>0)
        def leading(x,y,k):
            a=d*signed(k['Spin'])
            margin=curve(a,[(47,-18),(58,-8.21),(66,-3),(73,-.91),(82,-.14),(90,0),
                (95,-2.19),(101,-7.51),(109,-16.87)])
            shorten=e(a,91,107)+(1-e(a,49,69))
            return d*(700-x+margin),y+shorten*(93.48-y)*.66
        r.piece("Fly"+side,"FaceThread",81.56,leading,flank(d,45,115,(47,53,58,63,68,74,78,83,88,93,97,101,106,109)),
            lambda k:e(d*signed(k['Spin']),46,49)*(1-e(d*signed(k['Spin']),109,112)),leaf,5,d>0)
    ears(r)
    facial(r,locks,leaf)
    lateral(r,leaf)
    r.piece("Forelock","IvoryFringe",89,fringe,BROW_KEYS,
        lambda k:1-e(abs(signed(k['Spin'])),77,80),leaf,(5,5))
    for d,side in [(1,'L'),(-1,'R')]:
        r.piece("Temple"+side,"PorcelainLock",91,lambda x,y,k:lock(x,y,k,d),
            flank(d,-55,165,LOCK_KNOTS),lambda k:e(signed(k['Spin'])*d,-54,-51)*
            (1-e(signed(k['Spin'])*d,162,165)),locks,(4,5),d<0)
    spires(r)
    def rear(x,y,k):
        a=k['Spin']
        center,_,_=pinFrame(a)
        reach=e(abs(signed(a)),133,178)
        return center+18.9+(x-1218.9)*(.009+.991*reach),122+(y-122)*(.071+.929*reach)
    r.piece("RearWisp","RearSweep",97,rear,both(180,(133,138,143,148,153,158,163,168,173,178)),
        lambda k:e(abs(signed(k['Spin'])),130,134),leaf,4)
    ornament(r,pendant)
    tuft(r,plume)
