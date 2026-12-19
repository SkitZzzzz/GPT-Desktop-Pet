"""Sectional key shapes for the high collar, open skirt and sleeve assembly.
The three main bearings map to the supplied drawing in its native units.
Each material passes around the waist on its own section. Coats and
slippers share the same hip pivot but not the same follow-through.
"""
from common import *
from functools import lru_cache

front={'Spin':list(range(0,81,5))+list(range(280,361,5))}
back={'Spin':list(range(100,261,5))}
profile={1:{'Spin':[0]+list(range(10,171,5))+[360]},
        -1:{'Spin':[0]+list(range(190,351,5))+[360]}}
# More keys at the shoulder and hip handovers. Each seam follows a
# different meridian instead of crossfading the whole silhouette at once.
front['Spin']=sorted(set(front['Spin']+[33,38,42,44,47,48,51,53,56,58,302,304,307,309,312,313,316,318,322,327]))
for v in profile.values():
    ramp=(33,37,39,42,43,46,47,49,52,53,57,123,127,131,134,138,142)
    v['Spin']=sorted(set(v['Spin']+[a if v['Spin'][1]<90 else 360-a for a in ramp]))

def signed_stance(k):
    a=signed(k['Spin'])
    return abs(a),1 if a>=0 else -1

# The near and far edges, and the raised centre of each arched cross section.
# Each section describes an interval of the cut panel, not of its transparent
# atlas rectangle. This allows a tall embroidered panel to turn as a volume.
shaft=(
 ((140,-17,18),(175,-16,21),(190,-25,25),(205,-54,53),(225,-57,58),(259,-56,57),
  (279,-49,50),(310,-41,42),(326,-40,41),(349,-50,52),(386,-66,63),(415,-63,59)),
 ((140,-21,12),(175,-20,15),(190,-20,25),(205,-24,32),(225,-43,34),(244,-67,36),
  (259,-74,34),(276,-70,31),(284,-61,28),(315,-54,28),(338,-54,27),(370,-58,31),(415,-59,39)),
 ((140,-17,17),(176,-17,17),(190,-29,27),(205,-65,63),(228,-70,70),(260,-61,61),
  (290,-50,50),(318,-41,42),(347,-49,49),(394,-65,66),(423,-66,64)))
panel=(
 ((345,-60,58),(389,-77,76),(446,-68,85),(538,-50,91),(645,-23,103),
  (756,-1,127),(830,14,160),(888,37,197),(954,71,272),(1008,104,250)),
 ((350,-58,42),(389,-61,46),(470,-63,58),(565,-51,66),(657,-29,83),
  (750,-5,114),(825,7,149),(885,21,195),(944,65,279),(1008,105,253)),
 ((355,-57,56),(394,-70,69),(468,-80,79),(615,-109,103),(732,-123,111),(849,-144,140),
  (896,-176,186),(920,-218,211),(953,-245,249),(981,-216,206),(1008,-179,174)))
lining=(
 ((360,-47,54),(469,-91,94),(621,-152,114),(768,-179,145),(940,-189,174)),
 ((360,-49,38),(469,-61,51),(621,-72,73),(768,-87,78),(940,-110,119)),
 ((360,-57,57),(469,-70,73),(621,-101,104),(768,-118,120),(940,-199,210)))
tables=(shaft,panel,lining)
@lru_cache(maxsize=12000)
def section(y,which,s):
    guide=tables[which][s]
    lo=curve(y,[(p,a) for p,a,b in guide])
    hi=curve(y,[(p,b) for p,a,b in guide])
    return .5*(lo+hi),.5*(hi-lo)

@lru_cache(maxsize=80000)
def project_section(y,which,v,a,d):
    j=0 if a<=90 else 2
    t=a if a<=90 else 180-a
    # The belt, fitted panels and lining go around the same hip. The
    # loose bottom edge alone trails the high seam by a few degrees.
    w=e(t,0,90)
    if which==1:w=mix(w,e(t,6,90),.70*e(y,504,942))
    if which==2:w=mix(w,e(t,4,84),.67*e(y,449,846))
    c,h=section(y,which,j)
    cs,hs=section(y,which,1)
    cc=mix(c,-d*cs,w)
    hh=mix(h,hs,w)
    # Simulate the longer diagonal across the garment when the near plane
    # crosses in front of the far seam. Pull the centre toward the silhouette.
    wind=sin(radians(2*t))
    hh*=1+(.115 if which==0 else .042)*wind*wind
    slip=(.34 if which==0 else .17 if which==1 else .07)*wind
    if which==0:slip*=.35+.65*e(y,185,285)
    gain=d*(1 if v==0 else -1 if v==2 else (-1 if j==0 else 1))
    c0,h0=section(y,which,v)
    if v==1:c0*=(-d)
    return c0,h0,cc,hh,gain*slip

def section_x(x,y,which,v,a,d):
    c,h,cc,hh,bend=project_section(y,which,v,a,d)
    z=(x-c)/h
    # Extend the tangent into the empty texture margin, never reversing UVs.
    t=max(-1.,min(1.,z))
    u=z+bend*(1-t*t-2*t*(z-t))
    return cc+hh*u

# Coordinates at the outer edge of the halter and along the armhole.
# Positive coordinates point toward the direction the torso is turning.
facing=(
 ((143,-16,19),(176,-18,20),(187,-19,22),(199,-47,49),(215,-30,30),(221,-26,27),
  (240,-49,50),(254,-55,56),(267,-54,54),(281,-47,48),(305,-41,42),(322,-39,40),
  (341,-47,48),(365,-52,55),(395,-46,49)),
 ((140,-12,22),(160,-14,22),(175,-17,22),(190,-27,23),(195,-31,24),(205,-35,26),
  (215,-37,32),(220,-37,38),(225,-38,47),(230,-38,55),(235,-38,62),(240,-37,67),
  (250,-36,73),(260,-34,75),(270,-31,73),(275,-30,71),(285,-28,62),(300,-25,61),
  (315,-25,58),(335,-27,55),(355,-31,57),(380,-35,60),(405,-38,60)),
 ((142,-17,17),(175,-17,17),(189,-33,33),(201,-59,60),(220,-70,69),(243,-68,65),
  (262,-60,59),(280,-53,51),(301,-44,44),(324,-42,42),(350,-49,48),(377,-59,61),(403,-65,66)))
@lru_cache(maxsize=10000)
def pattern(y,v):
    guide=facing[v]
    return curve(y,[(z,p) for z,p,q in guide]),curve(y,[(z,q) for z,p,q in guide])
