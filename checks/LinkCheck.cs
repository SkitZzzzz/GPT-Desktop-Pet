using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Frostwing {
    // Exercises the same registration, animation scheduler, hit tests and WPF
    // templates as the actual application, without touching the user's home.
    internal static class LinkCheck {
        static int n;
        static string root;
        static void Check(bool b,string name){n++;if(!b)throw new Exception(name);}
        static byte[] Embedded(){
            using(Stream f=Assembly.GetExecutingAssembly().GetManifestResourceStream("Frostwing.Hook.exe"))
            using(MemoryStream b=new MemoryStream()){f.CopyTo(b);return b.ToArray();}
        }
        static void Save(BitmapSource s,string name){
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(s));
            using(var fs=File.Create(Path.Combine(root,name)))encoder.Save(fs);
        }
        static void Registration(){
            byte[] exe=Embedded();
            Check(exe.Length>4096 && exe[0]==77 && exe[1]==90,"embedded helper");
            string where=Path.Combine(root,"hooks"),helpers=Path.Combine(root,"bridge");
            var reg=new CodexRegistration(where,helpers,exe);
            Check(reg.Readable && !reg.Registered && !reg.Any && !Directory.Exists(where),"never auto-install");
            Check(reg.Change(false) && !File.Exists(reg.FilePath),"empty removal");
            Check(reg.Change(true) && reg.Registered && reg.Any,"first install "+reg.Issue);
            Check(!File.Exists(Path.Combine(where,"config.toml")),"no trust changes");
            string data=File.ReadAllText(reg.FilePath);
            foreach(string name in HookEvent.Names)Check(data.Contains("\""+name+"\""),"missing "+name);
            Check(!data.Contains("trusted") && !data.Contains("approvalDecision"),"untrusted registration");
            var written=File.GetLastWriteTimeUtc(reg.FilePath);
            File.Copy(reg.FilePath,Path.Combine(root,"hooks-sample.json"));
            Check(reg.Change(true) && written==File.GetLastWriteTimeUtc(reg.FilePath),"repeat install");
            var update=new CodexRegistration(where,helpers,new byte[]{1,2,3});
            Check(update.Any && !update.Registered,"older version recognized");
            Check(update.Change(true) && update.Registered,"upgrade");
            Check(!File.ReadAllText(reg.FilePath).Contains(Path.GetFileName(reg.HelperPath)),"no duplicate version");
            Check(reg.Change(false) && !reg.Any && !reg.Registered && File.Exists(reg.BackupPath),"uninstall old version");
            string other="{\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"example --flag\"}]}]},\"description\":\"A {\\\"tag\\\"} * 中文\"}";
            File.WriteAllText(reg.FilePath,other);
            Check(reg.Change(true) && reg.Registered && File.ReadAllText(reg.BackupPath)==other,"preserve backup");
            Check(reg.Change(false) && !reg.Any && File.ReadAllText(reg.FilePath).Contains("example --flag"),"preserve unrelated");
            Check(!File.ReadAllText(reg.FilePath).Contains(Path.GetFileName(reg.HelperPath)),"clean removal");
            foreach(string bad in new[]{"[]","{","{\"hooks\": 9}","{\"hooks\":{\"Stop\":[{}]}}","{\"other\":2}",""}){
                File.WriteAllText(reg.FilePath,bad);
                Check(!reg.Change(true) && File.ReadAllText(reg.FilePath)==bad,"bad config was changed");
            }
            File.WriteAllText(reg.FilePath,other);
            File.WriteAllText(reg.HelperPath,"bad");
            Check(!reg.Change(true) && File.ReadAllText(reg.HelperPath)=="bad" && File.ReadAllText(reg.FilePath)==other,"helper collision");
            var path=new CodexRegistration(Path.Combine(root,"settings for 化"),Path.Combine(root,"test path's folder"),exe);
            Check(path.Change(true) && path.Registered,"spaces and quotes");
            var m=new Motion();var w=new WorkDirector(m);
            using(var link=new WorkLink(w,Dispatcher.CurrentDispatcher,delegate{},path)){
                string[] legacy={"0","0","0","0","1","1","1","arc"};
                link.Load(legacy);
                Check(link.Enabled && link.QuietFull && !link.Balloon && w.ShowHelpers && w.ShowBanner && w.Celebrate,"old settings");
                link.Enabled=link.QuietFull=w.ShowBanner=w.ShowHelpers=w.Celebrate=false;link.Balloon=true;
                var settings=link.Store(legacy);
                Check(settings.Length==14 && settings[7]=="arc" && legacy.Length==8,"preserve settings");
                using(var next=new WorkLink(w,Dispatcher.CurrentDispatcher,delegate{},path)){
                    w.ShowHelpers=w.ShowBanner=w.Celebrate=true;
                    next.Load(settings);
                    Check(!next.Enabled && !next.QuietFull && next.Balloon && !w.ShowHelpers && !w.ShowBanner && !w.Celebrate,"settings roundtrip");
                }
                link.Load(new[]{"","","","","","","","","1","1","1","1","1","0"});
                var panel=new LinkPanel(link,delegate{return 0;},delegate{},delegate{},delegate{});
                FrameworkElement box=(FrameworkElement)panel.Content;
                box.Measure(new Size(358,900));
                int height=(int)Math.Ceiling(box.DesiredSize.Height);
                Check(height>400 && height<=625,"settings height "+height);
                box.Arrange(new Rect(0,0,358,height));box.UpdateLayout();
                var target=new RenderTargetBitmap(358,height,96,96,PixelFormats.Pbgra32);
                target.Render(box);Save(target,"LinkPanel.png");
                Check(((TextBlock)box.FindName("Status")).Text=="等待首个事件" && !link.Heard && link.Receipt=="","status promise");
                panel.Close();
            }
        }
        static HookEvent Evt(string name,WorkKind k,string turn="a",string child="",string session="s"){
            return new HookEvent(name,session,turn,child,k);
        }
        static void Send(WorkDirector w,double t,HookEvent e){w.Receive(e,t);w.Step(t);}
        static void State(){
            var m=new Motion();var w=new WorkDirector(m);
            int notified=0;w.OnNotice=delegate{notified++;};
            Check(WorkDirector.Clock(73.7)=="01:13" && WorkDirector.Clock(3723)=="1:02:03","elapsed");
            Send(w,1,Evt("UserPromptSubmit",WorkKind.Start));
            Check(w.Current==WorkKind.Start && w.Running==1,"start");
            w.Step(2.4);Check(w.Current==WorkKind.Think,"think");
            Send(w,3.2,Evt("PreToolUse",WorkKind.Read));
            Check(w.Current==WorkKind.Read,"reading");
            Send(w,3.7,Evt("PermissionRequest",WorkKind.Approve));
            Check(w.Current==WorkKind.Approve && w.NeedsAttention && notified==1,"approval priority");
            Send(w,3.75,Evt("UserPromptSubmit",WorkKind.Start,"b","","other"));
            Check(w.Current==WorkKind.Approve && w.Running==2,"approval over another session");
            Send(w,3.8,Evt("SessionEnd",WorkKind.Idle,"","","other"));
            Check(w.Current==WorkKind.Approve && w.Running==1,"end other");
            Send(w,4.8,Evt("PostToolUse",WorkKind.Trouble));
            Check(w.Current==WorkKind.Trouble && !w.NeedsAttention,"failure");
            Send(w,5.3,Evt("PreToolUse",WorkKind.Write));
            Check(w.Current==WorkKind.Trouble,"retain readable fault");
            w.Step(6.68);
            Check(w.Current==WorkKind.Write,"recover with edit");
            Send(w,7,Evt("PostToolUse",WorkKind.Think));
            Send(w,8.2,Evt("PreToolUse",WorkKind.Test));
            Check(w.Current==WorkKind.Test,"test");
            Send(w,8.25,Evt("PostToolUse",WorkKind.Think));
            w.Step(11.25);Check(w.Current==WorkKind.Think,"return to calm");
            Send(w,11.5,Evt("Stop",WorkKind.Done));
            Check(w.Current==WorkKind.Done && notified==2,"finish");
            Send(w,11.8,Evt("PermissionRequest",WorkKind.Approve));
            Send(w,11.9,Evt("SubagentStart",WorkKind.Think,"a","1"));
            Check(!w.HasWork,"no resurrection");
            w.Step(12.9);Check(m.Spinning,"long turn spin");
            m.Advance(16,0,0,0);w.Step(19);
            Check(!m.Spinning && !w.HasWork && w.Current==WorkKind.Idle,"back to idle");
            Send(w,20.2,Evt("UserPromptSubmit",WorkKind.Start,"b"));
            Send(w,20.3,Evt("SubagentStop",WorkKind.Done,"b","early"));
            Send(w,20.4,Evt("SubagentStart",WorkKind.Think,"b","early"));
            Check(w.Helpers==0,"late start");
            for(int i=0;i<7;i++)
                Send(w,21.0+i*.12,Evt("SubagentStart",WorkKind.Think,"b","c"+i));
            w.Step(23);Check(w.Helpers==7 && m.Flight.VisibleCount==4,"four visible");
            Check(w.Inspect("s|c0",23) && !w.Inspect("s|c6",23),"inspect visible child");
            Send(w,23.5,Evt("SubagentStop",WorkKind.Done,"b","c0"));
            w.Step(25.75);Check(w.Helpers==6 && w.Inspect("s|c4",25.8),"vacated slot");
            w.ShowHelpers=false;w.Step(26);w.Step(28);
            Check(w.Helpers==6 && m.Flight.VisibleCount==0,"opt out");
            w.ShowHelpers=true;w.Step(28.5);w.Step(30);
            Check(m.Flight.VisibleCount==4,"opt in");
            Send(w,30.1,Evt("Interrupt",WorkKind.Interrupted,"b"));
            w.Step(32.1);Check(w.Current==WorkKind.Interrupted && !w.HasWork && m.Flight.VisibleCount==0,"interruption cleanup");
            Check(!m.Spinning,"never celebrate interruption");
            w.IsMuted=true;
            Send(w,38,Evt("UserPromptSubmit",WorkKind.Start,"t"));
            int before=notified;
            Send(w,39,Evt("PermissionRequest",WorkKind.Approve,"t"));
            Send(w,60,Evt("Stop",WorkKind.Done,"t"));
            w.Step(62);Check(notified==before && !m.Spinning && !m.Ribbon.IsVisible,"quiet");
            w.IsMuted=false;
            Send(w,65,Evt("UserPromptSubmit",WorkKind.Start,"z"));
            Check(!w.StartDemo(66),"no overriding live session");
            w.Step(2801);Check(!w.HasWork,"stale timeout");
            Check(w.StartDemo(2802),"start demo");
            w.Step(2808);Check(w.Helpers==3 && w.Previewing,"demo brood");
            Send(w,2809,Evt("UserPromptSubmit",WorkKind.Start,"new"));
            Check(!w.Previewing && w.Running==1 && w.Helpers==0 && w.Current==WorkKind.Start,"live session interrupts demo");
        }
        static void EndOrdering(){
            foreach(string after in new[]{"", "Stop", "Interrupt"}){
                var m=new Motion(); var w=new WorkDirector(m);
                Send(w,.1,Evt("UserPromptSubmit",WorkKind.Start));
                Send(w,2,Evt("PreToolUse",WorkKind.Read));
                Send(w,3,Evt("SubagentStart",WorkKind.Think,"a","1"));
                w.Step(11);
                Send(w,12,Evt("SessionEnd",WorkKind.Idle,""));
                Check(!w.HasWork && w.Current!=WorkKind.Interrupted, "session close cannot imply interruption");
                Send(w,12.2,Evt("PostToolUse",WorkKind.Think,""));
                Check(!w.HasWork, "stale packet with no turn resurrected a closed CLI");
                if(after.Length>0)Send(w,12.41,Evt(after,after=="Stop"?WorkKind.Done:WorkKind.Interrupted));
                w.Step(13.8);
                Check(w.Current==(after=="Interrupt"?WorkKind.Interrupted:WorkKind.Done),"order "+after);
                Check(m.Spinning==(after=="Stop"),"Only turn end can spin "+after);
                Check(after!="" || w.Notices==0,"Closing an unobserved turn notified success");
                Send(w,14,Evt("SessionEnd",WorkKind.Idle,""));
                Send(w,14.2,Evt("UserPromptSubmit",WorkKind.Start,"next"));
                Check(w.HasWork && w.Current==WorkKind.Start, "reopened session");
                Send(w,15,Evt("Stop",WorkKind.Done,"next"));
                Send(w,15.03,Evt("SessionEnd",WorkKind.Idle,""));
                Check(w.Current==WorkKind.Done && !w.HasWork,"normal end order");
            }
        }
        static void Timeline(){
            foreach(double hz in new[]{30.0,60,144}){
                var m=new Motion(new Gaze(6)){EnableIdle=false};var w=new WorkDirector(m);
                Check(w.StartDemo(0),"preview start");
                int set=0,max=0;double spin=0;
                for(int f=0;f<=33*hz;f++){
                    double t=f/hz;
                    w.Step(t);m.Advance(t,40,-20,0);
                    if(m.Spinning)spin+=1/hz;
                    max=Math.Max(max,w.Helpers);set|=1<<(int)w.Current;
                }
                Check(max==3 && set==((1<<(int)WorkKind.Interrupted)-1),"all demo states "+hz+" "+set);
                Check(Math.Abs(spin-Motion.SpinSeconds)<.099,"time-based spin");
                Check(!w.Previewing && w.Current==WorkKind.Idle && m.Flight.VisibleCount==0 && !m.Ribbon.IsVisible && !w.HasWork,"demo cleanup");
                Check(w.LastSignal<0 && w.Notices==0,"never fake a signal");
            }
        }
        static void RenderFrames(double scale){
            int width=(int)Math.Round(Motion.Width*scale), height=(int)Math.Round(Motion.Height*scale);
            var target=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            var d=new DrawingVisual();
            var bytes=new byte[width*height*4];
            var m=new Motion(new Gaze(16)){EnableIdle=false};var w=new WorkDirector(m);
            var raster=new Stopwatch();int count=0,margin=width;
            w.StartDemo(0);
            int touches=0;
            for(int f=0;f<1920;f++){
                double t=f/60d;
                m.Flight.GazeAt(190+144*Math.Sin(t),50+160*Math.Cos(t));
                w.Step(t);m.Advance(t,92*Math.Sin(t),120*Math.Cos(t*.53),0);
                if(f==402){
                    var found=new HashSet<string>();
                    for(int y=0;y<400;y+=2)for(int x=32;x<288;x+=2){
                        string id=m.Flight.Hit(x,y);
                        if(id!=null)found.Add(id);
                    }
                    touches=found.Count;
                    foreach(string key in found){Check(w.Inspect(key,t),"live hit");break;}
                }
                if(f%12!=0 && f!=403)continue;
                raster.Start();
                using(var c=d.RenderOpen()){
                    c.PushTransform(new ScaleTransform(width/Motion.Width,height/Motion.Height));
                    c.PushTransform(new TranslateTransform((Motion.Width-Dragon.SpriteSize)*.5,0));
                    Dragon.Draw(c,m,scale,true);c.Pop();c.Pop();
                }
                target.Clear();target.Render(d);
                raster.Stop();count++;
                if(f==372 || f==504 || f==732 || f==960 || f==1104 || f==1632 || f==1668)
                    Save(target,"work-"+width+"-"+f+".png");
                target.CopyPixels(bytes,width*4,0);
                int border=width;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                    if(bytes[4*(y*width+x)+3]<32)continue;
                    border=Math.Min(border,Math.Min(Math.Min(y,height-y-1),Math.Min(x,width-x-1)));
                }
                if(border<1)throw new Exception("Work frame clipped at "+f+" @ "+scale);
                margin=Math.Min(margin,border);
            }
            Check(touches==3,"clickable brood "+touches);
            Console.WriteLine("WPF: {0}x{1}, {2} work frames, minimum border {3}px, mean offscreen draw {4:F2} ms",width,height,count,margin,raster.Elapsed.TotalMilliseconds/count);
        }
        static void ReturnTargets(){
            string family=CodexDesktop.Family,chrome="Chrome_WidgetWin_1";
            int desktop=CodexDesktop.Rank("ChatGPT",family,chrome,false,0,true,false);
            int legacy=CodexDesktop.Rank("Codex","",chrome,false,0,true,true);
            Check(desktop>legacy && legacy>0,"prefer packaged Codex desktop");
            Check(CodexDesktop.Rank("ChatGPT",family,chrome,false,0,true,true)>desktop,"active Codex frame");
            Check(CodexDesktop.Rank("ChatGPT",family,chrome,false,0,false,false)<desktop,"prefer main frame");
            Check(CodexDesktop.Rank("ChatGPT","OpenAI.ChatGPT_2p2nqsd0c76g0",chrome,false,0,true,true)==0,"other ChatGPT package");
            Check(CodexDesktop.Rank("ChatGPT","",chrome,false,0,true,true)==0,"unverified namesake");
            Check(CodexDesktop.Rank("codex","","ConsoleWindowClass",false,0,true,true)==0,"not the CLI");
            Check(CodexDesktop.Rank("ChatGPT",family,chrome,true,0,true,true)==0,"ignore owned splash");
            Check(CodexDesktop.Rank("ChatGPT",family,chrome,false,0x80,true,true)==0,"ignore tool window");
            Check(CodexDesktop.Rank("ChatGPT",family,chrome,false,0x08000000,true,true)==0,"ignore nonactivating overlay");
            Check(CodexDesktop.Rank("Browser",family,chrome,false,0,true,true)==0,"unrelated process");
            Check(!(new CodexDesktop.Target()).Exists,"empty target");
        }
        static void ClickZones(){
            foreach(double scale in new[]{.84375,1.0,1.375,1.875}){
                var b=new WorkBanner();
                b.Show(WorkKind.Read,"在读代码","53:32",0);b.Step(.4);
                using(var d=new DrawingVisual().RenderOpen())b.Draw(d,scale);
                Rect box=b.Bounds;
                foreach(double dpi in new[]{1.0,1.25,1.5,2.0}){
                    double width=Motion.Width*scale,height=Motion.Height*scale;
                    foreach(double x in new[]{box.Left+17,box.Left+51,box.Right-37,box.Right-12}){
                        Point physical=new Point((x-(Dragon.SpriteSize-Motion.Width)*.5)*scale*dpi,31*scale*dpi);
                        Point local=new Point(Math.Round(physical.X)/dpi,Math.Round(physical.Y)/dpi);
                        Point stage=WorkBanner.ToStage(local,width,height);
                        Check(b.Press(stage) && b.Pressed && b.Release(stage) && !b.Pressed,
                            "icon, title, timer and arrow must all open Codex");
                        Check(!b.Release(stage),"one release per click");
                    }
                }
                Point center=new Point(160,31);
                Check(b.Press(center) && !b.Release(new Point(160,99)),"release outside cancels");
                Check(!b.Press(new Point(160,105)) && !b.Release(center),"dragging a pet onto the banner cancels");
                b.Press(center);b.Cancel();Check(!b.Release(center),"lost capture cancels");
                b.Press(center);b.Hide(.5);b.Step(1);
                b.Show(WorkKind.Read,"在读代码","53:32",1.1);b.Step(1.5);
                using(var d=new DrawingVisual().RenderOpen())b.Draw(d,scale);
                Check(!b.Release(center),"dismissed banner cannot open a new one");
            }
        }
        static void Banner(){
            var m=new Motion();var w=new WorkDirector(m);
            Send(w,1,Evt("UserPromptSubmit",WorkKind.Start));
            w.Step(1.6);
            using(var d=new DrawingVisual().RenderOpen())m.Ribbon.Draw(d,.84375);
            Check(m.Ribbon.Hit(160,31) && !m.Ribbon.Hit(160,88),"only bubble clicks");
            w.ShowBanner=false;w.Step(1.7);w.Step(2.05);
            Check(!m.Ribbon.Hit(160,31) && !m.Ribbon.IsVisible,"hide");
            w.Reset(3.1);w.ShowBanner=true;w.StartDemo(4);
            w.Step(4);w.Step(4.6);
            using(var d=new DrawingVisual().RenderOpen())m.Ribbon.Draw(d,.84375);
            Check(m.Ribbon.Hit(160,31) && !m.Ribbon.Pressed,"preview waits for a deliberate click");
            Check(m.Ribbon.Press(new Point(160,31)) && m.Ribbon.Release(new Point(160,31)),"demo button");
        }
        [STAThread] static int Main(string[] args){
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try {
                root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"link-checks",Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                Console.WriteLine("Checks directory: "+root);
                Registration();State();EndOrdering();Timeline();Banner();ClickZones();ReturnTargets();
                foreach(double scale in new[]{.84375,1.0,1.375,1.875})RenderFrames(scale);
                Console.WriteLine("All {0} integration checks passed.",n);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
