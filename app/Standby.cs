using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Frostwing
{
    // Evaluate the linear parameter curves in the bundled motion3. The clip
    // supplies the moving base pose; expressions and gestures can interrupt it.
    internal sealed class Standby
    {
        public sealed class Track
        {
            public string Id {get;set;}
            public double[] Segments {get;set;}
            public double At(double time)
            {
                var a=Segments;
                int lo=0, hi=(a.Length-2)/3;
                while(hi>lo+1) {
                    int mid=(lo+hi)/2;
                    if(a[3*mid]>time)hi=mid;else lo=mid;
                }
                int j=3*lo;
                double f=Motion.Unit((time-a[j])/(a[j+3]-a[j]));
                return a[j+1]+f*(a[j+4]-a[j+1]);
            }
        }
        public sealed class Header {public double Duration {get;set;}}
        public sealed class Clip {public Header Meta {get;set;} public Track[] Curves {get;set;}}
        static readonly Dictionary<string,Track> tracks=new Dictionary<string,Track>();
        static readonly double duration;
        static Standby()
        {
            using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("Breathe.motion3.json"))
            using(var reader=new StreamReader(source)) {
                Clip c=new JavaScriptSerializer().Deserialize<Clip>(reader.ReadToEnd());
                duration=c.Meta.Duration;
                foreach(var track in c.Curves)tracks.Add(track.Id,track);
            }
        }
        double clock,amount,previous,prevR,prevL;
        internal double ArmL,ArmR,WristL,WristR,Tail,Curl,Step,Weight,Wing,Flush,Sleeve;
        internal double Intensity { get { return amount; } }
        internal bool MovingFast { get; private set; }
        static double Window(double t,double p,double q,double r,double s){
            return Motion.Pulse(t-p,q-p,r-p,s-p);
        }
        static double Bound(double x){return Math.Max(-1,Math.Min(1,x));}
        double Read(string id) {return tracks[id].At(clock);}
        internal void Update(Motion m,double dt)
        {
            Idle a=m.Rest;
            double now=m.Time,t=a.Elapsed;
            // Vary timing slowly. If she is picked up, release the gesture and
            // pause its local clock so that lowering a hand never snaps it.
            double quiet=m.EnableIdle && !m.Held && !m.MenuOpen ? 1:0;
            if(m.Spinning) quiet*=1-Motion.Pulse(m.Spin,.12,.80,.99);
            double rate=1+.083*Math.Sin(.63*now)+.064*Math.Sin(1.09*now+1.1);
            double forward=Math.Max(0,Math.Min(.2,now-previous));
            previous=now;
            clock=(clock+forward*rate*(1-.45*a.Weight)*(.25+.75*quiet))%duration;
            amount+=(quiet-amount)*(1-Math.Exp(-dt*(quiet<amount?11:5)));
            double basePose=amount*(1-.81*a.Weight)*(1-(m.Mood>=0?.46*Motion.Pulse(m.Reaction,.12,.62,1.21):0));
            double l=Read("ParamArmL")*basePose, r=Read("ParamArmR")*basePose;
            double wl=Read("ParamWristL")*basePose,wr=Read("ParamWristR")*basePose;
            double step=Read("ParamStep")*basePose, shift=Read("ParamBalance")*basePose;
            // A relaxed hand rests by the trailing skirt. The other balances
            // it in the space below the wing. Transition out of this pose as
            // either arm takes a gesture, keeping all fingertip targets intact.
            double ease=(1-a.Weight)*(1-Motion.Unit(m.Touch));
            double slow=amount*Math.Sin(.89*now+.36*Math.Sin(.72*now));
            double left=ease*(1-Motion.Ease((l-.04)/.34));
            double right=ease*(1-Motion.Ease((r+.24)/.57));
            l+=left*(.17+.052*slow);
            r+=right*(-.57+.105*slow);
            wl-=left*(.43+.069*slow);
            wr-=right*(.43-.057*slow);
            double tail=Read("ParamTail")*amount*(1-.36*a.Weight);
            double curl=Read("ParamTailCurl")*amount*(1-.42*a.Weight);
            Wing=basePose*Read("ParamWings");
            Flush=basePose*Read("ParamCheek");
            // Pose additions after an anticipation are timed to land with
            // each expression. The free hand counterbalances the hand in use.
            double w=a.Weight,gesture=0;
            switch(a.Kind) {
                case 0:
                    gesture=w*Window(t,.08,.69,1.33,2.28);
                    l+=.58*gesture;r-=.42*gesture;wr+=.44*gesture;shift+=.12*a.BodyX;break;
                case 1:
                    gesture=w*Window(t,.03,.4,1.22,1.76);
                    l+=.64*gesture;r+=gesture*(.28+.48*Math.Cos(9.8*t-1.7));wr+=.4*gesture;
                    step+=.49*gesture;break;
                case 2:
                    gesture=w*Window(t,.12,.49,.87,1.64);
                    l-=.46*gesture;r+=.55*gesture;wr+=.74*gesture;shift+=.29*gesture;break;
                case 3:
                    gesture=w*Window(t,.18,.82,1.84,2.91);
                    r+=.40*gesture;wr-=.35*gesture;l+=.51*gesture;wl+=.43*gesture;
                    shift-=.43*gesture;break;
                case 4:
                    gesture=w*Window(t,.14,.85,1.60,2.32);
                    r-=.65*gesture;l-=.66*gesture;wr+=.4*gesture;step+=.92*gesture;
                    curl+=.35*gesture;break;
                case 5:
                    gesture=w*Window(t,.3,1.23,1.83,2.83);
                    l+=.91*gesture;wl+=.35*gesture;r-=.84*gesture;wr-=.37*gesture;
                    shift-=.4*gesture;curl+=.37*gesture;break;
                case 6:
                    gesture=.13*a.BodyX;
                    l+=.54*gesture;r-=.6*gesture;wr-=.63*gesture;
                    shift+=gesture;step+=.48*Math.Max(gesture,0);break;
                case 7:
                    gesture=w*Window(t,.09,.59,1.31,2.17);
                    l+=.87*gesture;wl+=.57*gesture;r-=.57*gesture;wr-=.48*gesture;
                    shift+=.35*gesture;break;
                case 8:
                    gesture=w*Window(t,.12,.76,1.55,2.73);
                    r+=.63*gesture;wr+=.58*gesture;l+=.41*a.Smile;shift-=.3*gesture;break;
                case 9:
                    gesture=w*Window(t,.09,.90,1.17,1.75);
                    l+=.83*gesture;r-=.59*gesture;wl+=.33*gesture;
                    wr+=.65*gesture*Math.Sin(8*t);break;
                case 10:
                    gesture=w*Window(t,.13,.73,2.00,2.83);
                    r+=.90*gesture-.16*w*Window(t,0,.14,.17,.44);
                    wr+=gesture*(.31+.68*Math.Cos((t-.83)*9.37));
                    l+=.37*gesture;wl+=.42*gesture;shift-=.39*gesture;
                    curl+=.20*gesture;break;
                case 11:
                    gesture=w*Window(t,.29,.98,1.53,2.38);
                    shift+=.82*w*Window(t,.04,.68,1.67,2.63);
                    step+=gesture+.46*w*Window(t,2.16,2.43,2.47,2.91);
                    r-=.76*gesture;l+=.7*gesture;wr+=.5*gesture;curl-=.34*gesture;break;
                case 12:
                    gesture=w*Window(t,.1,.58,2.41,3.21);
                    tail=tail*(1-gesture)+.87*gesture*Math.Sin(3.62*t-1.14);
                    curl=curl*(1-gesture)+.89*gesture*Math.Sin(3.62*t-1.95);
                    shift-=.44*tail;r+=.43*curl;l-=.47*curl;
                    wr+=.57*tail;step+=.46*Math.Max(0,-tail);break;
            }
            if(m.Mood>=0){
                double react=Motion.Pulse(m.Reaction,.17,.35,.8);
                r+=.39*react;l+=.4*react;wr+=.4*react;tail+=.28*react;
            }
            double fade=m.Spinning?1-Motion.Pulse(m.Spin,.14,.78,.99):1;
            // Use a short follow time on every joint, even when jumping
            // between manual gestures or grabbing the character mid-wave.
            prevL=ArmL;prevR=ArmR;
            double oldStep=Step,oldWR=WristR,oldWL=WristL;
            double joint=1-Math.Exp(-21*dt),elastic=1-Math.Exp(-16*dt);
            ArmL+=(fade*Bound(l)-ArmL)*joint; ArmR+=(fade*Bound(r)-ArmR)*joint;
            WristL+=(fade*Bound(wl)-WristL)*elastic; WristR+=(fade*Bound(wr)-WristR)*elastic;
            Step+=(fade*Motion.Unit(step)-Step)*elastic;
            Weight+=(fade*Bound(shift)-Weight)*elastic;
            Tail+=(fade*Bound(tail)-Tail)*elastic;
            Curl+=(fade*Bound(curl)-Curl)*(1-Math.Exp(-13*dt));
            // A small arm excursion can produce a much larger fingertip
            // displacement while the elbow is unfolding.
            double sec=Math.Max(dt,.006);
            double speedR=Math.Abs(ArmR-prevR)*(ArmR>.37?5.5:1);
            double speedL=Math.Abs(ArmL-prevL)*(ArmL>.37?5.5:1);
            MovingFast=Math.Max(speedR,speedL)>.88*sec || Math.Abs(Step-oldStep)>1.42*sec ||
                Math.Max(Math.Abs(WristR-oldWR),Math.Abs(WristL-oldWL))>1.75*sec;
            double speed=(ArmR-prevR-.55*(ArmL-prevL))/Math.Max(dt,.008);
            Sleeve+=(Bound(.21*speed)-Sleeve)*(1-Math.Exp(-8*dt));
        }
    }
}