@lru_cache(maxsize=5000)
def edge(y):
    return curve(y,[(141,5),(180,14),(196,4),(217,22),(234,28),(254,26),(276,17),
          (296,4),(308,4),(322,5),(339,8),(357,18),(398,21)])

def three(t,p,q):
    # Three matched lines on the near edge, fold and horizon.
    return q*t/p if t<=p else q+(t-p)*(1-q)/(1-p)

@lru_cache(maxsize=48000)
def chest_row(y,a,d,v):
    lo,hi=pattern(y,v)
    if v!=1 and d<0:lo,hi=-hi,-lo
    cs,hs=section(y,0,1)
    _,_,c,h,_=project_section(y,0,v,a,d)
    sl,sr=pattern(y,1)
    # Rest silhouettes follow the original ink rather than the margin of
    # the texture. Side-view shoulder volume comes around on the same rib.
    a1=e(a,0,90) if a<=90 else e(a,180,90)
    hand=e(y,182,218)*e(y,298,250)
    il=-h+d*c; ir=h+d*c
    il+=a1*(sl-(-cs-hs)); ir+=a1*(sr-(-cs+hs))
    rim=mix(.48,max(.22,min(.65,(edge(y)-sl)/(sr-sl))),e(y,212,246))
    bias=.05+.085*hand
    # Track a single meridian on the collar, sternum and waist. The
    # silhouette is measured on the same section as the side panel.
    arc=sin(radians(min(90,a)))
    side=mix(bias,rim,mix(e(a,3,88),arc,.42))
    # Turning behind the shoulder brings the side binding toward the front.
    side+=.14*e(a,94,148)
    if v==0:
        l,r=pattern(y,0)
        if d<0:l,r=-r,-l
        # The opening is wider at the shoulders than across the narrow throat.
        shift=e(y,183,202)*e(y,252,211)
        shoulder=max(0,(l-il)/(ir-il))
        start=mix(shoulder,side,e(a,1,34))
        start=mix(start,.99,e(a,48+7*hand,86))
        end=1-min(.27,(ir-r)/(ir-il))*e(a,51,0)*shift
        end=max(.995 if a>55 else .74,end)
        meridian=.5+(.419-.044*e(y,209,184))*arc
        stripe=min(.87,(max(start+.001,meridian)-start)/max(.01,end-start))
        stripe=max(.25,stripe)
        return lo,hi,il+start*(ir-il),il+end*(ir-il),.5,stripe
    if v==2:
        amount=e(a,93+3*hand,148)
        end=.012+.988*amount
        return lo,hi,il,il+end*(ir-il),.5,.28+.22*amount
    return lo,hi,il,ir,rim,side

def bodice(x,y,v,a,d):
    lo,hi,left,right,p,q=chest_row(y,a,d,v)
    t=(d*x-lo)/(hi-lo)
    u=t if 0<t<1 else sat(t)+.25*(t-sat(t))
    return d*mix(left,right,three(u,p,q))

# Project the three natural panels on a single rounded silhouette.  The
# leading edge of one panel turns beneath the next one in texture space.
# A vanishing tangent still owns a positive area, even in empty UV padding.
@lru_cache(maxsize=100000)
def dart(y,a):
    sway=-1.3*e(y,442,709)-2.7*e(y,636,957)+.65*sin((y-377)*.014)*e(y,423,590)
    return (e(a+sway,15,77),e(a+sway,4,60),
            e(a+sway*.61,99,157),e(a+sway*.61,87,143))

def facet(v,x,y,a,d):
    # The train drags on the floor. Its ripples turn on the same vertical
    # ruling below the ankle, preserving the width of every scallop.
    drag=.44*sin(radians(a*2))**2
    if v==1 and a>90:drag=0
    if v==2:drag=.19*e(a,90,108)*e(a,166,132)
    guide=mix(y,961,drag*e(y,844,941))
    c,h,C,H,_=project_section(guide,1,v,a,d)
    t=.5*(1+d*(x-c)/h)
    f,s,b,k=dart(y,a)
    if v==0:
        t0,t1=f,1.
        bow=.85*f
    elif v==1:
        t0,t1=b,s
        bow=.82*(b+s-1)
    else:
        t0,t1=0.,mix(k,e(a,89,113),e(y,661,882))
        bow=-.83*(1-k)
    # Outside the painted area, extend the end tangent.  The visible edge
    # can slide round the horizon without flipping a single triangle.
    limit=sat(t)
    outside=t-limit
    t+=bow*(limit*(1-limit)+(1-2*limit)*(t-limit))
    span=max(.010,t1-t0)
    if v!=2 and y>636 and a>12:
        def fold(t):
            return .5*(t+span-((t-span)**2+.0025)**.5)
        q=limit if v==0 else 1-limit
        u=(fold(q)-fold(0))/(fold(1)-fold(0))
        u=mix(u if v==0 else 1-u,limit,.055)
        t=mix(t,u+.22*outside,e(y,636,880)*e(span,1,.52))
    p=t0+span*t
    return C+d*H*(p*2-1)

# A single curved chain follows the waist. The stitched links are projected
# onto the same arc throughout the turn, then drop vertically under gravity.
@lru_cache(maxsize=32000)
def loop(a,d):
    w=e(a,0,90);rear=e(a,90,180)
    return mix(mix(4,d*9,w),0,rear),mix(mix(76,53.5,w),72,rear)

@lru_cache(maxsize=98000)
def wire(x,a,d):
    front=curve(x,[(-84,409),(-73,405),(-50,390),(-34,400),(-10,413),(24,428),(55,439),(75,443),(83,441)])
    side=curve(d*x,[(-50,417),(-22,435),(3,443),(22,441),(51,429),(67,411)])
    rear=curve(x,[(-80,440),(-57,443),(-25,445),(0,433),(25,445),(57,443),(80,440)])
    return mix(mix(front,side,e(a,0,90)),rear,e(a,90,177))

@lru_cache(maxsize=9000)
def binding(x,a,d):
    # At one quarter turn the asymmetric front drape flows into the arc
    # above the side opening. The low point travels around the waist.
    front=curve(x,[(-1,399),(-.93,377),(-.76,358),(-.52,368),(-.13,380),
        (.22,381),(.57,371),(.7,366),(.86,379),(1,408)])
    side=curve(d*x,[(-1,407),(-.9,378),(-.55,369),(-.09,365),(.31,366),(.7,376),(1,384)])
    rear=curve(x,[(-1,403),(-.87,375),(-.38,377),(.04,388),(.58,383),(.86,379),(1,401)])
    # A diagonal pull raises the seam over the turning hip. The loose
    # opposite edge falls with the pleats, so it never flattens into a bar.
    u=d*x
    crest=sin(radians(2*min(90,a)))**2
    pull=(7.6*exp(-((u+.35)/.53)**2)-8.2*exp(-((u-.57)/.38)**2))*crest
    return mix(mix(front,side,e(a,5,83)),rear,e(a,98,177))+pull

