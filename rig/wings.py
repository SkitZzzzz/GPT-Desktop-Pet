"""The swept wings, their articulated membranes, and the scaled tail.

Coordinates are in the user's three-view sheet. Wings come from the fully
exposed rear and side surfaces. A narrowing membrane is passed behind the
torso at the edge-on angle. The head and its locks are bound elsewhere.
"""
from common import *

# Control points along the palm, three ribs, membrane and outer edge.
pose=[
(77.5,233.8,85.4,213.8),
(88,257,95.7,244),
(82,274,89,267),
(64,296,72.8,282.5),
(35,311,40.3,272),
(32,321,35.3,294),
(36,334,44,310),
(54.5,330,57.4,318.5),
(69,320,70.1,313),
(100.1,338,87,345.3),
(112,333.5,106.8,328.6),
(151.7,379.5,127.1,369.2),
(164,358.5,137.9,348.3),
(182,361.7,153.1,348.9),
(209,384.3,173,365),
(230,418,186.6,408),
(240.1,457,190,453),
(243,430,196.5,425),
(234.8,395,195.1,392),
(224,365,186.5,345),
(199,326,169,302),
(181,300,156,279),
(143,270,129.9,244),
(111,252,107.6,222),
(103,259,110,242),
(96,260,102,244)
]

def solve(pts,smooth):
    def kernel(x,y,u,v):
        q=(x-u)**2+(y-v)**2
        return q*log1p(q)
    n=len(pts)
    m=[[kernel(x,y,u,v)+(smooth if i==j else 0.) for j,(u,v,_,_) in enumerate(pts)]+[1.,x,y,s,t]
        for i,(x,y,s,t) in enumerate(pts)]
    m += [[1.]*n+[0.]*5,[x for x,y,s,t in pts]+[0.]*5,[y for x,y,s,t in pts]+[0.]*5]
    for i in range(n+3):
        p=max(range(i,n+3),key=lambda j:abs(m[j][i]))
        m[p],m[i]=m[i],m[p]
        m[i]=[a/m[i][i] for a in m[i]]
        for j in range(n+3):
            if j!=i:
                z=m[j][i]
                m[j]=[a-z*b for a,b in zip(m[j],m[i])]
    @lru_cache(maxsize=None)
    def project(x,y):
        ax=m[n][-2]+x*m[n+1][-2]+y*m[n+2][-2]
        ay=m[n][-1]+x*m[n+1][-1]+y*m[n+2][-1]
        for i,(u,v,_,_) in enumerate(pts):
            f=kernel(x,y,u,v)
            ax+=m[i][-2]*f
            ay+=m[i][-1]*f
        return ax,ay
    return project

# The measured side and rear surfaces share landmarks. Register both in
# the same palm space before assigning their angular visibility.
profile=solve(pose,15.)

