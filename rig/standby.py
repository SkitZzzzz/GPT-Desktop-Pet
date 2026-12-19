"""Loopable secondary motion and the full-body gesture tracks."""
from math import sin,cos,pi

def smooth(x):
    x=max(0,min(1,x))
    return x*x*x*(10+x*(-15+6*x))
def arc(t,a,b,c,d):
    return smooth((t-a)/(b-a))*smooth((d-t)/(d-c))
def pose(t):
    q=pi*t/8
    air=4*q+.16*sin(3*q)
    beat=5*q+.33*sin(2*q)+.18*sin(q)
    # The forearm leads the first turn of the wrist. Another settles palm
    # down after the foot touches down, leaving a calmer second half.
    hello=arc(t,.25,.93,2.04,2.95)
    offer=arc(t,6.02,7.24,7.68,8.66)
    reach=arc(t,12.19,12.87,13.87,14.92)
    tap=arc(t,3.60,4.21,4.45,5.18)
    toe=arc(t,9.67,10.35,10.84,11.62)
    twice=arc(t,11.35,11.75,11.77,12.26)
    step=.78*tap+.93*toe+.35*twice
    r= -.23+.22*sin(air-.48)+.1*sin(7*q)+1.01*hello+.66*offer+.78*reach
    wrist=.17*sin(air-1.01)+hello*(.35+.53*cos((t-1.10)*9.15))+.37*offer-.35*tap+.43*sin((t-12.62)*5.1)*reach
    l= -.12+.23*sin(air+.93)-.09*sin(3*q)+.54*hello+.78*arc(t,3.14,3.92,4.77,5.69)-.51*offer+.79*toe-.42*reach
    lean=.28*sin(2*q-.5)+.095*sin(7*q)-.31*hello+.54*tap+.78*toe+.13*twice-.42*reach
    pull=arc(t,2.28,2.99,3.05,3.8)+arc(t,8.43,9.15,9.61,10.54)
    return dict(Tail=.61*sin(beat-.42)+.16*sin(9*q)+.19*cos(3*q)+.22*pull,
       TailCurl=.61*sin(beat-1.47)+.19*sin(9*q-1.28)+.13*cos(q)+.29*pull,
       ArmL=l,ArmR=r,WristL=.27*sin(air+.1)+.4*tap+.31*toe-.31*reach,
       WristR=wrist,Step=step,Balance=lean,
       AngleX=-6*sin(2*q)+6*offer,AngleY=3*sin(air-.3)+3.8*toe,AngleZ=3*sin(2*q+.2)+4*hello-2*toe,
       BodyAngleX=-3*sin(2*q-.4)+3*offer,Breath=.49+.45*sin(air),HairBack=.18*sin(air-1)+.17*sin(3*q-.3),
       Wings=.13*sin(air-.54)+.28*hello+.18*toe,Sleeves=.18*sin(air-1.36)+.28*hello-.22*toe,
       Skirt=.19*sin(air-1.77)-.34*step,Cheek=.44*hello+.31*reach)
def animation():
    poses=[pose(i/24) for i in range(16*24+1)]
    out={name:[(round(i/24,6),round(max(-1,min(1,v[name])) if name not in ('AngleX','AngleY','AngleZ','BodyAngleX') else v[name],5)) for i,v in enumerate(poses)] for name in poses[0]}
    out['EyeLOpen']=out['EyeROpen']=[(0,1),(1.45,1),(1.54,0),(1.67,0),(1.83,1),(5.57,1),(5.65,0),(5.81,1),(9.25,1),(9.34,0),(9.5,1),(13.31,1),(13.41,0),(13.67,1),(16,1)]
    return out
