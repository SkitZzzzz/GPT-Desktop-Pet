using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

namespace Frostwing {
    internal sealed partial class WorkPose {
        static int[] ReadGrip(HandSurface surface,FingerKeys.Key key){
            var drawing=new DrawingGroup();
            using(var dc=drawing.Open())surface.Draw(dc,key);
            var bitmap=(BitmapSource)((ImageDrawing)drawing.Children[0]).ImageSource;
            var pixels=new int[bitmap.PixelWidth*bitmap.PixelHeight];
            bitmap.CopyPixels(pixels,4*bitmap.PixelWidth,0);
            return pixels;
        }
        internal static void CheckGripHistory(){
            foreach(int samples in new[]{4,5,7,9}){
                var surface=new HandSurface(samples);
                var key=FingerKeys.Chin.Mirror();
                int[] before=ReadGrip(surface,key);
                // A small movement of the index fingertip should have the
                // same silhouette whether the previous frame was drawn or not.
                key.P[9].X+=.046/samples;
                int[] after=ReadGrip(surface,key);
                int[] direct=ReadGrip(new HandSurface(samples),key);
                bool exercised=false;
                for(int i=0;i<after.Length;i++){
                    if(before[i]!=direct[i])exercised=true;
                    if(after[i]!=direct[i])throw new Exception("Grip depends on prior frame at "+samples);
                }
                if(!exercised)throw new Exception("Subpixel fingertip check made no visible change.");
            }
            Console.WriteLine("Exact fingertip raster after skipped frames at all four resolutions.");
        }
        // Measure the drawn joint model, including all five fingertips.
        internal Point[] ReadJoints(){
            if(!Inked)return null;
            var result=new Point[14];
            for(int s=0;s<2;s++){
                var p=s==0?left:right;
                result[s*7]=body.Transform(p.Elbow);
                result[s*7+1]=body.Transform(p.Wrist);
                for(int i=0;i<5;i++)result[s*7+2+i]=body.Transform(p.Fingers.Digit(p,i));
            }
            return result;
        }
        internal bool Downward(){
            var f=left.Fingers;
            if(!Inked || f.Dominant!=Shape.Chin || f.Confidence<.999)return false;
            Point tip=f.Digit(left,1),ridge=f.Project(left,-7.42,11.42*22.4/21.35);
            if(tip.X-ridge.X<4.1 || tip.Y-ridge.Y<3.4 || left.Wrist.Y-ridge.Y<4.1)
                throw new Exception("The back of the hand must stay above the curled fingertips.");
            return true;
        }
    }