def jewels(r,parent):
    def yoke(x,y,k):
        a,d=signed_stance(k)
        c,h=loop(a,d)
        v=(x-106)/100
        w=sat((v+1)*.5)*2-1
        bias=.448*sin(radians(signed(k['Spin'])*2.))-.074*d*e(a,49,90)*e(a,139,91)
        t=v+bias*(1-w*w-2*w*(v-w))
        yy=y+(binding(t,a,d)-380)*e(y,498,380)
        return c+h*t,yy
    r.piece("SilkBinding","Yoke",38.4,yoke,SPIN,parent=parent,step=(7,10))
    def strap(x,y,k):
        a,d=signed_stance(k)
        c,h=loop(a,d)
        rim=sin(radians(k['Spin']+17))
        px=c+h*rim
        py=wire(px,a,d)
        u=(x-3)/169
        reach=min(17*cos(radians(k['Spin']+17)),.77*h*(1-rim))
        return px+u*reach+(y-7)*.81,mix(py,binding(rim+reach/h,a,d)+1.8,u)
    r.piece("ChainHook","Wire",38.47,strap,SPIN,
            lambda k:e(signed((k['Spin']+17)%360),86,74)*e(signed((k['Spin']+17)%360),-88,-77),
            parent,step=(12,8))

    def cord(x,y,k):
        a,d=signed_stance(k)
        c,h=loop(a,d)
        t=(x-87.5)/84.5
        xx=c+h*t
        return xx,wire(xx,a,d)+(y-7)
    r.piece("Belt","Wire",38.48,cord,SPIN,parent=parent,step=(5,8))
    for s,label in [(-1,'L'),(1,'R')]:
        def charm(x,y,k):
            a,d=signed_stance(k)
            near=s*d<0
            sourceX=220.9 if s<0 else 338.6
            sourceY=385.4 if s<0 else 403.8
            w=e(a,0,90); r=e(a,90,180)
            if near:
                cx=curve(a,[(0,-54.1 if s<0 else -63.6),(23,-42),(45,-16),(65,7),(90,22.45),
                    (111,36),(132,49),(151,55),(180,54.5)])
                cy=mix(mix(sourceY,402,w),398,r)
                scale=1-.06*sin(radians(2*a))**2
            else:
                far=curve(a,[(0,54.1 if s<0 else 63.6),(19,66.7),(39,68),(61,64),(100,62),(125,64),(143,68),(160,63),(180,54.5)])
                cx=far if a<92 else -far
                cy=mix(sourceY,398,w)
                scale=1-.97*e(a,9,51)*e(a,174,141)
            return d*cx+(x-sourceX)*scale,cy+(y-sourceY)
        def visible(k):
            a,d=signed_stance(k)
            return 1 if s*d<0 else e(a,51,44)+e(a,138,145)
        r.piece('BeltFlower'+label,'Flower'+label,39.32,charm,SPIN,visible,parent,step=6)
    # Each pendant has its own longitude. The edge-on ones roll out of the
    # silhouette, without sliding over the rosette on the next side.
    for idx,phase in enumerate([-180,-160,-140,-107,-73,-46,17,46,73,107,140,160]):
        long=abs(phase) in (180,107,73)
        def place(k):
            a,d=signed_stance(k)
            angle=signed((k['Spin']+phase)%360)
            c,h=loop(a,d)
            cs=cos(radians(angle))
            x=c+h*sin(radians(angle))
            return x,wire(x,a,d),max(.025,min(1,.07+cs*3.12)),a,d,cs
        def charm(x,y,k):
            px,py,wide,a,d,co=place(k)
            if long:
                ox,oy=347,444
                if abs(phase)==73:
                    length=1 if phase>0 else e(a,14,74)
                    if phase<0:py-=12*e(a,49,0)
                else:
                    length=1 if abs(phase)==180 else e(a,99,155)
            else:
                ox,oy=299,427
                length=.92
            dy=y-oy
            if long:
                stem=min(70,max(-12,dy))
                wide*=1-.74*(1-length)*e(y,520,502)
                return px+(x-ox)*wide,py+dy-stem*.96*(1-length)
            return px+(x-ox)*wide,py+dy*length
        def show(k):
            px,py,wide,a,d,co=place(k)
            return e(co,.015,.16)*(e(a,26,44) if phase==-46 else e(a,123,149) if phase==-180 else 1)
        r.piece('Pendant'+str(idx),'Drop' if long else 'Bell',63 if phase==-180 else 38.67,
            charm,SPIN,show,parent,step=(10,12))

