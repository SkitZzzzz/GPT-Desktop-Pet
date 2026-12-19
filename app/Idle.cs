using System;

namespace Frostwing
{
    // Times are in seconds. Pose offsets use the 320 x 400 stage, angles are in degrees.
    internal sealed class Idle
    {
        internal const int Count = 13;
        internal static readonly string[] Names = {
            "歪头好奇", "开心点头", "调皮眨眼", "掌心星光", "扑翼悬停",
            "困倦哈欠", "闭眼摇摆", "害羞偷看", "追逐萤光", "小小喷嚏",
            "挥手问好", "踮脚探头", "龙尾轻扫"
        };
        static readonly double[] Lengths = { 2.45, 1.95, 1.85, 3.20, 2.65, 3.65, 3.30, 2.50, 3.55, 2.10, 2.96, 3.08, 3.38 };
        internal static double Duration(int index) { return index>=0 && index<Count ? Lengths[index] : 0; }

        internal int Kind = -1;
        internal double Elapsed, Weight, HeadTilt, HeadX, HeadY, BodyTilt, BodyX, BodyY;
        internal double EyeClosedL, EyeClosedR, LookX, LookY, LookWeight;
        internal double Blush, Smile, Yawn, Wing, Tail, Sparkle;
        internal bool Manual { get; private set; }

        readonly Random random = new Random();
        readonly int[] pool = new int[Count];
        int remaining, last = -1, active = -1;
        double start, speed, side, due = -1, interruptedAt = double.PositiveInfinity;
        double energy=1, phrasing;
        Idle previous;

        // Use every gesture before repeating and avoid repeats at the shuffle boundary.
        int Pick()
        {
            if (remaining==0) {
                for (int i=0; i<Count; i++) pool[i]=i;
                remaining=Count;
            }
            int iPick=random.Next(last<0 ? 5 : remaining);
            if (remaining>1 && pool[iPick]==last) iPick=(iPick+1)%remaining;
            last=pool[iPick];
            pool[iPick]=pool[--remaining];
            return last;
        }

        void Start(double now, bool manual, int requested=-1)
        {
            active=requested>=0?requested:Pick();
            Manual=manual;
            start=now;
            interruptedAt=double.PositiveInfinity;
            side=random.Next(2)==0 ? -1 : 1;
            speed=manual ? 1 : .95+.10*random.NextDouble();
            energy=.88+.12*random.NextDouble();
            phrasing=random.NextDouble()-.5;
        }

        internal void PlayNext(double now,int requested=-1)
        {
            // Snapshot only the outgoing pose. Its scheduler is never advanced.
            previous=null;
            if (Kind>=0) previous=(Idle)MemberwiseClone();
            Start(now,true,requested);
            Update(now,false);
        }

        internal void Update(double now, bool interrupted)
        {
            if (due<0) due=now+3.1+random.NextDouble()*1.2;
            if (interrupted) {
                due=Math.Max(due,now+3.0);
                if (active>=0 && double.IsPositiveInfinity(interruptedAt)) interruptedAt=now;
            }
            if (active<0 && !interrupted && now>=due) Start(now,false);
            if (active<0) {
                Reset();
                return;
            }
            // Let a moving pose coast briefly before it settles. The local clock
            // enters the release at full speed and slows to a stop over 140 ms.
            double release=Math.Max(0,now-interruptedAt);
            double coast=Math.Min(.14,release);
            double elapsed=Math.Max(0,Math.Min(interruptedAt,now)-start)+coast*(1-coast/.28);
            Sample(active,elapsed*speed,side,phrasing);
            if (Kind<0 || release>=.34) {
                active=-1;
                previous=null;
                Manual=false;
                due=now+3.9+random.NextDouble()*4.4;
                Reset();
                return;
            }
            Apply(Weight);
            HeadTilt*=energy; HeadX*=energy; HeadY*=energy;
            BodyTilt*=energy; BodyX*=energy; BodyY*=energy;
            Wing*=energy; Tail*=energy;
            if (previous!=null) {
                BlendOut(previous,1-Ease(elapsed,0,.24));
                if (elapsed>=.24) previous=null;
            }
            if (release>0) Settle(release);
        }

