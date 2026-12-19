using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Media;
namespace Frostwing {
    class ModelTest {
        static double D(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
        static void Cross(string file){
            LiveModel p=null;
            double dxy=0,da=0;
            int n=0;
            foreach(string line in File.ReadLines(file)){
                if(line.Length==0)continue;
                string[] row=line.Split('\t');
                if(row[0]=="pose"){
                    p=new LiveModel();
                    for(int j=2;j<row.Length;j+=2)p.Set(row[j],D(row[j+1]));
                    p.Update();
                } else {
                    var mesh=p.Meshes[int.Parse(row[0])];
                    if(mesh.Id!=row[1])throw new Exception("Unexpected mesh id "+mesh.Id);
                    da=Math.Max(da,Math.Abs(mesh.Alpha-D(row[2])));
                    for(int j=4;j<row.Length;j+=3){
                        int id=int.Parse(row[j]);
                        for(int k=0;k<2;k++){
                            double error=Math.Abs(512.0+512.0*mesh.XY[id*2+k]-D(row[j+k+1]));
                            if(error>.003 && error>dxy)Console.WriteLine("{0} vertex {1}, axis {2}, dx {3:F6} actual {4} reference {5}",mesh.Id,id,k,error,512.0+512.0*mesh.XY[id*2+k],row[j+k+1]);
                            dxy=Math.Max(dxy,error);
                        }
                        n++;
                    }
                }
            }
            Console.WriteLine("{0} positions checked, max delta {1:F5} px, alpha {2:F5}",n,dxy,da);
            if(dxy>.03 || da>.001 || n<120)throw new Exception("Cross-runtime mismatch.");
        }
        static void PositiveFaces(LiveModel model){
            foreach(var part in model.Meshes)if(part.Alpha>.04){
                var xy=part.XY;var idx=part.Indices;
                for(int i=0;i<idx.Length;i+=3){
                    int a=idx[i]*2,b=idx[i+1]*2,c=idx[i+2]*2;
                    double signed=(xy[b]-xy[a])*(xy[c+1]-xy[a+1])-(xy[b+1]-xy[a+1])*(xy[c]-xy[a]);
                    if(!(signed>0))throw new Exception("Folded triangle in "+part.Id+" at "+model.SpinDegrees);
                }
            }
        }
        static void IdleCheck(){
            int poses=0,angles=0;
            var m=new Motion(new Gaze(619)){EnableIdle=false};
            Puppet.Load();
            var model=Puppet.Model;
            m.Advance(0,0,0,0);
            for(int i=0;i<Idle.Count;i++){
                m.PlayNext(i);
                int frames=(int)(Idle.Duration(i)*30)+15;
                for(int f=0;f<frames;f++){
                    m.Advance(m.Time+1d/30,78,-38,0);
                    Puppet.Drive(m);PositiveFaces(model);
                    poses++;
                }
            }
            for(int i=0;i<6;i++){
                if(i<3)m.StartSpin();else m.StartWalk(i==4?-172:191,true);
                for(int f=0;f<(i<3?154:563);f++){
                    m.Advance(m.Time+1d/60,1600*Math.Cos(f/56d+i),1000*Math.Sin(f/62d),0);
                    Puppet.Drive(m);PositiveFaces(model);
                    angles++;
                }
            }
            Console.WriteLine("{0} gesture frames and {1} walking and spin frames with positive triangle areas.",poses,angles);
        }
        static void WalkCheck(){
            int checks=0;
            for(int left=-1920;left<=0;left+=1920)
            foreach(int width in new[]{256,352,480,600,720})
            foreach(int dir in new[]{-1,1})
            foreach(double choice in new[]{0,.5,1}){
                int right=left+1600;
                for(int home=left;home<=right-width;home+=197){
                    int x=home, next=dir;
                    for(int i=0;i<15;i++){
                        int target=WalkCycle.Destination(x,home,width,left,right,next,choice);
                        if(target<left || target+width>right || Math.Abs(target-home)>1.28*width+.501 || target==x)
                            throw new Exception("Stroll out of bounds or stalled.");
                        next=-Math.Sign(target-x);x=target;checks++;
                    }
                }
            }
            if(WalkCycle.Destination(0,0,300,0,306,1,.5)!=0)throw new Exception("No room");
            double maxSlip=0,peak=0;
            int contacts=0;
            foreach(double length in new[]{-216.0,329.3,-81.4,235.0})
            foreach(int rate in new[]{30,60,144}){
                string side=length>0?"R":"L";
                var front=Array.Find(Puppet.Model.Meshes,s=>s.Id=="ArtMeshNearStep"+side);
                var back=Array.Find(Puppet.Model.Meshes,s=>s.Id=="ArtMeshFarStep"+side);
                Motion m=new Motion(new Gaze(19)){EnableIdle=false};
                m.Advance(0,0,0,0);
                if(!m.StartWalk(length))throw new Exception("Start walk");
                WalkCycle g=m.Walk;
                int old=-1;
                double footX=0,footY=0,x=0;
                for(int n=1;n<=Math.Ceiling((g.Duration+.3)*rate);n++){
                    double t=n/(double)rate;
                    m.Advance(t,-460,115,0);
                    if((g.X-x)*Math.Sign(length)<-1e-7 || Math.Abs(g.X-x)>(1+.064*Math.PI)*40/(WalkCycle.Period*rate)+.00001)throw new Exception("Unexpected velocity "+(g.X-x)*rate);
                    x=g.X;
                    peak=Math.Max(peak,Math.Max(Math.Abs(g.Front),Math.Abs(g.Back)));
                    if(g.FrontLift*g.BackLift>1e-8 || peak>1.000001)throw new Exception("Both feet raised or joint clipped.");
                    if(t<WalkCycle.Prepare || t>g.Duration-WalkCycle.Settle)continue;
                    int step=(int)((t-WalkCycle.Prepare)/WalkCycle.Period);
                    Puppet.Drive(m);
                    var foot=g.FrontMoving?back:front;
                    if(foot.Alpha<.999 || g.Profile<.999 || Math.Abs(g.Yaw-90*Math.Sign(length))>.01)
                        throw new Exception("Moving before body is sideways");
                    int j=foot.XY.Length-12;
                    double xx=g.X+160*foot.XY[j],yy=160*foot.XY[j+1];
                    if(old!=step){
                        footX=xx;footY=yy;old=step;contacts++;
                    }
                    maxSlip=Math.Max(maxSlip,Math.Max(Math.Abs(xx-footX),Math.Abs(yy-footY)));
                }
                if(Math.Abs(g.X-length)>1e-8 || g.Active || g.Blend!=0)throw new Exception("Walk did not finish at destination.");
                if(!m.StartWalk(-length))throw new Exception("Return walk");
                for(int frame=0;frame<92;frame++)m.Advance(m.Time+.016,0,0,0);
                double stopped=g.X;
                if(rate==30)m.PickUp();else if(rate==60)m.Tap(false);else m.StartSpin();
                for(int frame=0;frame<36;frame++)m.Advance(m.Time+.016,0,0,0);
                if(g.Active || g.Blend!=0 || stopped!=g.X)throw new Exception("Walk interruption");
            }
            Console.WriteLine("{0} routes, {1} contacts at 30/60/144 Hz. Peak normalized stride {2:F4}, max planted sole drift {3:F4} stage px.",checks,contacts,peak,maxSlip);
            if(maxSlip>.12 || contacts<80 || peak<.8)throw new Exception("Foot contact check failed");
        }
        static void PivotCheck(){
            int samples=0,changes=0;
            foreach(int dir in new[]{-1,1})foreach(int hz in new[]{30,60,144}){
                Motion m=new Motion(new Gaze(879)){EnableIdle=false};
                WalkCycle g=m.Walk;
                m.Advance(0,0,0,0);
                if(!m.StartWalk(207*dir,true))throw new Exception("Return start");
                double last=0,previous=0;
                for(int n=1;n<=Math.Ceiling(g.Duration*hz);n++) {
                    double t=n/(double)hz;
                    m.Advance(t,900,-300,0);
                    Puppet.Drive(m);
                    double angle=g.Yaw*dir;
                    if(Math.Abs(angle-previous)>348.0/hz+.001)throw new Exception("Sudden change in bearing");
                    if(t>=g.OutboundEnd && t<=g.OutboundEnd+WalkCycle.TurnTime){
                        if(Math.Abs(g.X*dir-207)>1e-6 || angle>previous+.0001)throw new Exception("Pivot slid or reversed");
                        samples++;
                        if(previous>0 && angle<=0)changes++;
                    }
                    if(Math.Abs(g.X-last)>1e-6 && (g.Profile<.999 || Math.Sign(g.X-last)!=Math.Sign(g.Yaw)))
                        throw new Exception("Foot motion and body disagree.");
                    if(!Array.Exists(Puppet.Model.Meshes,s=>s.Alpha>.24))throw new Exception("Invisible turn");
                    previous=angle;last=g.X;
                }
                if(g.X!=0 || g.Active || g.Profile!=0 || g.Yaw!=0)throw new Exception("Return did not settle.");
            }
            if(changes!=6)throw new Exception("Missing half-turn");
            Console.WriteLine("{0} stationary turning samples, {1} smooth reversals with matched headings.",samples,changes);
        }
        static void FollowThrough(){
            string[] axes={"ParamArmR","ParamWristR","ParamSkirt","ParamTailCurl"};
            var r=new LiveModel();
            foreach(int hz in new[]{30,60,144})foreach(int sign in new[]{-1,1}){
                var walk=new WalkCycle();
                walk.Start(0,sign*194,true);
                var crest=new double[axes.Length];
                var peak=new double[axes.Length];
                for(int f=1;f/(double)hz<walk.OutboundEnd+WalkCycle.TurnTime;f++){
                    double t=f/(double)hz;
                    walk.Update(t);
                    double local=t-walk.OutboundEnd;
                    if(local<.43 || local>1.345)continue;
                    walk.Apply(r);
                    for(int j=0;j<axes.Length;j++){
                        double v=Math.Abs(r.Get(axes[j]));
                        if(v>crest[j]){crest[j]=v;peak[j]=local;}
                    }
                }
                for(int j=0;j<axes.Length;j++){
                    if(crest[j]<.115 || crest[j]>.7)throw new Exception("Wrong turn amplitude on "+axes[j]);
                    if(j>0 && (peak[j]<=peak[j-1] || peak[j]-peak[j-1]>.101))throw new Exception("Missing delay on "+axes[j]);
                }
                if(hz==60 && sign>0)Console.WriteLine("Pivot peak times, shoulder {0:F3}, wrist {1:F3}, train {2:F3}, tip {3:F3} s.",peak[0],peak[1],peak[2],peak[3]);
            }
            double prior=0;
            for(int i=1;i<=3600;i++){
                double theta=i*.1, now=Puppet.Bearing(theta);
                if(now-prior<.05 || now-prior>.15 || (i%900==0 && Math.Abs(now-theta)>1e-7))
                    throw new Exception("Nonuniform projection at "+theta);
                prior=now;
            }
        }
        static void GestureSequence(){
            foreach(double gap in new[]{.072,.156,.302,.475}){
                var m=new Motion(new Gaze(812)){EnableIdle=false};
                m.Advance(0,25,2,0);
                m.QueueTap(true,.5);
                for(int i=1;i/120d<gap;i++){
                    m.Advance(i/120d,25,2,0);Puppet.Drive(m);
                    if(m.Mood>=0 || Puppet.Model.Get("ParamEyeLOpen")<.69)throw new Exception("Double click started a single reaction.");
                }
                m.StartSpin();
                for(int i=1;i<=169;i++) {
                    m.Advance(gap+i/60d,25,2,0);Puppet.Drive(m);
                    if(m.Mood>=0 || m.BubbleAlpha>.0001)throw new Exception("Delayed click leaked into a twirl.");
                }
                m.QueueTap(true,.5);
                m.Advance(m.Time+.091,25,2,0);
                if(m.Touch<.6)throw new Exception("Missing immediate touch response");
                m.Advance(m.Time+.444,25,2,0);
                if(m.Mood!=0 || String.IsNullOrEmpty(m.Message))throw new Exception("Single tap failed");
            }
            Console.WriteLine("Single reaction and double tap separation checks passed.");
        }
        static double Center(LiveModel.Shape s) {
            return 256*(s.XY[0]+s.XY[s.XY.Length-2]);
        }
        static void SharedHeading(){
            // Test the authored MOC in isolation. Moving the single revolution
            // slider has to articulate the model, with all other axes at rest.
            var r=new LiveModel();
            string[] marks={"Head","CrownBack","Bridge","Forelock","IrisL","IrisR","Bodice","SilkBinding",
                "FrontPleat","ShoulderBaseL","ShoulderBaseR","FingersFrontL","RadiusFrontR",
                "BeltFlowerL","ForwardShoe","MantleWingR","LowerTailR"};
            foreach(var shape in r.Meshes)
                if(!r.Uses(shape,"ParamSpin"))throw new Exception("Missing turn binding on "+shape.Id);
            var parts=Array.ConvertAll(marks,id=>Array.Find(r.Meshes,p=>p.Id=="ArtMesh"+id));
            var delta=new double[marks.Length];
            r.Update();
            var baseXY=Array.ConvertAll(parts,p=>(float[])p.XY.Clone());
            foreach(double angle in new[]{8.0,16,23,39,54,78,90,116,144,180,237,290,329,345,352,360}){
                r.Set("ParamSpin",angle);r.Update();
                for(int i=0;i<marks.Length;i++){
                    var mesh=parts[i];
                    if(mesh.Alpha<.15) continue;
                    for(int j=0;j<mesh.XY.Length;j+=2){
                        double dx=512*Math.Abs((double)mesh.XY[j]-baseXY[i][j]);
                        if(angle==360 && dx>.008)throw new Exception("Turn seam in "+marks[i]);
                        delta[i]=Math.Max(delta[i],dx);
                    }
                }
            }
            for(int i=0;i<marks.Length;i++)
                if(delta[i]<.32)throw new Exception(marks[i]+" stayed fixed with ParamSpin.");
            Console.WriteLine("{0} mesh bindings share one bearing. {1} visible landmarks move with ParamSpin alone and close at 360 degrees.",r.Meshes.Length,marks.Length);
        }
        static void InterruptedTurns(){
            var live=new LiveModel();
            int samples=0;
            foreach(int dir in new[]{-1,1})foreach(int hz in new[]{30,60,144})
            foreach(double when in new[]{.4,.55,.76,.98,1.45,2.22,3.79,3.96,4.23,4.49,4.77,6.81}){
                var g=new WalkCycle();
                g.Start(0,160*dir,true);
                for(int i=1;i<=Math.Ceiling(hz*when);i++)g.Update(Math.Min(when,i/(double)hz));
                double x=g.X,prior=g.Yaw;
                g.Cancel();
                for(int i=0;i<=.65*hz;i++){
                    g.Update(when+i/(double)hz);g.Apply(live);
                    double a=g.Yaw;
                    if(Math.Abs(x-g.X)>1e-6||Math.Abs(a)>Math.Abs(prior)+1e-6||a*prior<-.001)
                        throw new Exception("Interrupted walk reversed twice.");
                    double p=Motion.Ease((Math.Abs(a)-51)/39);
                    double h=Motion.Ease((Math.Abs(a)-43)/45);
                    if(Math.Abs(live.Get("ParamProfile")-p*Math.Sign(a))>.0001 ||
                       Math.Abs(live.Get("ParamHem")-p*h)>.0001)
                       throw new Exception("Skirt slipped away from the stance.");
                    if(g.Blend>.01){
                        double angle=live.SpinDegrees;
                        if(Math.Abs((angle>180?angle-360:angle)-a)>.0001)
                            throw new Exception("Model kept a stale heading after a tap.");
                    }
                    samples++;prior=a;
                }
                if(g.Blend!=0||g.Yaw!=0||g.Profile!=0)throw new Exception("Interrupted turn did not finish.");
            }
            Console.WriteLine("{0} interrupted motion samples kept the hem and legs in phase with the shoulders.",samples);
        }
        static void LookAhead(){
            LiveModel r=Puppet.Model;
            int samples=0,blinks=0;
            foreach(int dir in new[]{1,-1})foreach(int hz in new[]{30,60,144}){
                Motion m=new Motion(new Gaze(901)){EnableIdle=false};
                WalkCycle g=m.Walk;
                for(int i=0;i<=hz;i++)m.Advance(i/(double)hz,-700*dir,130,0);
                if(!m.StartWalk(dir*207,true))throw new Exception("Stroll rejected.");
                LiveModel.Shape iris=Array.Find(r.Meshes,s=>s.Id=="ArtMeshIris"+(dir>0?"L":"R"));
                LiveModel.Shape white=Array.Find(r.Meshes,s=>s.Id=="ArtMeshSclera"+(dir>0?"L":"R"));
                double[] onset=new double[6];
                double x0=0,x1=0,prior=0,prev=0;
                for(int n=1;n<=Math.Ceiling((g.Duration+.23)*hz);n++){
                    double t=n/(double)hz;
                    m.Advance(1+t,-700*dir,130,0);
                    Puppet.Drive(m);
                    double gx=r.Get("ParamEyeBallX")*dir,body=g.Yaw*dir;
                    double actual=(r.SpinDegrees>180?r.SpinDegrees-360:r.SpinDegrees)*dir;
                    if(Math.Abs(actual-body)>.0001)throw new Exception("Walk and model headings differ.");
                    if(Math.Abs(body)>5 && Math.Abs(body)<85 && Math.Abs(r.Get("ParamAngleX"))>.01)
                        throw new Exception("Secondary head yaw during a pivot.");
                    double dt=t-g.OutboundEnd,end=t-g.Duration+WalkCycle.Settle;
                    if(Math.Abs(prior-actual)>326.0/hz+.005)throw new Exception("Turn jumped "+actual+" after "+prior);
                    prior=actual;
                    if(t<WalkCycle.Prepare){
                        if(gx>.8 && onset[0]==0)onset[0]=t;
                        if(body>1 && onset[1]==0)onset[1]=t;
                    }
                    if(dt<-.004)x0=(Center(iris)-Center(white))*dir;
                    if(dt>=0 && dt<WalkCycle.TurnTime){
                        if(gx<-.8 && onset[2]==0)onset[2]=dt;
                        if(body<89 && onset[3]==0)onset[3]=dt;
                        if(dt<.157)x1=(Center(iris)-Center(white))*dir;
                        if(dt>.03 && body>prev+.001)throw new Exception("Model changed its mind in mid-turn.");
                        prev=body;
                    }
                    if(end>0 && end<WalkCycle.Settle){
                        if(gx>.64 && onset[4]==0)onset[4]=end;
                        if(body>-89 && onset[5]==0)onset[5]=end;
                    }
                    if(g.Active && !g.FreeBlink) {
                        if(r.Get("ParamEyeLOpen")<.58 || r.Get("ParamEyeROpen")<.58)throw new Exception("Blink during rotation.");
                        if(r.Orbit>.999 && !Array.Exists(r.Meshes,s=>s.Id.StartsWith("ArtMeshIris") && s.Alpha>.98))
                            throw new Exception("No unoccluded iris.");
                        samples++;
                    }else if(g.FreeBlink && r.Get("ParamEyeLOpen")<.32)blinks++;
                }
                for(int i=0;i<6;i+=2)
                    if(!(onset[i]>0 && onset[i]+.04<onset[i+1]))
                        throw new Exception("Gaze sequence "+String.Join(", ",onset));
                if(x0-x1<2.35)throw new Exception("Iris did not move relative to its own socket. travel="+(x0-x1)+"");
                Console.WriteLine("{0} Hz, direction {1}, turn gaze/full body {2:F3}/{3:F3}s. Actual eye travel {4:F2}.",hz,dir,onset[2],onset[3],x0-x1);
                var spin=new Motion(new Gaze(211)){EnableIdle=false};
                spin.Advance(0,0,0,0);spin.StartSpin();
                double sight=0,turn=0,last=0;
                for(int i=1;i<Motion.SpinSeconds*hz;i++){
                    double t=i/(double)hz;
                    spin.Advance(t,-900,40,0);Puppet.Drive(spin);
                    if(r.Get("ParamEyeBallX")>.8 && sight==0)sight=t;
                    if(r.SpinDegrees>1 && turn==0)turn=t;
                    if(r.SpinDegrees<last-.001 || r.SpinDegrees-last>521.0/hz)throw new Exception("Irregular spin");
                    if(r.Orbit>.999 && (r.Get("ParamEyeLOpen")<.6 || r.Get("ParamEyeROpen")<.6))throw new Exception("Blink in twirl");
                    last=r.SpinDegrees;
                }
                if(!(sight>0 && sight+.04<turn && last>359.99))throw new Exception("Eye lead missing from spin.");
            }
            if(blinks<3)throw new Exception("Straight walking never blinks.");
            Console.WriteLine("{0} open-eye turn samples, {1} natural blink samples on straight paths. All gaze checks passed.",samples,blinks);
        }
        [STAThread] static int Main(string[] args){
            try{return Verify(args);}
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
        static void CheckHitAreas(LiveModel model){
            LiveModel.Shape body=Array.Find(model.Meshes,mesh=>mesh.Id=="ArtMeshBody");
            if(body==null)throw new Exception("Missing Body hit area");
            for(int i=0;i<=360;i++){
                Puppet.Bearings(model,true,i);
                model.Update();
                double l=1,b=-1,r=-1,t=1;
                for(int j=0;j<body.XY.Length;j+=2){
                    double x=body.XY[j],y=body.XY[j+1];
                    l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                }
                if(body.Alpha<.99 || (r-l)*512<85 || (b-t)*512<224 || l>=0 || r<=0)
                    throw new Exception("Truncated torso click area at angle "+i);
            }
            Puppet.Bearings(model,false,0);
            model.Update();
            Console.WriteLine("Full Body hit area at all 361 sampled headings.");
        }
        static void TimingCheck(){
            foreach(int rate in new[]{30,60,75,90,120,144}){
                var gate=new RefreshGate();
                int count=0;
                for(int i=0;i<rate*8;i++){
                    double t=(double)i/rate;
                    bool active=i>=rate*5;
                    bool visible=gate.Repaint(active,t);
                    if(active && !visible)throw new Exception("Refresh gate missed an action");
                    if(visible && !active)count++;
                }
                if(count<120 || count>191)throw new Exception("Idle cadence outside range: "+count);
            }
            var state=new Motion(new Gaze(683)){EnableIdle=true};
            var timeGate=new RefreshGate();
            int total=0,slow=0;
            for(int i=0;i<1080;i++){
                double t=i/60.0;
                bool active=state.Advance(t,500,112,0);
                if(!timeGate.Repaint(active,t)){
                    if(state.Eyes.Active || state.Limbs.MovingFast || state.Walk.Active || state.Spinning)
                        throw new Exception("Delayed gaze or limb animation.");
                    slow++;
                }
                total++;
            }
            if(!state.Advance(18.0,-600,112,0) || !timeGate.Repaint(true,18.0))
                throw new Exception("First pointer change must trigger a redraw.");
            Console.WriteLine("Quiet cadence at 30/60/75/90/120/144 Hz, all active frames kept. Saved {0}/{1} raster passes during 18s of standby.",slow,total);
        }
        static int Verify(string[] args){
            TimingCheck();
            IdleCheck();
            if(args.Length>0)Cross(args[0]);
            Puppet.Load();

            WalkCheck();
            PivotCheck();
            FollowThrough();
            SharedHeading();
            InterruptedTurns();
            LookAhead();
            GestureSequence();
            var p=Puppet.Model;
            CheckHitAreas(p);
            if(!p.HasTurn || p.Meshes.Length<110)throw new Exception("Missing model parts");
            var vis=new DrawingVisual();
            var timer=new Stopwatch();
            foreach(double scale in new[]{.84375,1.0,1.375,1.875,2.35}){
                Motion m=new Motion(new Gaze(123)){EnableIdle=false};
                for(int i=0;i<=66;i++)m.Advance(i/60.0,-1000,-1000,0);
                int samples=0,holds=0;
                double angle=-1;
                double[] cost=new double[240];
                for(int i=0;i<cost.Length;i++){
                    if(i==90)m.StartSpin();
                    m.Advance(1.1+(i+1)/60.0,900*Math.Sin(.12*i),740*Math.Cos(.12*i),0);
                    timer.Restart();
                    using(var d=vis.RenderOpen())Dragon.Draw(d,m,scale,true);
                    timer.Stop();
                    cost[i]=timer.Elapsed.TotalMilliseconds;
                    if(p.SpinDegrees>0 && p.SpinDegrees<360){
                        if(p.SpinDegrees<=angle)holds++;
                        angle=p.SpinDegrees;
                        ++samples;
                        double opacity=0;
                        foreach(var s in p.Meshes) if(!s.IsMask && s.Id.IndexOf("Iris")<0)opacity+=s.Alpha*(1-opacity);
                        if(opacity<.998)throw new Exception("Opacity dip at "+angle);
                    }
                }
                Array.Sort(cost);
                Console.WriteLine("scale {0:F3} - 240 render calls, median {1:F2}, p95 {2:F2}, worst {3:F2} ms. {4} active turn samples, {5} holds.",
                    scale,cost[120],cost[228],cost[239],samples,holds);
                if(holds!=0 || samples<88)throw new Exception("Uneven turn.");
            }
            return 0;
        }
    }
}
