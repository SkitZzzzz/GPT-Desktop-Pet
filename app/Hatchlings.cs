using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // Four independent helpers. A helper keeps its identity and side, even
    // when it flies up to occupy a vacant space by the shoulder.
    internal sealed class Hatchlings
    {
        const double Tau=2*Math.PI;
        static double Ease(double x) {return Motion.Ease(x);}
        static double Blend(double x,double a,double b) {return Ease((x-a)/(b-a));}
        static double Lerp(double a,double b,double u) {return a+(b-a)*u;}
        static double LowerBound(double x,double floor)
        {
            double d=x-floor;
            return floor+.5*(d+Math.Sqrt(d*d+1.3));
        }
        static void Spring(ref double x,ref double speed,double target,double rate,double dt)
        {
            double distance=x-target,impulse=speed+rate*distance,decay=Math.Exp(-rate*dt);
            x=target+(distance+impulse*dt)*decay;
            speed=(speed-rate*impulse*dt)*decay;
        }

        // Shared pose passed to the articulated artwork, facing right in local
        // space. Beat is continuous in radians, even if the work state changes.
        internal sealed class Flier
        {
            internal readonly int Slot;
            internal readonly HatchMesh Canvas=new HatchMesh();
            internal readonly HatchMesh Hand=new HatchMesh(16,24,67,64);
            internal Greeting Pair;
            internal Point Stage(double u,double v){
                double a=Bank*Math.PI/180;
                return new Point(X+Size*Sign*(u*Math.Cos(a)-v*Math.Sin(a)),
                                 Y+Size*(u*Math.Sin(a)+v*Math.Cos(a)));
            }
            readonly HatchMist mist=new HatchMist();
            internal string Key,Queued;
            internal WorkKind Kind,Was,Desired,QueuedKind;
            internal double X,Y,Size,Bank,Beat,Clock,Look,Blink,Gaze,Down;
            internal double To,From,Return,Petting,Peek,Stretch;
            internal bool Front,Retiring;
            internal double Phase { get {return path;} }
            internal double Action(WorkKind k){return (Was==k?From:0)+(Kind==k?To:0);}
            internal Flier(int slot){Slot=slot;}
            // Two ribbons of light leave the wrist at different heights so
            // a returning upper helper can pass a departing lower one.
            bool highLaunch;
            double riseAt=double.PositiveInfinity,level,rising;
            internal bool Upper {get;private set;}
            internal double RiseDelay(double now){return Math.Max(0,Math.Min(.54,riseAt+.54-now));}
            double OriginX{get{return highLaunch?97:93;}}
            double OriginY{get{return highLaunch?200:216.5;}}
            internal void Rise(double now){
                if(Upper || Retiring || Key==null || path<.9999 || now-contact<.68)return;
                riseAt=now; Upper=true;
            }
            void Altitude(double now){
                if(highLaunch){level=1;rising=0;return;}
                double u=Motion.Unit((now-riseAt)/1.84);
                level=u*u*u*(10+u*(-15+6*u));
                rising=(30/1.84)*u*u*(1-u)*(1-u);
            }
            double Sign{get{return (Slot&1)==0?1:-1;}}
            double ScreenX(double u){return 160+Sign*(u-160);}
            double born,start,span,path,pathRate,fromPath,fromRate,charge,bloom,disperse;
            double transition,transitionWeight,integral,contact=-99,turn,turnSpeed;
            double lag,dragSpeed,eyeSpeedX,eyeSpeedY,neckSpeed,bankSpeed;
            double twinkle,depth,age,launch,windup,arrival=double.NegativeInfinity;

            internal void Begin(string key,WorkKind k,double now,double stagger,bool? high=null)
            {
                Upper=highLaunch=high ?? (Slot<2);
                riseAt=highLaunch?double.NegativeInfinity:double.PositiveInfinity;
                level=highLaunch?1:0;rising=0;
                Key=key;Queued=null;Retiring=false;Front=true;Pair=null;
                mist.Reset(Slot);
                born=transition=launch=now+stagger;
                arrival=double.NegativeInfinity;
                start=born+.173+.013*Slot;
                span=.994+.067*Slot;
                Desired=Kind=k;Was=WorkKind.Idle;
                To=From=Return=Petting=Peek=Stretch=integral=transitionWeight=age=0;
                contact=-99;
                Size=Bank=Look=Gaze=Down=turn=lag=0;
                eyeSpeedX=eyeSpeedY=neckSpeed=bankSpeed=turnSpeed=dragSpeed=0;
                charge=bloom=disperse=path=pathRate=fromPath=fromRate=0;
                X=ScreenX(OriginX);Y=OriginY;
            }
            internal void Touch(double now)
            {
                if(!Retiring && Pair==null && now-contact>.79)contact=now;
            }
            internal void Request(WorkKind k,double now)
            {
                Desired=k;
                if(Retiring)Reverse(false,now);
            }
            void Reverse(bool back,double now)
            {
                Travel(now);
                Retiring=back;start=now;
                fromPath=path;
                span=back?.49+.45*path+.018*Slot:.34+.68*(1-path);
                if(back)arrival=start+span;
                else if(now<arrival-.25)arrival=double.NegativeInfinity;
                else if(path<.013)launch=now-.062;
                // Match the current velocity, including an interrupt halfway
                // through the takeoff. Limit the tangent only as we approach
                // the hand or the far end of the trajectory.
                double tangent=pathRate*span;
                double limit=Math.Sqrt(12*path*(1-path));
                fromRate=Math.Max(-Math.Max(6.7*path,limit),Math.Min(Math.Max(6.7*(1-path),limit),tangent));
            }
            internal void End(double now)
            {
                if(Retiring)return;
                if(now<born){Key=null;Size=0;return;}
                Reverse(true,now);Desired=WorkKind.Done;
            }
            void Travel(double now)
            {
                double u=Motion.Unit((now-start)/span),r=1-u;
                double end=Retiring?0:1;
                path=Motion.Unit(Lerp(fromPath,end,Ease(u))+fromRate*u*r*r);
                pathRate=(6*u*r*(end-fromPath)+fromRate*r*(1-3*u))/span;
            }
            void Transfer(double now,double dt)
            {
                Travel(now);
                // A turn takes time. A reversal does not teleport the dragon
                // from one side of the trajectory to the other.
                Spring(ref turn,ref turnSpeed,Retiring?1:0,13.4,dt);
                Return=turn;
                // Keep a finishing burst alive if another event resumes this
                // same task just after it has landed.
                double rest=now-arrival;
                windup=Blend(now-launch,0,.44);
                charge=Motion.Pulse(now-launch,.186,.23,.535);
                bloom=Motion.Pulse(rest+.34,.267,.315,.665);
                disperse=bloom>0?Blend(rest,-.14,.32):0;
            }
            void Gesture(double now,double dt)
            {
                // Debounce rapid tool calls; withdraw the outgoing prop first.
                double since=now-transition;
                bool urgent=Desired==WorkKind.Approve || Retiring;
                if(Desired!=Kind && (since>.48 || (urgent && (since>.17 || transitionWeight<.001)))){
                    Was=Kind;transitionWeight=To;Kind=Desired;transition=now;
                }
                From=transitionWeight*(1-Blend(now-transition,0,.163));
                To=Blend(now-transition,.137,.342);
                Petting=Motion.Pulse(now-contact,.182,.413,.755)*(1-turn);
                double f=Clock=age+Slot*2.97+.36*Slot*Slot;
                double beatTime=(age+1.82*Slot)%(7.73+.32*Slot);
                double calm=(1-Petting)*(1-turn)*Blend(path,.83,1)*(Pair==null?1:1-Pair.Near);
                Peek=calm*Motion.Pulse(beatTime-2.64,.32,.58,1.17);
                Stretch=calm*Motion.Pulse(beatTime-5.06,.35,.61,1.41);
                integral+=(Action(WorkKind.Approve)*2.7+Action(WorkKind.Test)*1.8+
                           Petting*3.3+Return*3.7+Stretch*2.1+(Pair==null?0:-3.54*Pair.Bliss+2.7*Pair.Paw))*dt;
                Beat=(2.39+.094*Slot)*Tau*f+1.18*Math.Sin(.98*f)+
                     3.2*(1-Math.Exp(-4.8*age))+integral;
                double blink=f/(3.91+.22*Slot)+.048*Math.Sin(f)+.36;
                Blink=Motion.Pulse((blink-Math.Floor(blink))*4,.083,.112,.23);
                double pleased=Action(WorkKind.Done)*Motion.Pulse(now-transition-.08,.16,.34,.62);
                Blink=Math.Max(Blink,Math.Max(pleased,Motion.Pulse(now-contact-.067,.081,.171,.312)));
                twinkle=.5+.5*Math.Cos(4.3*f);
            }
            static double Focus(double t)
            {
                return .5+.5*Math.Tanh(2.2*Math.Sin(1.31*t+.64*Math.Sin(.61*t))+.84*Math.Sin(2.7*t));
            }
            void Attend(double dt,double pointerX,double pointerY)
            {
                // The irises lead the neck. At close range draw attention to
                // the cursor gently without snapping through the centre.
                double examine=Action(WorkKind.Read)+Action(WorkKind.Write);
                double peep=Focus(Clock+.135);
                double yaw=1.18*Focus(Clock)-.14-.2*examine-.36*Action(WorkKind.Approve)+.245*Peek;
                double gaze=-.83+1.8*peep+.19*Math.Sin(7*Clock)*examine;
                double down=Lerp(-.4,.54,level)*peep+.24*Math.Cos(2.3*Clock)+examine*.81+.24*Peek-.26*Stretch;
                double dx=(pointerX-X)*Sign,dy=pointerY-Y+18*Size;
                double range=Math.Sqrt(110+dx*dx+dy*dy);
                double weight=(1-Blend(range,26,84))*(1-turn)*Blend(path,.62,.98);
                double watch=turn*Blend(path,.06,.64);
                Spring(ref Gaze,ref eyeSpeedX,Lerp(Lerp(gaze,.88,watch),dx/range,weight),42,dt);
                Spring(ref Down,ref eyeSpeedY,Lerp(Lerp(down,Lerp(-.66,.87,level),watch),dy/range,weight),35,dt);
                Spring(ref Look,ref neckSpeed,Lerp(Lerp(yaw,.83,watch),.51+.59*dx/range,weight),15,dt);
            }
            void Flight(double now,double dt,double tilt)
            {
                double f=Clock,slow=1.17*f+.19*Math.Sin(2*f);
                // Every helper has a unique rhythm even when they all start
                // together. The nearest part of each orbit is slightly larger.
                depth=Math.Sin((.772+.032*Slot)*f+.27*Math.Sin(slow));
                double far=Math.Max(0,-depth);
                double lift=4.64*Math.Sin(1.63*f+.36*Math.Cos(2.8*f))+1.18*Math.Sin(Beat-.72);
                double distance=4.48*Math.Sin(slow)+3.3*Math.Cos(1.84*f);
                // The train and curled tail are wider than the shoulders. Stay
                // out by the open air, then arc around the tip of the wing.
                double side=Slot&1;
                double x=Lerp(65.2-2.1*side+.67*distance,81+distance+13*far*far,level)-11*rising;
                double y=Lerp(254-9*side+9*depth,112+13*depth,level)+lift;
                double touch=now-contact;
                double tap=3*Motion.Pulse(touch,.074,.092,.198)-8.5*Motion.Pulse(touch-.074,.191,.255,.58)
                           +1.35*Motion.Pulse(touch-.482,.129,.147,.29);
                double read=Action(WorkKind.Read),write=Action(WorkKind.Write),wait=Action(WorkKind.Approve);
                y+=tap*(1-turn)+2.4*Peek-4.1*Stretch+read*(2+1.4*Math.Sin(3.21*f))-wait*(3+2.29*Math.Sin(5.8*f));
                x+=write*1.9*Math.Sin(4.43*f)+1.2*Petting;
                double target=Math.Max(-4,Math.Min(4,tilt*.72));
                Spring(ref lag,ref dragSpeed,target,9,dt);

                // A staggered, charged launch. The vertical parabola crests
                // before the upper landing; the lower flights first arc out.
                double k=4*path*(1-path);
                double arc=Lerp(Lerp(-14+4*side,4,turn),Lerp(37-4*side,-12,turn),level);
                double climb=(y-OriginY-4*arc*(1-2*path))*pathRate-142*rising*path;
                double rootX=Lerp(OriginX,x,path)-Lerp(19-3*side,16+2.4*side,level)*k;
                double rootY=Lerp(OriginY,y,path)-arc*k;
                Size=(.444+.047*depth+.009*Math.Sin(slow))*Blend(path,0,.63)*Lerp(.905-.033*side,1,level);
                double slope=2.36*Peek-2.92*Stretch+3.82*Math.Cos(slow)+2.65*Math.Sin(2.2*f)+2.9*Math.Cos(1.89*f)+
                             lag*Sign*1.15+read*2.3*Math.Sin(2.42*f)+4.6*Petting;
                Spring(ref Bank,ref bankSpeed,slope+14*Math.Tanh(climb/155),16.8,dt);
                // The flight corridor narrows beside the book or keyboard.
                // Ease into it before crossing the prop's vertical range.
                double narrow=Blend(rootY+54*Size,115,141)*(1-Blend(rootY-74*Size,238,266));
                Size*=1-.094*narrow;
                double outside=35+74*Size,inside=Lerp(125,96.5,narrow)-54*Size;
                double local=LowerBound(rootX-lag*Sign*path,outside);
                X=ScreenX(-LowerBound(-local,-inside));
                Y=LowerBound(rootY,60+73*Size);
                Front=level<.98 || path<.985 || depth>-.33;
            }
            internal bool Step(double now,double dt,double tilt,double px=10000,double py=10000)
            {
                if(Key==null)return false;
                if(now<born){Size=0;return true;}
                if(Retiring && now>=start+span+.327){
                    Key=null;Size=0;
                    if(Queued==null)return false;
                    Begin(Queued,QueuedKind,now,0,Upper);
                }
                double step=Math.Max(0,Math.Min(.12,dt));
                age=now-born;
                Transfer(now,step);
                Altitude(now);
                Gesture(now,step);
                Flight(now,step,tilt);
                Attend(step,px,py);
                if(Pair!=null)Pair.Flight(this);
                mist.Record(now,X-Sign*3*Size,Y+5*Size,Math.Abs(pathRate)+.75*rising);
                return true;
            }
            internal bool Matches(double x,double y)
            {
                if(Key==null || Retiring || Size<.145)return false;
                double a=-Bank*Math.PI/180;
                double dx=(x-X)*Sign/Size,dy=(y-Y)/Size;
                double u=Math.Cos(a)*dx-Math.Sin(a)*dy,v=Math.Sin(a)*dx+Math.Cos(a)*dy;
                if(Canvas.HasFrame)return Canvas.Contains(u,v) || (Hand.HasFrame && Hand.Contains(u,v));
                double h=(u-7)/36, j=(v+21)/34;
                if(h*h+j*j<=1)return true;
                h=(u+9)/37;j=(v-14)/33;
                if(h*h+j*j<=1)return true;
                return u<-24 && u>=-53 && v>=-20 && v<=13;
            }
            void Glimmer(DrawingContext d)
            {
                double power=Math.Max(charge,bloom);
                if(power<=.001)return;
                double px=ScreenX(OriginX),py=OriginY;
                double winding=windup;
                double progress=bloom>charge?disperse:winding;
                double radius=bloom>charge?9+25*progress:7+12*(1-winding)+14*Blend(age,.218,.535);
                HatchArt.Flash(d,px,py,1.17*power);
                HatchArt.Twinkle(d,px,py,power*(.94-.29*disperse),progress*79,false);
                for(int i=0;i<5;i++){
                    double a=i*Tau/5+.5+1.49*progress+.525*Slot;
                    double dist=radius*(i%2==0?.8:1);
                    double x=px+Sign*dist*Math.Cos(a),y=py+.81*dist*Math.Sin(a)-9*disperse;
                    HatchArt.Twinkle(d,x,y,(.17+.13*(i%3))*power,a*32,i%3!=2);
                }
            }
            internal void Draw(DrawingContext d,bool front,double scale,bool interactive)
            {
                if(Key==null)return;
                if(front)Glimmer(d);
                else mist.Draw(d);
                if(Size<.008 || front!=Front)return;
                double glint=Math.Sin(Math.PI*path);
                if(glint>.01)HatchArt.Twinkle(d,X-Sign*24*path,Y+10*path,.25*glint,16,false);
                HatchArt.Push(d,X,Y,Size*Sign,Size,Bank*Sign);
                HatchRig.Draw(d,this,scale,interactive);
                HatchArt.Twinkle(d,-39,48,.31*twinkle,10,true);
                d.Pop();
            }
        }

        readonly Flier[] fleet={new Flier(0),new Flier(1),new Flier(2),new Flier(3)};
        double lastStart=-10,cursorX=10000,cursorY=10000;
        internal int VisibleCount
        {
            get{
                int count=0;
                foreach(var b in fleet)if(b.Key!=null)count++;
                return count;
            }
        }
        void Launch(Flier b,string key,WorkKind kind,double now,double stagger){
            var other=fleet[b.Slot^2];
            bool high=other.Key==null || !other.Upper;
            if(!high)stagger=Math.Max(stagger,other.RiseDelay(now));
            b.Begin(key,kind,now,stagger,high);
        }
        internal void Set(string key,WorkKind kind,double now)
        {
            if(string.IsNullOrEmpty(key))return;
            HatchRig.Prepare();
            Flier empty=null,later=null;
            foreach(var b in fleet){
                if(key==b.Key){b.Request(kind,now);return;}
                if(key==b.Queued){b.QueuedKind=kind;return;}
                if(b.Key==null && b.Queued==null && (empty==null || (fleet[empty.Slot^2].Key!=null && fleet[b.Slot^2].Key==null)))empty=b;
                if((b.Retiring || b.Pair!=null && b.Pair.Reserved) && b.Queued==null && later==null)later=b;
            }
            if(empty!=null){
                double stagger=Math.Min(.498,Math.Max(0,lastStart+.159-now));
                lastStart=now+stagger;
                Launch(empty,key,kind,now,stagger);
            }else if(later!=null){
                later.Queued=key;later.QueuedKind=kind;
            }
        }
        internal Flier Find(string key){
            if(key!=null)foreach(var b in fleet)if(b.Key==key)return b;
            return null;
        }
        internal void Retire(string key,double now)
        {
            if(string.IsNullOrEmpty(key))return;
            foreach(var b in fleet){
                if(key==b.Queued)b.Queued=null;
                if(key==b.Key)b.End(now);
            }
        }
        internal void Clear(double now)
        {
            foreach(var b in fleet){
                b.Queued=null;
                if(b.Key!=null)b.End(now);
            }
            lastStart=-10;
        }
        internal void Pet(string key,double now)
        {
            if(string.IsNullOrEmpty(key))return;
            foreach(var b in fleet)if(b.Key==key)b.Touch(now);
        }
        // Both input and rendering use Dragon.Draw's 320-wide canvas.
        internal void GazeAt(double x,double y)
        {
            cursorX=x>=-200 && x<=520?x:10000;
            cursorY=y>=-200 && y<=600?y:10000;
        }
        internal bool Update(double now,double dt,double tilt)
        {
            // A task can resume while a successor is waiting on its slot.
            // Move that reservation to another vacated path without moving
            // either active helper or retaining an ever-growing task list.
            foreach(var b in fleet){
                if(b.Queued==null || b.Retiring)continue;
                foreach(var free in fleet){
                    if(free.Queued!=null || (free.Key!=null && !free.Retiring))continue;
                    if(free.Key==null)Launch(free,b.Queued,b.QueuedKind,now,0);
                    else{free.Queued=b.Queued;free.QueuedKind=b.QueuedKind;}
                    b.Queued=null;
                    break;
                }
            }
            bool busy=false;
            foreach(var b in fleet){
                var other=fleet[b.Slot^2];
                if(!b.Upper && other.Key==null && other.Queued==null)b.Rise(now);
                busy|=b.Step(now,dt,tilt,cursorX,cursorY);
            }
            return busy;
        }
        internal void Draw(DrawingContext d,bool foreground,double scale=1,bool interactive=false)
        {
            foreach(var b in fleet)b.Draw(d,foreground,scale,interactive);
        }
        internal string Hit(double x,double y)
        {
            for(int k=0;k<2;k++)
                for(int n=fleet.Length-1;n>=0;n--)
                    if(fleet[n].Front==(k==0)&&fleet[n].Matches(x,y))return fleet[n].Key;
            return null;
        }
    }
}