def dress_base(r):
    def position(address,v):
        def pose(x,y,k):
            a,d=signed_stance(k)
            if v==1:x=(700-x)*d
            else:x-=275 if v==0 else 1261
            if address==0:
                xx=bodice(x,y,v,a,d)
            elif address==1:
                xx=facet(v,x,y,a,d)
            else:
                xx=section_x(x,y,address,v,a,d)
            if v==0 and address==0:
                y-=3.4*e(a,20,54)*e(y,210,279)*e(y,380,283)
            if v==0 and address==1 and d>0:
                y+=18.7*e(a,0,54)*e(y,344,379)*e(y,563,415)
            if v==0 and address==1 and d<0:
                c=project_section(y,1,v,a,d)[2]
                xx=mix(xx,c,.23*e(a,50,77)*e(y,709,940))
                y-=2.4*e(a,26,52)*e(y,347,379)*e(y,502,411)
            if d>0 and v!=2 and address>0:
                q=e(a,19,44)*e(a,78,51)
                y-=33*q*e(y,711,985)
            if v==0 and address==2:
                tuck=e(a,16,69)
                xx*=1-(.37+.52*e(y,469,841))*tuck
                if d<0:xx+=133*e(a,16,58)*e(y,510,811)
                y-=tuck*(11+47*e(y,758,958))*e(y,518,896)
            if v>0 and address==0:
                edge=e(d*xx,1,58)*e(y,173,225)*e(y,330,268)
                xx-=d*19*edge*(e(a,151,122) if v==2 else e(a,100,126))
                if v==1:
                    # Recede under the nearby sleeve. Taper the narrow side
                    # strip into the waist instead of exposing the flat armhole.
                    roll=e(y,251,306)*e(y,374,327)*e(a,91,69)*e(a,12,31)
                    xx+=d*10.8*roll*e(d*xx,1,-33)
                    xx*=1-.33*e(a,31,6)*e(y,183,214)*e(y,291,243)
                    xx-=d*10*e(a,108,133)*e(y,192,245)*e(y,320,288)*e(d*xx,5,53)
            if v==1 and address==2:
                q=e(a,7,67)*e(a,162,115)
                xx*=.15+.85*q
            if v==2 and address==1:
                c=project_section(y,1,v,a,d)[2]
                xx=mix(xx,c,.42*e(a,137,97)*e(y,712,918))
                y-=49*e(a,135,97)*e(y,716,971)
            if v==1 and address==1:
                narrow=e(a,62,10)+.18*e(a,122,163)
                c=project_section(y,1,v,a,d)[2]
                xx=mix(xx,c,(.31*narrow+.29*e(a,49,9))*e(y,752,939))
                y-=42*narrow*e(y,716,971)
            if v==2 and address==2:
                xx*=1-.86*e(a,167,106)
            return xx,y
        return pose
    def cloth(x,y,k):
        wave=k['Skirt']
        s=e(y,394,997); arch=sin(pi*sat((y-425)/620))
        return x+wave*(24*s+7*arch),y-3.8*wave*wave*s+3.1*wave*s*tanh(x/116)
    skirt=r.warp("GownSilk",{"Skirt":SPAN},cloth,cols=7,rows=16,box=(-400,255,400,1090))
    def slip(x,y,k):
        s=e(y,416,982)
        return x+13*k['Skirt']*s,y-3*s*abs(k['Skirt'])
    under=r.warp("GownLining",{"Skirt":SPAN},slip,cols=2,rows=12,box=(-380,282,380,1090))
    def cover(x,y,k):
        # Let the fabric over the ankle float away, but keep the front
        # opening fixed to the hip. The knee can pass under a raised hem.
        lift=k['Hem']
        air=k['Profile']*lift
        s=e(y,482,908)
        tail=e(y,699,986)
        return x-air*(46*s-22*tail),y-lift*(28*s+26*tail)
    walking=r.warp("GownGather",{'Hem':[0,1],'Profile':SPAN},cover,parent=skirt,cols=3,rows=23,box=(-395,275,395,1082))
    def respond(x,y,k):
        f=e(y,466,656); h=e(y,670,999)
        st=k['Stride'];rise=k['FrontLift'];d=k['Profile']
        near=(1-e(-d*x,37,158))
        return x+st*f*(.56-.29*h)*near+d*rise*(19*near*f*(1-h)),y-10*near*rise*f
    active=r.warp("GownKnee",{'Stride':SPAN,'FrontLift':[0,1],'Profile':SPAN},
                  respond,parent=walking,cols=13,rows=18,box=(-387,295,387,1067))
    def floor(x,y,k):
        hem=k['Hem'];d=k['Profile']
        reach=e(y,507,955)
        return x-17*d*hem*reach,y-hem*55*reach
    liningLift=r.warp("Petticoat",{'Hem':[0,1],'Profile':SPAN},floor,parent=under,cols=3,rows=14,box=(-330,313,330,1060))
    def ripple(x,y,k):
        # The lighter lining lags the heavier front silk and lifts to the
        # opposite side when the weight transfers to the other foot.
        phase=k['Stride']
        rise=k['BackLift']
        h=e(y,582,962)
        sway=h*(13*phase-6*rise)
        roll=sin(.029*x+.012*(y-920))
        bounce=phase*(4.2*roll+3.2*tanh(x/75))+rise*4.7
        return x-sway,y-h*bounce
    skirtback=r.warp("SlipRipple",{"Stride":SPAN,"BackLift":[0,1]},ripple,parent=liningLift,
        cols=14,rows=13,box=(-173,357,173,1050))
    def step(x,y,k):
        p=k['Step']*e(y,486,805)
        return x-7*p,y-19*p
    stepper=r.warp("GownStep",{'Step':[0,1]},step,parent=skirt,cols=2,rows=12,box=(-300,368,350,1064))

    # The meshes are opaque through their whole travel. Alpha is retired
    # only once a surface has folded into its hidden tangent.
    def open_front(k):return e(abs(signed(k['Spin'])),75,67)
    def pleat_front(k):return e(abs(signed(k['Spin'])),72,65)
    def upper_front(k):return e(abs(signed(k['Spin'])),86,82)
    def open_back(k):return e(abs(signed(k['Spin'])),91,98)
    def rear_lining(k):return e(abs(signed(k['Spin'])),103,112)
    # Keep the original full silhouette for mouse interaction.
    def torso_hit(x,y,k):
        a,d=signed_stance(k)
        _,_,c,h,_=project_section(y,0,0,a,d)
        return c+((x-206)/137*2-1)*h,y
    def clear_uv(x,y):return 207.5+(x-206)/137,135.5+(y-134)/286
    r.piece("Body","Fitted",31.95,torso_hit,SPIN,step=(69,17),uv=clear_uv)
    fmesh={'Spin':[0]+list(range(5,91,5))+list(range(270,361,5))}
    smesh={1:{'Spin':[0]+list(range(5,176,5))+[360]},-1:{'Spin':[0]+list(range(185,356,5))+[360]}}
    bmesh={'Spin':[0]+list(range(85,276,5))+[360]}
    def foundation(tex,v,axes,label):
        def pose(x,y,k):
            a,d=signed_stance(k)
            x-=275 if v==0 else 1261
            return section_x(x,y,0,v,a,d),y
        def weight(k):
            a,d=signed_stance(k)
            return e(a,31,16) if v==0 else e(a,146,168)
        r.piece(label,tex,30.85,pose,axes,weight,step=(10,10))
    foundation("Fitted",0,fmesh,"BodiceGround")
    foundation("BBody",2,bmesh,"BackGround")
    r.piece("Bodice","Halter",32,position(0,0),fmesh,upper_front,step=(8,7))
    r.piece("Shoulders","Mantle",32,position(0,2),bmesh,open_back,step=(10,9))
    r.piece("InnerTrain","FLining",23,position(2,0),fmesh,pleat_front,parent=under,step=(38,22))
    r.piece("FrontPleat","FTrain",35.2,position(2,0),fmesh,pleat_front,parent=stepper,step=(19,17))
    r.piece("Ripple","FInnerRuffle",35.5,position(2,0),fmesh,pleat_front,parent=stepper,step=(16,16))
    r.piece("Sash","FGown",38,position(1,0),fmesh,open_front,parent=stepper,step=(18,14))
    def insets(k):
        a,d=signed_stance(k)
        return 1-e(a,27 if d>0 else 39,45 if d>0 else 56)
    r.piece('FrontNeedle','FInsets',38.14,position(1,0),front,insets,stepper,step=10)
    # One satin knot is continuous for a complete revolution. It follows
    # the train, not a particular rendered layer. Its outline survives the
    # change of curvature and the approaching foot can still lift it.
    embroidery=r.warp("Embroidery",{'Step':[0,1]},step,parent=active,cols=2,rows=5,box=(-300,710,350,1064))
    def center_motif(x,y,k):
        a,d=signed_stance(k)
        _,_,c,h,_=project_section(920,1,0,a,d)
        mid=mix(165-section(920,1,0)[0],d*(section(920,1,1)[0]-141),e(a,3,83))
        rear=e(a,94,177)
        px=c+mix(mid,11-section(920,1,2)[0],rear)
        py=mix(920,890,rear)
        if d>0:py-=33*e(a,19,44)*e(a,78,51)*e(py,711,985)
        squash=sin(radians(a*2))**2
        return px+(x-440)*(1-.14*squash)+.116*rear*(y-920),py+(y-920)*(1-.04*squash)
    def rear_seal(x,y,k):
        a,d=signed_stance(k)
        _,_,c,h,_=project_section(902,1,0,a,d)
        f=e(a,112,175)
        px=c+h*mix(-.74,-.44,f)
        return px+(x-440)*(.02+.97*e(a,111,145))-.24*(y-920),902+(y-920)
    r.piece('ApronKnot','FPearl',38.18,center_motif,SPIN,parent=embroidery,step=9)
    r.piece('TrainKnot','FPearl',38.16,rear_seal,bmesh,lambda k:e(abs(signed(k['Spin'])),115,123),parent=embroidery,step=9)
    jewels(r,active)
    r.piece("BackLining","BVeil",26.5,position(2,2),bmesh,rear_lining,parent=under,step=(25,20))
    r.piece("BackTrain","BTrain",35.7,position(1,2),bmesh,open_back,parent=skirt,step=(24,15))
    for d,m in [(-1,'L'),(1,'R')]:
        def reach(k):
            a=signed(k['Spin'])*d
            return e(a,7,15)*e(a,167,156)
        def piece(tex,z,part,parent,alpha=reach,step=(20,18)):
            r.piece(tex+m,tex,z,position(part,1),smesh[d],alpha,parent,step=step,flip=d>0)
        def flank(k):
            a=signed(k['Spin'])*d
            return e(a,6,17)*e(a,153,142)
        def chest_uv(x,y):
            a,b=pattern(y,1)
            return 700-mix(b+2,a-2,(x-615)/133),y
        def chest_pose(x,y,k):return position(0,1)(*chest_uv(x,y),k)
        r.piece("SBody"+m,"SBody",31,chest_pose,smesh[d],flank,step=(9,4),flip=d>0,uv=chest_uv)
        def middle(k):
            a=signed(k['Spin'])*d
            return e(a,13,24)*e(a,82,68)+e(a,98,111)*e(a,149,136)
        piece('SFold',34.1,2,under,middle,(16,14))
        piece('SInner',22,2,skirtback,step=(13,20))
        piece('SBehind',24,2,liningLift)
        piece('SOver',36,1,active,step=(18,14))
        def stitch(k):
            a=signed(k['Spin'])*d
            return e(a,58 if d>0 else 48,74 if d>0 else 64)*e(a,124,110)
        def inset(x,y,k):
            a=signed(k['Spin'])*d
            raw=position(1,1)
            xx,yy=raw(x,y,k)
            xp,yp=raw(747,875,k)
            flat=.6*e(a,96,109)*e(a,124,108)
            return mix(xx,xp-d*(x-747),flat),mix(yy,yp+y-875,flat)
        r.piece('SInsets'+m,'SInsets',36.14,inset,smesh[d],stitch,active,step=(9,10),flip=d>0)