        // Eyes reacquire the cursor before the shoulders and tail come to rest.
        void Settle(double t)
        {
            double lid=1-Ease(t,.01,.18);
            double face=1-Ease(t,0,.20);
            double head=1-Ease(t,.015,.26);
            double body=1-Ease(t,.045,.32);
            LookWeight*=1-Ease(t,0,.13);
            EyeClosedL*=lid; EyeClosedR*=lid;
            Blush*=head; Smile*=face; Yawn*=face; Sparkle*=face;
            HeadTilt*=head; HeadX*=head; HeadY*=head;
            BodyTilt*=body; BodyX*=body; BodyY*=body;
            Wing*=1-Ease(t,.03,.29);
            Tail*=1-Ease(t,.07,.34);
            Weight*=1-Ease(t,0,.34);
        }

        // A deterministic pose for the gallery and for frame-by-frame checks.
        internal void Preview(int index, double seconds)
        {
            Sample(index,seconds,1,0);
            Apply(Weight);
        }

        void Reset()
        {
            Kind=-1;
            Elapsed=Weight=HeadTilt=HeadX=HeadY=BodyTilt=BodyX=BodyY=0;
            EyeClosedL=EyeClosedR=LookX=LookY=LookWeight=0;
            Blush=Smile=Yawn=Wing=Tail=Sparkle=0;
        }

        void BlendOut(Idle old, double a)
        {
            // Keep the old pose visible until the new movement eases in. Do not
            // carry over the old particle cue, which belongs to a different action.
            double b=1-a;
            HeadTilt=a*old.HeadTilt+b*HeadTilt;
            HeadX=a*old.HeadX+b*HeadX; HeadY=a*old.HeadY+b*HeadY;
            BodyTilt=a*old.BodyTilt+b*BodyTilt;
            BodyX=a*old.BodyX+b*BodyX; BodyY=a*old.BodyY+b*BodyY;
            Wing=a*old.Wing+b*Wing; Tail=a*old.Tail+b*Tail;
            EyeClosedL=a*old.EyeClosedL+b*EyeClosedL;
            EyeClosedR=a*old.EyeClosedR+b*EyeClosedR;
            // Interpolate gaze contributions, avoiding a detour through the
            // center when only one of the two poses has an explicit target.
            double oldLook=a*old.LookWeight, newLook=b*LookWeight;
            LookWeight=oldLook+newLook;
            if (LookWeight>.0001) {
                LookX=(oldLook*old.LookX+newLook*LookX)/LookWeight;
                LookY=(oldLook*old.LookY+newLook*LookY)/LookWeight;
            }
            Blush=a*old.Blush+b*Blush; Smile=a*old.Smile+b*Smile; Yawn=a*old.Yawn+b*Yawn;
            Sparkle*=b;
            Weight=a*old.Weight+b*Weight;
        }

        void Apply(double scale)
        {
            HeadTilt*=scale; HeadX*=scale; HeadY*=scale;
            BodyTilt*=scale; BodyX*=scale; BodyY*=scale;
            EyeClosedL*=scale; EyeClosedR*=scale; LookWeight*=scale;
            Blush*=scale; Smile*=scale; Yawn*=scale;
            Wing*=scale; Tail*=scale; Sparkle*=scale;
        }

        // Zero endpoint speed and acceleration keep holds and reversals soft.
        static double Ease(double t, double from, double to)
        {
            double u=Math.Max(0,Math.Min(1,(t-from)/(to-from)));
            return u*u*u*(10+u*(-15+6*u));
        }
        static double Pulse(double t, double a, double b, double c, double d)
        {
            return Ease(t,a,b)*(1-Ease(t,c,d));
        }
        static double Beat(double t, double a, double b, double c)
        {
            return Pulse(t,a,b,b,c);
        }

        void BothLids(double t,double s,double close,double shut,double open,double clear)
        {
            // The near lid leads by a fraction of a frame, then eases open first.
            EyeClosedL=Pulse(t+.008*s,close,shut,open,clear);
            EyeClosedR=Pulse(t-.008*s,close,shut,open,clear);
        }

        void Sample(int index, double t, double s, double variation)
        {
            Reset();
            double duration=Duration(index);
            if (t<0 || t>=duration) return;
            Kind=index;
            Weight=Pulse(t,0,.15,duration-.20,duration);
            // Small changes in the timing of the middle of a phrase preserve
            // the start, ending and overall duration for every performance.
            double arch=Math.Sin(Math.PI*t/duration);
            t+=.13*variation*arch*arch;
            Elapsed=t;
            switch(index)
            {
                case 0: Curious(t,s); break;
                case 1: Nod(t,s); break;
                case 2: Wink(t,s); break;
                case 3: Magic(t); break;
                case 4: Hover(t,s); break;
                case 5: Yawning(t,s); break;
                case 6: Sway(t,s); break;
                case 7: Peek(t,s); break;
                case 8: Firefly(t); break;
                case 9: Sneeze(t,s); break;
                case 10: Wave(t); break;
                case 11: Tiptoe(t); break;
                case 12: TailSweep(t); break;
            }
        }