def pinions(r):
    for d,code in ((-1,'L'),(1,'R')):
        def flutter(x,y,k):
            # Twist a thin membrane over its two stronger leading ribs. The
            # thumb rises well before the palm; the distal part falls back.
            w=k['Wings']
            u=d*x
            hinge=e(u,54,209)
            reach=e(u,62,269)
            lift=hinge*(.55+.45*e(y,215,387))
            s=1-.041*w*w*reach
            u=55+(u-55)*s+w*(5.4*hinge+15.6*reach)+6*w*e(y,269,455)*hinge
            y-=w*(45.7*lift+41.3*reach)+6.1*w*w*hinge
            return d*u,y
        joint=r.warp('WingSpan'+code,{'Wings':[-1,-.5,0,.5,1]},flutter,
            box=(-360,120,360,550),cols=26,rows=12)
        def spread(x,y,a):
            q=abs(a)
            # Rear wings are tucked flush to the cape. At shallow angles the
            # nearer wing opens and the farther side turns behind the dress.
            front=1-e(q,13,95)
            u=x+front*(23*e(x,53,124)-17.2*e(x,150,235))
            v=y+front*(14.1*e(y,322,230)-2.5*e(y,287,358))
            if a>=0:
                sx,sy=profile(x,y)
                t=e(q,17,78)*(1-e(q,102,170))
                u=mix(u,sx,t)
                v=mix(v,sy,t)
                dome=sin(radians(q*2))**2
                u+=abs(dome)*(18.2+19.7*e(x,70,211))
                v-=abs(dome)*6.1*e(x,65,243)
            else:
                t=e(q,7,71)*(1-e(q,109,176))
                u=mix(u,4+.075*x,t)
                v-=(17*e(y,300,437)+3.6)*t
            return d*u,v
        def rear(x,y,k):
            u=1261-x
            return spread(u,y,-d*signed(k['Spin']))
        # A single painted membrane and common landmarks from the side and
        # back views preserve the three ribs through both quarter turns.
        # Use one regular grid for the wing and its raised leading edge.
        r.piece('MantleWing'+code,'DragonWing',10,rear,SPIN,None,joint,
                step=(9.5,10),flip=d>0)
        # The other wing passes behind the body to reveal its leading tip.
        def distant(x,y,k):
            a=-d*signed(k['Spin'])
            u=1261-x
            t=e(a,29,89)*(1-e(a,91,151))
            x0=8+.058*u
            xx=mix(x0,18+.897*u,t)
            yy=y-18+(7+3*e(y,334,451))*t-35.7*t*e(u,91,150)*e(u,207,156)*e(y,241,356)
            return d*xx,yy
        r.piece('DistantWing'+code,'DragonWing',7.75,distant,SPIN,
            lambda k:e(-d*signed(k['Spin']),20,27)*(1-e(-d*signed(k['Spin']),153,161)),
            joint,step=17,flip=d>0)
        # At the back the wing passes in front of the arm. Its outer edge
        # crests before its base. The sheets occupy exactly the same points
        # in world and material space, independent of depth.
        x0,y0,w,h,*_=r.art['DragonWing']
        for column in range(12):
            def map_uv(x,y):return x0+(x-x0+column*w)/12,y
            def pose_band(x,y,k):return rear(*map_uv(x,y),k)
            def crest(k):
                a=-d*signed(k['Spin'])
                t=(column+.5)/12
                return e(a,104+16*t,108+16*t)+e(-a,129+24*t,133+24*t)
            r.piece('MantleRim'+code+str(column),'DragonWing',65,pose_band,SPIN,
                    crest,joint,step=(114,10),flip=d>0,uv=map_uv)


# Each row is a cross section: center and projected half-width vector.
# Their quads share a single UV island which follows the spine around the tip.
BACK=(
 (23,399,61,0), (37,455,62,0), (55,518,70,0),
 (76,580,75,0), (113,645,76,0), (160,694,63,0),
 (189,737,60,0), (211,780,53,0), (218,824,44,0),
 (216,858,36,6), (204,893,32,14), (181,924,24,22),
 (150,942,13,26), (120,951,0,22), (97,947,-7,19),
 (84,937,-13,10), (81,920,-13,-2), (86,905,-9,-9),
 (96,897,-6,-8.2), (111,890,-2,-6))
FLANK=(
 (18,379,34,0), (56,424,47,0), (92,470,56,0),
 (129,517,59,0), (163,564,54,0), (192,611,46,0),
 (212,659,42,0), (222,705,40,0), (222,747,40,0),
 (213,789,40,6), (191,824,37,17), (159,852,32,24),
 (125,866,15,29), (96,868,0,25), (71,860,-8,19),
 (57,847,-12,11), (54,829,-12,0), (60,816,-9,-8),
 (71,807,-5,-7), (86,803,-1,-5))

