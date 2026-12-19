using System;

namespace Frostwing
{
    // Time is in seconds. Both eyes share a fixation, but each lid has its own timing.
    internal sealed class Gaze
    {
        internal double X, Y, Focus, Wide, Lid, BlinkL, BlinkR;
        internal double Pupil=1;
        internal bool Active;

        readonly Random rng;
        double last, gazeX, gazeY, vx, vy, anchorX, anchorY;
        double nextDart, dartX, dartY, dartHold, dartAt=-100, offsetX, offsetY, lastContact=-10;
        double interestAt=-100, interest, blinkAt=-100, nextBlink;
        double closing, pause, opening, skew;
        bool first=true, near, second;

        internal Gaze() : this(Environment.TickCount) {}
        internal Gaze(int seed)
        {
            rng=new Random(seed);
            closing=.074; pause=.04; opening=.14;
        }

        double Rand(double lo,double hi) { return lo+(hi-lo)*rng.NextDouble(); }
        static double Clamp(double x) { return Math.Max(0,Math.Min(1,x)); }
        static double Ease(double x)
        {
            x=Clamp(x);
            return x*x*(3-2*x);
        }
        static double Pulse(double t,double rise,double hold,double end)
        {
            return Ease(t/rise)*(1-Ease((t-hold)/(end-hold)));
        }
        static double Mix(double x,double y,double speed,double dt)
        {
            return y+(x-y)*Math.Exp(-speed*dt);
        }

        // Exact damped pursuit. Velocity is continuous through direction changes.
        // The very small corrective return after a large saccade settles in ~150 ms.
        static void Pursue(ref double position,ref double velocity,double goal,double dt)
        {
            const double decay=36, frequency=30;
            double c=Math.Cos(frequency*dt), s=Math.Sin(frequency*dt)/frequency;
            double e=Math.Exp(-decay*dt), delta=position-goal;
            position=goal+e*(delta*c+(velocity+decay*delta)*s);
            velocity=e*(velocity*c-(decay*velocity+(decay*decay+frequency*frequency)*delta)*s);
        }

        double Closure(double elapsed)
        {
            return Ease(elapsed/closing)*(1-Ease((elapsed-closing-pause)/opening));
        }

        void Lids(double now,bool occupied,bool inTransit)
        {
            // A reaction can postpone a blink, but never freezes a half-closed eye.
            if(inTransit) {
                if(nextBlink<now+.13)nextBlink=now+Rand(.67,1.85);
                second=false;
            }else if (occupied) {
                nextBlink=Math.Max(nextBlink,now+.65);
                second=false;
            }
            if (now>=nextBlink)
            {
                blinkAt=now;
                closing=Rand(.060,.086);
                pause=Rand(.028,.059);
                opening=Rand(.115,.177);
                skew=Rand(-.012,.012);
                bool again=!second && rng.NextDouble()<.12;
                nextBlink=now+closing+pause+opening+(again?Rand(.091,.18):Rand(2.0,4.95));
                second=again;
            }
            double age=now-blinkAt;
            BlinkL=Closure(age-Math.Max(skew,0));
            BlinkR=Closure(age-Math.Max(-skew,0));
        }

        void Fixate(double now,double dt,double dx,double dy,double radius,bool occupied)
        {
            // A resting gaze occasionally glances slightly inward and reacquires the
            // pointer. One decision per glance avoids per-frame random vibration.
            double mx=dx-anchorX, my=dy-anchorY;
            if (occupied || mx*mx+my*my>9) {
                anchorX=dx; anchorY=dy;
                dartAt=-100;
                nextDart=Math.Max(nextDart,now+1.25);
            }
            if (!occupied && now>=nextDart) {
                nextDart=now+Rand(1.65,3.35);
                if (now-blinkAt>.36 && nextBlink-now>.51) {
                    // An occasional brief look back breaks a long stare toward
                    // a parked cursor. New mouse input always wins immediately.
                    bool contact=radius>158 && now-lastContact>9 && rng.NextDouble()<.44;
                    if (contact) lastContact=now;
                    double angle=Math.Atan2(dy,dx)+(contact?Rand(-.07,.07):Rand(-1.14,1.14));
                    double reach=(contact?Rand(.58,.77):Rand(.15,.27))*Ease((radius-34)/145);
                    dartX=-Math.Cos(angle)*reach;
                    dartY=-Math.Sin(angle)*reach;
                    dartAt=now;
                    dartHold=contact?Rand(.37,.52):Rand(.17,.31);
                }
            }
            double a=Pulse(now-dartAt,dartHold>.35?.098:.064,dartHold,dartHold+.128);
            offsetX=Mix(offsetX,a*dartX,48,dt);
            offsetY=Mix(offsetY,a*dartY,48,dt);
        }

