using System;

namespace Frostwing
{
    // A step is specified by two world-space footholds. The desktop window
    // follows the hips. Each leg gets only the difference from its foothold.
    internal sealed class WalkCycle
    {
        internal const double Prepare=1.10, Period=.46, Settle=1.10, TurnTime=1.65;
        internal const double Reach=100*Dragon.Factor;
        internal double Blend, Front, Back, FrontLift, BackLift, X, Duration, PixelCorrection=0;
        internal bool Active {get; private set;}
        internal bool FrontMoving {get; private set;}
        internal int Direction {get; private set;}
        int runs;
        double distance, step, time, previous, phase, cancelled, fade, landing, rise;
        double walking, yaw, glanceAngle, releaseAngle, start;
        double aim, elevation, focus, residual, hem, releaseAim, releaseFocus;
        double alert,curiosity,chin,transfer,recoverTime,releaseCarry,releaseGlance;
        internal double Recovery { get { return !Active && fade>0?Math.Max(0,recoverTime*.80-(previous-cancelled)):0; } }
        double drive, cuff, train, tip, press, releaseDrive, releaseCuff, releaseTrain, releaseTip, releasePress;
        bool articulated, stoppedArt;
        internal double Intent {get {return aim;}}
        internal bool FreeBlink {get {return Active && start>.03 && start<walking-.35;}}
        int outward;
        bool roundTrip;
        internal double Profile {get; private set;}
        internal double Yaw {get {return yaw;}}
        internal double HandSpace {get{return Active?1-Greeting.Glide(time,0,.19):1-Blend;}}
        internal double OutboundEnd {get {return Prepare+walking;}}
        internal static int Destination(int x,int anchor,int width,int left,int right,int preferred,double choice)
        {
            int radius=(int)Math.Round(1.28*width);
            int lower=Math.Max(left,anchor-radius), upper=Math.Min(right-width,anchor+radius);
            if(width<=0 || x<lower || x>upper)return x;
            int l=x-lower,r=upper-x;
            int dir=preferred>=0?1:-1;
            if(l<.56*width || r<.56*width)dir=r>=l?1:-1;
            int room=dir==1?r:l;
            if(room<.25*width)return x;
            int delta=Math.Min(room,(int)Math.Round((.68+.47*Motion.Unit(choice))*width));
            return x+dir*delta;
        }

