using System;
using System.Windows;

namespace Frostwing
{
    // All animation parameters are time-based, independent of display refresh rate.
    internal sealed class Motion
    {
        public const double Width = 256, Height = 400, EyeX = 128.57, EyeY = 107.94;
        public double Time, LookX, LookY, Blink=0, Reaction, Released, Tilt;
        public double HeadX, HeadY, HeadRoll, HeadYaw, HeadPitch;
        public double ShoulderYaw;
        double shoulderYawSpeed;
        public double Flutter, Sweep;
        public readonly Gaze Eyes;
        internal Motion() : this(new Gaze()) { }
        internal Motion(Gaze eyes) { Eyes=eyes; }
        public double Lean, Reach, Breath, Attention, Spark, Nod, Sway;
        public double HairWind, SleeveWind, SkirtWind;
        double hairSpeed, sleeveSpeed, skirtSpeed, tressRate, lastBearing;
        internal double HairMomentum;
        public const double SpinSeconds=2.75;
        public bool Spinning { get; private set; }
        public double Spin { get; private set; }
        double spinStart, spinDue=15;
        readonly Random spinRandom=new Random();
        public readonly Idle Rest = new Idle();
        internal readonly Standby Limbs=new Standby();
        internal readonly Hatchlings Flight=new Hatchlings();
        internal readonly WorkBanner Ribbon=new WorkBanner();
        internal readonly WorkPose Job=new WorkPose();
        internal readonly WalkCycle Walk=new WalkCycle();
        internal bool MayStroll { get { return !Job.Busy && !Walk.Active && !Spinning && !MenuOpen && !Held && !Pressed &&
            Rest.Kind<0 && Mood<0 && Released>4 && Time-lastIntent>1.7 && BubbleAlpha<=0; } }
        public bool EnableIdle=true, MenuOpen=false;
        double yawRate, pitchRate, rollRate, fringeRate, pointerLastX, pointerLastY;
        double wingRate, lastIntent=-100, shoulderRate, reachRate, attentionRate, nearAt=-100, sparkAt=-100;
        bool hovering;
        public bool Held, Pressed;
        public int Mood = -1;
        public string Message;
        public double BubbleAlpha;
        private double clickAt = -100, releasedAt = -100, speechAt = -100, speechFor;
        private double last;
        private int clicks;

        static readonly string[][] Words = new string[][] {
            new string[] { "摸摸收到啦！", "嘿嘿，好痒呀", "再摸一下嘛" },
            new string[] { "送你一颗星星", "今天也闪闪发光", "给你一点龙之力" },
            new string[] { "嗯？我在呢", "被你发现啦", "要一起飞吗？" }
        };

        public void Say(string words, double seconds)
        {
            Message = words;
            speechAt = Time;
            speechFor = seconds;
        }

        // Show a small acknowledgement immediately. The single-click
        // reaction is committed once Windows can rule out a double-click.
        bool pendingTap,wantsSpeech;
        double singleAt,touchedAt=-100;
        internal double Touch {get {return Pulse(Time-touchedAt,.105,.129,.348);}}
        internal void QueueTap(bool talk,double wait)
        {
            if(Spinning || Held)return;
            touchedAt=Time;
            singleAt=Time+Math.Max(0,wait);
            pendingTap=true;wantsSpeech=talk;
            lastIntent=Time;
        }
        internal void CancelPendingTap(){pendingTap=false;}
        public void Tap(bool talk)
        {
            pendingTap=false;
            if (Spinning) return;
            Walk.Cancel();
            Mood = clicks % 3;
            clickAt = Time;
            sparkAt = Time+.46;
            if (talk) Say(Words[Mood][(clicks / 3) % 3], 2.15);
            clicks++;
        }

        public void PlayNext(int requested=-1)
        {
            if (Spinning) return;
            Walk.Cancel();
            Message=null;
            Mood=-1; clickAt=-100;
            pendingTap=false;
            Rest.PlayNext(Time,requested);
        }

        internal bool StartWalk(double distance,bool returnTrip=false)
        {
            if (Spinning || Held || Pressed || Walk.Active || Math.Abs(distance)<1) return false;
            pendingTap=false;
            Walk.Start(Time,distance,returnTrip,Job.HandRecovery);
            spinDue=Math.Max(spinDue,Time+Walk.Duration+10);
            Message=null; Mood=-1; clickAt=-100;
            Rest.Update(Time,true);
            return true;
        }
        public void StartSpin()
        {
            if (Held || Spinning) return;
            Walk.Cancel();
            pendingTap=false;
            Spinning=true; Spin=0; spinStart=Time+Math.Max(Walk.Recovery,Job.HandRecovery);
            spinDue=Time+42+spinRandom.NextDouble()*24;
            Message=null; Mood=-1; clickAt=-100;
            Rest.Update(Time,true);
        }

