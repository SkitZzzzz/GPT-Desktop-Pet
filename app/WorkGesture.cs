using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    internal sealed partial class WorkPose
    {
        struct Target {
            internal Point Elbow,Wrist,Tip,RestPoint;
            internal double Amount;
            internal bool Outside;
        }
        Matrix body;
        bool custom,overShoulder;
        internal bool Inked {get{return custom;}}
        Target lGoal,rGoal;
        Point contact,star;
        double pressAt;
        internal double ContactError {get;private set;}
        internal double ChinError {get;private set;}
        internal bool TracksChin {get{return left!=null && left.Face!=null;}}

        void AttentionToDragon(LiveModel r){
            var p=Pair;
            double w=p.Focus+.72*p.Glance;
            if(w<.00001 && p.Smile<.00001)return;
            double s=p.LookSide;
            r.Mix("ParamEyeBallX",s*.93,w);
            r.Mix("ParamEyeBallY",-.37+.29*p.Near-.095*p.Rub+.16*p.Nuzzle,w);
            r.Mix("ParamAngleX",s*(21.4+3.5*p.Nuzzle),w);
            r.Mix("ParamAngleY",-7.4+4.3*p.Near-2.7*p.Rub+3.7*p.Nuzzle,w);
            r.Mix("ParamAngleZ",-s*(6.95+3.95*p.Nuzzle+1.25*p.Stroke-3*p.Flash),w);
            r.Mix("ParamBodyAngleX",s*(8.65+1.7*p.Rub),w);
            r.Mix("ParamBalance",s*.48,w);
            r.Mix("ParamNod",.1+.45*p.Rub-.32*p.Nuzzle+.48*p.Flash,w);
            r.Mix("ParamTailCurl",.61+.22*S(p.Age*4.81),w);
            r.Mix("ParamArmL",s<0?.17:-.18,p.Hold);
            r.Mix("ParamArmR",s>0?.17:-.18,p.Hold);
            r.Mix("ParamWristL",0,p.Hold);r.Mix("ParamWristR",0,p.Hold);
            r.Mix("ParamMouthForm",1,p.Smile);
            r.Mix("ParamMouthOpenY",.078+.24*p.Flash+.095*p.Nuzzle,p.Smile);
            r.Mix("ParamCheek",.73,p.Smile);
            r.Mix("ParamEyeSmile",1,p.Smile);
            double close=p.Five?.56*p.Bliss:Window(p.Age,1.578,1.83,2.11,2.368)*p.Bliss;
            r.Mix("ParamEyeLOpen",0,close);r.Mix("ParamEyeROpen",0,close);
        }
        Target Think(){
            Clip c=clips[(int)WorkKind.Think];
            var goal=new Target();
            if(!moving || !c.Active || c.Arm.X<.00005)return goal;
            double t=c.Age,loop=Loop(t,6.65);
            double easeOff=Window(Loop(t,13.3),5.39,6.12,6.45,7.42);
            double settle=Beat(loop,1.22,1.66,2.27);
            double breathe=S(t*2.07-.34+.21*S(.74*t));
            Point chin=left.Chin();
            // Rest the jaw on the dorsal ridge of the folded index. The
            // other fingers hang freely below it, clear of the mouth.
            double a=(85.1+.36*(chin.X-159)+1.63*breathe+1.05*settle+4.3*easeOff)*Pi/180;
            Vector forward=new Vector(S(a),-C(a)),normal=new Vector(C(a),S(a));
            double look=Pair.Active?Pair.Hold*(1-Pair.Lift):0;
            goal.RestPoint=chin+new Vector(-.92+.28*S(t*1.37)-1.64*look,-.28+4.85*easeOff+5.68*look);
            goal.Wrist=goal.RestPoint-11.42*forward+7.42*normal;
            goal.Tip=goal.Wrist+21.35*forward;
            goal.Elbow=new Point(132.15+.24*(goal.Wrist.X-146)+.38*S(1.75*t-.83),
                161.84+.42*(goal.Wrist.Y-127)-.31*S(2.07*t-.85));
            goal.Amount=handCover*Motion.Unit(c.Arm.X);
            return goal;
        }
        Target Support(Target chin){
            // The other hand takes the elbow's weight a little later. As
            // the arm reaches out, let the supporting hand settle at the waist.
            Target a=new Target();
            if(chin.Amount<.00005)return a;
            a.Amount=handCover*Motion.Unit(clips[(int)WorkKind.Think].Fingers.X)*(Pair.Side>0?1-Pair.Lift:1);
            double rest=Pair.Side<0?Pair.Hold:0;
            if(a.Amount<.00005)return a;
            a.Elbow=new Point(184.95+.42*(chin.Elbow.X-134),170.3+.36*(chin.Elbow.Y-163));
            a.Elbow+=new Vector(4.43*rest,1.43*rest);
            a.Wrist=chin.Elbow+new Vector(16.74+9.65*rest,5.63+18.09*rest);
            a.Tip=chin.Elbow+new Vector(-4.28+13.08*rest,-4.48+34.43*rest);
            return a;
        }
        static Vector PawPad(int side,double roll){
            // Metacarpal pad between the middle and ring finger.
            return new Vector(side*(1.65*.76*C(roll)+11.79*21.5/23.4*S(roll)),
                1.65*.76*S(roll)-11.79*21.5/23.4*C(roll));
        }
        Target Greet(){
            var goal=new Target();
            var p=Pair;
            if(!p.Active || p.Lift<.00005)return goal;
            contact=HatchRig.Contact(p.Friend);
            Matrix local=body;local.Invert();
            Point hit=local.Transform(contact);
            int s=p.Side;
            // Pull toward a comfortable wrist position before entering the
            // small last arc that makes contact with the moving forelock.
            if(p.Five){
                double follow=Window(p.Age,.395,.664,.749,1.022)*(1-p.EaseAway);
                double ready=Beat(p.Age,0,.309,.641);
                double back=Beat(p.Age,.717,.851,1.103);
                double roll=(-3.5-5.6*back+11.2*(1-follow)-3.52*ready)*Pi/180;
                hit.X=hit.X*follow+(160+s*(48.47-2.2*ready))*(1-follow)-s*3.41*back;
                hit.Y=hit.Y*follow+(129.4-1.57*ready)*(1-follow);
                Vector axis=new Vector(s*S(roll),-C(roll));
                goal.Wrist=hit-PawPad(s,roll);
                goal.Tip=goal.Wrist+21.5*axis;
                goal.Elbow=new Point(160+s*(35.65+.79*ready),161.7+1.7*back-.94*ready);
            }else{
                double meet=Window(p.Age,.91,1.207,2.31,2.612)*(1-p.EaseAway);
                double arc=Beat(p.Age,.561,.98,1.236)+.68*Beat(p.Age,2.294,2.525,2.716);
                double roll=(-4.9-3.2*p.Stroke+2.2*p.Nuzzle+3.78*arc)*Pi/180;
                hit.X=hit.X*meet+(160+s*68)*(1-meet);
                hit.Y=hit.Y*meet+(122.5-10.62*arc)*(1-meet);
                Vector axis=new Vector(s*C(roll),S(roll));
                goal.Wrist=hit-(12.31+1.45*p.Stroke)*axis-new Vector(0,.62);
                goal.Tip=goal.Wrist+21.49*axis;
                goal.Elbow=new Point(160+s*(38.3+1.22*p.Stroke),148.55+1.42*p.Rub-1.12*p.Nuzzle-3.41*arc);
            }
            if(p.Connected && !p.Five && p.TurnPalm>0){
                // Turn the same raised palm toward the paw while both
                // performers stay close. Travel slightly inside the crown.
                double f=p.TurnPalm, roll=7.7*Pi/180;
                Point next=new Point(160+s*48.47,129.4)-PawPad(s,roll);
                goal.Elbow+=f*(new Point(160+s*35.65,161.7)-goal.Elbow);
                Vector from=goal.Tip-goal.Wrist;
                double a=Math.Atan2(s*from.X,-from.Y)*(1-f)+roll*f;
                goal.Wrist+=f*(next-goal.Wrist)+new Vector(-s*6.25*S(Pi*f),-3.65*S(Pi*f));
                goal.Tip=goal.Wrist+(21.49+.01*f)*new Vector(s*S(a),-C(a));
            }
            goal.Outside=true;
            goal.Amount=p.Lift*handCover;
            return goal;
        }
        void ResolvePalms(Motion m,double dx,double dy,double angle){
            body=Matrix.Identity;
            body.RotateAt(angle,160,200);body.Translate(dx,dy);
            double bearing=m.Spinning?Puppet.Angle(m.Spin):Math.Abs(m.Walk.Yaw);
            if(bearing>180)bearing=360-bearing;
            custom=bearing<6.8 && contactModel.Orbit<.5;
            Target reach=custom?Greet():new Target(),chin=custom?Think():new Target();
            bool sweep=overShoulder && Pair.Side<0 && Pair.Active;
            Target support=Support(chin);
            chin.Amount*=Pair.Free(-1);
            Target greetL=Pair.Side<0?reach:new Target();
            Target greetR=Pair.Side>0?reach:new Target();
            lGoal=greetL.Amount>chin.Amount?greetL:chin;
            rGoal=greetR.Amount>support.Amount?greetR:support;
            left.Place(moving?pose.FoldL:new Bend(),moving?lagL.X:0,chin,greetL,sweep);
            right.Place(moving?pose.FoldR:new Bend(),moving?lagR.X:0,support,greetR,false);
            custom=custom && left.Valid && right.Valid;
            if(custom){
                Fingers(left,-1,chin.Amount,greetL.Amount);
                Fingers(right,1,support.Amount,greetR.Amount);
            }
            ContactError=ChinError=-1;
            if(custom && lGoal.Amount>.998 && !lGoal.Outside){
                ChinError=(left.Fingers.Project(left,-7.42,11.42*22.4/21.35)-lGoal.RestPoint).Length;
            }
            if(custom && reach.Amount>.998){
                Limb arm=Pair.Side<0?left:right;
                Point point=Pair.Five?arm.Fingers.Project(arm,-1.65,11.79):
                    arm.Fingers.Project(arm,0,(12.31+1.45*Pair.Stroke)*22.4/21.49)+new Vector(0,.62);
                ContactError=(body.Transform(point)-contact).Length;
                if(Pair.Five && Pair.Age<.74){star=contact;pressAt=Pair.Age;}
            }
        }
        internal void HideOldPalms(bool hide){
            if(!custom)return;
            left.Hand.Alpha=hide?0:left.HandAlpha;
            right.Hand.Alpha=hide?0:right.HandAlpha;
        }
        void Palm(DrawingContext d,Limb arm,int s,Target goal,bool front,double scale){
            // Change depth while hand and horns are still separated. Waiting
            // until the final contact frame can make the fingertips pop out.
            bool visit=goal.Outside && goal.Amount>(Pair.Five?.42:.82);
            if(visit!=front)return;
            arm.Fingers.Draw(d,arm,s,scale);
        }
        static class Signs {
            internal static readonly Drawing Heart=Art(delegate(DrawingContext d){
                var p=Path("M0,5.54 C-1.7,3.91 -6.01,1.07 -5.89,-2.18 C-5.74,-5.38 -1.89,-6.17 0,-3.17 C2.12,-6.13 5.87,-5.21 5.94,-2.18 Q6.14,.68 0,5.54Z");
                d.DrawGeometry(Silk(61,"F9FFFF","A7F1FF","88C5FF","9A8FF1"),Ink("FFFFFF",.93),p);
                PaintPath(d,Paint("94FFFFFF"),null,"M0,-3.17 L-1.38,1.6 0,5.36 1.81,-.41 4.48,-3.89Z");
                PaintPath(d,null,Ink("FFFFFF",1.01),"M-4.23,-1.43 Q-4.4,-3.73 -2.29,-3.54");
            });
            internal static readonly Drawing Crystal=Art(delegate(DrawingContext d){
                PaintPath(d,Silk(25,"FFFFFF","B3F4FF","798DEF"),Ink("F4FFFF",.56),"M0,-6 L2.2,-.6 .35,5.27 -2.36,.66Z");
                PaintPath(d,null,Ink("F8FFFF",.47),"M0,-6 L.23,5.15 M-2.1,.56 L2.14,-.52");
            });
        }
        void Accent(DrawingContext d){
            var p=Pair;
            if(!p.Active)return;
            double t=p.Age;
            if(p.Five){
                if(t>=.64 && t<1.49 && pressAt>.61){
                    double u=Motion.Unit((t-.655)/.801);
                    HatchArt.Flash(d,star.X,star.Y,.44*p.Flash);
                    HatchArt.Twinkle(d,star.X,star.Y,.47*p.Flash,13+u*46,true);
                    for(int i=0;i<9;i++){
                        double v=Motion.Unit((u-.018*(i%3))*1.097);
                        if(v<=0 || v>=1)continue;
                        double a=Tau*i/9+.31,r=4+(17+6*C(4.18*i))*(1-Math.Pow(1-v,3));
                        double x=star.X+p.Side*r*C(a),y=star.Y+r*S(a)-6*v+9*v*v;
                        double k=Math.Pow(S(Pi*v),.71)*(.55+.15*C(5*i));
                        if(i%3==0)At(d,Signs.Crystal,x,y,k,k,i*40+217*v);
                        else HatchArt.Twinkle(d,x,y,.81*k,i*17+v*85,i%2==0);
                    }
                }
            }else if(p.Heart && t>1.47 && t<2.93){
                double u=(t-1.47)/1.46,k=Window(u,0,.18,.68,1);
                double x=p.Friend.X+p.Side*(6+5*S(u*Pi)),y=p.Friend.Y-36-19*u;
                d.PushOpacity(k*p.Focus);
                HatchArt.Flash(d,x,y,.683*k);
                double size=k*(1+.11*S(u*14));
                At(d,Signs.Heart,x,y,size,size,-12*C(4*u));
                HatchArt.Twinkle(d,x-7,y-1,.269*k,21,false);
                HatchArt.Twinkle(d,x+5,y-5,.31*k,9,true);
                d.Pop();
            }
        }
        internal void DrawPalms(DrawingContext d,bool front,double scale){
            if(!custom){
                if(front && Pair.Five && Pair.Lift>.08)HatchRig.HighPaw(d,Pair.Friend);
                return;
            }
            if(front && !Pair.Active)return;
            d.PushTransform(new MatrixTransform(body));
            Palm(d,left,-1,lGoal,front,scale);Palm(d,right,1,rGoal,front,scale);
            d.Pop();
            if(front && Pair.Five && Pair.Lift>.08)HatchRig.HighPaw(d,Pair.Friend);
            if(front)Accent(d);
        }
    }
}