        double recovery;
        internal void Start(double now,double delta,bool returnTrip,double handRecovery=0)
        {
            distance=delta;
            outward=Direction=Math.Sign(delta);
            roundTrip=returnTrip;
            runs=Math.Max(1,(int)Math.Ceiling(Math.Abs(delta)/40.0));
            step=Math.Abs(delta)/runs;
            walking=Period*(runs+1);
            recovery=handRecovery;
            Duration=recovery+Prepare+walking+Settle+(roundTrip?TurnTime+walking:0);
            previous=now;time=-recovery;fade=X=0;
            Active=true;
            Update(now);
        }
        internal void Cancel()
        {
            if(!Active)return;
            Active=false; cancelled=previous; fade=Blend;
            releaseAngle=yaw;releaseGlance=glanceAngle;
            releaseAim=aim;releaseFocus=focus;stoppedArt=articulated;
            releaseCarry=residual;
            releaseDrive=drive;releaseCuff=cuff;releaseTrain=train;releaseTip=tip;releasePress=press;
            recoverTime=.215+.31*Math.Abs(releaseAngle)/90;
        }
        static double Swing(double t)
        {
            t=Motion.Unit(t);
            return t*t*t*(10+t*(6*t-15));
        }
        static double Accelerate(double t){return .5*(t-Math.Sin(Math.PI*t)/Math.PI);}
        static double E(double x,double begin,double end) {return Motion.Ease((x-begin)/(end-begin));}
        // A short acceleration at either end leaves a steady sweep across
        // the face. Only soft material flexes behind the shared bearing.
        static double Turn(double t,double a,double b)
        {
            return Puppet.Travel((t-a)/(b-a),.238);
        }
        static double Follow(double t,double a,double b,double delay)
        {
            double main=Math.Sin(Math.PI*Turn(t-delay,a,b));
            double follow=Math.Sin(Math.PI*E(t-delay,b-.21,b+.148));
            return main-.235*follow;
        }
        void Sway(double t,double a,double b,double dir)
        {
            drive=dir*Follow(t,a,b,.014);
            cuff=dir*Follow(t,a,b,.071);
            train=dir*Follow(t,a,b,.126);
            tip=dir*Follow(t,a,b,.181);
            press=Math.Sin(Math.PI*E(t,a-.084,a+.236))-.50*Math.Sin(Math.PI*E(t,b-.25,b+.16));
        }
        // Use the same projected stance for a normal turn and a walk
        // interrupted by picking up the pet, clicking it, or starting a spin.
        void MatchStance()
        {
            Profile=E(Math.Abs(yaw),51,90);
            hem=E(Math.Abs(yaw),43,88);
        }
        internal void Update(double now)
        {
            if(!Active){
                if(fade>0){
                    previous=now;
                    double progress=Motion.Unit((now-cancelled)/recoverTime);
                    Blend=fade*(1-E(progress,.79,1));
                    yaw=releaseAngle*(1-Turn(progress,.125,.788));
                    MatchStance();
                    glanceAngle=releaseGlance*(1-E(progress,0,.225));
                    aim=releaseAim+(-Math.Sign(releaseAngle)*.67-releaseAim)*E(progress,0,.22);
                    focus=releaseFocus*(1-E(progress,.22,.84));
                    residual=releaseCarry*(1-E(progress,.53,.96));
                    articulated=stoppedArt && progress<.79;
                    alert=chin=curiosity=0;
                    drive=releaseDrive*(1-E(progress,0,.43));
                    cuff=releaseCuff*(1-E(progress,0,.55));
                    train=releaseTrain*(1-E(progress,0,.65));
                    tip=releaseTip*(1-E(progress,0,.78));
                    press=releasePress*(1-E(progress,0,.51));
                    if(Blend<=0)fade=Profile=yaw=glanceAngle=focus=0;
                }
                return;
            }
            time+=Math.Max(0,Math.Min(.12,now-previous));
            previous=now;
            double back=time-OutboundEnd;
            bool returning=roundTrip && back>=TurnTime/2;
            Direction=returning?-outward:outward;
            start=time-Prepare-(returning?walking+TurnTime:0);
            double after=start-walking, t=start/Period;
            // Gaze and a small nod anticipate the turn. The root then
            // carries the skull, rib cage, pelvis and supporting foot.
            Blend=E(time,.054,.219)*(1-E(after,.86,1.07));
            residual=E(time,.064,.262)*(1-E(after,.844,1.046));
            transfer=E(time,.12,.362)*(1-E(after,.819,1.044));
            articulated=time>=.19 && after<=.876;
            focus=E(time,.008,.115)*(1-E(after,.57,.912));
            double a=Turn(start,-.88,-.13),b=1-Turn(after,.157,.858);
            if(start<walking*.5)Sway(start,-.88,-.13,Direction);
            else Sway(after,.157,.858,-Direction);
            yaw=Puppet.Bearing(Direction*90*a*b);
            glanceAngle=0;
            double rest=.37+.062*Math.Sin(time*3.13+.44)+.035*Math.Cos(time*4.7);
            aim=Direction*(.976+(rest-.976)*E(start,-.666,-.19));
            if(!roundTrip || returning){
                aim+=(Direction*(-.84)-aim)*E(after,-.051,.103);
                aim*=1-E(after,.28,.73);
            }
            // Briefly widen while acquiring the target, then relax. The nod
            // peaks just after the shoulder starts, never on the gaze cue.
            alert=Motion.Pulse(time,.096,.157,.41);
            curiosity=outward*1.52*Math.Sin(Math.PI*E(time,.126,.743));
            chin=.39*Math.Sin(Math.PI*E(time,.235,.756));
            elevation=-.053+.089*Math.Cos(time*2.9)-.142*(1-E(time,.223,.715));
            if(roundTrip && back>=-.12 && back<TurnTime+.11){
                // Turn around the planted instep. No time-based eyelid command.
                double body=Turn(back,.205,1.445);
                Sway(back,.205,1.445,-outward);
                yaw=Puppet.Bearing(outward*90*(1-2*body));
                double glance=E(back,-.004,.119);
                double track=E(back,.66,1.324);
                aim=outward*(rest-(rest+.998)*glance+(.998-rest)*track);
                elevation-=.105*Math.Sin(Math.PI*E(back,0,1.445));
                alert=Motion.Pulse(back,.088,.149,.42);
                curiosity=-outward*(1.45*Math.Sin(Math.PI*E(back,.092,.823))-.56*Math.Sin(Math.PI*E(back,.766,1.433)));
                chin=.38*Math.Sin(Math.PI*E(back,.216,.852))-.22*Math.Sin(Math.PI*E(back,.833,1.386));
                articulated=true;transfer=residual=focus=Blend=1;
            }
            MatchStance();
            double gait=E(start,.14,.56)*(1-E(after,-.68,-.16));
            if(gait>0){
                double beat=Math.PI*t;
                double carry=2.4-1.72*Math.Cos(beat-.76)+.34*Math.Sin(2*beat-1.26);
                // On a longer leg glance briefly towards the viewer, leading
                // with the pupils. The eyes recover before the head does.
                double lookAt=start-walking*(returning?.57:.42);
                double room=E(walking,2.06,3.45);
                double look=room*E(lookAt,-.59,-.13)*(1-E(lookAt,.14,.68));
                double eye=room*E(lookAt,-.73,-.48)*(1-E(lookAt,.048,.38));
                double arc=(returning?7.1:10.4)*look;
                glanceAngle=-Direction*gait*(carry+arc);
                aim-=Direction*gait*(.61*eye+.044*Math.Sin(beat-.23));
                elevation-=.085*gait*eye;
                chin-=.181*gait*look;
            }
            double z=Math.Max(0,Math.Min(runs+1,t));
            int i=Math.Min(runs,(int)z);
            double u=z-i, k=Math.Sin(Math.PI*u);
            double center=i==0?Accelerate(u):i==runs?runs-Accelerate(1-u):
                i-.5+u-.032*Math.Sin(2*Math.PI*u)*k*k;
            double lo=Math.Max(0,i-1), hi=Math.Min(runs,i+1);
            double shoe=lo+(hi-lo)*Swing((u-.07)/.84);
            double lift=Math.Sin(Math.PI*Motion.Unit((u-.044)/.90));
            lift*=lift*(i==0 || i==runs?.79:1);
            X=(returning?distance:0)+Direction*center*step;
            FrontMoving=i%2==1;
            Front=((FrontMoving?shoe:i)-center)*step*Direction/Reach;
            Back=((FrontMoving?i:shoe)-center)*step*Direction/Reach;
            FrontLift=FrontMoving?lift:0;
            BackLift=FrontMoving?0:lift;
            phase=Math.PI*z;
            landing=Math.Max(0,after);
            rise=-.32+.98*k*k;
            if(start<0)rise*=E(start,-.11,0);
            if(after>0)rise=-.32*Math.Exp(-7*after)*Math.Cos(13*after);
            if(time+recovery>=Duration){
                Active=articulated=false; Blend=Profile=yaw=glanceAngle=Front=Back=FrontLift=BackLift=focus=0;
                drive=cuff=train=tip=press=0;
                X=roundTrip?0:distance;
            }
        }
        internal void Apply(LiveModel r)
        {
            double w=Blend,d=Direction,p=Profile;
            r.Set("ParamProfile",d*p);

            r.Set("ParamStride",p*Front);r.Set("ParamBackStride",p*Back);
            r.Set("ParamFrontLift",p*FrontLift);r.Set("ParamBackLift",p*BackLift);
            r.Set("ParamTravel",0); r.Set("ParamHem",p*hem);r.Set("ParamRise",p*rise-.146*press*w);
            if(!Active && w<=0)return;
            Puppet.Bearings(r,articulated,yaw);
            double q=phase,contact=Math.Cos(2*q),shift=Math.Sin(q-.13);
            double flow=E(start,-.09,.255)*(1-E(landing,0,.215))*p;
            double speed=flow*Math.Exp(-landing*4.8);
            double arm=Math.Cos(q-.22)*speed,hand=Math.Cos(q-.61)*speed;
            double air=Math.Exp(-landing*2.7)*flow,breeze=Math.Sin(q-.81)*air;
            double roll=(.32*shift-.13*contact)*speed;
            r.Mix("ParamStep",0,w);
            r.Mix("ParamEyeBallX",aim,focus);r.Mix("ParamEyeBallY",elevation,focus);
            // Preserve an existing same-side mouse look as the turn grows.
            // Returning through zero first would make the face backtrack.
            double prior=Active?E(d*r.Get("ParamAngleX"),0,21):0;
            r.Mix("ParamAngleX",glanceAngle,residual+(transfer-residual)*prior);
            r.Mix("ParamAngleY",0,residual);
            r.Mix("ParamBreath",0,w);
            r.Mix("ParamPupil",.28,alert);
            r.Set("ParamEyeLOpen",r.Get("ParamEyeLOpen")*(1+.057*alert));
            r.Set("ParamEyeROpen",r.Get("ParamEyeROpen")*(1+.057*alert));
            r.Mix("ParamAngleZ",curiosity+d*(-1.6+1.25*shift)*speed,w);
            r.Mix("ParamBodyAngleX",0,w);
            r.Mix("ParamNod",chin+.33*Math.Sin(2*q-.46)*speed,w);
            // The support foot absorbs the change in load. The inner
            // shoulder leads the wrist, then the drape and the tail.
            r.Mix("ParamBalance",roll+.18*drive,w);
            r.Mix("ParamArmL",.88*arm-.155*drive,w);r.Mix("ParamArmR",-.92*arm+.176*drive,w);
            r.Mix("ParamWristL",.69*hand-.236*cuff,w);r.Mix("ParamWristR",-.59*hand+.218*cuff,w);
            r.Mix("ParamWings",.15*speed+.38*Math.Cos(2*q-.73)*speed+.2*breeze+.184*Math.Abs(drive)-.068*press,w);
            r.Mix("ParamTail",.09*flow+.65*Math.Sin(q-.69)*air+.14*Math.Cos(.52*q)*flow-.232*train,w);
            r.Mix("ParamTailCurl",.07*flow+.73*Math.Sin(q-1.43)*air+.12*Math.Sin(.52*q-.84)*flow-.326*tip,w);
            r.Mix("ParamHairBack",-.48*speed+.32*breeze+.10*Math.Sin(2*q-.54)*air-.168*cuff,w);
            r.Mix("ParamHairFront",d*(-.23*speed+.23*Math.Cos(2*q-1.26)*air),w);
            r.Mix("ParamSkirt",-.25*speed+.67*Math.Cos(q-1.16)*air-.224*train,w);
            r.Mix("ParamSleeves",-.28*speed-.65*Math.Cos(q-.86)*air-.208*cuff,w);
        }
    }
}