def shoes(r):
    def toe(x,y,k):
        f=e(y,487,878)
        return x-k['Step']*(29*f+8*e(y,918,1008)),y-42*k['Step']*f
    tap=r.warp("ToeLift",{'Step':[0,1]},toe,cols=2,rows=16,box=(-202,408,202,1069))
    # The vamp, heel and ankle describe different arcs.  The ornament
    # sits on the outward roll of the shoe, ahead of the ankle.  Project
    # each course of the upper onto that curve before adding its width.
    leading=((474,-50,32),(575,-40,33),(696,-37,29),(743,-36,27),
             (820,-25,34),(848,-24,40),(880,-23,46),(908,-21,57),
             (928,-21,66),(952,-19,81),(978,-18,96),(997,-17,105),(1010,-16,114))
    @lru_cache(maxsize=512)
    def pivot(y):
        return _section(y,leading)
    @lru_cache(maxsize=256)
    def bearing(angle):
        a=abs(signed(angle))
        # Returning to the back, each shoe recedes under its own skirt.
        turn=e(a,4,82)
        roll=sin(radians(min(a,90)))**1.24
        return a,turn,roll,e(a,96,142)
    @lru_cache(maxsize=512)
    def profile_point(y):
        return _section(y,((831,37,833),(850,39,850),(877,39,877),
            (900,39,898),(924,50,925),(936,54,934),(947,56,940),
            (959,61,950),(969,68,959),(979,74,965),(991,81,973),
            (1000,91,979),(1010,100,983),(1017,104,986)))
    @lru_cache(maxsize=512)
    def tip_width(y):
        return curve(y,((831,.72),(849,.95),(875,.86),(903,.97),
            (926,1.06),(948,.96),(960,.92),(979,1.08),(995,1.33),(1016,1.24)))
    def surface(u,y,d,turn,roll):
        center,sole=pivot(y)
        lower=e(y,857,954)
        point=e(u,27,72)*lower
        width=mix(.69,.433,lower)
        start=mix(center,-18,lower)
        origin=mix(sole,59,lower)
        xx=(1-turn)*start+d*(roll*u+(1-roll)*(u-origin)*width)
        # Back of the heel passes behind the toe before the sole opens.
        xx+=d*6.8*(1-e(turn,.04,.25))*(1-e(u,15,51))*e(y,866,962)
        xx-=d*5.3*e(u,85,118)*(1-e(turn,.15,.4))*lower
        chord=(u-80)/38
        h=y+(1-turn)*(-8*lower+point*(22-5*chord*chord))
        h-=3*(1-e(turn,.22,.49))*e(y,948,983)
        return xx,h
    def top(x,y,k):
        a,d=signed_stance(k)
        _,turn,roll,_=bearing(k['Spin'])
        anchor,forward=pivot(y)
        u,v=profile_point(y)
        t=e(a,3,29+4*e(y,935,982))
        xx,h=surface(u,v,d,turn,roll)
        # Roll each row of the upper onto a matching station of the sole.
        # As the heel clears the arch the toe outline lies inside the welt.
        w=tip_width(y)*(roll+(1-roll)*mix(.69,.433,e(v,857,954)))
        center=mix(anchor*(1-turn)+d*u*roll,xx,t)
        return center+(x-275-anchor)*mix(1,w,t),mix(y-23*turn*e(y,838,1009),h,t)
    def frontleg(x,y,k):
        a,d=signed_stance(k)
        _,turn,roll,_=bearing(k['Spin'])
        anchor,forward=pivot(y)
        toe=e(y,905,991)
        center=(1-turn)*anchor+d*roll*mix(forward,47,toe)
        width=1-.46*e(a,7,44)
        xx=center+(x-275-anchor)*width
        yy=y-22*e(y,927,1006)
        q=e(a,2,15)*e(y,789,848)
        v=840+(y-840)*.53
        xi,yi=surface(37+9*e(v,884,924),v,d,turn,roll)
        return mix(xx,xi+(x-275-anchor)*.36,q),mix(yy,yi,q)
    def backleg(x,y,k):
        a,d=signed_stance(k)
        _,turn,roll,_=bearing(k['Spin'])
        z=e(a,4,24)
        u=37+38*e(y,900,971)
        center=24+4*e(y,770,900)-11*e(y,942,977)
        px=(1-turn)*24+d*(roll*(.89*u-53)+(1-roll)*(u-37)*(.51-.33*e(y,857,954)))
        return mix(center,px,z)+(x-275-center)*(1-.79*z),y-22*e(y,440,968)*z
    def leg_on(k):return 1-e(abs(signed(k['Spin'])),20,38)
    r.piece("ForwardLeg","FLeg",27.91,frontleg,front,leg_on,tap,step=(15,16))
    def cap_on(k):return 1-e(abs(signed(k['Spin'])),19,33)
    r.piece("ForwardShoe","FShoe",29.01,top,front,cap_on,tap,step=(8,8))
    r.piece("OtherHeel","FFar",24.51,backleg,front,leg_on,step=(13,16))
    for f in (True,False):
        move='Stride' if f else 'BackStride'
        lift='FrontLift' if f else 'BackLift'
        def swing(x,y,k):
            # Keep the heel and toe locked to one foothold. The shin trails
            # the knee, while the point of the shoe rolls briefly off the floor.
            shift=k[move]; high=k[lift]; d=k['Profile']
            s=sat((y-434)/440); t=e(y,443,855)
            fwd=.55*s+.45*t
            q=sin(pi*s)*e(y,448,595)
            pitch=high*(-17*shift+2.5*d)*e(y,762,919)
            x,y=rot(x,y,1.5*d,898,pitch)
            x+=100*fwd*shift+49*d*high*q
            y-=54*t*high+7*q*high
            return x,y
        bone=r.warp("LeadLeg" if f else "RearLeg",{move:SPAN,lift:[0,.5,1],"Profile":SPAN},swing,
                   cols=3,rows=32,box=(-207,340,207,1100))
        def plant(x,y,k):
            # Match both ankle pivots in a continuous walk. At rest one heel
            # stands behind the other as on the turnaround.
            tip=e(y,505,845)*k['Hem']
            return x+(-39 if f else 17)*k['Profile']*tip,y+(0 if f else 18)*tip
        setfoot=r.warp("ToePlant" if f else "HeelPlant",{'Hem':[0,1],"Profile":SPAN},plant,
                   parent=bone,cols=2,rows=15,box=(-245,363,245,1068))
        for d,m in [(-1,'L'),(1,'R')]:
            def pose(x,y,k):
                a,turn,roll,tuck=bearing(k['Spin'])
                u=700-x
                lower=e(y,857,954)
                if f:
                    xx,h=surface(u,y,d,turn,roll)
                else:
                    xx=(1-turn)*24+d*(roll*(.89*u-53)+(1-roll)*(u-37)*(.51-.33*lower))
                    h=y-22*e(y,440,968)
                return xx*(1-.68*tuck),h-31*tuck*e(h,672,980)
            def show(k):
                a=signed(k['Spin'])*d
                return (e(a,1,19) if f else e(a,6,24))*(1-e(a,135,148))
            r.piece(('NearStep' if f else 'FarStep')+m,'SBoot',28 if f else 24.6,pose,profile[d],show,setfoot,step=(10,11),flip=d>0)
            if not f:
                r.piece('ShoeShadow'+m,'SFootShade',24.7,pose,profile[d],show,setfoot,step=(10,11),flip=d>0)


