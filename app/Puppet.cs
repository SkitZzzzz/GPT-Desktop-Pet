using System;
using System.Windows.Media;

namespace Frostwing
{
    internal static class Puppet
    {
        internal static LiveModel Model;
        static MeshPainter painter;
        internal static void Load()
        {
            if(Model!=null)return;
            Model=new LiveModel();
            painter=new MeshPainter(Model);
        }
        static readonly int[] cues={
            Effects.Curious,Effects.Hearts,Effects.Glint,Effects.Crystal,Effects.Snow,
            Effects.Sleep,Effects.None,Effects.Hearts,Effects.Firefly,Effects.Sneeze,
            Effects.Glint,Effects.None,Effects.None
        };
        internal static void Ambient(DrawingContext d,Motion m)
        {
            Idle a=m.Rest;
            if (a.Kind<0 || a.Kind>=cues.Length || a.Sparkle<=.001) return;
            Effects.Draw(d,cues[a.Kind],a.Elapsed,a.Weight,a.Sparkle,
                m.HeadX+a.HeadX+1.2*(m.HeadRoll+a.HeadTilt),m.HeadY+a.HeadY,
                a.LookX,a.LookY);
        }
        internal static double Lift(double t)
        {
            double s=Math.Sin(Math.PI*Motion.Unit((t-.073)/.786));
            return 4.9*Motion.Pulse(t,.075,.08,.143)-25*s*s-
                4.7*Motion.Pulse(t-.106,.146,.555,.665)+
                4.2*Motion.Pulse(t-.787,.068,.08,.161)-1.1*Motion.Pulse(t-.881,.047,.056,.117);
        }
        // Integrate a smooth acceleration ramp into a constant angular
        // velocity. Both joins and the end points have zero acceleration.
        internal static double Travel(double progress,double ramp)
        {
            double u=Motion.Unit(progress),x=Math.Min(u,1-u);
            double k=x/ramp;
            double q=(x<ramp?ramp*k*k*k*(1-.5*k):x-.5*ramp)/(1-ramp);
            return u<.5?q:1-q;
        }
        // Even angular steps move projected shoulders and the train much
        // faster at a diagonal. Spend a little longer crossing those views.
        // All four principal bearings stay fixed and the rate stays positive.
        internal static double Bearing(double yaw)
        {
            double t=yaw*Math.PI/180;
            if(yaw%90==0)return yaw;
            return yaw+2.56*Math.Sin(4*t)+.31*Math.Sin(6*t)-.51*Math.Sin(2*t)+.33*Math.Sin(8*t);
        }
        const double spinIn=.107,spinOut=.835;
        internal static double Angle(double time)
        {
            return Bearing(360*Travel((time-spinIn)/(spinOut-spinIn),.157));
        }
        // ParamSpin is the sole bearing in the MOC. Eyes, a nod and
        // a small local look can move without twisting the neck seam.
        internal static void Bearings(LiveModel r,bool orbit,double yaw)
        {
            if(!r.HasTurn)return;
            r.Set("ParamOrbit",orbit?1:0);
            r.Set("ParamSpin",yaw<0?360+yaw:yaw);
            r.Set("ParamPivot",Math.Sin(yaw*Math.PI/180));
        }
        static readonly string[] spinQuiet={"ParamBalance","ParamWristL","ParamWristR","ParamArmL","ParamArmR",
            "ParamStep","ParamTail","ParamTailCurl","ParamWings","ParamHairBack","ParamHairFront","ParamSkirt","ParamSleeves","ParamBreath"};
        internal static void Drive(Motion m,double dx=0,double dy=0,double tilt=0)
        {
            Load();
            LiveModel r=Model;
            Idle a=m.Rest;
            double t=m.Time, p=m.Reaction;
            double beat=m.Mood<0?0:Motion.Pulse(p,.12,.13,.32)-.44*Motion.Pulse(p-.30,.14,.15,.46);
            double flutter=1.35*Math.Sin(1.85*t-.98)+.62*Math.Sin(3.7*t+.38)+m.Flutter+a.Wing;
            Standby limbs=m.Limbs;
            double swish=.065*Math.Sin(1.57*t)*(1-limbs.Intensity)+a.Tail*.082+.026*m.Tilt+.049*m.Lean;
            flutter+=7.6*beat-.65*m.Breath+1.6*m.Attention;

            double lockOn=1-.95*a.LookWeight;
            double yaw=m.HeadYaw*lockOn+a.LookWeight*a.LookX*.72;
            double pitch=m.HeadPitch*lockOn+a.LookWeight*a.LookY*.67;
            double shoulders=.82*m.ShoulderYaw*lockOn+.53*a.LookWeight*a.LookX+.035*a.HeadX;
            double roll=.81*m.HeadRoll*lockOn+a.HeadTilt*1.08+.45*m.Sway
                +(m.Mood==1?4:-1.6)*beat-.52*m.Tilt+2.55*m.Attention;
            double nod=.99*m.Touch+.55*a.HeadY+.32*Math.Sin(t*1.85-.64)+1.47*beat+.58*m.Nod;
            double pulse=m.Mood<0?0:Motion.Pulse(p,.14,.59,.99);
            bool smile=m.Mood==0 || m.Mood==1;
            double wink=m.Mood==1?Motion.Pulse(p,.104,.42,.66):0;
            double joy=m.Mood==0?Motion.Pulse(p,.11,.35,.59):0;
            double delight=Math.Max(a.Smile,smile?pulse:0);
            double open=Math.Max(a.Yawn,m.Held?.74:m.Mood==2?pulse:0);
            double angle=0,settle=1,glance=0;
            if(m.Spinning){
                double v=m.Spin;
                settle=1-Motion.Pulse(v,.111,spinOut,.974);
                yaw*=settle;
                pitch=pitch*settle+.27*Motion.Pulse(v-.791,.089,.095,.19);
                shoulders*=settle;
                nod=nod*settle+.77*Motion.Pulse(v-.791,.082,.09,.18);
                roll=roll*settle-1.83*Motion.Pulse(v,.068,.075,.156)+3.24*Motion.Pulse(v-.791,.069,.082,.208);
                glance=Motion.Pulse(v-.006,.047,.638,.811);
                delight=.57*Motion.Pulse(v-.775,.082,.12,.217);
                angle=Angle(v);
            }
            Bearings(r,m.Spinning && m.Spin>=spinIn && m.Spin<=spinOut,angle);
            r.Set("ParamAngleX",30*yaw);r.Set("ParamAngleY",-30*pitch);
            r.Set("ParamAngleZ",-roll);r.Set("ParamBodyAngleX",15*shoulders);r.Set("ParamNod",nod/2.52);
            r.Set("ParamBreath",.5+.43*m.Breath);
            // The eyes counter-rotate as the head catches up with the cursor.
            double gx=m.LookX+(a.LookX-m.LookX)*a.LookWeight;
            double gy=m.LookY+(a.LookY-m.LookY)*a.LookWeight;
            double z=(roll+a.BodyTilt+m.Tilt+m.Lean)*Math.PI/180;
            double u=Math.Cos(z)*gx+Math.Sin(z)*gy;
            double vEye=Math.Cos(z)*gy-Math.Sin(z)*gx;
            r.Set("ParamEyeBallX",u-.17*yaw);
            r.Set("ParamEyeBallY",-vEye+.11*pitch);
            r.Set("ParamPupil",(m.Eyes.Pupil-1)*5.1+.55*m.Attention+.31*m.Touch+.46*m.Spark+(m.Held?-.2:0));
            double awake=1-.19*m.Eyes.Lid+.085*m.Eyes.Wide-.041*vEye-.05*delight+.064*m.Touch;
            double l=Math.Max(Math.Max(a.EyeClosedL,m.Eyes.BlinkL),Math.Max(wink,joy));
            double rr=Math.Max(Math.Max(a.EyeClosedR,m.Eyes.BlinkR),joy);
            r.Set("ParamEyeLOpen",awake*(1-Math.Max(l,m.Blink)));
            r.Set("ParamEyeROpen",awake*(1-Math.Max(rr,m.Blink)));
            r.Set("ParamEyeSmile",Math.Max(joy,Math.Max(wink,delight*1.6)));
            r.Set("ParamCheek",Math.Max(.54*m.Touch,Math.Max(limbs.Flush,Math.Max(.68*m.Attention,Math.Max(a.Blush,smile?pulse:0)))));
            r.Set("ParamMouthOpenY",Math.Max(delight,open));r.Set("ParamMouthForm",delight>open?1:0);
            r.Set("ParamWings",flutter/13+limbs.Wing*.74);
            r.Set("ParamTail",limbs.Tail+swish);r.Set("ParamTailCurl",limbs.Curl+.43*swish);
            r.Set("ParamArmR",limbs.ArmR);r.Set("ParamArmL",limbs.ArmL);
            r.Set("ParamWristR",limbs.WristR);r.Set("ParamWristL",limbs.WristL);
            r.Set("ParamStep",limbs.Step);r.Set("ParamBalance",limbs.Weight);
            r.Set("ParamHairFront",(m.Sweep+2.3*Math.Sin(1.85*t-.89)+.23*flutter-.54*a.HeadTilt-.53*m.Nod+3.5*m.HairWind)/19);
            r.Set("ParamHairBack",m.HairWind);r.Set("ParamSkirt",m.SkirtWind);
            r.Set("ParamSleeves",.81*m.SleeveWind+.19*m.SkirtWind);
            if(m.Spinning){
                r.Mix("ParamEyeBallX",.975-.51*Motion.Ease((m.Spin-.137)/.167),glance);
                r.Mix("ParamEyeBallY",.055+.106*Math.Sin(m.Spin*11),glance);
                double alert=Motion.Pulse(m.Spin,.05,.104,.232);
                r.Mix("ParamPupil",.29,alert);
                r.Set("ParamEyeLOpen",r.Get("ParamEyeLOpen")*(1+.047*alert));
                r.Set("ParamEyeROpen",r.Get("ParamEyeROpen")*(1+.047*alert));
                double still=Motion.Pulse(m.Spin,.103,spinOut,.965);
                foreach(string axis in spinQuiet)r.Mix(axis,0,still);
                // The trailing hem lags behind the silk sleeve and the root of
                // the tail leads its tip. Settle with zero velocity.
                double uSpin=m.Spin, theta=angle*Math.PI/180;
                double turn=Motion.Pulse(uSpin-.105,.171,.56,.812);
                double drift=Motion.Pulse(uSpin-.137,.188,.58,.844);
                double coast=Motion.Pulse(uSpin-.716,.086,.123,.279);
                double flourish=turn*(1-.52*Math.Abs(Math.Sin(theta)));
                r.Mix("ParamArmL",.22*flourish,still);
                r.Mix("ParamArmR",.29*flourish,still);
                r.Mix("ParamWristL",.22*Math.Sin(theta-.54)*turn,still);
                r.Mix("ParamWristR",.31*Math.Sin(theta-.25)*turn,still);
                r.Mix("ParamWings",.208*turn+.108*Math.Sin(2*theta)*turn-.084*coast,still);
                r.Mix("ParamHairBack",-.245*Math.Cos(theta-.26)*turn+.15*coast,still);
                r.Mix("ParamSleeves",-.285*Math.Cos(theta-.46)*turn+.18*coast,still);
                r.Mix("ParamSkirt",-.402*Math.Cos(theta-.71)*drift+.234*coast,still);
                r.Mix("ParamTail",-.258*Math.Cos(theta-.28)*turn+.16*coast,still);
                r.Mix("ParamTailCurl",-.38*Math.Cos(theta-.97)*drift+.21*coast,still);
            }
            m.Job.Apply(r,m);
            m.Walk.Apply(r);
            r.Set("ParamHairFront",r.Get("ParamHairFront")+.48*m.HairMomentum);
            r.Update();
            m.Job.PoseHands(r,m,dx,dy,tilt);
        }
        internal static void Draw(DrawingContext d,Motion m,double scale,bool interactive,double x=0,double y=0,double angle=0)
        {
            Drive(m,x,y,angle);
            painter.Drape(m.Job);
            m.Job.HideOldPalms(true);
            try { painter.Draw(d,Model,scale,interactive,x,y,angle); }
            finally { m.Job.HideOldPalms(false); }
            if(m.Job.HasContact){
                d.PushTransform(new TranslateTransform(x,y));
                d.PushTransform(new RotateTransform(angle,160,200));
                m.Job.DrawObject(d,interactive);
                d.Pop(); d.Pop();
                if(!m.Job.Inked)painter.Hands(d,m.Job.LeftContact,m.Job.RightContact,interactive);
            }
            m.Job.DrawPalms(d,false,scale);
        }
    }
}
