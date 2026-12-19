using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing {
    internal sealed partial class WorkPose {
        // Orthographic hand surface. Each tapered bone contributes its nearest
        // depth to one small buffer. Resolve a single ink outline after the
        // joints join, so rolling the wrist cannot expose a second fingertip.
        sealed class HandSurface {
            readonly int U,W,H,Ox,Oy;
            readonly double[] height,edge,nail;
            readonly int[] digits;
            readonly uint[] pixels;
            readonly WriteableBitmap sheet;
            readonly Phalanx[] previous=new Phalanx[22];
            double lastBack=-1,lastWidth,lastMid,lastRoll;
            double jointAngle,jointX,jointY;
            internal int Samples {get{return U;}}
            internal HandSurface(int samples=9){
                U=samples;W=26*U;H=36*U;Ox=13*U;Oy=26*U;
                height=new double[W*H];edge=new double[W*H];nail=new double[W*H];
                digits=new int[W*H];pixels=new uint[W*H];
                sheet=new WriteableBitmap(W,H,96,96,PixelFormats.Pbgra32,null);
            }
            static double Sat(double x){return x>=1?1:x<=0?0:x;}
            double X(double x){return Ox+x*U-.5;}
            double Y(double y){return Oy-y*U-.5;}
            void Bone(int id,Phalanx a,Phalanx b,double ra,double rb,double heightRatio,double gloss=0,double squash=1){
                double ax=X(a.X),ay=Y(a.Y),bx=X(b.X),by=Y(b.Y);
                double r=U*Math.Max(ra,rb)+2;
                int x0=Math.Max(1,(int)(Math.Min(ax,bx)-r)),x1=Math.Min(W-2,(int)(Math.Max(ax,bx)+r));
                int y0=Math.Max(1,(int)(Math.Min(ay,by)-r)),y1=Math.Min(H-2,(int)(Math.Max(ay,by)+r));
                double nx=bx-ax,ny=(by-ay)*squash,k=1/Math.Max(.01,nx*nx+ny*ny);
                double vz=b.Z-a.Z,dr=rb-ra,root=Math.Sqrt(k);
                for(int y=y0;y<=y1;y++){
                    double ty=(y-ay)*squash;
                    for(int x=x0,at=y*W+x0;x<=x1;x++,at++){
                        double tx=x-ax,f=(tx*nx+ty*ny)*k,u=Sat(f);
                        double dx=tx-u*nx,dy=ty-u*ny;
                        double radius=U*(ra+dr*u+.066*u*(1-u));
                        double d2=dx*dx+dy*dy;
                        if(d2>(radius+1)*(radius+1))continue;
                        double h=radius-Math.Sqrt(d2)+.72;
                        if(h<=0)continue;
                        if(h>edge[at])edge[at]=h;
                        double shell=Math.Sqrt(Math.Max(0,radius*radius-d2))/U;
                        double z=a.Z+vz*u+heightRatio*shell+5.5;
                        double prev=height[at],diff=z-prev;
                        double blend=id==digits[at] || id==0 || digits[at]==0?.38:.05;
                        if(diff<=-blend)continue;
                        double glow=0;
                        if(gloss>.001){
                            double along=(f-1)/root/U+.44,side=(tx*ny-ty*nx)*root/U+.09;
                            double t=along*along*1.11+side*side*3.59;
                            if(t<1.45)glow=gloss*(11*Sat(2.7*(1-t))-46*Sat(1-Math.Abs(1-t)*2.42));
                        }
                        if(diff>0){
                            digits[at]=id;
                            nail[at]=glow;
                        }
                        double union=blend-Math.Abs(diff);
                        height[at]=Math.Max(z,prev)+(union>0?.25*union*union/blend:0);
                    }
                }
            }
            static readonly double[] width={1.24,1.071,1.13,1.055,.929};
            static double Fall(double x){
                double t=1-Math.Min(1,x*x);
                return t*t;
            }
            static double Curve(double x,double y,double z){return Fall(x)*Fall(y)*z;}
            // Tendons on the dorsum, the thenar pad and two light folds in
            // the palm. Keep the tones in the same ramp as the upper arm.
            static double Light(double x,double y,FingerKeys.Key key){
                double f=key.Back;
                double m=key.P[0].X,n=key.P[1].X,k=key.Width;
                double c=m*Sat(y/6)+(n-m)*Sat((y-6)/5);
                double u=(x-c)/k;
                double tone=-Curve((u+.64)/.49,(y-4.8)/3.4,29)-Curve((u-.91)/.38,(y-6.4)/4.7,21);
                tone+=Curve((u+.19)/.49,(y-7.4)/4,12);
                tone-=Curve((u-.55)/.42,(y-3.0)/2.2,22);
                if(f>.03 && y>3.8){
                    for(int j=1;j<=4;j++){
                        Phalanx root=key.P[2+j*4];
                        double hand=Sat((y-3)/(root.Y-3));
                        double tx=x-(m*.35+(root.X-m*.35)*hand);
                        tone+=f*Curve((tx+.25)/.62,(y-8.46)/5.1,14);
                        tone-=f*Curve((tx-.57)/.72,(y-root.Y+.86)/2.41,32);
                    }
                }
                if(f<.85){
                    double g=Sat(1-f*1.43);
                    double a=x-n-(.27+.068*(y-5.8)*(y-5.8));
                    double b=y-9.47-.58*(x-n)-.067*(x-n)*(x-n);
                    double z=y-9.71-.87*(x-n);
                    tone-=g*(Curve(a/.265,(y-6.7)/4.76,41)+Curve(a/1.15,(y-6.6)/4.75,16));
                    tone-=g*(Curve(b/.216,(x-n+1.73)/3.5,42)+Curve(b/1.32,(x-n+2.43)/3.5,16));
                    tone-=g*Curve(z/.22,(x-n-.75)/3.3,33);
                    tone-=g*Curve((y-2.48-.15*(x-m))/.634,(x-m+.67)/3.62,24);
                }
                return tone;
            }
            void Segment(int id,Phalanx a,Phalanx b,Phalanx start,Phalanx end,double ra,double rb){
                Phalanx p=a;
                double prev=ra;
                for(int i=1;i<=4;i++){
                    double u=i*.25,s=1-u;
                    Phalanx q=a*(s*s*s)+start*(3*s*s*u)+end*(3*s*u*u)+b*(u*u*u);
                    double r=ra+(rb-ra)*u;
                    Bone(id,p,q,prev,r,.87);
                    prev=r;p=q;
                }
            }
            static Phalanx Axis(Phalanx a,Phalanx b,double scale){
                Phalanx q=b-a;
                double length=Math.Sqrt(.001+q.X*q.X+q.Y*q.Y);
                return q*(scale/length);
            }
            // The atlas moves with the wrist. Translation and rotation need
            // no new skin pass. A resting grip can reuse its last exposure.
            bool Changed(FingerKeys.Key key){
                // Even small changes at a fingertip can cross a pixel edge.
                // Only reuse an identical local pose, independent of which
                // frames were actually drawn since the last gesture.
                if(lastBack!=key.Back || lastRoll!=key.Roll ||
                    lastMid!=key.Mid || lastWidth!=key.Width)return true;
                for(int i=0;i<previous.Length;i++){
                    Phalanx a=key.P[i],b=previous[i];
                    if(a.X!=b.X || a.Y!=b.Y || a.Z!=b.Z)return true;
                }
                return false;
            }
            internal void Draw(DrawingContext d,FingerKeys.Key key,double hinge=0,double sx=1,double sy=1){
                if(Changed(key) || hinge!=jointAngle || sx!=jointX || sy!=jointY){
                    jointAngle=hinge;jointX=sx;jointY=sy;
                    Array.Copy(key.P,previous,previous.Length);
                    lastBack=key.Back;lastRoll=key.Roll;lastMid=key.Mid;lastWidth=key.Width;
                    PaintGrip(key);
                }
                d.DrawImage(sheet,new Rect(-Ox/(double)U,-Oy/(double)U,W/(double)U,H/(double)U));
            }
            // Sample the proximal part of the hand in the forearm's frame.
            // Undo foreshortening here so rolling the palm never pinches the
            // wrist. Merge depths and shade one silhouette around the bend.
            void Wrist(FingerKeys.Key key){
                // The centre line leaves the band parallel to the radius
                // and arrives tangent to the metacarpals. In a bent wrist
                // the inside of this arc stays smooth and the outer knuckle
                // never becomes a separate round cap.
                double w=Math.Abs(jointX),sn=S(jointAngle)*Math.Sign(jointX),cs=C(jointAngle);
                double ax=sn*BandSetback,ay=-cs*BandSetback;
                double bx=key.P[0].X*w,by=key.P[0].Y*jointY;
                double x0=ax,y0=ay,r0=3.00;
                for(int part=1;part<=7;part++){
                    double t=part/7d,h=1-t;
                    double a=h*h*(h+.66*t),b=t*t*(.86*t+.84*h);
                    double x1=a*ax+b*bx,y1=a*ay+b*by;
                    double r1=2.34+.66*(1-E(t,-.11,.54))+(.94*w*key.Mid-2.34)*E(t,.43,1.19);
                    double dx=x1-x0,dy=y1-y0,inv=1/Math.Max(.001,dx*dx+dy*dy);
                    double pad=Math.Max(r0,r1)+.35;
                    int xl=Math.Max(1,(int)X((Math.Min(x0,x1)-pad)/w)),xr=Math.Min(W-1,(int)X((Math.Max(x0,x1)+pad)/w)+2);
                    int yl=Math.Max(1,(int)Y((Math.Max(y0,y1)+pad)/jointY)),yr=Math.Min(H-1,(int)Y((Math.Min(y0,y1)-pad)/jointY)+2);
                    for(int y=yl;y<yr;y++){
                        double q=(Oy-y-.5)*jointY/U;
                        for(int x=xl,k=y*W+xl;x<xr;x++,k++){
                            double p=(x+.5-Ox)*w/U;
                            if(p*sn-q*cs>BandSetback+.54)continue;
                            double u=Sat(((p-x0)*dx+(q-y0)*dy)*inv);
                            double vx=p-x0-dx*u,vy=q-y0-dy*u,r=r0+(r1-r0)*u;
                            double d2=vx*vx+vy*vy;
                            double gap=(r-Math.Sqrt(d2))*U+.72;
                            if(gap<=edge[k])continue;
                            edge[k]=gap;
                            height[k]=5.5+.64*Math.Sqrt(Math.Max(0,r*r-d2));
                        }
                    }
                    x0=x1;y0=y1;r0=r1;
                }
            }
            void PaintGrip(FingerKeys.Key key){
                Array.Clear(height,0,height.Length);
                Array.Clear(edge,0,edge.Length);
                Array.Clear(nail,0,nail.Length);
                Array.Clear(digits,0,digits.Length);
                Array.Clear(pixels,0,pixels.Length);
                Phalanx[] p=key.P;
                double tilt=key.Roll;
                Wrist(key);
                Bone(0,p[0],p[1],key.Mid,key.Width,.43,0,1.72-.65*Math.Abs(tilt));
                Phalanx pad=p[2]*.32+p[3]*.68;
                pad.Z*=.48;
                Phalanx mound=pad*.65+p[0]*.35;
                mound.Y+=.46;
                Bone(0,p[0],mound,2.64,2.15,.72);
                Bone(0,mound,pad,2.22,1.58,.76);
                Phalanx web=p[6]*.49+p[3]*.51;
                web.Y-=.41;
                Bone(0,pad,web,1.66,1.38,.83);
                Phalanx thumbBase=p[3]*.63+p[2]*.37;
                thumbBase.Y+=.18;
                Bone(0,mound,thumbBase,2.26,1.52,.73);
                Bone(0,p[1]*.85+p[0]*.15,pad,2.0,1.31,.77);
                for(int j=0;j<5;j++){
                    int offset=2+j*4;
                    double w=width[j];
                    Phalanx a=p[offset],b=p[offset+1],c=p[offset+2],q=p[offset+3];
                    Phalanx m=p[j==0?0:1];
                    Phalanx start=a+(m-a)*.20;
                    start.Y-=j==0?.63:1.41;
                    start.Z-=.14;
                    Bone(0,m*.52+start*.48,start,Math.Min(2.66,1.84*w),1.35*w,.68);
                    Bone(j+1,start,a,1.24*w,1.12*w,.85);
                    Phalanx v1=Axis(a,c,.85),v2=Axis(b,q,.65);
                    Segment(j+1,a,b,a+(b-start)*.24,b-v1*.56,w*1.07,w*.961);
                    Segment(j+1,b,c,b+v1*.68,c-v2*.92,w*.962,w*.875);
                    Phalanx mid=c+(q-c)*.59;
                    mid.X+=.11*tilt;
                    Bone(j+1,c,mid,w*.874,w*.812,.91);
                    Phalanx tip=q+Axis(c,q,.314);
                    Bone(j+1,mid,tip,w*.811,w*.327,.95);
                    Bone(j+1,c,q,w*.85,w*.526,1.035,j==0?Math.Min(1,key.Back+.32*Math.Abs(tilt)):.69*key.Back);
                }
                for(int y=1;y<H-1;y++){
                    for(int x=1,at=y*W+1;x<W-1;x++,at++){
                        double radius=edge[at];if(radius<=0)continue;
                        double h=height[at],l=height[at-1],r=height[at+1],t=height[at-W],b=height[at+W];
                        double nx=Math.Max(-1,Math.Min(1,(l-r)*.5*U));
                        double ny=Math.Max(-1,Math.Min(1,(t-b)*.5*U));
                        double ambient=Sat(1-radius/(U*1.43));
                        double light=237-27*nx-11*ny-11*(nx*nx+ny*ny)-37*ambient*ambient;
                        double sy=(Oy-y-.5)/U, sx=(x+.5-Ox)/U;
                        if(sy<14)light+=Light(sx,sy,key);
                        light-=Math.Min(29,Math.Max(0,5.58-h)*28);
                        int digit=digits[at];
                        if(digit>0){
                            double visible=Sat((Oy-y-8.88*U)/(3.2*U))*U/9;
                            if((digits[at+1]!=digit && digits[at+1]>0) ||
                                (digits[at+W]!=digit && digits[at+W]>0))light-=41*visible;
                            if((digits[at-1]!=digit && digits[at-1]>0) ||
                                (digits[at-W]!=digit && digits[at-W]>0))light-=23*visible;
                        }
                        double slope=Math.Max(Math.Max(l,r),Math.Max(t,b))-h;
                        if(slope>.14)light-=52*Sat((slope-.14)*1.25);
                        if(nail[at]!=0)light+=nail[at];
                        double rim=Sat(.51+.2167*U-radius);
                        light+=(102-light)*rim;
                        uint c=SkinLight.PalmTone((int)(light+.5));
                        int alpha=(int)(255*Sat(radius)+.5);
                        if(alpha<255)c=((((c&0xff00ff)*(uint)alpha)>>8)&0xff00ff)|((((c&0xff00)*(uint)alpha)>>8)&0xff00);
                        pixels[at]=c|((uint)alpha<<24);
                    }
                }
                sheet.WritePixels(new Int32Rect(0,0,W,H),pixels,W*4,0);
            }
        }
    }
}
