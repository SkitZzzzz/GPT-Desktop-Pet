using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    internal sealed partial class WorkPose
    {
        // The inlays and pen strokes are independent of the live geometry.
        static class Emblems
        {
            // Penumbra and central glint are translucent. Large clear gaps in
            // the orbits keep her hands and the silk behind the frost visible.
            internal static readonly Pen Ray=Ink("D54E93C7",1.96),
                Cut=Ink("DE559FE0",1.13),Silver=Ink("FFF9FFFF",.84);
            internal static readonly Brush Jewel=Silk(28,"FFFFFF","D1FAFF","75BDED","CEF5FF","F9FEFF");
            internal static readonly Brush Halo=Glow("925DAFE7");
            internal static readonly Drawing Clock=Art(delegate(DrawingContext d){
                var center=new Point();
                var low=Ink("4455B3EC",2.76);
                d.DrawEllipse(null,low,center,30,30);
                d.DrawEllipse(null,Ink("357EA8F7",1.96),center,32.9,32.9);
                d.DrawEllipse(null,Ink("BB509CCC",1.44),center,32.5,32.5);
                d.DrawEllipse(null,Silver,center,32.5,32.5);
                d.DrawEllipse(null,Ink("AA5499C8",1.04),center,27.7,27.7);
                d.DrawEllipse(null,Ink("EFF2FFFF",.56),center,27.78,27.78);
                var arc=Path("M-6.1,-32.8 Q0,-34 6.1,-32.8");
                var facet=Path("M0,-37.5 L2.56,-32.1 L0,-26.5 L-2.56,-32.1Z");
                var frost=Path("M0,-35.7 L1.06,-32.1 L0,-28.3 L-1.06,-32.1Z");
                var side=Path("M-5.7,-29.2 L0,-34.5 L5.7,-29.2");
                var bead=Path("M0,-34.5 L1.55,-31.1 L0,-28.6 L-1.55,-31.1Z");
                var ticks=Ink("E3D8FAFF",.52);
                for(int i=0;i<6;i++){
                    d.PushTransform(new RotateTransform(60*i));
                    Dot(d,FrostLight,0,-31,8.3);
                    d.DrawGeometry(null,Cut,side);
                    d.DrawGeometry(null,Fine,side);
                    d.DrawGeometry(Jewel,Ink("9D6AAFE3",.72),facet);
                    d.DrawGeometry(null,Silver,frost);
                    Line(d,Fine,0,-37.1,0,-26.8);
                    Dot(d,Pearl,0,-31,1.27);
                    d.PushTransform(new RotateTransform(30));
                    d.DrawGeometry(null,Cut,arc);d.DrawGeometry(null,Fine,arc);
                    d.DrawGeometry(Gradient("FFFFFF","AEE6FF"),Ink("A25DABDA",.55),bead);
                    Line(d,Fine,0,-33.4,0,-28);
                    for(int n=-2;n<=2;n++){
                        if(n==0)continue;
                        d.PushTransform(new RotateTransform(n*6.4));
                        Line(d,ticks,0,-31.64,0,n%2==0?-29.19:-30.03);
                        d.Pop();
                    }
                    d.Pop();d.Pop();
                }
            });
            internal static readonly Drawing Compass=Art(delegate(DrawingContext d){
                var center=new Point();
                d.DrawEllipse(null,Ink("7282C9F0",1.97),center,23,23);
                d.DrawEllipse(null,Ink("D668AAD5",1.22),center,23,23);
                d.DrawEllipse(null,Ink("E8F2FFFF",.71),center,23,23);
                var net=Path("M-11.75,-20.4 L0,-17.8 L11.75,-20.4");
                var shard=Path("M0,-25.6 L1.38,-23 L0,-20.68 L-1.38,-23Z");
                var veil=Ink("8E609DD5",1.04);
                var sheen=Ink("D4FFFFFF",.44);
                var facet=Ink("AC60B5D7",.58);
                for(int i=0;i<6;i++){
                    d.PushTransform(new RotateTransform(60*i));
                    d.DrawGeometry(null,veil,net);d.DrawGeometry(null,sheen,net);
                    d.DrawGeometry(Ice,facet,shard);
                    Dot(d,Bloom,0,-23.5,2.3);
                    Dot(d,Pearl,0,-17.8,.74);
                    Dot(d,Pearl,7.42,-21.04,.71);
                    Dot(d,Pearl,-7.42,-21.04,.71);
                    d.Pop();
                }
            });
            internal static readonly Drawing Snow=Art(delegate(DrawingContext d){
                // Three tiers of paired branches on six tapered crystal axes.
                var forks=Path("M0,-2 L0,-20.8 M-5.8,-15.2 L0,-10 L5.8,-15.2 M-4,-18.7 L0,-14.8 L4,-18.7 M-3.8,-9.8 L0,-6.5 L3.8,-9.8");
                var cuts=Path("M-4.06,-13.7 L-4.11,-16.24 M-4.06,-13.7 L-6.41,-13.62 M4.06,-13.7 L4.11,-16.24 M4.06,-13.7 L6.41,-13.62");
                var tip=Path("M0,-22.7 L1.71,-19.67 L0,-16.3 L-1.71,-19.67Z");
                var arrow=Path("M0,-11.3 L2.7,-5 L0,-.8 L-2.7,-5Z");
                var net=Path("M0,-9.6 L4.12,-7 L8.31,-4.8");
                var frost=Ink("EFFFFFFF",.62);
                var aura=Ink("7A5CBFFA",3.29);
                var lace=Ink("B763AADD",1.03);
                var ice=Ink("F5F7FFFF",1.2);
                var tipLine=Ink("BC56A7DB",.68);
                var bright=Gradient("A5DCFF","FFFFFF",0);
                var crystal=Silk(21,"6CC9F4","EDFCFF","FFFFFF","74B7EC");
                Dot(d,Halo,0,0,20.2);Dot(d,FrostLight,0,0,10.5);
                for(int i=0;i<6;i++){
                    d.PushTransform(new RotateTransform(60*i));
                    d.DrawGeometry(null,lace,net);d.DrawGeometry(null,Fine,net);
                    d.DrawGeometry(null,aura,forks);
                    d.DrawGeometry(null,Ray,forks);d.DrawGeometry(null,ice,forks);
                    d.DrawGeometry(null,Cut,cuts);d.DrawGeometry(null,frost,cuts);
                    d.DrawGeometry(bright,tipLine,tip);
                    Line(d,Fine,0,-22.6,0,-16.7);
                    d.DrawGeometry(crystal,tipLine,arrow);Line(d,Fine,0,-11,0,-2.3);
                    Dot(d,Pearl,0,-14.65,.95);
                    Dot(d,Pearl,4.05,-7,.91);
                    d.Pop();
                }
                PaintPath(d,Jewel,Silver,"M0,-4.5 L3.9,-2.25 L3.9,2.25 L0,4.5 L-3.9,2.25 L-3.9,-2.25Z");
                Dot(d,Bloom,0,0,6);
            });
            internal static readonly Drawing Bell=Art(delegate(DrawingContext d){
                var edge=Ink("738DB8",.78);
                Dot(d,Halo,0,1,17);
                // A thin scalloped sapphire rim under a milky glazed crown.
                PaintPath(d,Silk(14,"8DAFDC","DFF5FF","F4FEFF","BFDEFB","88AFDC"),edge,
                    "M-10.3,6.6 Q-10.5,5.5 -9,4.4 C-5.54,.9 -8.11,-4.7 -4.4,-7.4 C-2.27,-9.1 2.61,-9.2 4.53,-7.37 C8.2,-4.2 5.7,.8 9.15,4.55 Q10.5,5.75 10.3,6.6Z");
                PaintPath(d,Gradient("00B9D9FC","9AA694E8"),null,
                    "M-9,5 C-4,1 4,2 5.4,-5 C7.2,0 6.8,3 9.16,5 Q3.4,3 -9,5Z");
                PaintPath(d,Paint("DFFFFFFF"),null,
                    "M-4.95,1.4 Q-5.06,-5.5 -1.45,-6.7 Q-3.18,-4.8 -2.89,.7Z");
                PaintPath(d,null,Ink("D9F8FFFF",.54),
                    "M-7.6,3.33 Q-3.1,1.84 0,2.83 Q3,1.84 7.6,3.33 M-6,-1.9 Q-4.21,-1.7 -2.64,-.37 Q-1,-.63 0,-2.2 Q.9,-.63 2.64,-.37 Q4.21,-1.7 6,-1.9");
                PaintPath(d,Gradient("F8FFFF","8DBBE8"),Ink("8AA3D6",.42),
                    "M0,-4.7 L1.62,-1.86 L0,1.34 L-1.62,-1.86Z");
                Dot(d,Pearl,0,-1.8,.83);
                d.DrawEllipse(Silk(89,"99B2DE","908ACA","C9BEF2","EDF3FF"),edge,new Point(0,6.45),10.4,2.58);
                PaintPath(d,null,Ink("F2FFFF",.83),"M-9.94,5.78 C-7.6,3.71 7.35,3.68 9.99,5.83");
                PaintPath(d,null,Ink("BDB8F6",.6),"M-9.86,7.1 Q-7.86,8.86 0,8.86 Q7.86,8.86 9.86,7.1");
                Dot(d,Pearl,5,1.4,.82);Dot(d,Pearl,-6.86,5.83,.7);
            });
            internal static readonly Drawing Bow=Art(delegate(DrawingContext d){
                var silk=Silk(67,"A1D4F8","F4FEFF","BCE5FC","9DBFEB","DDE6FF");
                var shade=Gradient("769CCD","BDDBF6",18);
                var edge=Ink("7497C4",.62);
                for(int i=0;i<2;i++){
                    d.PushTransform(new ScaleTransform(i==0?-1:1,1));
                    PaintPath(d,silk,edge,
                        "M.3,.2 C5.1,-.6 5.6,6.86 10.7,4.5 L9.86,7 L12,7.97 C5.25,11.1 5.2,1.87 .5,2.17Z");
                    PaintPath(d,null,Fine,"M2.17,1.3 Q6.9,8.56 9.52,6.9");
                    PaintPath(d,silk,edge,
                        "M.5,.51 C2.62,-2.6 7.86,-5.8 9.71,-4.12 Q11.44,-2.5 10.8,1.8 Q9.73,4.44 5.34,2.5 Q2.5,1.34 .5,.51Z");
                    PaintPath(d,shade,null,
                        "M1.3,.87 C5.4,-.42 7.73,-3.3 9.06,-1.74 C6.9,-2.1 8.4,2 4.4,1.71Z");
                    PaintPath(d,null,Fine,"M2,-.5 Q9.56,-7 10,-2.3 M4.7,1.6 Q8.77,3.1 9.59,1.87");
                    d.Pop();
                }
                PaintPath(d,Jewel,edge,"M0,-2.5 L2.43,-.6 L1.8,1.71 L0,3 L-1.8,1.71 L-2.43,-.6Z");
                Dot(d,Pearl,-.41,-.44,1.01);
            });
            internal static readonly Drawing Ringing=Art(delegate(DrawingContext d){
                const string arc="M11.3,-7.4 Q14.66,-4.5 14.58,.55 M14,-10 Q18,-6.9 18,-3.88";
                PaintPath(d,null,Ink("8275C2F5",1.44),arc);
                PaintPath(d,null,Ink("DEF3FFFF",.54),arc);
                Dot(d,Pearl,15.3,2.55,.68);
            });
            internal static readonly Brush Bead=Silk(35,"FFFFFF","D7E7FF","BDB5F2","EDF3FF");
            internal static readonly Pen BeadEdge=Ink("8095C8",.63);
            internal static readonly Drawing Rain=Art(delegate(DrawingContext d){
                PaintPath(d,Gradient("E5FAFF","79A8F7",52),Ink("5369A6",.95),
                    "M0,-10 C-1,-4 -6,-2 -6,3 A6,6 0 1 0 6,3 C6,-2 1,-4 0,-10Z");
                PaintPath(d,Pearl,null,"M-1,-4 Q-6,2 -3.5,4 Q-2.5,0 -1,-4Z");
                Dot(d,Pearl,2.5,5,.94);
            });
        }

        static void Orrery(DrawingContext d,double t,double w,bool live){
            double orbit=DialAngle(t);
            d.PushOpacity(w);
            d.PushTransform(new TranslateTransform(0,173.7+1.05*S(1.83*t)+(1-w)*7));
            d.PushTransform(new ScaleTransform(.43+.57*w,.46+.54*w));
            Dot(d,Emblems.Halo,0,0,42+2*S(1.82*t));
            At(d,live?Cache.Dial.Value:Emblems.Clock,0,0,1,1,-7*t-1.67*DialLift(t));
            At(d,live?Cache.Rose.Value:Emblems.Compass,0,0,1,1,14*t);
            double pulse=.952+.016*S(2.65*t);
            At(d,live?Cache.Snow.Value:Emblems.Snow,0,0,pulse,pulse,-.78*DialLift(t));
            At(d,FrostFlare,0,0,.87+.24*S(2.32*t),1.24+.21*S(2.32*t),13*t);
            for(int i=0;i<3;i++){
                double a=i==0?orbit:i==1?orbit+Pi:-.83*orbit+2.6;
                double r=i==0?32.5:i==1?23:27.7;
                for(int j=1;j<8;j++){
                    double e=a+(i==2?1:-1)*j*.077;
                    Dot(d,i==0?Pearl:Ice,r*C(e),r*S(e),1.12-.113*j);
                }
                double x=r*C(a),y=r*S(a);
                Dot(d,Emblems.Halo,x,y,7.35);
                At(d,FrostFlare,x,y,i==0?1.17:.79,i==0?1.26:.88,t*35);
            }
            d.Pop();d.Pop();d.Pop();
        }

        void KeySpark(DrawingContext d,double t,double w,Limb limb,int side){
            double u=Loop(KeyClock(t,side)-.285,1)/.87;
            if(u>=1)return;
            double f=w*AtKeys*S(Pi*u)*(1-Window(Loop(t,3.95),2.73,2.96,3.48,3.91));
            if(f<.02)return;
            double x=limb.Finger.X-side*(2+6*u),y=limb.Finger.Y-9*u;
            At(d,FrostFlare,x,y,.74*f,.92*f,28*side*u);
            Dot(d,Ice,x-3.73*side,y+4.57,.86*f);
        }
        static void Chime(DrawingContext d,double t,double w){
            double phase=Loop(t,5.9),wave=Window(phase,.1,.47,1.89,2.71);
            double a=8.92*t,angle=wave*16*S(a)+2*S(2.84*t);
            double pivot=79.4-3.5*wave+1.6*S(t*3);
            d.PushTransform(new TranslateTransform(203+3*wave,pivot));
            d.PushTransform(new ScaleTransform(.93*w,.93*w));
            d.PushTransform(new RotateTransform(angle));
            d.PushTransform(new TranslateTransform(0,8.15));
            d.DrawDrawing(Emblems.Bell);
            double dx=-3.9*wave*S(a-.63);
            d.DrawEllipse(Emblems.Bead,Emblems.BeadEdge,new Point(dx,8.72),2.65,2.82);
            Dot(d,Pearl,dx-.6,7.9,.96);
            if(wave>.02) {
                d.PushOpacity(wave);
                At(d,Emblems.Ringing,0,0);At(d,Emblems.Ringing,0,0,-1);
                d.Pop();
            }
            d.Pop();d.Pop();
            At(d,Emblems.Bow,0,0,1,1,.27*angle+1.92*S(5.8*t-.67));
            d.Pop();d.Pop();
            At(d,FrostFlare,193.4,pivot-4.6,.76*w,.86*w,15);
            At(d,FrostFlare,213.9,pivot+13,.47*w,.68*w,41);
        }
        // Keep a spark in the space where the hand released it. Lowering
        // an arm must not drag the already airborne sparks back down.
        Point[] launch;
        int emitted;
        double burstAt=double.NaN;
        static Point ReleasePoint(Bend b,int side){
            // Fallback for an offscreen render or a stalled desktop that
            // skipped straight past the instant of release.
            double dx=30.3+b.Shift+b.Fore*S(b.Arm)+b.Reach*S(b.Hand);
            double dy=165.4-b.Lift+b.Fore*C(b.Arm)+b.Reach*C(b.Hand);
            return new Point(160+side*dx,dy);
        }
        void ReleaseStars(){
            var c=clips[(int)WorkKind.Done];
            if(!c.Active || c.Age<.58 || c.Age>2.52)return;
            if(launch==null)launch=new Point[20];
            if(burstAt!=c.Since){emitted=0;burstAt=c.Since;}
            while(emitted<10 && c.Age>=.58+.037*emitted){
                double at=.58+.037*emitted;
                if(c.Age-at>.044){
                    Gesture g=Sample(WorkKind.Done,at);
                    launch[2*emitted]=ReleasePoint(g.FoldL,-1);
                    launch[2*emitted+1]=ReleasePoint(g.FoldR,1);
                } else {
                    launch[2*emitted]=left.Finger;
                    launch[2*emitted+1]=right.Finger;
                }
                emitted++;
            }
        }
        void SparkShower(DrawingContext d,Point finger,double t,double w,int side){
            double charge=Window(t,.34,.62,.74,1.04);
            if(charge>.01)
                At(d,WarmFlare,finger.X,finger.Y,1.73*charge*w,1.78*charge*w,t*80);
            for(int i=0;i<emitted;i++){
                double u=(t-.58-.037*i)/(1.11+.31*C(2.19*i+.31*side));
                if(u<=0 || u>=1)continue;
                double h=S(Pi*u)*w;
                Point origin=launch[2*i+(side<0?0:1)];
                double x=origin.X-side*(2+u*(13+26*C(i*1.72+.29*side)))+3.2*S(u*12+i);
                double y=origin.Y-4-(44+25*S(i*2.09-.33*side))*u-77*u*(1-u);
                double f=h*(.85+.41*C(i*2.41));
                At(d,i%3==0?VioletFlare:i%3==1?WarmFlare:FrostFlare,x,y,f,1.12*f,50*u-18);
            }
        }

        internal void Draw(DrawingContext d,Motion m,bool foreground){
            if(!moving || left==null || Math.Abs(m.Walk.Yaw)>15 || (m.Spinning && m.Spin>.12))return;
            double w,t;
            if(!foreground){
                w=Light(WorkKind.Done);
                if(w>.01) {
                    t=Age(WorkKind.Done);
                    double k=w*Window(t,.07,.44,.67,1.57);
                    d.DrawEllipse(GoldLight,null,new Point(160,145),92*k,82*k);
                }
                return;
            }
            if((w=Light(WorkKind.Write))>.01){
                t=Age(WorkKind.Write);
                KeySpark(d,t,w,left,-1);KeySpark(d,t,w,right,1);
            }
            if((w=Light(WorkKind.Start))>.01) {
                t=Age(WorkKind.Start);
                double k=w*Beat(t,.17,.44,.91);
                At(d,WarmFlare,125,96-18*t,1.28*k,1.41*k,16);
                At(d,WarmFlare,117,103-18*t,.68*k,.74*k,9);
            }
            if((w=Light(WorkKind.Think))>.01){
                t=Age(WorkKind.Think);
                d.PushOpacity(w);
                for(int i=0;i<3;i++){
                    double k=w*(.63+.36*S(3.28*t-1.62*i));
                    double x=190+8.51*i,y=89+1.4*S(3.28*t-1.62*i)-4.2*i+.31*i*i;
                    d.DrawEllipse(Emblems.Jewel,Emblems.BeadEdge,new Point(x,y),.9+1.93*k,.9+1.93*k);
                    Dot(d,Pearl,x-.4,y-.51,k);
                }
                d.Pop();
            }
            if((w=Light(WorkKind.Trouble))>.01) {
                t=Age(WorkKind.Trouble);
                double u=Loop(t,3.56),k=w*Window(u,.08,.52,1.72,2.46);
                At(d,Emblems.Rain,127.5,87+10.8*E(u,.31,2.14),.91*k,k,11);
            }
            if((w=Light(WorkKind.Approve))>.01)Chime(d,Age(WorkKind.Approve),w);
            if((w=Light(WorkKind.Done))>.01){
                t=Age(WorkKind.Done);
                SparkShower(d,left.Finger,t,w,-1);
                SparkShower(d,right.Finger,t,w,1);
            }
        }
    }
}
