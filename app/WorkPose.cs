using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // Work clips share one clock with the desktop puppet. Each section has
    // its own response time. An interrupted gesture can continue its outgoing
    // motion while the next one takes over, without freezing either pose.
    internal sealed partial class WorkPose
    {
        const double Pi=Math.PI, Tau=Math.PI*2;
        static double S(double t){ return Math.Sin(t); }
        static double C(double t){ return Math.Cos(t); }
        static double Loop(double t,double length){return t-length*Math.Floor(t/length);}
        static double E(double x,double a,double b){
            double u=Motion.Unit((x-a)/(b-a));
            return u*u*u*(10+u*(-15+6*u));
        }
        static double Window(double x,double a,double b,double c,double d){return E(x,a,b)*(1-E(x,c,d));}
        static double Beat(double x,double a,double b,double c){return Window(x,a,b,b,c);}

        struct Spring
        {
            internal double X,V;
            internal void Chase(double goal,double rate,double dt){
                double x=X-goal, j=V+rate*x, decay=Math.Exp(-dt*rate);
                X=goal+(x+j*dt)*decay;
                V=(V-j*rate*dt)*decay;
            }
        }
        // Give the wrists and elbows a third pole. Even a hard change of
        // state leaves both angular velocity and acceleration continuous.
        struct FollowThrough
        {
            internal double X,V,A;
            internal void Chase(double goal,double rate,double dt){
                double x=X-goal,v=V+rate*x,a=.5*A+rate*V+.5*rate*rate*x;
                double decay=Math.Exp(-rate*dt);
                double p=x+dt*(v+a*dt),q=v+2*a*dt;
                X=goal+p*decay;V=(q-rate*p)*decay;
                A=(2*a-2*rate*q+rate*rate*p)*decay;
            }
        }
        struct Clip
        {
            internal bool Active;
            internal double Since, Age;
            internal Spring Eyes, Neck, Spine, Drape, Light;
            internal FollowThrough Arm, Fingers;
            internal void Advance(double now,double target,double dt)
            {
                Age=Math.Max(0,now-Since);
                Eyes.Chase(target,34,dt);
                Neck.Chase(target,15.5,dt);
                Spine.Chase(target,10.4,dt);
                Arm.Chase(target,7.38,dt);
                Fingers.Chase(target,7.13,dt);
                Drape.Chase(target,8.4,dt);
                Light.Chase(target,7.68,dt);
                if(target==0 && Drape.X<.0002 && Fingers.X<.00018)Active=false;
            }
        }
        readonly Clip[] clips=new Clip[(int)WorkKind.Interrupted+1];
        WorkKind current;
        bool moving;
        double handCover=1;
        internal readonly Greeting Pair=new Greeting();
        internal bool Busy { get {return current!=WorkKind.Idle || moving || Pair.Active;} }
        internal double HandRecovery {
            get {
                // A manual turn can start with the hand still on the jaw
                // or the dragon. The celebration already has a release cue.
                if(!moving || current==WorkKind.Done)return 0;
                double bend=Math.Max(Math.Abs(pose.FoldL.Arm),Math.Abs(pose.FoldR.Arm));
                double raised=E(Math.Max(clips[(int)WorkKind.Think].Arm.X,bend/2.3),.01,.92);
                return Math.Max(.43*raised,.523*E(Pair.Lift,.038,.78));
            }
        }
        internal double Lean {
            get {
                if(!moving)return 0;
                double reach=Pair.Side*((1.17-.40*Pair.TurnPalm)*Pair.Focus+.29*Pair.Rub+.19*Pair.Nuzzle);
                return .79*pose.Balance-.12*skirt.X*lower+reach;
            }
        }
        internal void Set(WorkKind kind,double now)
        {
            if(current==kind || (uint)kind>=(uint)clips.Length)return;
            current=kind;
            if(kind==WorkKind.Idle)return;
            int i=(int)kind;
            // Preserve a still-visible outgoing clip on a rapid A/B/A event.
            if(!clips[i].Active || clips[i].Arm.X<.025)clips[i].Since=now;
            clips[i].Active=true;
        }

        // Coordinates for the gaze are in screen directions. Only the final
        // hand-off to the model converts them into Cubism's upward-positive Y.
        struct Gesture
        {
            internal double EyeX,EyeY,Focus,Yaw,Pitch,Roll,Nod,Shoulder,Smile,Cheek,Open,Wide;
            internal double L,R,WL,WR,Balance,Wing,Tail,Curl,Step,Skirt,Hair,Sleeve;
            internal Bend FoldL,FoldR;
        }
        Gesture pose;
        double face,eyes,head,arms,hands,lower,drape;
        Spring hair,skirt,sleeve,lagL,lagR;
        double previousL,previousR;
        double previousBend,previousRoll,previousBalance;
        internal bool Update(Motion m,double dt)
        {
            if(!Busy)return false;
            bool overridePose=m.Walk.Active || m.Walk.Blend>0 || m.Spinning || m.Held ||
                m.Mood>=0 || (m.Rest.Manual && m.Rest.Kind>=0);
            moving=Pair.Active && !overridePose;
            pose=new Gesture();
            face=eyes=head=arms=hands=lower=drape=0;
            // The first beat of a manual walk or spin still faces forward.
            // Lower the arms through that beat, before switching silhouettes.
            double turn=m.Spinning?Puppet.Angle(m.Spin):Math.Abs(m.Walk.Yaw);
            double cover=1-E(turn,7,43);
            handCover=cover;
            if(m.Spinning)handCover*=1-Greeting.Glide(m.Spin,0,.106);
            if(m.Walk.Active || m.Walk.Blend>0)handCover*=m.Walk.HandSpace;
            for(int i=1;i<clips.Length;i++){
                bool on=i==(int)current && !overridePose;
                if(!on && !clips[i].Active)continue;
                if(on)clips[i].Active=true;
                clips[i].Advance(m.Time,on?1:0,dt*(overridePose?1.32:1));
                if(!clips[i].Active)continue;
                moving=true;
                Mix((WorkKind)i,clips[i],cover);
            }
            if(!moving){
                previousBend=previousRoll=previousBalance=0;
                hair=skirt=sleeve=lagL=lagR=new Spring();
                previousL=previousR=0;
                return false;
            }
            // Choose the route on the animation clock. Infrequent drawing
            // must take the same route as a full-frame presentation.
            if(!Pair.Active || Pair.Lift<.00001 || Pair.Lift>.99999)
                overShoulder=!overridePose && Pair.Side<0 && Pair.Active && clips[(int)WorkKind.Think].Arm.X>.46 &&
                    (current==WorkKind.Think || current==WorkKind.Read || current==WorkKind.Write || current==WorkKind.Test);
            // The cloth reacts to the velocity of the torso and wrists. Limit
            // the forcing, not the cloth position, to avoid a hard reversal.
            double bend=pose.R-.66*pose.L-.56*pose.FoldR.Arm+.39*pose.FoldL.Arm;
            double step=Math.Max(.002,dt);
            sleeve.Chase(Math.Tanh(.18*(bend-previousBend)/step),12,dt);
            skirt.Chase(Math.Tanh(.29*(pose.Balance-previousBalance)/step),7.5,dt);
            hair.Chase(Math.Tanh(.04*(pose.Roll-previousRoll)/step),15,dt);
            double thinking=clips[(int)WorkKind.Think].Arm.X*handCover;
            double l=pose.FoldL.Shift+.82*pose.FoldL.Spread-3.98*thinking*Pair.Free(-1);
            double r=pose.FoldR.Shift+.82*pose.FoldR.Spread-(5.26-3.1*Pair.Hold)*thinking*Pair.Free(1);
            if(Pair.Active){
                double reach=(8.76-3.52*Pair.TurnPalm+1.2*Pair.Stroke)*Pair.Lift*handCover;
                if(Pair.Side<0)l+=reach;else r+=reach;
            }
            lagL.Chase(-4.1*Math.Tanh(.041*(l-previousL)/step),10.6,dt);
            lagR.Chase(-4.1*Math.Tanh(.041*(r-previousR)/step),10.6,dt);
            previousL=l;previousR=r;
            previousBend=bend;previousRoll=pose.Roll;previousBalance=pose.Balance;
            return true;
        }
        void Mix(WorkKind kind,Clip c,double cover)
        {
            Gesture g=Sample(kind,c.Age);
            double e=cover*g.Focus*c.Eyes.X;
            eyes+=e;
            pose.EyeX+=e*g.EyeX;
            pose.EyeY+=e*g.EyeY;
            double f=cover*c.Neck.X;
            face+=f;
            pose.Smile+=f*g.Smile;
            pose.Cheek+=f*g.Cheek;
            pose.Open+=f*g.Open;
            pose.Wide+=f*g.Wide;
            double h=f*(.59+.41*g.Focus);
            head+=h;
            pose.Yaw+=h*g.Yaw;
            pose.Pitch+=h*g.Pitch;
            pose.Roll+=h*g.Roll;
            pose.Nod+=h*g.Nod;
            double free=1-Pair.Hold;
            double a=cover*c.Arm.X*free, w=cover*c.Fingers.X*free;
            arms+=a;hands+=w;
            pose.L+=a*g.L;pose.R+=a*g.R;
            pose.WL+=w*g.WL;pose.WR+=w*g.WR;
            // Move from the actual working pose to the greeting. Passing
            // through a neutral hanging arm adds a spurious dip on both ends.
            double l=handCover*Pair.Free(-1),r=handCover*Pair.Free(1);
            pose.FoldL.Add(g.FoldL,l*c.Arm.X,l*c.Fingers.X);
            pose.FoldR.Add(g.FoldR,r*c.Arm.X,r*c.Fingers.X);
            double b=cover*c.Spine.X;
            lower+=b;
            pose.Shoulder+=b*g.Shoulder;
            pose.Balance+=b*g.Balance;
            pose.Step+=b*g.Step;
            pose.Wing+=b*g.Wing;
            double d=cover*c.Drape.X;
            drape+=d;
            pose.Tail+=d*g.Tail;pose.Curl+=d*g.Curl;
            pose.Hair+=d*g.Hair;pose.Skirt+=d*g.Skirt;pose.Sleeve+=d*g.Sleeve;
        }
        static void Blend(LiveModel r,string key,double value,double weight){
            r.Set(key,r.Get(key)*(1-Motion.Unit(weight))+value);
        }
        internal void Apply(LiveModel r,Motion m)
        {
            if(!moving)return;
            // Keep some live pointer tracking while reading or writing. A
            // closer cursor can steal a glance from the page, then let it go.
            double interest=Math.Min(.72,.48*m.Eyes.Focus+.32*m.Eyes.Wide);
            double gaze=1-interest;
            Blend(r,"ParamEyeBallX",pose.EyeX*gaze,eyes*gaze);
            Blend(r,"ParamEyeBallY",-pose.EyeY*gaze,eyes*gaze);
            double attention=1-.51*interest;
            Blend(r,"ParamAngleX",pose.Yaw*attention,head*attention);
            Blend(r,"ParamAngleY",-pose.Pitch*attention,head*attention);
            Blend(r,"ParamAngleZ",-pose.Roll,.84*head);
            Blend(r,"ParamNod",pose.Nod,.72*head);
            Blend(r,"ParamBodyAngleX",pose.Shoulder,.83*lower);
            r.Set("ParamPupil",r.Get("ParamPupil")+.18*pose.Cheek+.45*pose.Wide);
            r.Set("ParamEyeLOpen",r.Get("ParamEyeLOpen")*(1+pose.Wide));
            r.Set("ParamEyeROpen",r.Get("ParamEyeROpen")*(1+pose.Wide));
            r.Set("ParamEyeSmile",Math.Max(r.Get("ParamEyeSmile"),1.28*pose.Smile));
            r.Set("ParamMouthOpenY",Math.Max(r.Get("ParamMouthOpenY"),pose.Open));
            Blend(r,"ParamMouthForm",pose.Smile*1.62,face);
            r.Set("ParamCheek",Math.Max(r.Get("ParamCheek"),pose.Cheek));
            Blend(r,"ParamArmL",pose.L,arms);Blend(r,"ParamArmR",pose.R,arms);
            Blend(r,"ParamWristL",pose.WL,hands);Blend(r,"ParamWristR",pose.WR,hands);
            Blend(r,"ParamBalance",pose.Balance,.88*lower);
            Blend(r,"ParamStep",pose.Step,.74*lower);
            Blend(r,"ParamWings",pose.Wing,.59*lower);
            Blend(r,"ParamTail",pose.Tail,.86*drape);
            Blend(r,"ParamTailCurl",pose.Curl,.86*drape);
            r.Set("ParamHairFront",r.Get("ParamHairFront")+.16*hair.X*head-.012*pose.Roll);
            Blend(r,"ParamHairBack",pose.Hair+.28*hair.X*drape,.42*drape);
            Blend(r,"ParamSleeves",pose.Sleeve-.35*sleeve.X*drape,.54*drape);
            Blend(r,"ParamSkirt",pose.Skirt-.31*skirt.X*drape,.41*drape);
            AttentionToDragon(r);
        }

        static Gesture Sample(WorkKind kind,double t)
        {
            var g=new Gesture();
            double inhale=S(2.07*t+.21*S(.74*t));
            double sway=S(1.55*t+.29*S(.9*t-.4));
            double tail=.44*S(1.84*t-.65)+.116*S(3.3*t+.84);
            g.Focus=.67; g.Roll=.93*sway;g.Nod=.12*inhale;
            g.L=.04+.07*inhale;g.R=.09-.06*inhale;
            g.WL=.13*sway;g.WR=-.17*sway;
            g.Balance=.15*sway;g.Tail=tail;g.Curl=.37*S(1.84*t-1.59);
            g.Wing=.18*inhale;g.Hair=.13*S(t*1.61-.67);
            g.Sleeve=.15*S(t*1.64-1.18);g.Skirt=.12*S(t*1.71-1.42);
            switch(kind){
                case WorkKind.Start:{
                    double nod=.99*Beat(t,.06,.31,.61)-.58*Beat(t,.34,.6,.95);
                    g.Focus=.33;g.Pitch=18*nod;g.Nod=nod;g.Roll+=-3.5*Beat(t,.19,.56,1.16);
                    g.EyeY=.19*nod;g.Smile=.54;g.Cheek=.4;g.Open=.32*Beat(t,0,.38,.99);
                    g.L+=.16*nod;g.R+=.16*nod+.065;
                    g.Wing+=.44*Beat(t,.17,.49,.93);g.Step=.52*Beat(t,.14,.46,.92);
                    g.Tail+=.36*Beat(t,.19,.58,1.17);
                    break;
                }
                case WorkKind.Think:{
                    double a=Loop(t,6.65);
                    double ponder=Window(a,.43,1.07,3.02,3.73),other=Window(a,3.4,3.95,5.48,6.58);
                    g.Focus=.63+.23*ponder-.29*other;
                    g.EyeX=.67*Window(a,.21,.36,2.71,2.88)-.56*Window(a,3.24,3.43,5.44,5.67);
                    g.EyeY=-.54*ponder-.19*other+.06*inhale;
                    double shift=Window(a,.69,1.42,3.33,4.15);
                    double settle=Beat(a,1.03,1.51,2.16)-.38*Beat(a,1.67,2.34,2.90);
                    g.Yaw=11*ponder-8*other+.87*sway;g.Pitch=-10*ponder-4*other+2.83*settle;
                    g.Roll+=-7.6-3.48*ponder+5.1*other-1.12*settle;
                    g.Shoulder=-3.7+2.35*shift+.72*S(1.7*t-.55);g.Balance-=.26+.125*shift;
                    g.Nod+=.14*settle;
                    g.L=.02;
                    // The knuckles follow the final projected jaw.
                    g.FoldL.Spread=.86;
                    g.R-=.31+other*.18;g.WR+=.42*ponder;g.Cheek=.18;
                    g.Curl+=.26*other;g.Open=.21*Window(a,2.63,2.83,3.2,3.64);
                    break;
                }
                case WorkKind.Read:{
                    double a=Loop(t,4.1),turn=PageTurn(t);
                    double scan=LineOfText(a);
                    double away=Window(Loop(t,12.3),8.63,8.82,9.26,9.58);
                    double glance=Window(Loop(t,12.3),8.72,9.03,9.39,9.83);
                    g.Focus=.9-.37*away;g.EyeY=.79+.06*S(3.6*t)-.97*away;
                    g.EyeX=.71*scan*(1-away);
                    g.Pitch=18.5+2.7*inhale-13.9*glance;g.Nod=.42+.29*inhale-.62*glance;
                    g.Yaw=6.3*LineOfText(Loop(t-.14,4.1));
                    g.Roll+=2.5*S(1.48*t+.23)+3.8*turn;
                    g.Shoulder=3.4*S(1.58*t-.62);g.Balance+=.18*S(t*1.74+.81);
                    g.L=.18+.05*inhale;g.R=.23-.14*turn+.06*S(2.15*t+.4);
                    double v=PageBob(t), reach=Window(a,2.86,3.26,3.55,4.04);
                    g.FoldL=Bend.Toward(32.9,185.1+v,15.9,183.3+v,42.9,162.5);
                    g.FoldR=Bend.Toward(33.1+1.1*turn,185.4+v-4.6*reach,16.1+2.3*turn,182.2+v-7.5*reach,43.1,162.5);
                    g.Wide=-.045;g.Sleeve+=.14*turn;
                    break;
                }
                case WorkKind.Write:{
                    double a=Loop(t,3.95);
                    double look=Window(a,2.8,2.98,3.3,3.62);
                    g.Focus=.91-.50*look;g.EyeY=.73-.89*look+.04*sway;
                    g.EyeX=.55*S(3.7*t-.22)*(.91-.77*look);
                    g.Pitch=16.1+2.3*inhale-16*Window(a,2.91,3.17,3.36,3.87);
                    g.Nod=.33-.48*look+.18*inhale;
                    g.Yaw=4.4*S(3.7*t-.77);g.Roll+=1.9*S(2.31*t+.23);
                    g.Balance=.26*S(1.98*t-.67);g.Shoulder=3.6*S(1.82*t);
                    g.FoldL=Typing(t,-1,out g.L);g.FoldR=Typing(t,1,out g.R);
                    g.Sleeve+=.094*S(8.3*t);g.Wing+=.13*S(4.1*t);
                    break;
                }
                case WorkKind.Test:{
                    double a=DialAngle(t),d=DialLift(t);
                    double pause=Window(Loop(t,5.37),2.77,3.35,4.4,5.12);
                    g.Focus=.86;g.EyeX=.52*C(a+.15);g.EyeY=.65+.21*S(a+.15);
                    g.Yaw=9.4*C(a-.13);g.Pitch=12+4.47*S(a-.15);g.Nod=.28+.26*S(a);
                    g.Roll+=-4.6*C(a-.26)-4.5*pause;g.Balance+=.29*C(a-.41);
                    g.Shoulder=3.76*C(a-.39);
                    g.L=.23+.08*S(a);g.R=.19-.12*S(a);
                    g.FoldL=Bend.Toward(32.2,190.8+d,14.3,199.3+d,39.3,166.3);
                    g.FoldR=Bend.Toward(32.2,190.8-d,14.3,199.3-d,39.3,166.3);
                    g.Wing+=.19*pause;g.Step=.28*pause;g.Wide=.064*pause;
                    break;
                }
                case WorkKind.Trouble:{
                    double start=Beat(t,0,.23,.61),sink=Window(t,.21,.66,2.14,3.55);
                    g.Focus=.71;g.Roll+=7.8*sink-4.4*start+2*inhale;
                    g.Pitch=16*sink-8*start;g.EyeX=.43*sink;g.EyeY=.46*sink-.21*start;
                    g.Nod=.57*sink-.47*start;g.Yaw=8.2*sink;
                    g.Shoulder=5.8*sink;g.Balance-=.42*sink;
                    g.L+=.24*start-.39*sink;g.R+=.26*start-.58*sink;
                    g.WL-=.21*sink;g.WR+=.17*sink;
                    g.Wing+=.44*start-.48*sink;g.Tail=.18*S(1.02*t);g.Curl=.29*C(.8*t)-.34*sink;
                    g.Smile=-.95;g.Open=.46*start+.13*sink;g.Wide=.16*start-.12*sink;
                    break;
                }
                case WorkKind.Approve:{
                    double a=Loop(t,5.9),wave=Greeting.Glide(a,0,.719)*(1-Greeting.Glide(a,2.21,3.12));
                    double greet=Window(a,.12,.79,2.34,3.22);
                    double phase=8.82*t+.21*S(3.61*t);
                    double arc=S(phase-.24),palm=S(phase-.91);
                    g.Focus=.42;g.EyeX=.24*wave+.36*Window(a,.10,.25,.45,.68);
                    g.EyeY=-.21*wave;
                    g.Roll+=-5.7*wave-2.4;g.Nod+=.42*S(5.08*a)*wave;
                    g.Yaw=4.1*wave;g.Shoulder=4.36*wave;
                    g.R=.14+.09*wave-.046*inhale;g.WR=.19*greet;
                    g.FoldR=Bend.Arc(40.1+1.66*arc,161-1.19*inhale,
                        Pi-.39-.118*arc,29.7,Pi-.13-.339*palm,23.6,wave,
                        Greeting.Glide(a,.027,.769)*(1-Greeting.Glide(a,2.271,3.158)),.92);
                    g.L=.16+.13*wave+.08*inhale;g.WL=.16+.39*wave+.15*sway;
                    g.Balance-=.44*wave+.09*palm*wave;g.Step=.59*Window(a,.1,.58,1.98,2.78);
                    g.Wing+=.27*wave;g.Smile=.39;g.Open=.28*wave*(1+.36*arc);g.Cheek=.27*wave;
                    g.Tail+=.19*S(3.16*t)*wave;g.Curl+=.27*wave;
                    break;
                }
                case WorkKind.Done:{
                    double open=Window(t,.05,.62,.888,1.598);
                    double present=Window(t,.13,.69,.975,1.622);
                    double release=Window(t,.40,.817,1.013,1.53);
                    g.Focus=.42;g.EyeY=-.13*open;g.Nod=-.62*open+.31*Beat(t,.94,1.29,1.72);
                    g.Roll+=-6.8*open;g.Pitch=-6.8*open;
                    g.Smile=.62+.19*open;g.Open=.13+.49*open+.14*Beat(t,0,.39,.93);
                    g.Cheek=.46+.19*open;g.Wide=-.085*open;
                    g.L=.16+.08*open;g.R=.19+.07*open;
                    g.WL=-.18*present;g.WR=-.22*present;
                    g.FoldL=Bend.Toward(68.1+1.27*sway,170.4-7.7*release,
                        92.1+.57*inhale,165-16.2*release,38.5,164.2+.88*inhale,open,present,.49);
                    g.FoldR=Bend.Toward(69.5+.94*sway,165.1-9.5*release,
                        92.3,158.8-18.7*release,39.2,161.9-.96*inhale,open,present,.69);
                    g.Step=.73*open;g.Tail+=.37*open;g.Curl+=.25*open;
                    g.Wing+=.58*open;g.Balance-=.17*open;
                    break;
                }
                case WorkKind.Interrupted:{
                    double surprise=Window(t,0,.16,.43,1.17);
                    g.Focus=.46;g.Wide=.17*surprise;g.Open=.36*surprise;
                    g.Pitch=-7.1*surprise;g.Roll+=6.9*Window(t,.08,.43,1.35,1.97);
                    g.L=.16*surprise;g.R=.22*surprise;
                    g.WL=-.29*surprise;g.WR=.31*surprise;
                    g.EyeX=-.26*Window(t,.14,.31,.62,.88);g.EyeY=-.18*surprise;
                    g.Step=.35*surprise;g.Wing+=.42*surprise;
                    g.Tail-=.35*surprise;
                    break;
                }
            }
            return g;
        }
        static double LineOfText(double a){
            if(a<2.84){
                double line=Loop(a,1.42);
                return -.75+1.5*E(line,.04,1.13)-1.5*E(line,1.2,1.42);
            }
            return -.75+1.4*E(a,2.84,3.17)-1.4*E(a,3.34,4.1);
        }
        static double PageBob(double t){return 1.76*S(1.7*t+.17*S(.8*t));}
        static double PageTurn(double t){return Beat(Loop(t,4.1),2.91,3.55,4.08);}
        static double DialAngle(double t){return 1.81*t+.3*S(2.3*t);}
        static double DialLift(double t){return 3.7*S(1.68*t)+1.17*S(2.45*t+.33);}
        static double KeyClock(double t,int side){
            // Authored repeats have a short rest every few words.
            double phase=t*Tau/3.95;
            // Let the two hands trade the lead within a phrase. The clock
            // stays monotonic and the contact highlights use the same phase.
            double shuffle=.082*S(1.5*phase-.45)+.051*S(3*phase+.64);
            return t*8/3.95+.32*S(phase-.27)+.08*S(2*phase)+.129+side*shuffle+(side>0?.485:0);
        }
        static double KeyPress(double t,int side){
            double frame=Loop(KeyClock(t,side),1);
            return Beat(frame,.045,.325,.722)*(1-Window(Loop(t,3.95),2.73,2.96,3.48,3.91));
        }
        // Travel between contacts, not through a depressed key. Alternating
        // hands use different parts of a short, asymmetric typing pattern.
        static readonly double[] columns={27.4,20.1,13.1,20.1,27.4,34.6,27.4,20.1,
                                        27.4,34.6,27.4,20.1,27.4,20.1,13.1,20.1};
        static readonly int[] rows={0,1,0,0,-1,0,1,0,0,1,0,-1,0,1,0,-1};
        double AtKeys {get{return E(clips[(int)WorkKind.Write].Fingers.X,.65,.92);} }
        static Bend Typing(double t,int side,out double arm){
            double tap=KeyPress(t,side),clock=KeyClock(t,side);
            int step=(int)Math.Floor(clock-.27);
            double slide=E(clock-step,.46,1.21);
            int i=(step+(side>0?5:0))&15,j=(i+1)&15;
            double heavy=Window(Loop(t,3.95),2.71,3.07,3.52,3.94);
            double x=columns[i]+(columns[j]-columns[i])*slide;
            x+=(25+2.67*S(2.9*t+side)-x)*heavy;
            double row=(rows[i]+(rows[j]-rows[i])*slide)*(1-heavy);
            double v=.73*S(2.03*t-.7)+.54*S(2.76*t+side);
            double travel=Window(Loop(clock-.33,1),.07,.49,.54,.97)*(1-heavy);
            double light=1.3+.82*S(1.83*t+side*1.6)+.77*heavy*(1+side);
            double lift=(1-tap)*light+1.15*travel;
            arm=.15+.041*S(4.1*t+side)+.041*tap-.028*travel;
            return Bend.Toward(8.6+.80*x+side*.45*travel,180.4+1.88*tap+.47*v+.95*row-lift,
                x,197.6+tap*(3.53+4.08*row)+v-1.85*heavy-1.16*lift,31.2+.22*(x-24.5),163.7);
        }
    }
}