        void Wave(double t)
        {
            double lift=Pulse(t,.14,.76,2.02,2.84);
            double rock=lift*Math.Cos((t-.93)*4.68);
            HeadTilt=-5.3*lift+.82*rock;HeadY=-1.15*lift+.61*rock;
            BodyTilt=-1.06*lift; BodyY=-1.42*lift+.58*rock;
            LookWeight=.38*Pulse(t,.12,.61,1.65,2.63);
            EyeClosedR=Pulse(t,.75,.94,1.16,1.37);
            Wing=2.94*lift+1.28*rock;Tail=1.99*rock;
            Smile=.82*Pulse(t,.18,.58,2.03,2.71);Blush=.75*lift;
            Sparkle=.72*Pulse(t,.42,.78,1.68,2.31);
        }
        void Tiptoe(double t)
        {
            double rise=Pulse(t,.24,.97,1.52,2.34);
            double tap=Beat(t,2.14,2.45,2.90);
            HeadTilt=5.38*rise-1.37*tap;HeadY=-1.4*rise+.84*tap;
            BodyTilt=.64*rise;BodyY=-2.93*rise+.82*Beat(t,1.83,2.17,2.53)-1.16*tap;
            LookX=.3;LookY=-.67;LookWeight=.61*Pulse(t,.06,.60,1.37,2.26);
            Wing=4.17*rise+1.51*tap; Tail=3.73*rise-2*tap;
            Smile=.66*rise;Blush=.43*rise;
            BothLids(t,1,1.82,1.96,2.03,2.22);
        }
        void TailSweep(double t)
        {
            double lift=Pulse(t,.08,.56,2.33,3.17);
            double rock=lift*Math.Sin(3.62*t-1.70);
            HeadTilt=-2.76*rock+1.73*lift;HeadY=1.73*lift;
            BodyTilt=.96*rock;BodyX=1.37*rock;
            LookX=.72;LookY=.54;LookWeight=.74*Pulse(t,.15,.60,1.47,2.31);
            Wing=1.95*rock;Smile=.61*Pulse(t,.56,1.24,2.19,3.08);
            BothLids(t,1,1.78,2.04,2.56,2.88);
        }

        void Curious(double t, double s)
        {
            // A quick glance, a lean, then a second closer look.
            double lean=Pulse(t,.20,.82,1.32,2.18);
            double perk=Beat(t,.78,1.16,1.68);
            double shift=Pulse(t,.30,1.01,1.49,2.33);
            LookX=s*(.57-.27*Ease(t,.45,.90));
            LookY=-.26-.31*Beat(t,.73,.98,1.42);
            LookWeight=.35*Beat(t,.03,.27,.74)+.30*Beat(t,.76,1.02,1.70);
            HeadTilt=s*(7.4*lean-1.15*Beat(t,0,.20,.52)-1.5*perk-.63*Beat(t,1.94,2.19,2.43));
            HeadX=s*(1.46*lean+.58*perk);
            HeadY=1.48*lean-2.37*perk+.53*Beat(t,1.55,1.86,2.25);
            BodyTilt=.92*s*shift;
            BodyX=2.8*s*shift;
            BodyY=-1.55*Beat(t,.93,1.35,2.08);
            Wing=2.8*Beat(t,.91,1.27,1.88)-.88*Beat(t,1.62,1.93,2.35);
            Tail=-4.8*Pulse(t,.38,1.15,1.34,2.33)+.70*Beat(t,1.83,2.16,2.42);
            Sparkle=Pulse(t,.44,.74,1.54,1.98);
        }

