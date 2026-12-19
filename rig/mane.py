"""Crown-to-hip hair. Positive angles turn from the front towards screen right."""
from common import *

def build(r):
    # The parting, jaw and back hair have one neck pivot. Only the free
    # lengths are allowed to slip as the dress and wings pass behind them.
    def root_offset(x,y,k):
        return x+2.9*k['AngleX']/30*(1-e(y,120,260)),y
    comb=r.warp("Nape",{'AngleX':[-30,30]},root_offset,parent=r.neck,
        box=(-360,-55,360,566),cols=3,rows=20)
    def section(name,start,end,flex,phase):
        def move(x,y,k):
            w=k['HairBack']
            h=e(y,max(146,start),end)
            t=e(y,125,274)
            d=k['Profile']
            speed=k['HairFront']
            # Local tangent springs. When walking the wind is defined in
            # the direction of travel. In a turn it is in screen space.
            draft=w*(1+d-abs(d))
            shift=flex*(draft*(44*h-10*sin(pi*h))+speed*(4*t+phase*8*h))
            return x+shift,y-flex*(h*9*w*w+(x/170)*(4*w*h+2.2*t*speed))
        return r.warp(name,{'HairFront':[-1,1],'HairBack':SPAN,'Profile':SPAN},move,
              parent=comb,cols=4,rows=20,box=(-320,-10,320,573))
    under=section('ManeBacking',120,358,.42,.24)
    locks=section('ManeLength',130,389,.68,.76)
    wisp=section('ManeFly',91,319,1.08,.19)
    veil=section('ManeRib',149,423,.92,-.51)
    curl=section('ManeEnds',180,478,1.19,-.72)
    def lining(x,y,k):
        u=x-275
        a=radians(k['Spin'])
        side=sin(a)
        return u*(1-.384*side*side)-side*mix(24,90,e(y,110,348)),y
    r.piece('Hinter','Lining',7,lining,SPIN,parent=under,step=17)
    # Bearing tables in model space. One lock keeps the same painted
    # strand throughout an orbit, only its projected centre and section
    # change. The far strand travels inside the silhouette at the profile.
    @lru_cache(maxsize=None)
    def field(v,a):
        return curve(a,tuple(zip(range(0,181,15),v)))
    def bearing(a,front,far):
        return field(front,a) if a>=0 else field(far,-a)
    @lru_cache(maxsize=24000)
    def wheel(a):
        # The shoulder locks turn round the ribcage. Centre measured at
        # y=122 and y=307; the outer end winds behind the wing spar.
        root=bearing(a,(65,70,74,76,73,67,62,64,71,74,72,70,65),
                       (65,49,31,13,-9,-27,-44,-27,-8,14,33,50,65))
        end=bearing(a,(123,130,134,133,122,111,106,110,123,132,135,130,123),
                      (123,98,70,36,0,-40,-84,-40,0,36,70,98,123))
        breadth=bearing(a,(1,.987,.937,.833,.676,.518,.423,.53,.718,.847,.952,.987,1),
                         (1,.924,.77,.59,.438,.33,.316,.34,.46,.61,.77,.932,1))
        return root,end,breadth
    @lru_cache(maxsize=24000)
    def ribs(q):
        # Extra hand-set knots near the two shoulder projections. The
        # lateral mass emerges from under the lining at a shallow bearing.
        cap=field((0,15,30,44,52,60,60,58,52,41,30,13,0),q)
        belly=field((0,38,72,97,108,114,111,112,103,85,63,30,0),q)
        tip=field((0,39,77,115,133,143,148,148,137,106,76,32,0),q)
        width=field((.111,.338,.586,.799,.931,.986,1,.945,.824,.67,.52,.294,.111),q)
        return cap,belly,tip,width
    pieces=(('Arc',8,wisp,1.12),('Outer',8.1,locks,.7),('FrostLine',8.24,wisp,1),('Ripple',8.32,wisp,1))
    for d,code in [(-1,'R'),(1,'L')]:
        for i,(tx,z,warp,depth) in enumerate(pieces):
            def swathe(x,y,k):
                a=d*signed(k['Spin'])
                lead,trail,width=wheel(a)
                f=e(y,107,272)
                g=e(y,248,410)
                u=275-x
                dist=mix(lead,trail,f)
                bow=sin(2*radians(a))
                cx=mix(65,123,f)
                # Each flyaway sits slightly off the main ribbon.
                radius=dist+(u-cx)*width+bow*(depth-.7)*13*g
                return -d*radius,y-(1-width)*(9*f+23*g)
            r.piece('Edge'+code+tx,tx,z,swathe,SPIN,None,warp,step=11,flip=d<0)
        for i,(tx,wp) in enumerate([('Spun',wisp),('Rapids',curl),('Length',locks),('Shaded',locks)]):
            def flank(x,y,k):
                q=max(0,d*signed(k['Spin']))
                cap,belly,tip,width=ribs(q)
                upper=e(y,87,255)
                lower=e(y,245,427)
                center=mix(mix(cap,belly,upper),tip,lower)
                base=mix(mix(60,111,upper),148,lower)
                x=center+(x-700-base)*width
                x+=sin(radians(q*2))*(6 if i==0 else -9 if i==1 else 0)*upper
                return -d*x,y-(1-width)*(43*upper+22*lower)
            r.piece('Cascade'+code+tx,tx,8.51+.1*i,flank,SPIN,None,wp,step=11,flip=d>0)
    # Lock the curls to a common hairline all the way down. Shoulder,
    # belt and end loops follow the turn in that order. A profile occludes
    # the full length along one seam beside the wing.
    cascade=(('BackFalls',locks),('BackRope',veil),('BackReel',veil),
             ('BackSpindrift',curl),('BackScarf',veil),('BackSatin',locks))
    keys={'Spin':sorted(set(ANG+[91,92,94,97,102,107,112,117,122,127,132,137,
                                 223,228,233,238,243,248,253,258,263,266,268,269]))}
    def back(x,y,k):
        a=signed(k['Spin'])
        q=abs(a)
        cross=sin(radians(a))
        f=e(y,108,300)
        g=e(y,282,438)
        tip=e(y,92,461)
        delay=4.75*tip
        spread=e(q,91+delay,123+delay)
        show=e(q,103+delay,175)
        tight=1-e(q,138,180)
        span=.012+.63*spread+.358*show
        # The outside is visible first. The broad root rolls over the
        # leading rib while the heavy lengths still hug the far arm.
        root=51-20*e(q,94,159)
        middle=115-69*e(q,101,143)
        foot=148-53*e(q,118,159)
        radius=mix(mix(root,middle,f),foot,g)
        center=mix(6,51,f)+8*g
        spread_x=(x-1261-center*tight*(.67-.31*cross))*span
        u=spread_x-cross*radius
        lift=(22*tip+5*sin(pi*tip))*(1-show)
        return u,y-lift
    def reveal(k):
        return float(abs(signed(k['Spin']))>90)
    for i,(tx,wp) in enumerate(cascade):
        r.piece('Plait'+tx,tx,72+.24*i,back,keys,reveal,wp,step=9)
