"""Frostwing. Coordinates are in the 1024 pixel model, pivot (0, 175)."""
from math import *
from functools import lru_cache

def sat(x):return min(1.,max(0.,x))
def e(x,a=0,b=1):
    t=sat((x-a)/(b-a))
    return t*t*(3-2*t)
def mix(x,y,t):return x+(y-x)*t
def signed(a):return a-360 if a>180 else a
def rot(x,y,cx,cy,angle):
    t=radians(angle)
    u=x-cx; v=y-cy
    return cx+u*cos(t)-v*sin(t),cy+u*sin(t)+v*cos(t)
def curve(x,rows):
    if x<=rows[0][0]:return rows[0][1]
    if x>=rows[-1][0]:return rows[-1][1]
    i=0
    while i<len(rows)-2 and x>rows[i+1][0]:i+=1
    a,b,c,q=rows[max(0,i-1)],rows[i],rows[i+1],rows[min(len(rows)-1,i+2)]
    h=c[0]-b[0]
    t=sat((x-b[0])/h)
    def slope(a,b,step):
        k=(b[1]-a[1])*h/(b[0]-a[0])
        if step*k<=0:return 0.
        return min(abs(k),2*abs(step))*(1 if step>0 else -1)
    delta=c[1]-b[1]
    return b[1]+delta*t*t*(3-2*t)+t*(1-t)*((1-t)*slope(a,c,delta)-t*slope(b,q,delta))
@lru_cache(maxsize=16000)
def at(x,*v):
    return curve(x,[(i*30,y) for i,y in enumerate(v)])

ANG=list(range(0,361,5))
SPAN=[-1,0,1]
SPIN={'Spin':ANG}