# A material coordinate runs from each bracelet down the hanging silk.
# The front drawing has an embroidered fan on one side only. The profile
# has a narrow, ruffled edge. The rows below pair corresponding folds,
# including the hem and the junction at the sleeve opening.
_COURSE=(
    ((239,237),(249,245),(266,264),(292,290),(332,334),(366,362),
     (399,397),(433,419),(463,446),(509,481),(574,535),(645,590),
     (706,644),(782,697),(830,731),(873,761),(900,781),(925,800)),
    ((239,237),(249,245),(266,264),(292,290),(332,334),(366,362),
     (399,397),(433,419),(462,444),(526,501),(604,574),(675,640),
     (724,685),(779,743),(814,781),(840,807)))
_PANEL=(
    ((241,65,89),(260,63,88),(270,55,92),(290,61,100),(306,65,105),
     (327,66,114),(348,67,124),(369,76,132),(386,81,134),(399,83,136),
     (440,87,146),(461,89,159),(490,90,150),(557,95,178),(645,104,210),
     (710,109,230),(775,118,249),(800,123,255),(827,128,228),
     (850,132,206),(870,163,217),(891,180,205),(910,181,205)),
    ((241,65,89),(260,62,90),(270,55,93),(295,61,102),(325,64,115),
     (348,64,124),(369,69,132),(387,76,134),(399,84,136),
     (438,89,149),(462,90,158),(490,91,150),(564,91,159),
     (621,93,167),(658,99,156),(698,106,162),(719,111,154),
     (755,120,162),(781,125,149),(814,124,148),(834,124,148)))