        void Nod(double t, double s)
        {
            double bow=Beat(t,.14,.50,.87)+.68*Beat(t,.80,1.12,1.50);
            double rise=.74*Beat(t,0,.20,.42)+Beat(t,.51,.81,1.13)+.43*Beat(t,1.17,1.49,1.91);
            double dip=Beat(t,.24,.60,.94)+.58*Beat(t,.91,1.23,1.65);
            double bounce=.65*Beat(t,.04,.30,.57)+Beat(t,.60,.93,1.23)+.51*Beat(t,1.28,1.58,1.91);
            HeadY=4.05*bow-2.16*rise;
            HeadTilt=s*(2.38*bow-1.19*rise-.94*Beat(t,.82,1.22,1.75));
            HeadX=.82*s*Beat(t,.13,.60,1.40);
            BodyY=2.12*dip-3.21*bounce;
            BodyX=s*1.38*Beat(t,.25,.89,1.82);
            Wing=4.78*rise-2.2*dip;
            Tail=4.08*Beat(t,.11,.55,1.12)-3.18*Beat(t,.74,1.14,1.62)+1.06*Beat(t,1.27,1.59,1.92);
            BothLids(t,s,.18,.37,1.13,1.40);
            Smile=Pulse(t,.11,.37,1.21,1.74)*(1-.12*Beat(t,.57,.82,1.07));
            Blush=.89*Pulse(t,.17,.59,1.28,1.86);
            Sparkle=Pulse(t,.26,.52,1.17,1.8);
        }

        void Wink(double t, double s)
        {
            double tip=Pulse(t,.16,.61,.72,1.49);
            HeadTilt=s*(6.7*tip-1.34*Beat(t,0,.19,.48)-.69*Beat(t,1.26,1.49,1.83));
            HeadY=1.39*tip-1.31*Beat(t,.77,1.14,1.61);
            HeadX=.8*s*Beat(t,.19,.55,1.06);
            BodyX=s*3.63*Pulse(t,.27,.75,.85,1.62);
            BodyTilt=1.23*s*Pulse(t,.28,.74,.91,1.56);
            BodyY=-4.1*Beat(t,.20,.62,1.25)+1.12*Beat(t,.94,1.26,1.68);
            Wing=4.80*Beat(t,.18,.52,1.02)-1.66*Beat(t,.77,1.10,1.55);
            Tail=-5.08*Beat(t,.36,.87,1.49)+.92*Beat(t,1.17,1.49,1.84);
            double closure=Pulse(t,.26,.45,.86,1.13);
            if (s>0) EyeClosedR=closure; else EyeClosedL=closure;
            // Brief eye contact before the wink, then find the cursor again.
            LookX=-s*.06;
            LookY=-.10;
            LookWeight=.47*Pulse(t,.035,.23,.64,1.22);
            Blush=Pulse(t,.21,.63,.96,1.70);
            Smile=Pulse(t,.19,.49,.95,1.54);
            Sparkle=Pulse(t,.36,.55,.91,1.38);
        }

        void Magic(double t)
        {
            double cast=Pulse(t,.22,.91,1.82,2.94);
            double lift=Ease(t,.66,1.65);
            double release=Beat(t,2.22,2.73,3.18);
            HeadTilt=4.41*cast-2.03*Beat(t,1.20,2.16,2.90)-.69*release;
            HeadX=1.68*cast-.83*release;
            HeadY=cast*(2.77-4.56*lift)+.88*release;
            BodyTilt=-1.17*Pulse(t,.35,1.24,2.12,3.06);
            BodyY=-4.86*Pulse(t,.61,1.71,1.92,2.90)+.84*Beat(t,2.57,2.89,3.19);
            Wing=4.4*Beat(t,.42,1.30,2.47)+1.81*Beat(t,1.83,2.40,3.07);
            Tail=-2.75*Beat(t,.31,1.26,2.15)+3.49*Beat(t,1.64,2.31,3.17);
            BothLids(t,1,.16,.34,.49,.76);
            // The crystal rises from her palm but stays just below eye level.
            // Follow its orbit, then glance back before lowering the wings.
            double orbit=Pulse(t,.71,1.30,1.95,2.36);
            LookX=.82+.09*orbit*Math.Cos(t*3.6);
            LookY=.50-.30*Ease(t,.45,1.19)+.11*orbit*Math.Sin(t*3.6);
            LookWeight=.94*Pulse(t,.09,.51,2.06,2.54);
            Smile=.68*Pulse(t,1.23,1.83,2.27,2.86);
            Blush=.52*Pulse(t,.58,1.61,2.36,3.05);
            Sparkle=Pulse(t,.42,.91,2.27,2.97);
        }