def polar_rings(rows):
    prev=rows[0]
    out=[]
    for i,row in enumerate(rows):
        x,y,u,v=row
        dx,dy=x-prev[0],y-prev[1]
        tangent=atan2(dy,dx)-pi/2
        tilt=atan2(v,u)
        if i>=14 and tangent<0:tangent+=2*pi
        if i>=14 and tilt<0:tilt+=2*pi
        out.append((hypot(dx,dy),tangent,hypot(u,v),tilt))
        prev=row
    return out

LATERAL,POSTERIOR=polar_rings(FLANK),polar_rings(BACK)
WRAP={'Spin':sorted(set(ANG+[92,94,96,98,262,264,266,268]))}
def timing(a,t):
    delay=12.7*e(t,0,19)
    enter=e(a,91+delay,166+delay)
    depart=e(a,184+delay*.5,250+delay*.5)
    return enter,enter*(1-depart)

@lru_cache(maxsize=2000)
def chain(a):
    # Integrate segment orientations, not Cartesian tip positions. During
    # reversal the hook unwinds, follows the weight of the shaft and curls
    # back the other way. It flexes in depth at its longest projection.
    x=y=0
    vals=[]
    for i,(lat,post) in enumerate(zip(LATERAL,POSTERIOR)):
        f,shape=timing(a,i)
        d=2*f-1
        l,theta,w,bank=(mix(u,v,shape) for u,v in zip(lat,post))
        if i==0:
            x=d*mix(FLANK[0][0],BACK[0][0],shape)
            y=mix(FLANK[0][1],BACK[0][1],shape)
            y0=y
        else:
            x-=l*sin(theta*d)
            y+=l*cos(theta*d)
        # The attachment sits on the far hip behind the falling sleeve.
        # Hold it there as the heavier free section starts to swing back.
        hip=(1-e(i,0,3.4))*(1-e(min(a,360-a),117,153))
        xx=x+hip*(-34*e(a,92,116) if a<180 else 0)
        vals.append((xx,y,w*cos(bank*d),w*sin(bank*d)))
    low=max(y+abs(v) for x,y,u,v in vals)
    k=min(1.,(978-y0)/(low-y0))
    return tuple((x,y0+(y-y0)*k,u,v*k) for x,y,u,v in vals)

@lru_cache(maxsize=16000)
def interpolate(track,v):
    j=min(len(track)-2,int(v))
    p,q,r,s=track[max(0,j-1)],track[j],track[j+1],track[min(len(track)-1,j+2)]
    h=v-j
    return tuple(mix(a,b,h*h*(3-2*h))+.5*h*(1-h)*((1-h)*(b-z)-h*(c-a)) for z,a,b,c in zip(p,q,r,s))

def ribbon(x,y,rows):
    r=(x-1140)/229.-1.
    t=(y-288)/740.*(len(rows)-1)
    # Narrow only the transparent border on the inside of the tight
    # return, so opposing curl and sway can both reach full travel.
    r*=1-.15*e(t,10,12.5)*(1-e(t,15,17))
    cx,cy,u,v=interpolate(rows,t)
    return cx+r*u,cy+r*v