_SIDE_FOLD=(
    (237,8,37),(251,8,37),(261,3,41),(277,0,41),(300,-2,48),
    (329,-6,56),(355,-7,64),(388,-9,74),(417,-9,79),
    (445,8,84),(475,23,89),(527,25,99),(586,33,111),
    (652,50,130),(678,58,114),(733,78,126),(749,86,130),
    (768,96,119),(781,98,118),(806,98,118))
_ARC_KEYS=(0,6,10,14,19,23,27,31,36,41,46,51,56,61,66,71,76,82,90)
_ARC={'Spin':sorted({180*i+j*k for i in (0,1,2) for j in (-1,1)
                      for k in _ARC_KEYS if 0<=180*i+j*k<=360})}
_JOINT=[-1,-.93,-.75,-.5,-.25,0,.25,.5,.75,.93,1]

@lru_cache(maxsize=1024)
def _section(y,rows):
    return tuple(curve(y,[(v[0],v[i]) for v in rows]) for i in (1,2))

@lru_cache(maxsize=4096)
def _material(y,s,outer):
    j=int(s>0)
    if outer:fy=y; sy=curve(y,_COURSE[j])
    else:fy=curve(y,[(b,a) for a,b in _COURSE[j]]); sy=y
    f0,f1=_section(fy,_PANEL[j])
    s0,s1=_section(sy,_SIDE_FOLD)
    return fy,sy,f0,f1,s0,s1

@lru_cache(maxsize=512)
def _orbit(angle,s):
    a=signed(angle)
    q=min(abs(a),180-abs(a))
    near=a*s<=0
    w=e(q,0,90)
    return q,near,w,cos(radians(q)),sin(radians(2*q))**2

@lru_cache(maxsize=30000)
def _cloth_row(y,s,angle,outer):
    q,near,w,c,rounding=_orbit(angle,s)
    fy,sy,f0,f1,s0,s1=_material(y,s,outer)
    weight=e(sy,330,721)
    root=e(sy,246,386)
    drift=e(sy,284,519)
    # Around the fixed cuff, the loose quarter turn opens
    # the inner pleats while the embroidered fan is turning edge on.
    turn=q-4.5*weight
    h=mix(fy,sy,w)+rounding*(2.1*root-7.4*weight)
    f=.5*(f0+f1)
    side=.5*(s0+s1)
    if not near:side=mix(5.5,-34,drift)
    width=mix(f1-f0,(s1-s0)*(1 if near else .90-.31*drift),w)
    if near:
        center=c*f+side*w+rounding*(.9+6.6*weight)
        width*=1+rounding*(.058-.152*weight)
    else:
        center=c*f+side*w-rounding*(8-3*root+10*weight)
        width*=1-rounding*(.05+.22*weight)
    if outer:
        origin=f0; extent=f1-f0
        # A taut inner edge stays fixed. A loose fold rolls onto the
        # opposite face, ending entirely underneath the visible ruffle.
        factor=1-.825*e(turn,19,62)
        left=.35*e(turn,29,62)
    else:
        origin=s0; extent=s1-s0
        opening=e(sy,282,370)*(1-e(sy,412,486))
        cap=e(sy,496,330)
        factor=.022+.978*e(turn,11-4*cap,60-10*cap-2*opening)
        # The inner face is tucked under the elbow. It follows the seam
        # before sliding over the cuff, never across the bare forearm.
        left=(1-factor)*(.83-.16*cap-.24*opening*(1-e(q,31,52)))
    amplitude=width*factor/extent
    return center+width*(left-.5)-origin*amplitude,amplitude,h