        void Hover(double t, double s)
        {
            // A strong first downstroke, two smaller corrections, then the landing.
            double beat=(t-.24)*Math.PI*3.15+.30*Math.Sin(3.9*(t-.24));
            double flap=Pulse(t,.015,.255,1.76,2.52);
            double lift=Pulse(t,.24,1.02,1.53,2.32);
            double floatTime=Pulse(t,.63,1.11,1.46,1.97);
            double dip=Beat(t,.025,.235,.52);
            double landing=Beat(t,1.99,2.28,2.63);
            Wing=(1.6+(8.32-1.35*floatTime)*Math.Cos(beat+.13*Math.Sin(beat)))*flap;
            BodyY=2.51*dip-13.18*lift+1.32*flap*Math.Cos(beat-1.40)+2.47*landing;
            BodyX=3.13*s*Pulse(t,.39,1.36,1.44,2.48);
            BodyTilt=1.18*s*flap*Math.Sin(2.72*t);
            Tail=-3.97*Pulse(t,.46,1.22,1.65,2.43)+1.46*flap*Math.Cos(beat-1.89)+1.62*landing;
            HeadY=.92*flap*Math.Cos(beat-2.83)-1.47*lift+1.02*Beat(t,2.08,2.38,2.64);
            HeadTilt=s*(-2.01*lift+.86*landing);
            LookX=.21*s; LookY=-.8+1.51*Ease(t,1.30,1.92);
            LookWeight=.42*Beat(t,.01,.36,.92)+.39*Beat(t,1.43,1.90,2.35);
            Smile=.74*Pulse(t,.49,1.01,1.61,2.11);
            Blush=.52*Pulse(t,.56,1.20,1.67,2.45);
            Sparkle=Pulse(t,.32,.86,1.86,2.53);
        }

        void Yawning(double t, double s)
        {
            double inhale=Pulse(t,.42,1.39,1.61,2.42);
            double slump=Beat(t,1.90,2.60,3.40);
            double stretch=Pulse(t,.57,1.60,1.78,2.57);
            double exhale=Beat(t,2.05,2.78,3.60);
            HeadY=1.36*Beat(t,.035,.44,.89)-3.13*inhale+3.58*slump-.45*Beat(t,3.08,3.34,3.62);
            HeadTilt=s*(5.03*inhale-2.66*slump);
            HeadX=s*(1.13*inhale-.76*slump);
            BodyTilt=.91*s*stretch;
            BodyY=-3.27*stretch+2.5*exhale;
            Wing=6.2*Beat(t,.50,1.57,2.45)-3.25*Beat(t,2.00,2.64,3.52);
            Tail=4.5*Beat(t,.78,1.88,3.10)-1.13*Beat(t,2.62,3.08,3.63);
            BothLids(t,s,.18,.88,2.26,2.96);
            EyeClosedL=Math.Max(EyeClosedL,.82*Beat(t,2.86,3.05,3.32));
            EyeClosedR=Math.Max(EyeClosedR,.82*Beat(t,2.87,3.07,3.34));
            LookX=-.17*s; LookY=.60;
            LookWeight=.56*Pulse(t,.01,.41,2.89,3.51);
            Yawn=Pulse(t,.47,1.23,1.70,2.33)*(1-.082*Beat(t,1.23,1.47,1.72));
            Blush=.72*Pulse(t,.56,1.58,2.05,3.06);
            Sparkle=Pulse(t,.61,1.23,2.15,2.89);
        }

        void Sway(double t, double s)
        {
            double phase=(t-.37)*Math.PI*.91+.15*Math.Sin(2.78*t-.52);
            double soft=Pulse(t,.06,.65,2.55,3.26);
            double swing=soft*(1-.13*Ease(t,1.28,2.63));
            HeadTilt=4.89*s*swing*Math.Sin(phase+.20);
            HeadY=soft*(1.12+.91*Math.Cos(phase*2+.17));
            HeadX=.96*s*swing*Math.Sin(phase+.37);
            BodyTilt=1.8*s*soft*Math.Sin(phase);
            BodyX=4.73*s*swing*Math.Sin(phase-.24);
            BodyY=1.94*swing*Math.Cos(phase*2-.57);
            Tail=4.60*s*soft*Math.Sin(phase-1.09);
            Wing=2.79*swing*Math.Cos(phase*2+.55);
            BothLids(t,s,.14,.52,2.47,2.98);
            Smile=(.55+.10*Math.Cos(phase*2))*Pulse(t,.31,.75,2.45,3.07);
            Blush=.56*Pulse(t,.19,.84,2.37,3.24);
        }