        internal void Advance(double now,double dx,double dy,double headYaw,double headPitch,bool held,bool busy,
                              bool turning=false,bool strolling=false)
        {
            double dt=Math.Min(.12,Math.Max(0,now-last));
            double r=Math.Sqrt(dx*dx+dy*dy);
            if (first || now-last>1)
            {
                anchorX=dx; anchorY=dy;
                nextDart=now+Rand(1.34,2.42);
                nextBlink=now+Rand(1.75,3.42);
                dartAt=blinkAt=-100;
                near=r<140;
            }
            last=now;

            // Retain useful motion when the cursor is only a few dozen units away.
            // At the center of the face, a small neutral area prevents flips.
            double amount=Math.Tanh(Math.Max(0,r-1.4)/58)*Ease((r-1.4)/6.4);
            double k=amount/Math.Max(1,r);
            double tx=k*dx, ty=k*dy;
            double error=(tx-gazeX)*(tx-gazeX)+(ty-gazeY)*(ty-gazeY);
            bool arrival=!near && r<121;
            if (r>180) near=false;
            if (arrival) near=true;
            // A cursor crossing the screen may already have triggered the gentler
            // orienting response. Do not let that suppress the close approach.
            if (!first && !busy && !held &&
                ((arrival && (interest<.98 || now-interestAt>.82)) || (error>.42 && now-interestAt>.82))) {
                interestAt=now;
                interest=arrival?1:.48+.32*Clamp(error/2);
            }
            first=false;

            Pursue(ref gazeX,ref vx,tx,dt);
            Pursue(ref gazeY,ref vy,ty,dt);
            Lids(now,(busy && !strolling) || held || now-interestAt<.26,turning);
            Fixate(now,dt,dx,dy,r,busy || held);
            // The eyes ease back toward their sockets as the neck catches up.
            double x=.96*gazeX+.105*(gazeX-headYaw)+offsetX;
            double y=.96*gazeY+.105*(gazeY-headPitch)+offsetY;
            double norm=Math.Max(1,Math.Sqrt(x*x+y*y));
            X=x/norm; Y=y/norm;

            double age=now-interestAt;
            Focus=Mix(Focus,1-Ease((r-18)/156),12,dt);
            Wide=interest*Pulse(age,.092,.176,.650);
            double delayed=interest*Pulse(age-.083,.18,.39,.86);
            double scale=.975+.080*Focus+.010*Math.Sin(2.2*now+.4);
            scale+=.101*delayed-.095*Wide-(held?.088:0);
            Pupil=Mix(Pupil,Math.Max(.88,Math.Min(1.15,scale)),14,dt);
            double rest=.135+.055*Math.Sin(1.58*now)+.58*Math.Max(0,Y)-.115*Math.Max(0,-Y);
            Lid=Mix(Lid,Clamp(rest-.31*Wide),12,dt);

            Active=error>.00008 || Math.Abs(vx)+Math.Abs(vy)>.08 ||
                age<.92 || now>nextBlink-.065 || now-blinkAt<closing+pause+opening+.032 ||
                now>nextDart-.07 || now-dartAt<dartHold+.21 ||
                Math.Abs(offsetX)+Math.Abs(offsetY)>.005;
        }
    }
}
