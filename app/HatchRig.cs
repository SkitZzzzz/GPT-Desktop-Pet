using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Part=Frostwing.HatchMesh.Part;
using Joint=Frostwing.HatchMesh.Joint;

namespace Frostwing
{
    internal static class HatchRig
    {
        // Only the middle portrait is used, even for three simultaneous tasks.
        sealed class Parts
        {
            internal readonly Part Head,Body,Wing,Tail,Paw;
            internal Parts()
            {
                var faces=new HatchMesh.Atlas("HatchHeads.png");
                Head=new Part(faces,724,0,724,724,1104,369,.108,
                    new double[]{0,74,163,237,290,339,371,389,406,423,442,462,480,498,515,531,546,566,580,589,596,603,610,617,624,631,638,646,655,674,702,724},
                    new double[]{0,65,128,191,237,280,308,333,346,357,368,379,390,405,421,436,447,459,470,479,490,506,521,536,550,571,603,655,724});
                var a=new HatchMesh.Atlas("HatchBody.png");
                Body=new Part(a,0,0,588,625,329,242,.093,10,12);
                Wing=new Part(a,594,0,660,623,1153,510,.093,12,12);
                Tail=new Part(a,0,641,652,582,543,737,.091,15,13);
                Paw=new Part(a,665,704,589,464,798,937,.052,8,7);
            }
        }
        // Decode on the first charge, before the dragon becomes visible.
        // There are no live WPF controls or Dispatcher objects in Parts.
        static readonly Lazy<Task<Parts>> Ready=new Lazy<Task<Parts>>(
            delegate{return Task.Run(delegate{return new Parts();});});
        internal static Task Prepare(){return Ready.Value;}
        static double Ease(double value,double start,double stop)
        {
            double t=(value-start)/(stop-start);
            return t<=0?0:t>=1?1:t*t*(3-2*t);
        }
        static void Turn(ref double x,ref double y,double cx,double cy,double a)
        {
            double dx=x-cx,dy=y-cy;
            // Joint deflections are at most 0.33 radians.
            double q=a*a,c=1-q*(.5-q/24),s=a*(1-q/6);
            x=cx+c*dx-s*dy;y=cy+s*dx+c*dy;
        }
        static double Eyelid(double u,double v,double cx,double cy,double width,double h,double happy)
        {
            double r=(u-cx)/width;
            double w=1-Ease(Math.Abs(r),.77,1.19);
            if(w<=0)return 0;
            double eye=cy+h*(-.96+.71*r*r);
            double shut=cy+h*(.22-.48*happy+(.61*happy-.27)*r*r);
            double baseLine=cy+.92*h;
            if(v<eye+8)return w*(shut-eye)*Ease(v,eye-59,eye);
            double end=shut+8-baseLine;
            if(v>baseLine)return w*end*(1-Ease(v,baseLine,baseLine+45));
            return w*(shut-eye-(v-eye-8)*.985);
        }
        // A shorter power stroke, then a slower recovery. The carpus and
        // outer fingers use different phase offsets to follow the shoulder.
        static double Stroke(double phase)
        {
            return Math.Sin(phase-.23*Math.Sin(phase)-.046*Math.Cos(2*phase));
        }
        // Projection shared by the skin and both contact targets. The point
        // chosen for a stroke is on the soft forelock, clear of the horns.
        static Joint Portrait(Hatchlings.Flier b,double study,double read,double write,double wait,double trouble){
            double t=b.Clock, yaw=b.Look-.34;
            double chest=Math.Sin(t*2.47+.19*Math.Sin(3.56*t));
            double nod=1.83*b.Peek-.7*b.Stretch+1.1*read*Math.Sin(3.2*t)+.5*write*Math.Sin(7*t)+1.4*trouble;
            double hx=14.25+2.7*yaw,hy=-18.9+.73*chest-.42*Stroke(b.Beat-.68)+1.3*study-.8*wait+nod;
            double roll=-.53*b.Bank+3.9*Math.Sin(2.54*t)+5.5*study-9*wait+6*trouble-7*b.Petting+5.1*b.Peek-3.6*b.Stretch;
            var g=b.Pair;
            if(g!=null){
                double lean=g.Five?g.Paw:g.Near;
                hx+=1.44*g.Nuzzle-1.75*g.Stroke-2.8*g.Paw;
                hy+=2.3*g.Rub-2.4*g.Nuzzle-3.3*g.Paw;
                roll=roll*(1-.86*lean)-8.2*lean+5.3*g.Rub-9.4*g.Nuzzle+4.63*g.Stroke;
            }
            return new Joint(hx,hy,.84,.84,roll);
        }
        static Joint Raise(double amount,double bend,double low,double write){
            double x=-3.13+2.35*write,sx=1.245+.045*write;
            return new Joint(x+(13.25-x)*amount,low+(8.1-low)*amount,
                sx+(1.64-sx)*amount,1.178+.084*amount,bend+(-15-bend)*amount);
        }
        internal static Point Contact(Hatchlings.Flier b){
            var g=b.Pair;
            if(g.Five){
                // Midpoint of the soft metacarpal pad.
                Joint paw=Raise(1,0,0,0);
                return b.Stage(paw.X+paw.XX*16.7-paw.XY*2.58,paw.Y+paw.YX*16.7-paw.YY*2.58);
            }
            double read=b.Action(WorkKind.Read),write=b.Action(WorkKind.Write);
            var j=Portrait(b,read+write,read,write,b.Action(WorkKind.Approve),b.Action(WorkKind.Trouble));
            double x=15.34-5.92*g.Stroke,y=-11.72-1.47*g.Stroke;
            return b.Stage(j.X+j.XX*x+j.XY*y,j.Y+j.YX*x+j.YY*y);
        }
        static readonly Brush warmth=Blush();
        static Brush Blush(){
            var b=new RadialGradientBrush(Color.FromArgb(174,255,133,168),Color.FromArgb(0,255,154,187));
            b.Freeze();return b;
        }
        static readonly Pen smile=Rim();
        static Pen Rim(){
            var pen=new Pen(new SolidColorBrush(Color.FromRgb(81,65,115)),1.06);
            pen.StartLineCap=pen.EndLineCap=PenLineCap.Round;pen.Freeze();return pen;
        }
        static readonly Geometry closedEyes=Lids();
        static Geometry Lids(){
            var path=Geometry.Parse("M1.34,6.88 C3.12,6.62 5.55,3.82 8.66,4.02 Q11.37,3.93 14.04,6.43 M23.61,5.05 Q25.07,1.66 26.69,4.35");
            path.Freeze();return path;
        }
        internal static void Draw(DrawingContext d,Hatchlings.Flier b,double device,bool interactive)
        {
            var parts=Ready.Value.GetAwaiter().GetResult();
            var mesh=b.Canvas;
            mesh.Start(device,interactive);
            double t=b.Clock,cycle=b.Beat;
            double arm=Stroke(cycle),blade=Stroke(cycle-.66),fan=Stroke(cycle-1.14);
            double ripple=Math.Sin(3.56*t),chest=Math.Sin(t*2.47+.19*ripple);
            double tilt=b.Bank,kick=Math.Sin(cycle-1.22);
            double read=b.Action(WorkKind.Read),write=b.Action(WorkKind.Write);
            double trouble=b.Action(WorkKind.Trouble),wait=b.Action(WorkKind.Approve);
            var g=b.Pair;
            double joy=g==null?0:g.Bliss, slap=g==null?0:g.Paw;
            double comfortable=g==null || g.Five?0:g.Bliss;
            double happy=Motion.Unit(b.Petting+b.Action(WorkKind.Done)+.4*b.Return+joy);
            arm*=1-.22*comfortable;blade*=1-.23*comfortable;fan*=1-.17*comfortable;
            double study=read+write;
            double response=Stroke(cycle-.68);
            double torso=1.6*chest+1.22*response-.14*tilt-2.6*b.Stretch;
            double tailBeat=2.87*t-.27;
            double curve=.16*Math.Sin(tailBeat-.52);
            double curl=.226*Math.Sin(tailBeat-1.33)+.1*happy+joy*.39*Math.Sin(8.7*t);
            double flutter=.19*Math.Sin(tailBeat-1.86);
            mesh.Layer(parts.Tail,new Joint(-10.7,16.1+.41*kick,.98,.98,7+4.2*Math.Sin(tailBeat)-.4*tilt+3*b.Stretch+1.24*kick),
                delegate(double u,double v,ref double x,ref double y){
                    double a=Math.Max(1-Ease(u,156,476),Ease(v,98,399));
                    double tip=1-Ease(u,83,294);
                    Turn(ref x,ref y,-4,16,a*curve);
                    Turn(ref x,ref y,-38,29,tip*curl);
                    Turn(ref x,ref y,-45,20,(1-Ease(u,202,369))*(1-Ease(v,141,355))*flutter);
                });
            HatchMesh.Warp feather=delegate(double u,double v,ref double x,ref double y){
                double joint=1-Ease(v,246,502);
                Turn(ref x,ref y,-6,-18,joint*.17*blade);
                Turn(ref x,ref y,-27,-39,.135*fan*(1-Ease(u,120,384)));
                y+=2.7*fan*joint*Ease(v,30,240);
            };
            mesh.Layer(parts.Wing,new Joint(1.2,1.4,.88,.95+.057*blade,26+16*Stroke(cycle+.092)+1.5*b.Stretch),feather);
            double lift=1.71*kick+3.5*ripple;
            double high=9.4+.5*chest-.32*response;
            double low=11.7+.76*chest-.25*response-.52*write;
            // The elbow trails the shoulder. Pivot the wrist separately,
            // then curl the fingertips only as a tool comes into the palm.
            double hold=Motion.Unit(study+b.Action(WorkKind.Think)+b.Action(WorkKind.Test));
            double bend=20+lift-13*b.Petting-7*wait+5.8*write-1.37*read-4*b.Stretch;
            var nearArm=Raise(slap,bend-14*comfortable,low,write);
            double wrist=(-.12+.12*write*Math.Sin(7*t)+.2*happy*Math.Sin(10*t)+.064*kick)*(1-slap);
            double close=(.081+.224*hold)*(1-slap);
            // The quill follows a point on the near palm, through exactly
            // the same elbow and wrist transforms used to skin the hand.
            double px=16.2,py=-2.08;
            Turn(ref px,ref py,10,-.5,wrist);
            double gripX=nearArm.X+nearArm.XX*px+nearArm.XY*py;
            double gripY=nearArm.Y+nearArm.YX*px+nearArm.YY*py;
            // The rear arm bends towards the viewer. Its wrist supports
            // the far edge of the book, higher and further from the chest.
            double farPitch=14-.54*lift+27*write-5*wait;
            double farBend=-.078+.087*ripple-.054*kick+.22*write;
            if(read>0){
                // Keep the rear fingertips on the rim of the turning book.
                double fx=15.72,fy=-2.07;
                Turn(ref fx,ref fy,10,-.7,farBend);
                fx*=1.098;fy*=1.023;
                double aim=(gripY-4.11-high)/Math.Sqrt(fx*fx+fy*fy);
                double reach=(Math.Asin(Math.Max(-.3,Math.Min(.5,aim)))-Math.Atan2(fy,fx))*180/Math.PI;
                farPitch+=read*(reach-farPitch);
            }
            mesh.Layer(parts.Paw,new Joint(11.26+3.12*write,high+2.85*write,1.098+.071*write,1.023,farPitch),
                delegate(double u,double v,ref double x,ref double y){
                    double finger=Ease(u,218,391);
                    y+=finger*(-1.77-y)*(.16+.11*study);
                    Turn(ref x,ref y,10,-.7,finger*farBend);
                });
            mesh.Layer(parts.Body,new Joint(.4,4.35,1.063+.024*chest,1.044-.02*chest,torso),
                delegate(double u,double v,ref double x,ref double y){
                    double flex=Ease(v,310,555)*(ripple+.31*kick);
                    double side=Ease(u,291,341);
                    Turn(ref x,ref y,-9,13,flex*(1-side)*.21);
                    Turn(ref x,ref y,6,13,-.16*flex*side);
                });
            mesh.Layer(parts.Wing,new Joint(-9.5,3.7,1.005,.99+.083*blade,5+19*arm+3*b.Stretch),feather);
            double yaw=b.Look-.34;
            double dip=1.3*study-.8*wait;
            var head=Portrait(b,study,read,write,wait,trouble);
            double earLift=2.15*Math.Sin(t*3.1)+.54*fan+3*trouble-3*happy+8.2*comfortable;
            mesh.Layer(parts.Head,head,
                delegate(double u,double v,ref double x,ref double y){
                    u+=724;
                    double ear=1-Ease(u,786,1021);
                    double snout=Ease(u,1056,1300)*Ease(v,217,438);
                    x+=yaw*((6.58-3.9*Ease(u,1274,1387))*snout-2.76*Ease(v,278,100)-2.14*ear);
                    y+=ear*earLift+.62*snout*dip;
                    if(v>290 && v<535 && u>1070){
                        bool near=u<1282;
                        double width=near?67:22,h=near?55:44,cx=near?1177:1337,cy=near?425:401;
                        double dx=(u-cx)/width,dy=(v-cy)/h;
                        double eye=1-Ease(dx*dx+dy*dy,.23,1.5);
                        x+=eye*(near?1.38:.63)*b.Gaze;
                        y+=eye*.96*b.Down;
                        if(b.Blink>.001)y+=.108*b.Blink*Eyelid(u,v,cx,cy,width,h,happy);
                    }
                    if(u>1246 && v>469)y+=Ease(v,469,522)*(1-Ease(v,523,568))*(-1.5*study+.51*ripple-.86*joy);
                });
            mesh.Finish(d);
            if(joy>.002){
                d.PushTransform(new MatrixTransform(head.XX,head.YX,head.XY,head.YY,head.X,head.Y));
                d.PushOpacity(joy);
                d.DrawEllipse(warmth,null,new Point(8.2,13.83),7.98,3.44);
                d.DrawEllipse(warmth,null,new Point(25.24,10.16),2.11,2.73);
                d.PushOpacity(Ease(joy,.68,.98));d.DrawGeometry(null,smile,closedEyes);
                d.Pop();d.Pop();d.Pop();
            }
            double props=g==null?1:1-Ease(g.Near,.015,.55);
            HatchArt.Tool(d,b.Was,b.From*props,t,gripX,gripY);
            HatchArt.Tool(d,b.Kind,b.To*props,t,gripX,gripY);
            var hand=b.Hand;
            hand.Start(device,interactive);
            hand.Layer(parts.Paw,nearArm,
                delegate(double u,double v,ref double x,ref double y){
                    double finger=Ease(u,281,409);
                    y+=finger*(-2.02-y)*close;
                    x+=finger*(15.5-x)*(.179*hold*(1-slap));
                    Turn(ref x,ref y,10,-.5,Ease(u,209,387)*wrist);
                });
            hand.Finish(d,g==null || !g.Five || g.Lift<=.08);
        }
        internal static void HighPaw(DrawingContext d,Hatchlings.Flier b){
            int sign=(b.Slot&1)==0?1:-1;
            HatchArt.Push(d,b.X,b.Y,b.Size*sign,b.Size,b.Bank*sign);
            b.Hand.Overlay(d);d.Pop();
        }
    }
}