        void Peek(double t, double s)
        {
            double tuck=Pulse(t,.08,.57,1.04,1.89);
            double peek=Beat(t,.76,1.44,2.24);
            double hide=Pulse(t,.22,.78,1.22,2.21);
            HeadY=3.65*tuck-2.19*peek+.46*Beat(t,1.87,2.13,2.47);
            HeadX=s*(1.64*peek-.83*tuck);
            HeadTilt=s*(-4.26*tuck+6.15*peek-.72*Beat(t,1.96,2.23,2.48));
            BodyY=2.23*hide-1.23*Beat(t,1.07,1.63,2.27);
            BodyX=-3.47*s*hide;
            Wing=-3.77*hide+2.05*Beat(t,1.21,1.74,2.34);
            Tail=4.66*hide*Math.Sin(4.92*t-.36);
            double open=Pulse(t,.20,.41,.73,1.08);
            double late=Pulse(t,.22,.42,1.34,1.65);
            EyeClosedL=s>0 ? late : open; EyeClosedR=s>0 ? open : late;
            double glance=Ease(t,.45,.83);
            LookX=s*(-.64+1.01*glance-.32*Ease(t,1.09,1.27));
            LookY=.63-1.37*glance+.43*Ease(t,1.11,1.34);
            LookWeight=.78*Pulse(t,.02,.23,1.19,1.76);
            Blush=Pulse(t,.11,.66,1.58,2.35);
            Smile=.71*Pulse(t,1.31,1.62,1.82,2.22);
            Sparkle=Pulse(t,.90,1.23,1.63,2.19);
        }

        static double Flight(double t)
        {
            return -.12-.87*Ease(t,.16,.98)+.24*Ease(t,.93,1.36)
                   -1.97*Ease(t,1.22,2.67)+.24*Ease(t,2.55,3.30);
        }

        void Firefly(double t)
        {
            double follow=Pulse(t,.15,.64,2.70,3.47);
            double angle=Flight(t-.13);
            LookX=Math.Cos(Flight(t)); LookY=Math.Sin(Flight(t));
            LookWeight=.96*Pulse(t,.08,.37,2.77,3.23);
            HeadTilt=4.91*follow*Math.Cos(angle);
            HeadX=1.5*follow*Math.Cos(angle);
            HeadY=2.4*follow*Math.Sin(angle);
            double drift=Pulse(t,.28,.88,2.83,3.54);
            BodyTilt=1.18*drift*Math.Cos(Flight(t-.26));
            BodyX=2.90*drift*Math.Cos(Flight(t-.32));
            BodyY=-4.2*Beat(t,1.14,2.15,3.24)+.65*Beat(t,2.73,3.12,3.51);
            Tail=-4.03*drift*Math.Cos(Flight(t-.47));
            Wing=3.62*Beat(t,1.04,1.95,2.93)-1.02*Beat(t,2.47,2.97,3.49);
            Smile=.43*Beat(t,1.67,2.39,3.16);
            Blush=.40*Beat(t,1.83,2.62,3.45);
            Sparkle=Pulse(t,.02,.43,2.79,3.39);
        }

        void Sneeze(double t, double s)
        {
            double prep=Pulse(t,.09,.79,.84,1.09);
            double snap=Beat(t,.86,1.105,1.46);
            double recoil=Beat(t,1.15,1.44,1.86);
            double dip=Beat(t,.92,1.18,1.54);
            double spring=Beat(t,1.19,1.53,2.00);
            double shake=Pulse(t,1.21,1.42,1.48,2.02)*Math.Sin((t-1.33)*14.1);
            HeadY=-3.03*prep+4.29*snap-1.41*recoil+.39*Beat(t,1.59,1.78,2.07);
            HeadTilt=s*(-2.95*prep+3.31*snap+1.25*shake);
            BodyY=-2.82*Pulse(t,.20,.87,.91,1.18)+3.82*dip-1.59*spring;
            BodyTilt=s*(-1.08*prep+1.55*dip);
            Wing=4.45*prep-6.57*dip+3.05*spring;
            Tail=4.73*Beat(t,.91,1.28,1.69)-2.42*Beat(t,1.33,1.66,2.05);
            BothLids(t,s,.70,.97,1.23,1.57);
            Yawn=.50*prep+.91*snap;
            Blush=.83*Pulse(t,.73,1.12,1.43,2.01);
            LookX=-.15*s; LookY=-.60;
            LookWeight=.43*Pulse(t,.085,.59,.73,1.02);
            Sparkle=Pulse(t,1.01,1.13,1.35,1.76);
        }
    }
}