def tail(r):
    def bend(x,y,k):
        # The pelvis stays planted. Weight travels down the long curve and
        # the turned-up tip follows a separate delayed angular control.
        a,b=k['Tail'],k['TailCurl']
        mass=e(y,413,750)
        tip=e(y,692,970)
        swell=mass*(1-.76*tip)
        x+=54.3*a*swell+60.5*b*tip
        y-=a*13.1*swell+18.8*b*tip+9.2*mass*a*a+7.2*tip*b*b
        y-=x*(a*.049*swell+b*.06*tip)
        return x,y
    spine=r.warp('CaudalSpine',{'Tail':[-1,-.5,0,.5,1],'TailCurl':[-1,0,1]},bend,
        box=(-450,281,450,1060),cols=8,rows=33)
    def hook(x,y,k):
        a=signed(k['Spin'])
        angle=(1-e(x,94,167))*min(23,abs(a))*.62
        x,y=rot(x,y,122,870,angle)
        u=x-275
        hide=e(a,10,51) if a>0 else e(-a,1,48)
        return mix(u,u*.69+102,hide),y-22*hide
    def curl(x,y,k):
        a=k['TailCurl']
        x,y=rot(x,y,-158,856,18.5*e(x,-148,-226)*a)
        return x,y-6.3*a*a*e(y,847,962)
    barb=r.warp('CaudalHook',{'TailCurl':[-1,-.5,0,.5,1]},curl,spine,
        box=(-331,753,140,1035),cols=20,rows=15)
    r.piece('TailTip','DragonHook',5.2,hook,SPIN,
        lambda k:1-e(abs(signed(k['Spin'])),53,61),barb,step=11)

    # Measured center and radius at quarter rings of the painted tail.
    core=(
        (-0.203,0.384), (-0.226,0.403), (-0.223,0.44), (-0.199,0.494), (-0.18,0.529),
        (-0.193,0.578), (-0.184,0.593), (-0.176,0.61), (-0.143,0.634), (-0.134,0.627),
        (-0.124,0.613), (-0.09,0.6), (-0.055,0.605), (-0.02,0.598), (-0.02,0.612),
        (-0.051,0.638), (-0.096,0.653), (-0.087,0.674), (-0.084,0.657), (-0.075,0.63),
        (-0.052,0.6), (-0.034,0.567), (-0.032,0.538), (-0.033,0.518), (-0.041,0.5),
        (-0.048,0.5), (-0.04,0.491), (-0.031,0.504), (-0.027,0.519), (-0.023,0.545),
        (-0.033,0.573), (-0.055,0.579), (-0.064,0.61), (-0.07,0.597), (-0.085,0.603),
        (-0.098,0.588), (-0.106,0.587), (-0.11,0.578), (-0.139,0.56), (-0.143,0.55),
        (-0.154,0.55), (-0.114,0.568), (-0.084,0.558), (-0.056,0.566), (-0.017,0.545),
        (0.019,0.557),
    )
    @lru_cache(maxsize=1024)
    def width(t):
        j=min(len(core)-1,max(0,int(4*t-3+.5)))
        c,w=core[j]
        u=e(t,10.5,13.2)
        return c*(1-u),mix(w,1,u)
    @lru_cache(maxsize=4800)
    def passage(a):
        # The tip curls up behind the ankle, passes the outside of the
        # skirt, then rolls back over it. Both depth layers must follow
        # exactly the same arc while their order changes.
        q=abs(signed(a))
        d=-1 if a<180 else 1
        spring=e(q,86,100)*e(q,137,101)
        return d,spring,e(q,88,100)*e(q,128,103)

    def unwind(x,y,a):
        d,spring,reach=passage(a)
        depth=e(y,490,764)
        u=d*x
        # One invertible section at every height. The inner return is
        # viewed end-on as the weight rolls outwards, then opens again.
        roll=depth*spring
        u+=roll*(.52-.21*e(u,134,240))*(217-u)+depth*(8*spring+29*reach)
        return d*u,y-depth*(27*spring+31*reach)

    def shaft(x,y,a,straight=False):
        t=19*(y-288)/740
        c,hw=width(t)
        _,shape=timing(a,t)
        # Keep the mass centered during the axial roll. The near edge
        # of the white scales and their ink stay on a single UV island.
        r=(x-1369)/229.
        r=mix((r-c)/hw,r,shape)
        u,v=ribbon(1369+229*r,y,chain(a))
        return (u,v) if straight else unwind(u,v,a)
    def cascade(x,y,k):
        return shaft(x,y,k['Spin'])
    def source(x,y):
        u,v=ribbon(x,y,BACK)
        return 1261+u,v
    # A matching underlay carries each profile into the waist. Pick up
    # the near side a few rows at a time as the arc clears the skirt.
    def appear(k):return e(k['Spin'],93,97)*(1-e(k['Spin'],263,267))
    def band(x,y):
        return 1369+.5*(x-1140),288+(y-288)*12/19
    def finuv(x,y):return source(*band(x,y))
    for d,side in ((-1,'L'),(1,'R')):
        base=270 if d>0 else 90
        def behind(x,y,k):
            a=-d*signed(k['Spin'])
            if a>=90:return shaft(x,y,k['Spin'])
            u,y=shaft(x,y,base,True)
            u=d*u
            if d==1:
                # Viewed head on, the underside rolls into the slit behind
                # the train and the outer row of scales stays in profile.
                t=1-e(a,-1,90)
                u+=t*(12.5+(200-u)*.197+5.8*e(y,715,490))
                y+=t*(4.1+19.5*e(y,769,470))
                collapse=e(-a,7.5+3.2*e(y,540,821),57)
            else:
                collapse=1-e(a,27,88)
            s=abs(sin(radians(2*max(0,a))))
            # Keep the width of the outer scales as the curve goes
            # behind the train. Only shorten the hidden projection.
            axis=92+145*e(y,404,720)-78*e(y,773,890)
            thickness=.24*sin(pi*collapse)*(u-axis)
            u=mix(u,4+.081*u,collapse)+thickness
            u+=s*(1-collapse)*(14+24*e(y,463,775)-32*e(y,735,849))
            return unwind(d*u,y-11.8*s*e(y,453,680),k['Spin'])
        def reveal(k):
            a=signed(k['Spin'])
            if d==1:return e(a,-120,-115)*(1-e(a,66,73))
            return e(a,12,19)*(1-e(a,115,120))
        angles={'Spin':[a for a in WRAP['Spin'] if a<=120 or a>=240]}
        r.piece('LowerTail'+side,'DragonLower',5.1,behind,angles,reveal,spine,
            step=(57.26,9.74),uv=source)
        def near(x,y,k):
            x,y=band(x,y)
            c,hw=width((y-288)*19/740)
            x=1369+229*(c+d*((x-1369)/229.-c))
            return behind(x,y,k)
        def spurs(k):
            a=signed(k['Spin'])
            if d==1:return e(a,-100,-97)*(1-e(a,66,73))
            return e(a,12,19)*(1-e(a,97,100))
        r.piece('LowerFin'+side,'DragonRidge',5,near,angles,spurs,spine,
            step=(114.51,15.42),flip=d<0,uv=finuv)
        def crest(x,y,k):
            a=k['Spin']
            x,y=band(x,y)
            t=19*(y-288)/740
            c,hw=width(t)
            open_=1-e(a,102+t,130+t) if d<0 else e(a,108+t,137+t)
            span=.18+.82*open_
            x=1369+229*(c+d*((x-1369)/229.-c)*span)
            return shaft(x,y,a)
        def expose(k):
            a=k['Spin']
            return appear(k)*((1-e(a,141,145)) if d<0 else e(a,105,110))
        r.piece('TailFins'+side,'DragonRidge',53.8,crest,WRAP,expose,spine,
                step=(114.51,15.42),flip=d<0,uv=finuv)
    cross={'Spin':[a for a in WRAP['Spin'] if a==0 or a==360 or 90<=a<=270]}
    strips=(0,3,6,9,10,11,12,13,14,15,16,17,19)
    for row,end in zip(strips,strips[1:]):
        def cut(x,y):
            return x,288+(740*row+(y-288)*(end-row))/19
        def material(x,y):return source(*cut(x,y))
        def overlay(x,y,k):return cascade(*cut(x,y),k)
        def pass_hem(k):
            q=abs(signed(k['Spin']))
            phase=94+e(row,1,9)*6.4
            return e(q,phase-1.35,phase+1.35)
        r.piece('TailCascade'+str(row),'DragonCascade',54,overlay,cross,pass_hem,spine,
            step=(57.26,740.01/(4*(end-row))),uv=material)

def build(r):
    tail(r)
    pinions(r)