    static class ContinuityTest {
        static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
        static readonly WorkKind[] changes={
            WorkKind.Think, WorkKind.Read, WorkKind.Write, WorkKind.Think,
            WorkKind.Test, WorkKind.Approve, WorkKind.Think, WorkKind.Done,
            WorkKind.Write, WorkKind.Test, WorkKind.Think, WorkKind.Idle};
        static Point[][] Run(int hz,string story,int stride,Point[][] expected){
            bool demo=story=="demo",pair=story=="short",hold=story=="hold";
            var m=new Motion(new Gaze(911)){EnableIdle=false};
            var w=new WorkDirector(m){ShowBanner=false};
            int count=hz*(demo?32:pair?11:hold?16:2*changes.Length);
            if(demo)w.StartDemo(0);
            if(hold)m.Job.Set(WorkKind.Think,0);
            var trace=new Point[count][];
            int down=0,joint=0,checkedFrames=0,connected=0;
            double peak=0,peakAt=0,peakTip=0,tipAt=0,peakAcc=0,peakElbow=0,projected=0;
            double delta=0;
            for(int f=0;f<count;f++){
                double t=(double)f/hz;
                if(pair){
                    if(f==0)w.Receive(new HookEvent("UserPromptSubmit","check","turn","",WorkKind.Start),t);
                    if(f==3*hz)w.Receive(new HookEvent("SubagentStart","check","turn","a",WorkKind.Think),t);
                    if(f==3*hz+(int)Math.Round(.37*hz))w.Receive(new HookEvent("SubagentStop","check","turn","a",WorkKind.Done),t);
                }else if(!demo && !hold && f%(2*hz)==0)m.Job.Set(changes[f/(2*hz)],t);
                double dx=demo?84*Math.Cos(.795*t):19*Math.Sin(.94*t);
                double dy=demo?36*Math.Sin(.88*t):13*Math.Cos(.85*t)-8;
                m.Flight.GazeAt(160+dx,Motion.EyeY+dy);
                if(demo || pair)w.Step(t);
                m.Advance(t,dx,dy,0);
                if(f%stride!=0)continue;
                double tilt=m.Job.Lean+.42*m.Lean+m.Tilt;
                Puppet.Drive(m,2.94*(tilt-m.Tilt)+.57*m.Reach+.47*m.Sway,.14*m.Breath+.075*Math.Sin(3.2*t),tilt);
                Point[] a=trace[f]=m.Job.ReadJoints();
                if(expected!=null)Check((a==null)==(expected[f]==null),"view mismatch on sparse draw");
                if(a==null)continue;
                checkedFrames++;
                if(m.Job.Downward())down++;
                if(pair && t>5.38 && t<6.89){
                    Check(m.Job.Pair.Connected && m.Job.Pair.Lift>.999,"lowered hand on quick completion");
                    Check(a[1].Y<151.5,"unexpected return to waist");
                    connected++;
                }
                for(int j=0;j<a.Length;j++){
                    Check(!Double.IsNaN(a[j].X+a[j].Y),"joint NaN");
                    if(expected!=null)delta=Math.Max(delta,(expected[f][j]-a[j]).Length);
                    if(f<stride || trace[f-stride]==null)continue;
                    Point b=trace[f-stride][j];
                    double v=(a[j]-b).Length*hz/stride;
                    int part=j%7;
                    if(part==0)peakElbow=Math.Max(peakElbow,v);
                    if(part==1){
                        if(v>peak){peak=v;peakAt=t;}
                        double r=(a[j]-a[j-1]).Length;
                        Check(r>10 && r<47,"arm projection at "+t+" = "+r);
                        if(f>=2*stride && trace[f-2*stride]!=null){
                            Vector dv=a[j]-b-(b-trace[f-2*stride][j]);
                            peakAcc=Math.Max(peakAcc,dv.Length*hz*hz/(stride*stride));
                        }
                    }
                    if(part>=2){
                        if(v>peakTip){peakTip=v;tipAt=t;joint=j;}
                        projected=Math.Max(projected,(a[j]-a[j-part+1]).Length);
                    }
                }
            }
            Console.WriteLine("{0} {1}Hz, step {2}, drawn {3}, palm down {4}, elbow {5:F1}/s, wrist {6:F1}/s at {7:F3}, tip {8:F1}/s at {9:F3} (joint {10}), acceleration {11:F0}, sparse delta {12:F5}",
                story,hz,stride,checkedFrames,down,peakElbow,peak,peakAt,peakTip,tipAt,joint,peakAcc,delta);
            Check(down>hz/stride/2,"missing chin pose");
            Check(!pair || connected>hz/stride,"quick completion was not exercised");
            Check(peak<395 && peakTip<760 && peakElbow<220 && projected<29,"joint discontinuity");
            Check(delta<.001,"skipping render frames changed the trajectory");
            return trace;
        }
        static void Interrupt(int hz,bool flight,bool walk){
            var m=new Motion(new Gaze(911)){EnableIdle=false};
            var w=new WorkDirector(m){ShowBanner=false};
            Point[] before=null;
            double wrist=0,tip=0;
            bool seen=false,returned=false;
            for(int i=0;i<hz*12;i++){
                double t=i/(double)hz;
                if(flight){
                    if(i==0)w.Receive(new HookEvent("UserPromptSubmit","test","turn","",WorkKind.Start),t);
                    if(i==3*hz)w.Receive(new HookEvent("SubagentStart","test","turn","a",WorkKind.Think),t);
                }else if(i==0)m.Job.Set(WorkKind.Think,t);
                if(i==(int)Math.Round((flight?4.6:2.7)*hz)){
                    if(walk)Check(m.StartWalk(-112),"walk refused");
                    else m.StartSpin();
                }
                if(flight)w.Step(t);
                m.Advance(t,46*Math.Sin(t*1.2),21*Math.Cos(.92*t),0);
                double tilt=m.Job.Lean+.42*m.Lean+m.Tilt;
                Puppet.Drive(m,2.94*(tilt-m.Tilt)+.57*m.Reach+.47*m.Sway,.14*m.Breath,tilt);
                Point[] joints=m.Job.ReadJoints();
                if(joints==null)seen=true;
                if(seen && joints!=null)returned=true;
                if(before!=null && joints!=null){
                    for(int j=0;j<14;j++){
                        double v=(joints[j]-before[j]).Length*hz;
                        if(j%7==1)wrist=Math.Max(wrist,v);
                        if(j%7>1)tip=Math.Max(tip,v);
                    }
                }
                before=joints;
            }
            Console.WriteLine("Manual {0} during {1}, {2}Hz, wrist {3:F1}/s, tip {4:F1}/s",
                walk?"walk":"spin",flight?"stroke":"thought",hz,wrist,tip);
            Check(seen && returned && !m.Spinning && !m.Walk.Active,"incomplete turn");
            Check(wrist<385 && tip<690,"abrupt withdrawal before a manual turn");
        }
        static void Send(WorkDirector w,string e,double t,string id="",WorkKind k=WorkKind.Think){
            w.Receive(new HookEvent(e,"jitter","turn",id,k),t);
        }
        // Exercise actual irregular ticks, including a 92 ms stall. Completion
        // times straddle the transition from stroking to withdrawing the hand.
        static void VariableTiming(){
            int samples=0,pairs=0,contacts=0;
            double worst=0,tips=0,maxHit=0,maxJaw=0;
            var r=new Random(1256);
            foreach(int variant in new[]{0,1,2}){
                foreach(double delay in new[]{.10,.37,1.7,2.26,2.345,2.355,2.446,2.98,3.16,4.1}){
                    var m=new Motion(new Gaze(911)){EnableIdle=false};
                    var w=new WorkDirector(m){ShowBanner=false};
                    var g=m.Job.Pair;
                    double previous=-1;
                    Point[] last=null;
                    bool go=false,stop=false;
                    int pulses=0;
                    for(double t=0;t<11;){
                        if(previous<0)Send(w,"UserPromptSubmit",0,"",WorkKind.Start);
                        if(!go && t>=3){Send(w,"SubagentStart",t,"a");go=true;}
                        if(!stop && t>=3+delay){Send(w,"SubagentStop",t,"a",WorkKind.Done);stop=true;}
                        double x=40*Math.Sin(t*1.22),y=16*Math.Cos(t*.78);
                        m.Flight.GazeAt(160+x,Motion.EyeY+y);w.Step(t);m.Advance(t,x,y,0);
                        double a=m.Job.Lean+.42*m.Lean+m.Tilt;
                        Puppet.Drive(m,2.94*(a-m.Tilt)+.57*m.Reach+.47*m.Sway,.14*m.Breath+.075*Math.Sin(m.Time*3.2),a);
                        var p=m.Job.ReadJoints();
                        if(last!=null && p!=null){
                            for(int i=0;i<14;i++){
                                double v=(p[i]-last[i]).Length/(t-previous);
                                if(i%7==1)worst=Math.Max(v,worst);
                                else if(i%7>1)tips=Math.Max(tips,v);
                            }
                            samples++;
                        }
                        if(g.Active && g.Lift>.9999 && (g.Five?(g.Age>.68 && g.Age<.74):(g.Age>1.25 && g.Age<2.30))){
                            Check(m.Job.ContactError>=0,"missing contact sample");
                            maxHit=Math.Max(maxHit,m.Job.ContactError);contacts++;
                        }
                        maxJaw=Math.Max(maxJaw,m.Job.ChinError);
                        previous=t;last=p;
                        t+=variant==0?(.008+.015*r.NextDouble()):variant==1?(.013+.038*r.NextDouble()):((pulses++%31==30)?.092:.01667);
                    }
                    Check(g.Welcomes==1 && g.Salutes==1 && !g.Active && w.Helpers==0,"missing action "+delay);
                    pairs++;
                }
            }
            Console.WriteLine("{0} variable-timing sequences, {1} motion frames, {2} contact samples. Peaks wrist {3:F2} tip {4:F2} contact {5:F3} jaw {6:F3}.",
                pairs,samples,contacts,worst,tips,maxHit,maxJaw);
            Check(pairs==30 && samples>14000 && contacts>1400,"insufficient coverage of irregular ticks");
            Check(worst<=420 && tips<=760 && maxHit<=.4 && maxJaw<=.54,"irregular tick motion limit");
        }
        [STAThread]static int Main(){
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try{
                WorkPose.CheckGripHistory();
                foreach(int hz in new[]{30,60,144}){
                    foreach(string s in new[]{"demo","short","changes","hold"}){
                        var full=Run(hz,s,1,null);
                        if(hz==60 && s!="hold")Run(hz,s,7,full);
                    }
                    Interrupt(hz,false,true);
                    Interrupt(hz,true,false);
                    if(hz==60){Interrupt(hz,true,true);Interrupt(hz,false,false);}
                }
                VariableTiming();
                Console.WriteLine("All hand trajectories verified.");
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