def arms(r):
    # An extra 13 source units between shoulder and elbow. Move the joint,
    # upper sleeve and underarm together. The train retains its floor height.
    upper_gain=13
    def drop(y):
        return upper_gain*e(y,206,322)
    for s,m in [(-1,'L'),(1,'R')]:
        arm='Arm'+m; wrist='Wrist'+m
        # A continuous set of nested joints also drives the gesture and
        # walking channels. ParamPivot is the sine of the body bearing.
        def piv(k):
            p=k['Pivot']
            return e(abs(p),.08,.994),s*p<=0
        def shoulder(x,y,k):
            a=k[arm]; g,near=piv(k)
            angle=mix(-s*(3.3*a+4.4*e(a,.28,1)),a*14.2,g)
            return rot(x,y,s*mix(60,19 if near else 2,g),217-5.5*g,angle)
        humerus=r.warp('Deltoid'+m,{'Pivot':_JOINT,arm:[-1,0,.32,.63,.9,1]},
                        shoulder,cols=2,rows=3)
        def elbow(x,y,k):
            a=k[arm];g,near=piv(k);p=k['Pivot']
            side=5.5*a-4.6*p*abs(a)
            angle=mix(-s*(9.6*a+91*e(a,.37,.99)),side,g)
            # Lengthen along the resting forearm before rotating the elbow.
            # Keep the same palm, wrist and bracelet in every view.
            ex,ey=s*mix(92,15,g),320+10*g
            x=ex+(x-ex)*mix(1.067,1.025,g)
            y=ey+(y-ey)*1.105
            x,y=rot(x,y,ex,ey,angle)
            return x,y+upper_gain
        lower=r.warp('Elbow'+m,{'Pivot':_JOINT,arm:[-1,0,.25,.4,.5,.6,.7,.8,.9,1]},
                     elbow,parent=humerus,cols=2,rows=3)
        def gesture(x,y,k):
            g,near=piv(k)
            return rot(x,y,s*mix(147,15,g),412+17*g,k[wrist]*mix(-s*23.5,12,g))
        hand=r.warp('Knuckle'+m,{'Pivot':_JOINT,wrist:SPAN},gesture,
                    parent=lower,cols=2,rows=3)
        def drape(x,y,k):
            p=k['Pivot']; g,near=piv(k)
            a=k[arm]; breeze=k['Sleeves']
            f=e(y,274,873); lift=e(a,.43,1)
            u=-15*s*f*e(a,.24,.94)+28*f*breeze+6*f*sin((y-280)*.014)*breeze
            u-=s*12*lift*e(y,286,400)*(1-e(y,405,654))
            v=-12*e(a,.54,1)*e(y,301,435)
            top=e(y,275,706); bottom=e(y,393,790)
            u=mix(u,113*a*bottom-46*p*breeze*top,g)
            v=mix(v,-(14+14*a*a)*bottom*abs(breeze),g)
            return x+u,y+v+drop(y)*(1-e(y,383,694))
        silk=r.warp('SnowSilk'+m,{'Pivot':[-1,-.8,-.51,0,.51,.8,1],
              'Sleeves':SPAN,arm:[-1,0,.37,.7,1]},drape,parent=humerus,
              cols=2,rows=23,box=(-350,171,350,1064))

        # All bearings carry the same arm and the same hand. The wrist
        # rolls first, then the fingers align with the plane of the elbow.
        def upper(x,y,k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            z=x-700
            h=e(y,191,254)
            front=mix(55,68.6,h)
            center=c*front+w*(19 if near else 3)+b*(1.45 if near else -8)
            width=mix(.692,1 if near else .87,w)
            return s*(center+(z-19)*width),y+(1-w)*(7.8-5.6*h)+drop(y)
        def forearm(x,y,k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            u=curve(y,((304,96),(320,97.5),(345,106),(370,121.5),(410,145)))
            z=curve(y,((304,82),(320,89),(345,101),(370,120),(410,146)))
            h=e(y,325,411)
            side=mix(17 if near else 5,14,h)
            quarter=mix(1.8 if near else -7,3 if near else -1,h)
            center=c*z+w*side+b*quarter
            width=(.852+.15*h)*(1-.08*w*(not near))
            return s*(center+(275-x-u)*width),y+w*(5.8+11.2*sat((y-304)/107))
        def palm(x,y,k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            a=33.8*e(q,6,86)+3.9*b
            u,v=rot(275-x-146,y-410,0,0,a)
            bridge=e(v,9,51)
            u*=1-w*(.013+.065*bridge)
            u+=w*(1.4*bridge-3.1*e(v,51,90))
            center=c*146+w*15+b*(3 if near else -1)
            return s*(center+u),410+16.5*w+v*(1-.097*w)-2*w*e(v,49,86)
        def near_weight(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return e(q,6,26) if near else 0
        def under_weight(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return 1-e(q,26,36) if near else 1
        def radius_weight(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return 1 if near else 1-e(q,10,23)
        def front_weight(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return 1 if near else 1-e(q,13,29)
        def far_weight(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return 0 if near else e(q,0,15)
        # Where a limb rounds the body the underlay carries the identical
        # geometry and material. Only its occlusion changes at the jacket.
        r.piece('ShoulderBase'+m,'SUpper',29.04,upper,_ARC,under_weight,humerus,
                step=10,flip=s<0)
        r.piece('ShoulderTurn'+m,'SUpper',57.7,upper,_ARC,near_weight,humerus,
                step=10,flip=s<0)
        for name,texture,level,pose,parent,step,reverse in [
            ('Radius','FArm',.1,forearm,lower,10,s>0),
            ('Fingers','FPalm',.77,palm,hand,7,s>0)]:
            r.piece(name+'Far'+m,texture,29+level,pose,_ARC,far_weight,parent,
                    step=step,flip=reverse)
            r.piece(name+'Front'+m,texture,58+level,pose,_ARC,radius_weight if name=='Radius' else front_weight,parent,
                    step=step,flip=reverse)

        # The profile drawing contains a small drop on the bracelet. Map
        # just that faceted jewel, leaving the same hand beneath it.
        def jewel_uv(x,y):
            z=422+27*(y-398)/120
            width=curve(z,((422,1.1),(429,5.55),(434,3.85),(437,1.2),(441,3.8),(449,.6)))
            return 718.1+width*(x-714)/27,z
        def jewel(x,y,k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            u,v=jewel_uv(x,y)
            center=c*146+w*15+b*(3 if near else -1)
            a=e(q,17,79)
            local=3+4*(1-a)+(u-718.1)*(.58+.42*a)
            u,v=rot(local,8.5+.95*(v-429),0,0,-28*(1-a))
            return s*(center+u),410+16.5*w+v
        def gemstone(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return e(q,18,58) if near else 0
        r.piece("FrostDrop"+m,"SPalm",58.81,jewel,_ARC,gemstone,hand,step=(17,8),
                flip=s<0,uv=jewel_uv)

        # A small underarm gusset bridges the armhole in three-quarter
        # views. The bodice covers its inner edge. Its lower end folds
        # back behind the visible cuff as the elbow swings forward.
        def inside_uv(x,y):
            return 702+(x-702)*.64,266+(y-266)*.35
        def inside(x,y,k):
            u,v=inside_uv(x,y)
            q,near,w,c,b=_orbit(k['Spin'],s)
            t=e(v,282,433)
            base=c*68.6+19*w+b*1.45
            x=base-11+6*t+22*e(v,392,449)+(u-734)*(.65-.49*e(v,383,447))
            h=247+(v-270)*.80
            return s*x,h+drop(h)
        def gusset(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return e(q,19,43)*(1-e(q,58,77)) if near else 0
        r.piece("Armhole"+m,"SFlounce",29.89,inside,_ARC,gusset,humerus,
                step=(21,32),flip=s<0,uv=inside_uv)

        # Each drawing supplies a face of the same folded material.
        def front_silk(x,y,k):
            offset,rate,h=_cloth_row(y,s,k['Spin'],True)
            return (x-275)*rate+s*offset,h
        def reverse_silk(x,y,k):
            offset,rate,h=_cloth_row(y,s,k['Spin'],False)
            return s*(offset+(x-700)*rate),h
        def material_front(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return (1-e(q,65,82))*(1 if near else 1-e(q,13,27))
        def material_back(k):
            q,near,w,c,b=_orbit(k['Spin'],s)
            return 0 if near else e(q,0,16)*(1-e(q,65,82))
        name='FCascade' if s<0 else 'RCascade'
        r.piece('FanOutside'+m,name,58.34,front_silk,_ARC,material_front,silk,step=(13,14))
        r.piece('FanInside'+m,name,29.34,front_silk,_ARC,material_back,silk,step=(13,14))
        # The decorative edge follows the turn of the wrist.  The heavy
        # undersleeve opens later. Its folds have usable width by the time
        # they pass over the embroidery, even at the very bottom.
        for z,name,close in [(29,'Behind',False),(58,'Above',True)]:
            for tex,dz,step,t0,t1 in [('SFlounce',.42,(12,14),25,34),
                                     ('SFrill',.44,(12,14),29,40),
                                     ('SCuff',.51,(10,10),24,33)]:
                def exposure(k):
                    q,near,w,c,b=_orbit(k['Spin'],s)
                    return e(q,t0,t1) if near==close else 0
                r.piece(tex+name+m,tex,z+dz,reverse_silk,_ARC,exposure,silk,step=step,flip=s<0)

def build(r):
    dress_base(r)
    shoes(r)
    arms(r)
