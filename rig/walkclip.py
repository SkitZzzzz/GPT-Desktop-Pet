"""Two steady steps for standalone players. Desktop gait adds starts and stops."""
from collections import defaultdict
from math import pi,sin,cos,exp,tanh

def clamp(x):
    return min(1,max(0,x))

def stroll(direction):
    tracks=defaultdict(list)
    for n in range(49):
        t=round(.92*n/48,6)
        z=(n%48)/24
        i=int(z)
        u=z-i
        q=pi*z
        body=u-.5-.032*sin(2*pi*u)*sin(pi*u)**2
        a=clamp((u-.07)/.84)
        shoe=2*a**3*(10+a*(6*a-15))-1
        lift=sin(pi*clamp((u-.044)/.90))**2
        f=38/(100*320/1024)
        arm=cos(q-.22)
        wrist=cos(q-.61)
        shift=sin(q-.13)
        breeze=sin(q-.81)
        glance=-direction*(2.4-1.72*cos(q-.76)+.34*sin(2*q-1.26))
        values=dict(Stride=direction*f*((shoe if i else 0)-body),BackStride=direction*f*((0 if i else shoe)-body),
            FrontLift=lift*i,BackLift=lift*(1-i),Profile=direction,Hem=1,Rise=-.32+.98*sin(q)**2,
            Orbit=1,Spin=(90*direction)%360,Pivot=direction,AngleX=glance,
            EyeBallX=direction*(.37+.058*sin(q)-.044*sin(q-.23)),EyeBallY=-.053+.058*cos(q),EyeLOpen=1,EyeROpen=1,
            Balance=.32*shift-.13*cos(2*q),AngleZ=direction*(-1.6+1.25*shift),Nod=.33*sin(2*q-.46),
            ArmL=.88*arm,ArmR=-.92*arm,WristL=.69*wrist,WristR=-.59*wrist,
            Tail=.09+.65*sin(q-.69),TailCurl=.07+.73*sin(q-1.43),Wings=.15+.38*cos(2*q-.73)+.2*breeze,
            HairFront=direction*(-.23+.23*cos(2*q-1.26)),HairBack=-.48+.32*breeze+.10*sin(2*q-.54),
            Skirt=-.25+.67*cos(q-1.16),Sleeves=-.28-.65*cos(q-.86))
        for name,value in values.items():
            tracks[name].append((t,round(value,6)))
    return tracks

def ease(t,a,b):
    v=clamp((t-a)/(b-a))
    return v*v*(3-2*v)

def pulse(t,a,b,c):
    return ease(t,0,a)*(1-ease(t,b,c))

def bearings(yaw):
    return dict(Orbit=1,Spin=yaw%360,Pivot=sin(yaw*pi/180))

def floating(tracks):
    """Sample the same closed-form second-order response as the desktop."""
    curve=tracks["HairFront"]
    x=v=0.
    time=prev=None
    for t,a in tracks["Spin"]:
        if prev is not None:
            dt=t-time
            delta=(a-prev+540)%360-180
            goal=-tanh(delta/(281*dt))
            f=14.4;d=10.5;diff=x-goal
            h=sin(dt*f)/f
            c=cos(dt*f)
            r=exp(-dt*d)
            x,v=goal+r*(diff*c+(v+d*diff)*h),r*(v*c-(v*d+(d*d+f*f)*diff)*h)
        curve.append((t,round(.48*x,6)))
        time=t;prev=a
    return tracks

def travel(progress,ramp=.238):
    u=clamp(progress)
    x=min(u,1-u)
    k=x/ramp
    q=(ramp*k*k*k*(1-.5*k) if x<ramp else x-.5*ramp)/(1-ramp)
    return q if u<.5 else 1-q

def turn(t,a,b):
    return travel((t-a)/(b-a))

def follow(t,delay):
    return sin(pi*turn(t-delay,.205,1.445))-.235*sin(pi*ease(t-delay,1.235,1.593))

def bearing(yaw):
    t=yaw*pi/180
    if yaw%90==0:return yaw
    return yaw+2.56*sin(4*t)+.31*sin(6*t)-.51*sin(2*t)+.33*sin(8*t)

