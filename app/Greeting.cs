using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // One shared clock for both performers. The flight, the hand target and
    // the face sample the same phase, even when a frame has been dropped.
    internal sealed class Greeting
    {
        internal Hatchlings.Flier Friend { get; private set; }
        string identity;
        double start, lastWelcome=-100, stopAt=Double.PositiveInfinity;
        double glanceAt=-100, glanceSide;
        bool departing, deferred, released, littleHeart, linked;
        readonly Random dice=new Random();
        internal bool Active {get{return Friend!=null;}}
        internal bool Five {get{return departing;}}
        // A quick success connects two actions without returning to the chin.
        internal bool Connected {get{return linked;}}
        internal double TurnPalm {get{return departing?1:linked?Glide(Age,2.353,3.125):0;}}
        internal bool Reserved {get{return departing || deferred;}}
        internal int Side {get;private set;}
        internal double Age, Focus, Hold, Lift, Near, Rub, Stroke, Nuzzle, Paw, Bliss, Flash, Smile, Glance;
        internal double LookSide {get{return Active?Side:glanceSide;}}
        internal bool Heart { get{return littleHeart;} }
        internal int Welcomes, Salutes;
        static double E(double t,double a,double b){
            double k=Motion.Unit((t-a)/(b-a));
            return k*k*k*(10+k*(-15+6*k));
        }
        // Integrate a smooth acceleration into a longer interval at cruising
        // speed. Velocity, acceleration and jerk all vanish at both ends.
        internal static double Glide(double t,double a,double b){
            double u=Motion.Unit((t-a)/(b-a)),x=Math.Min(u,1-u);
            const double ramp=.324;
            double k=x/ramp;
            double p=(x<ramp?ramp*k*k*k*k*(2.5+k*(k-3)):x-.5*ramp)/(1-ramp);
            return u>.5?1-p:p;
        }
        internal double EaseAway {get;private set;}
        internal double Free(int s){return s==Side?1-Lift:1-.66*Hold;}
        double Band(double a,double b,double c,double d){
            return E(Age,a,b)*(1-E(Age,c,d));
        }
        double Bump(double a,double b,double d){return Band(a,b,b,d);}
        void Begin(Hatchlings.Flier b,double now,bool five,bool demo){
            Friend=b;identity=b.Key;start=now;Side=(b.Slot&1)==0?-1:1;
            b.Pair=this;
            stopAt=Double.PositiveInfinity;
            departing=five;linked=deferred=released=false;glanceAt=-100;
            if(five)Salutes++;
            else{
                littleHeart=demo || Welcomes==0 || dice.Next(3)!=0;
                lastWelcome=now;Welcomes++;
            }
        }
        internal void Arrive(Hatchlings.Flier b,double t,bool demo){
            if(b==null || b.Retiring || Active)return;
            // The first launch gets a full welcome. In bursts, acknowledge
            // latecomers with the eyes and keep the hands on the job.
            if(b.Upper && (demo || t-lastWelcome>7.4 && (Welcomes==0 || t-lastWelcome>45 || dice.Next(4)!=0))){
                Begin(b,t,false,demo);return;
            }
            glanceAt=t;glanceSide=(b.Slot&1)==0?-1:1;
        }
        internal bool Finish(Hatchlings.Flier b,double t,bool demo){
            if(b==null || b.Retiring || !b.Upper)return false;
            // A fast helper can finish before the second stroke. Its task
            // leaves the counter now, and the same flier stays for the tap.
            if(Active && b==Friend && b.Key==identity && !departing && Double.IsInfinity(stopAt)){
                if(t-start<=2.353)linked=true;
                deferred=true;
                return true;
            }
            if(b.Phase<.84 || Active)return false;
            Begin(b,t,true,demo);
            return true;
        }
        void Clear(double now){
            if(Friend!=null && Friend.Pair==this){
                Friend.Pair=null;
                if(Reserved && Friend.Key==identity && !Friend.Retiring)Friend.End(now);
            }
            Friend=null;identity=null;departing=linked=deferred=false;
            Age=Focus=Hold=Lift=Near=Rub=Stroke=Nuzzle=Paw=Bliss=Flash=Smile=EaseAway=0;
        }
        internal void Reset(double now){
            Clear(now);lastWelcome=glanceAt=-100;Glance=0;
        }
        internal void Step(double now,bool blocked){
            Glance=blocked?0:Motion.Pulse(now-glanceAt,.24,.54,.93);
            if(!Active)return;
            if(Friend.Key!=identity || Friend.Pair!=this){Clear(now);return;}
            Age=Math.Max(0,now-start);
            if(blocked || (!departing && Friend.Retiring))stopAt=Math.Min(stopAt,now);
            if(deferred && Age>=3.15 && Double.IsInfinity(stopAt)){
                bool connect=linked;
                Begin(Friend,start+3.15,true,false);
                linked=connect;
                Age=Math.Max(0,now-start);
            }
            // An interruption changes the destination once. Multiplying two
            // simultaneous releases used to pull the wrist back twice as fast.
            double release=departing?.802:2.353, end=departing?1.51:3.127;
            bool joining=!departing && linked;
            bool early=stopAt<start+release || (joining && !Double.IsInfinity(stopAt));
            if(early){release=stopAt-start;end=release+.696;}
            double outWeight=joining && !early?1:1-Glide(Age,release,end);
            double fade=early?outWeight:1;
            EaseAway=early?E(now-stopAt,0,.321):0;
            if(fade<=0 || Age>=(departing?1.53:joining && early?end:3.15)){Clear(now);return;}
            if(departing){
                Focus=(linked?1:E(Age,0,.373))*(1-E(Age,1.01,1.47));
                Hold=(linked?1:Glide(Age,0,.525))*(early?1:1-Glide(Age,.851,1.51));
                Near=(linked?1:E(Age,.06,.695))*(1-E(Age,.78,1.35));
                Lift=(linked?1:Glide(Age,.029,.674))*outWeight;
                Paw=Band(.19,.68,.80,1.16);
                Flash=Bump(.635,.729,1.014);
                Smile=(linked?.58+.42*E(Age,.33,.65):E(Age,.33,.65))*(1-E(Age,.98,1.48));
                Bliss=Band(.625,.736,.86,1.03);
                Rub=Nuzzle=Stroke=0;
                if(Age>=1.02 && !released){Friend.End(now);released=true;}
            }else{
                Focus=Band(.06,.57,2.45,3.09);
                Hold=Glide(Age,.073,.761)*(early?1:1-Glide(Age,2.355,3.13));
                Near=Band(.53,1.25,2.43,3.05);
                Lift=Glide(Age,.216,1.201)*outWeight;
                // Pressure down, yielding back up, two different strokes.
                Rub=Bump(1.19,1.423,1.686)+.84*Bump(1.695,1.912,2.156);
                Stroke=Band(1.227,1.575,1.626,1.83)+.81*Band(1.832,2.12,2.21,2.476);
                Nuzzle=.52*Bump(1.409,1.677,1.993)+Bump(1.943,2.295,2.682);
                Bliss=Band(1.22,1.423,2.30,2.583);
                Smile=Band(.742,1.386,2.453,3.085);
                if(joining){
                    Focus=E(Age,.06,.57);
                    Hold=Glide(Age,.073,.761);
                    Near=E(Age,.53,1.25);
                    Smile=E(Age,.742,1.386)*(1-.42*TurnPalm);
                }
                Paw=Flash=0;
            }
            Focus*=fade;Hold*=fade;Near*=fade;Rub*=fade;Stroke*=fade;
            Nuzzle*=fade;Bliss*=fade;Paw*=fade;Flash*=fade;Smile*=fade;
        }

        // A gentle curve into the reach envelope. Leave the base orbital
        // trajectory running underneath so the departure is continuous.
        internal void Flight(Hatchlings.Flier b){
            double u=Near;
            if(u<=0)return;
            double ripple=Math.Sin((Age+(linked && departing?3.15:0))*4.34);
            double x=Five?76.3+4.7*Band(.50,.69,.72,.92)-3.9*Bump(.74,.90,1.25):
                75.3+1.3*Nuzzle-1.31*Stroke+.86*ripple;
            double y=Five?131.5-3.1*Paw+3.1*Bump(.72,.89,1.12):
                146.4+3.39*Rub-3.73*Nuzzle+.46*ripple;
            double turn=TurnPalm;
            if(linked && !departing){
                x+=(76.3-x)*turn;y+=(131.5-y)*turn;
            }
            b.X+=(160+Side*(160-x)-b.X)*u;
            b.Y+=(y-b.Y)*u;
            b.Size+=(.556-.029*turn+.007*ripple-b.Size)*u;
            b.Bank+=((Five?-5*Paw+8*Bump(.73,.9,1.2):(1-turn)*(1.26*ripple+2.4*Rub-5*Nuzzle))-b.Bank)*u;
            b.Look+=(.81-b.Look)*u;b.Gaze+=(.93-b.Gaze)*u;
            b.Down+=(-.65+.49*turn-b.Down)*u;
            b.Blink=Math.Max(b.Blink,Bliss);
            if(u>.01)b.Front=true;
        }
    }
}
