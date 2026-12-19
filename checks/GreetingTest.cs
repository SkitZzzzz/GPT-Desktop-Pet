using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    // Deterministic rehearsal of the real input path. There is no registration,
    // process launch, network traffic, live desktop window or named pipe.
    internal static class GreetingTest
    {
        static int frames,jaw,rubs,taps;
        static double peakJaw,peakRub,peakTap,fastest;
        static void Check(bool pass,string label){if(!pass)throw new Exception(label);}
        static void Send(WorkDirector w,string e,double t,string id="",WorkKind k=WorkKind.Think){
            w.Receive(new HookEvent(e,"case","turn",id,k),t);
        }
        // A shoulder can have the correct mesh count and still contain two
        // ink contours. Inspect the unlit source so matching skin colours
        // and low-resolution sampling cannot conceal a double outline.
        static void ShoulderArt(){
            Puppet.Load();
            int inspected=0,skin=0,echo=0;
            foreach(var mesh in Puppet.Model.Meshes){
                bool upper=mesh.Id=="ArtMeshShoulderBaseL";
                if(!upper && mesh.Id!="ArtMeshEdgeLFrostLine" && mesh.Id!="ArtMeshCascadeLLength")continue;
                var art=new HatchMesh.Atlas("atlas"+mesh.Texture+".png").Image;
                int x=art.PixelWidth,y=art.PixelHeight,right=0,bottom=0;
                for(int i=0;i<mesh.UV.Length;i+=2){
                    int u=(int)Math.Round(mesh.UV[i]*art.PixelWidth),v=(int)Math.Round(mesh.UV[i+1]*art.PixelHeight);
                    x=Math.Min(x,u);y=Math.Min(y,v);right=Math.Max(right,u);bottom=Math.Max(bottom,v);
                }
                int width=right-x,height=bottom-y;
                var pixels=new uint[width*height];
                art.CopyPixels(new Int32Rect(x,y,width,height),pixels,4*width,0);
                if(upper){
                    for(int col=width/3;col<width*2/3;col++){
                        int brightest=0;
                        for(int row=0;row<height/3;row++){
                            uint c=pixels[row*width+col];
                            if((c>>24)<235)continue;
                            int green=(int)((c>>8)&255);
                            if(brightest>211 && green<brightest-27){echo++;break;}
                            brightest=Math.Max(brightest,green);
                        }
                    }
                }else{
                    foreach(uint c in pixels){
                        int alpha=(int)(c>>24);if(alpha<75)continue;
                        int r=(int)(c>>16)&255,g=(int)(c>>8)&255,b=(int)c&255;
                        if(255*r>188*alpha && 255*(r-g)>12*alpha && 255*(r-b)>6*alpha)skin++;
                    }
                }
                inspected++;
            }
            Console.WriteLine("Shoulder artwork: {0} regions, {1} columns with a second contour, {2} warm hair spill pixels.",inspected,echo,skin);
            Check(inspected==3 && echo==0 && skin==0,"overlapping shoulder artwork");
        }
        // Sample the visible sleeve in arm coordinates. Joint positions alone
        // cannot detect a clipping edge sliding along an otherwise steady arm.
        static void CuffContact(){
            var m=new Motion(new Gaze(911)){EnableIdle=false};
            var w=new WorkDirector(m){ShowBanner=false};
            var frame=new DrawingVisual();
            var target=new RenderTargetBitmap(96,96,96,96,PixelFormats.Pbgra32);
            var pixels=new uint[96*96];
            int samples=0,turned=0;
            double low=99,high=-99;
            for(int i=0;i<480;i++){
                double t=i/60d;
                if(i==0)Send(w,"UserPromptSubmit",t,"",WorkKind.Start);
                if(i==180)Send(w,"SubagentStart",t,"a");
                if(i==207)Send(w,"SubagentStop",t,"a",WorkKind.Done);
                w.Step(t);m.Advance(t,-39,4,0);
                var pair=m.Job.Pair;
                if(i%3!=0 || !pair.Active || pair.Lift<.63)continue;
                using(var dc=frame.RenderOpen()){
                    dc.PushTransform(new ScaleTransform(4,4));
                    Dragon.Draw(dc,m,4,true);
                    dc.Pop();
                }
                Point e=m.Job.Joint(pair.Side>0,false);
                Vector axis=m.Job.Joint(pair.Side>0,true)-e;
                axis.Normalize();
                frame.Offset=new Vector(48-4*e.X,48-4*e.Y);
                target.Clear();target.Render(frame);target.CopyPixels(pixels,384,0);
                double edge=10;
                for(int u=-24;u<80;u++){
                    int x=(int)(48+u*.5*axis.X),y=(int)(48+u*.5*axis.Y);
                    uint c=pixels[96*y+x];
                    int r=(int)(c>>16)&255,g=(int)(c>>8)&255,b=(int)c&255;
                    if(r>201 && r-g>10 && r-b>9){edge=u/8d;break;}
                }
                low=Math.Min(low,edge);high=Math.Max(high,edge);samples++;
                if(pair.Five)turned++;
            }
            Console.WriteLine("Cuff on skin: {0} frames including {1} high-five frames, edge {2:f3} to {3:f3}.",samples,turned,low,high);
            Check(samples>48 && turned>10 && low>2.25 && high<5.35 && high-low<1.55,
                "elbow detached from sleeve on wrist turn");
        }
        static void CheckSkin(LiveModel model,WorkPose pose){
            int shoulders=0,radii=0,fingers=0;
            pose.HideOldPalms(true);
            try{
                foreach(var shape in model.Meshes){
                    if(shape.Alpha<.02f)continue;
                    if(shape.Id.StartsWith("ArtMeshShoulderBase") || shape.Id.StartsWith("ArtMeshShoulderTurn"))shoulders++;
                    if(shape.Id.StartsWith("ArtMeshRadius"))radii++;
                    if(shape.Id.StartsWith("ArtMeshFingers"))fingers++;
                }
                Check(shoulders==2 && radii==2 && fingers==0 && pose.Inked,"duplicate or missing limb");
            }finally{pose.HideOldPalms(false);}
        }
        static void Story(int hz,double end,string finish,bool debug=false){
            var m=new Motion(new Gaze(911)){EnableIdle=false};
            var w=new WorkDirector(m){ShowBanner=false};
            var pair=m.Job.Pair;
            int first=hz*3,stop=first+(int)Math.Round(end*hz);
            int nJaw=0,nRub=0,nTap=0;
            var last=new Point[2];
            double top=0,at=0;int hand=0;
            bool full=finish=="SubagentStop";
            double lip=0;
            for(int i=0;i<=hz*11;i++){
                double t=i/(double)hz;
                if(i==0)Send(w,"UserPromptSubmit",t,"",WorkKind.Start);
                if(i==first){Send(w,"SubagentStart",t,"a");Send(w,"SubagentStart",t,"a");}
                if(i==stop){
                    if(finish=="fault")Send(w,"PostToolUse",t,"a",WorkKind.Trouble);
                    if(finish=="approval")Send(w,"PermissionRequest",t,"",WorkKind.Approve);
                    if(finish=="hide")w.ShowHelpers=false;
                    Send(w,finish=="Interrupt"?"Interrupt":"SubagentStop",t,"a",WorkKind.Done);
                }
                w.Step(t);
                m.Advance(t,19*Math.Sin(.94*t),13*Math.Cos(.85*t)-8,0);
                double lean=m.Job.Lean+.42*m.Lean+m.Tilt;
                Puppet.Drive(m,2.94*(lean-m.Tilt)+.57*m.Reach+.47*m.Sway,.14*m.Breath,lean);
                if(i==first-1 || i==first+hz*2 || i==stop+hz/2)CheckSkin(Puppet.Model,m.Job);
                if(i>stop+hz)Check(w.Helpers==0,"stale worker count");
                for(int d=0;d<2;d++){
                    Point p=m.Job.Joint(d==1,true),e=m.Job.Joint(d==1,false);
                    double v=(p-last[d]).Length*hz;
                    if(i>0 && v>top){top=v;at=t;hand=d;}
                    if(i>first && i<first+hz*3 && d==0 && full){
                        if(t>3.2 && t<5.4)lip=Math.Max(lip,p.Y);
                    }
                    Check((p-e).Length>10 && (p-e).Length<47,"arm collapsed at "+t);
                    last[d]=p;
                }
                if(m.Job.ChinError>=0){
                    nJaw++;peakJaw=Math.Max(peakJaw,m.Job.ChinError);
                    Check(m.Job.ChinError<.48,"chin: "+m.Job.ChinError+" at "+t);
                }
                if(pair.Active && full && pair.Lift>.99995){
                    if(!pair.Five && pair.Age>=1.25 && pair.Age<=2.30){
                        nRub++;peakRub=Math.Max(peakRub,m.Job.ContactError);
                        Check(m.Job.ContactError>=0 && m.Job.ContactError<.21,"missed crown "+m.Job.ContactError+" at "+t);
                    }
                    if(pair.Five && pair.Age>=.68 && pair.Age<=.74){
                        nTap++;peakTap=Math.Max(peakTap,m.Job.ContactError);
                        Check(m.Job.ContactError>=0 && m.Job.ContactError<.22,"missed paw "+m.Job.ContactError);
                    }
                }
                frames++;
            }
            if(debug)Console.WriteLine("{0}Hz {1} {2:0.00}s wrist {3:0.0}/s at {4:0.000}s, side {5}, hand-off low {6:0.0}",
                hz,finish,end,top,at,hand,lip);
            Check(nJaw>0 && m.Job.TracksChin && pair.Welcomes==1,"missing contact or duplicate welcome");
            Check(full ? pair.Salutes==1 && nTap>0 && nRub>0 : pair.Salutes==0,"unexpected high five");
            Check(!pair.Active && m.Flight.VisibleCount==0 && w.Helpers==0,"failed to return");
            Check(lip<153,"the wrist fell between two raised poses");
            Check(top<790,"wrist discontinuity, "+top+" at "+at+" s");
            jaw+=nJaw;rubs+=nRub;taps+=nTap;fastest=Math.Max(fastest,top);
        }
        static void Capacity(){
            var m=new Motion(new Gaze(479)){EnableIdle=false};var w=new WorkDirector(m);
            Send(w,"UserPromptSubmit",0);
            for(int f=0;f<=60*12;f++){
                double t=f/60d;
                if(f==120)for(int c=1;c<=4;c++)Send(w,"SubagentStart",t,"h"+c);
                if(f==200)Send(w,"SubagentStop",t,"h1",WorkKind.Done);
                if(f==204)Send(w,"SubagentStart",t,"h5");
                if(f==550)Send(w,"Interrupt",t,"",WorkKind.Interrupted);
                w.Step(t);m.Advance(t,50,0,0);
                Check(m.Flight.VisibleCount<=4,"physical helper cap");
                if(f==531)Check(w.Helpers==4 && m.Flight.Find("case|h5")!=null,"reserved slot failed to release");
            }
            Check(m.Flight.VisibleCount==0 && w.Helpers==0 && !m.Job.Pair.Active,"slot cleanup");
        }
        [STAThread]static int Main(){
            try{
                ShoulderArt();
                CuffContact();
                foreach(int hz in new[]{30,60,144}){
                    Story(hz,4.7,"SubagentStop",true);
                    Story(hz,.37,"SubagentStop",true);
                }
                foreach(string state in new[]{"Interrupt","fault","approval","hide"})Story(60,1.7,state,true);
                Capacity();
                Console.WriteLine("Paired gestures: {0} frames, {1} chin, {2} rub, {3} paw samples. Peak error {4:f3}, {5:f3}, {6:f3}. Wrist max {7:f1}/s.",
                    frames,jaw,rubs,taps,peakJaw,peakRub,peakTap,fastest);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