        // Each part has its own natural frequency and damping. Integrating the
        // spring analytically keeps the drape stable even after a long frame.
        static void Cloth(ref double x,ref double v,double target,double damping,double freq,double dt)
        {
            double c=Math.Cos(freq*dt),s=Math.Sin(freq*dt)/freq;
            double e=Math.Exp(-damping*dt),p=x-target;
            x=target+e*(p*c+(v+damping*p)*s);
            v=e*(v*c-(v*damping+(damping*damping+freq*freq)*p)*s);
            if (Math.Abs(x)>1) { x=Math.Sign(x); if (v*x>0) v=0; }
        }

        public void PickUp()
        {
            Walk.Cancel();
            Spinning=false; Spin=0;
            pendingTap=false;
            Held = true;
            Mood = -1;
            Message = null;
            clickAt = -100;
        }

        public void Drop()
        {
            if (Held) releasedAt = Time;
            Held = Pressed = false;
        }

        public static double Unit(double a) { return Math.Min(1, Math.Max(0, a)); }
        public static double Ease(double v) { v=Unit(v);return v*v*(3-2*v); }
        public static double Pulse(double age,double rise,double stay,double end)
        {
            return Ease(age/rise)*(1-Ease((age-stay)/(end-stay)));
        }

        public static Vector Target(double dx, double dy)
        {
            double d = Math.Sqrt(dx*dx + dy*dy);
            if (d < 3.0) return new Vector();
            // Soft saturation lets nearby pointer motion remain easy to see.
            double scale = Math.Tanh((d-3.0) / 125) / d;
            return new Vector(dx*scale, dy*scale);
        }

        // Closed form of a critically damped spring. A busy dispatcher or a switch to the
        // quiet frame rate changes the time step, not the response of the neck.
        static void Follow(ref double x,ref double speed,double target,double omega,double dt)
        {
            double d=x-target, b=speed+omega*d, decay=Math.Exp(-omega*dt);
            x=target+(d+b*dt)*decay;
            speed=(speed-omega*b*dt)*decay;
        }