def reversal(direction):
    tracks=defaultdict(list)
    # The complete puppet crosses the front in one sample interval.
    times={round(1.65*i/99,6) for i in range(100)}
    times.update((.82495,.82505))
    for t in sorted(times):
        yaw=bearing(direction*90*(1-2*turn(t,.205,1.445)))
        profile=ease(abs(yaw),51,90)
        hem=ease(abs(yaw),43,88)
        rest=.37+.040*sin(2*pi*t/1.65)
        glance=ease(t,-.004,.119)
        track=ease(t,.66,1.324)
        alert=pulse(t,.088,.149,.42)
        roll=-direction*(1.45*sin(pi*ease(t,.092,.823))-.56*sin(pi*ease(t,.766,1.433)))
        nod=.38*sin(pi*ease(t,.216,.852))-.22*sin(pi*ease(t,.833,1.386))
        pose=bearings(yaw)
        drive,cuff,train,tip=(-direction*follow(t,k) for k in (.014,.071,.126,.181))
        press=sin(pi*ease(t,.121,.441))-.50*sin(pi*ease(t,1.195,1.605))
        pose.update(Profile=direction*profile*(1 if t<.825 else -1),Hem=profile*hem,
            Rise=-.146*press,Balance=.18*drive,ArmL=-.155*drive,ArmR=.176*drive,
            WristL=-.236*cuff,WristR=.218*cuff,Wings=.184*abs(drive)-.068*press,
            Tail=-.232*train,TailCurl=-.326*tip,HairBack=-.168*cuff,
            Sleeves=-.208*cuff,Skirt=-.224*train,
            EyeBallX=direction*(rest-(rest+.998)*glance+(.998-rest)*track),
            EyeBallY=-.053-.105*sin(pi*ease(t,0,1.445)),Pupil=.28*alert,
            EyeLOpen=1+.057*alert,EyeROpen=1+.057*alert,AngleZ=roll,Nod=nod)
        for name,value in pose.items():tracks[name].append((round(t,6),round(value,6)))
    return floating(tracks)

def twirl():
    tracks=defaultdict(list)
    for i in range(166):
        t=i/165
        body=bearing(360*travel((t-.107)/.728,.157))
        glance=pulse(t-.006,.047,.638,.811)
        alert=pulse(t,.05,.104,.232)
        theta=body*pi/180
        turn=pulse(t-.105,.171,.56,.812)
        drift=pulse(t-.137,.188,.58,.844)
        coast=pulse(t-.716,.086,.123,.279)
        flourish=turn*(1-.52*abs(sin(theta)))
        pose=bearings(body)
        pose.update(ArmL=.22*flourish,ArmR=.29*flourish,
            WristL=.22*sin(theta-.54)*turn,WristR=.31*sin(theta-.25)*turn,
            Wings=.208*turn+.108*sin(2*theta)*turn-.084*coast,
            HairBack=-.245*cos(theta-.26)*turn+.15*coast,
            Sleeves=-.285*cos(theta-.46)*turn+.18*coast,
            Skirt=-.402*cos(theta-.71)*drift+.234*coast,
            Tail=-.258*cos(theta-.28)*turn+.16*coast,
            TailCurl=-.38*cos(theta-.97)*drift+.21*coast)
        pose.update(Orbit=int(.107<=t<=.835),Spin=body,
            EyeLOpen=1+.047*alert,EyeROpen=1+.047*alert,
            Pupil=.29*alert,EyeBallX=(.975-.51*ease(t,.137,.304))*glance,
            EyeBallY=(.055+.106*sin(t*11))*glance,
            AngleZ=1.83*pulse(t,.068,.075,.156)-3.24*pulse(t-.791,.069,.082,.208),
            Nod=.31*pulse(t-.791,.082,.09,.18),MouthOpenY=.57*pulse(t-.775,.082,.12,.217))
        for name,value in pose.items():tracks[name].append((round(i/60,6),round(value,6)))
    return floating(tracks)