        public bool Advance(double now, double dx, double dy, double tilt)
        {
            double dt = Math.Min(0.12, Math.Max(0, now-last));
            last = Time = now;
            Walk.Update(now);
            double r=dx*dx+dy*dy;
            double deltaX=dx-pointerLastX, deltaY=dy-pointerLastY;
            double speed2=deltaX*deltaX+deltaY*deltaY;
            Vector before=Target(pointerLastX,pointerLastY);
            Vector direction=Target(dx,dy);
            pointerLastX=dx; pointerLastY=dy;
            if ((r<210*210 && speed2>18) || (direction-before).Length>.30) lastIntent=now;
            Tilt += (1-Math.Exp(-10*dt))*((Held ? tilt : 0)-Tilt);
            // The eyeballs lead. The neck has less range at close distances, so a
            // small movement over the face does not make the whole head shake.
            Vector head=Target(dx*.58,dy*.58);
            Follow(ref HeadYaw,ref yawRate,head.X,10.6,dt);
            Follow(ref HeadPitch,ref pitchRate,head.Y,10.1,dt);
            Follow(ref HeadRoll,ref rollRate,4.35*head.X,7.65,dt);
            HeadX=HeadYaw*4.3;
            HeadY=HeadPitch*3.9;
            Follow(ref Lean,ref shoulderRate,1.14*HeadYaw+.16*Tilt,6.4,dt);
            Follow(ref ShoulderYaw,ref shoulderYawSpeed,HeadYaw,13.4,dt);
            Follow(ref Reach,ref reachRate,1.44*HeadYaw,5.4,dt);
            Follow(ref Sweep,ref fringeRate, -1.32*yawRate+.74*Tilt-.11*rollRate,12.0,dt);
            Follow(ref Flutter,ref wingRate, Held?9:0,10,dt);
            if(pendingTap && now>=singleAt && !Pressed && !MenuOpen)Tap(wantsSpeech);
            Reaction = now - clickAt;
            Released = now - releasedAt;
            if (Reaction > 1.4) Mood = -1;
            if (Spinning) {
                Spin=Unit((now-spinStart)/SpinSeconds);
                if (Spin>=1) { Spinning=false; Spin=0; sparkAt=now-.12; }
            } else if (EnableIdle && !Job.Busy && !Walk.Active && !Pressed && !Held && !MenuOpen && Rest.Kind<0 &&
                       Mood<0 && now>spinDue && now-lastIntent>2.2 && Released>4) StartSpin();
            bool stop=pendingTap || Walk.Active || Spinning || Pressed || Held || Mood>=0 || Released<.62 || MenuOpen ||
                (!Rest.Manual && (Job.Busy || !EnableIdle || now-lastIntent<.42));
            Rest.Update(now,stop);
            Limbs.Update(this,dt);
            bool occupied=pendingTap || Walk.Active || Spinning || Pressed || Held || Mood>=0 || MenuOpen || Rest.Kind>=0;
            Eyes.Advance(now,dx,dy,HeadYaw,HeadPitch,Held,occupied,
                Spinning || (Walk.Active && !Walk.FreeBlink),Walk.FreeBlink);
            LookX=Eyes.X; LookY=Eyes.Y;
            if (r<37*37 && !hovering && !occupied) {
                nearAt=now;
                hovering=true;
                if (now-sparkAt>1.4) sparkAt=now+.13;
            }
            if (r>54*54 || Held || Pressed || MenuOpen) hovering=false;
            double attention=hovering && !occupied ? Pulse(now-nearAt,.30,1.2,2.45) : 0;
            Follow(ref Attention,ref attentionRate,attention,12.3,dt);
            Spark=Pulse(now-sparkAt,.23,.34,.89);
            // A slight lean toward the pointer, then a small relaxed release.
            Nod=Attention*(-2.05+.48*Math.Sin((now-nearAt)*4.0))-.19*pitchRate;
            double phase=1.85*now+.19*Math.Sin(.86*now);
            Breath=Math.Sin(phase)-.19*Math.Cos(2*phase+.36);
            Sway=.55*Math.Sin(now*1.4+.4)+.33*Math.Sin(.97*now+2);
            double breeze=.18*Math.Sin(1.78*now+.44*Math.Sin(.72*now))+.09*Math.Sin(2.93*now);
            double whip=Spinning ? -.78*Pulse(Spin,.14,.29,.48)+.98*Pulse(Spin-.34,.20,.39,.54) : 0;
            double drive=-.13*yawRate-.087*Tilt-.052*Rest.HeadTilt-.064*Rest.BodyX;
            double kick=Mood>=0?.55*Math.Sin(Reaction*10)*Math.Exp(-2*Reaction):0;
            // Track angular velocity in the skull frame. The wrap from
            // 360 to zero has no visual impulse. An interrupted spin should
            // release the existing swing without generating a fresh one.
            double bearing=Spinning?Puppet.Angle(Spin):Walk.Yaw;
            double turn=(bearing-lastBearing+540)%360-180;
            lastBearing=bearing;
            double load=dt>1e-6 && Math.Abs(turn)<64?-Math.Tanh(turn/(281*dt)):0;
            Cloth(ref HairMomentum,ref tressRate,load,10.5,14.4,dt);
            Cloth(ref HairWind,ref hairSpeed,breeze+.17*HeadYaw+drive+whip+kick,6.9,9.6,dt);
            Cloth(ref SleeveWind,ref sleeveSpeed,.75*breeze+.58*drive+.34*HairWind+whip+kick-.62*Limbs.Sleeve,5.8,7.8,dt);
            Cloth(ref SkirtWind,ref skirtSpeed,.7*breeze+.48*drive+.48*SleeveWind+whip-.08*Lean-.31*Limbs.Step+.20*Limbs.Weight,4.9,6.0,dt);
            double age = now - speechAt;
            BubbleAlpha = Message == null ? 0 : Unit(age/.14) * Unit((speechFor-age)/.22);
            bool working=Job.Update(this,dt);
            return working || pendingTap || Touch>0 || Walk.Active || Walk.Blend>0 || Limbs.MovingFast || Spinning || Math.Abs(hairSpeed)+Math.Abs(skirtSpeed)>1.5 || Pressed || Reaction < 1.4 || Released < .6 || Math.Abs(Tilt) > .03 ||
                Rest.Kind>=0 || Math.Abs(yawRate)+Math.Abs(pitchRate)+.1*Math.Abs(rollRate)>.03 ||
                Math.Abs(Sweep)>.06 || Math.Abs(tressRate)>.15 || Math.Abs(Flutter)>.04 ||
                Eyes.Active || Math.Abs(shoulderRate)+Math.Abs(reachRate)>.045 ||
                Spark>.001 || Math.Abs(attentionRate)>.04 ||
                (BubbleAlpha > 0 && BubbleAlpha < 1);
        }
    }

    // The input clock keeps running between quiet renders so the first
    // frame of a glance, a blink, a step or a click is never delayed.
    internal sealed class RefreshGate
    {
        double last=-1, coast;
        internal bool Repaint(bool active,double t)
        {
            if(active)coast=t+.081;
            if(t>=last && t>coast && t-last<.0265)return false;
            last=t;
            return true;
        }
    }

    internal sealed class DragGesture
    {
        private Point start;
        private double thresholdX, thresholdY;
        public bool Active { get; private set; }
        public bool Moved { get; private set; }
        public void Start(Point screen, double x, double y)
        {
            Active=true; Moved=false; start=screen;
            thresholdX=x; thresholdY=y;
        }
        public Vector Update(Point screen)
        {
            Vector delta=screen-start;
            if (Active && (Math.Abs(delta.X)>=thresholdX || Math.Abs(delta.Y)>=thresholdY))
                Moved=true;
            return delta;
        }
        public bool Finish(bool cancel)
        {
            bool tap=Active && !Moved && !cancel;
            Active=Moved=false;
            return tap;
        }
    }
}
