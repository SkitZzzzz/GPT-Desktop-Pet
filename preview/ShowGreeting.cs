using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal static partial class ShowWalk
    {
        // Isolated rehearsal. Same rig, event path and real-time timing as
        // the desktop application. No writes to config, no pipes, no hooks.
        static void Rehearse(WorkDirector w,int f){
            string e=null,child="";
            WorkKind k=WorkKind.Think;
            switch(f){
                case 0:e="UserPromptSubmit";k=WorkKind.Start;break;
                case 236:e="SubagentStart";child="A";break;
                case 433:e="PreToolUse";k=WorkKind.Write;break;
                case 515:e="PreToolUse";k=WorkKind.Write;child="A";break;
                case 568:e="SubagentStop";child="A";k=WorkKind.Done;break;
                case 625:e="PostToolUse";break;
                case 656:e="PreToolUse";k=WorkKind.Read;break;
                case 906:e="PostToolUse";break;
                case 922:e="PreToolUse";k=WorkKind.Test;break;
                case 1052:e="PostToolUse";break;
                case 1075:e="PermissionRequest";k=WorkKind.Approve;break;
                case 1205:e="Stop";k=WorkKind.Done;break;
                default:return;
            }
            w.Receive(new HookEvent(e,"rehearsal","turn",child,k),f/60d);
        }
        static void RehearseFlow(WorkDirector w,int f){
            if(f==0 || f==236)Rehearse(w,f);
            if(f==338)w.Receive(new HookEvent("SubagentStop","rehearsal","turn","A",WorkKind.Done),f/60d);
        }
        static void StageFriend(DrawingContext d,Motion m,double t,bool proof,bool flow){
            double close=Hold(t,.38,1.94,19.38,21.03);
            double pair=Hold(t,3.51,4.93,6.33,7.69)+Hold(t,9,9.97,10.45,11.38);
            double detail=Hold(t,1.03,2.15,3.19,4.42);
            double reading=Hold(t,11.34,12.94,14.15,15.83);
            double wave=Hold(t,17.57,18.61,19.27,20.34);
            double key=Hold(t,7.18,7.93,8.91,9.86);
            double zoom=1.015+1.42*close+.74*pair+.91*detail+.16*reading+.16*key+.21*wave;
            double cx=160-37.2*pair-3*detail-9*key+11*wave;
            double cy=201-60*close-19*pair-16*detail+3*reading+7*key-5*wave;
            if(flow){
                zoom=2.68;cx=137.5;cy=134;
            }else if(proof){
                zoom=3.74;cy=125;
                if(t>=3.94 && t<7.20 || t>9.52 && t<10.90){cx=117;cy=125;}
                if(t>=7.20 && t<=9.52 || t>=10.90 && t<17.92){cy=163;zoom=3.21;}
                if(t>=17.92 && t<20.04){cx=183;cy=125;}
                if(t>=20.04){zoom=2.66;cy=145;}
            }
            double halo=(zoom-1)*.06, shift=(160-cx)*.15;
            d.PushTransform(new TranslateTransform(-Width*.5*halo+shift,-Height*.36*halo));
            d.PushTransform(new ScaleTransform(1+halo,1+halo));
            d.DrawImage(sky,new Rect(0,0,Width,Height));Air(d,t);
            d.Pop();d.Pop();
            d.PushTransform(new TranslateTransform(Width*.5-cx*zoom,Height*.5-cy*zoom));
            d.PushTransform(new ScaleTransform(zoom,zoom));
            if(zoom<1.48) {
                d.PushOpacity(1-.51*Motion.Pulse(m.Spin,.21,.69,.97)*(m.Spinning?1:0));
                d.DrawEllipse(Shade,null,new Point(160,379),117,12);
                d.DrawEllipse(BaseShadow,null,new Point(155,379),67,7.1);d.Pop();
            }
            Dragon.Draw(d,m,proof?5.3:5.65,true);
            d.Pop();d.Pop();
        }
        // Fixed full-figure view, with the same cues and live status banner
        // as the desktop menu. No real subagents or registration are involved.
        static int DesktopDemo(string path){
            const int fw=720,fh=960;
            const double z=2.25;
            var m=new Motion(new Gaze(911)){EnableIdle=false};
            var w=new WorkDirector(m);
            int count=(int)Math.Round(60*WorkDirector.DemoLength);
            int[] proofs={162,330,390,482,590,1017,1513};
            var layer=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(layer,BitmapScalingMode.HighQuality);
            var image=new RenderTargetBitmap(fw,fh,96,96,PixelFormats.Pbgra32);
            var buf=new byte[fw*fh*4];
            Lights();
            var horizon=Picture(fw,fh,delegate(DrawingContext d){
                d.PushTransform(new ScaleTransform(fh/(double)Height,fh/(double)Height));
                d.PushTransform(new TranslateTransform(-Width*.5+fw*.5*Height/fh,0));
                Landscape(d,new Random(5367));d.Pop();d.Pop();
            });
            var info=new ProcessStartInfo(path,"-nostdin -hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size 720x960 -framerate 60 -i pipe:0 -an "+
                "-vf scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=lanczos+accurate_rnd,format=yuv420p,setsar=1 "+
                "-colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:v libx264 -preset fast -threads 4 -g 120 -crf 15 -movflags +faststart DesktopDemo.mp4");
            info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardInput=true;
            var clock=Stopwatch.StartNew();
            using(var encoder=Process.Start(info)){
                try{
                    w.StartDemo(0);
                    for(int f=0;f<count;f++){
                        double t=f/60d,dx=84*Math.Cos(t*.795),dy=36*Math.Sin(t*.88);
                        m.Flight.GazeAt(160+dx,Motion.EyeY+dy);
                        w.Step(t);m.Advance(t,dx,dy,0);
                        using(var d=layer.RenderOpen()){
                            d.DrawImage(horizon,new Rect(0,0,fw,fh));
                            d.PushTransform(new ScaleTransform(fh/(double)Height,fh/(double)Height));
                            d.PushTransform(new TranslateTransform(-Width*.5+fw*.5*Height/fh,0));
                            Air(d,t);d.Pop();d.Pop();
                            d.PushTransform(new TranslateTransform(0,40));
                            d.PushTransform(new ScaleTransform(z,z));
                            d.DrawEllipse(Shade,null,new Point(160,379),109,13);
                            d.DrawEllipse(BaseShadow,null,new Point(158,379),68,6);
                            Dragon.Draw(d,m,z,true);
                            d.Pop();d.Pop();
                        }
                        image.Clear();image.Render(layer);image.CopyPixels(buf,4*fw,0);
                        encoder.StandardInput.BaseStream.Write(buf,0,buf.Length);
                        if(Array.IndexOf(proofs,f)>=0)Save(image,"desk-"+f+".png");
                        if(f%300==0)Console.WriteLine("{0}/{1}  {2:f1}s",f,count,clock.Elapsed.TotalSeconds);
                    }
                    encoder.StandardInput.Close();encoder.WaitForExit();
                    if(encoder.ExitCode!=0)throw new IOException("Desktop demo encoding failed.");
                    Console.WriteLine("Desktop demo {0} frames, {1} greeting, {2} high fives.",count,m.Job.Pair.Welcomes,m.Job.Pair.Salutes);
                }finally{if(!encoder.HasExited)encoder.Kill();}
            }
            return 0;
        }
        static int ShowGreeting(string mode,bool flow=false){
            bool sample=mode=="contact" || mode=="joints";
            bool proof=mode=="detail";
            bool progress=mode=="motion";
            var m=new Motion(new Gaze(911)){EnableIdle=false};
            var w=new WorkDirector(m){ShowBanner=false};
            RenderOptions.SetBitmapScalingMode(film,BitmapScalingMode.HighQuality);
            Lights();
            sky=Picture(filmW,filmH,delegate(DrawingContext d){
                d.PushTransform(new ScaleTransform(Super,Super));
                Landscape(d,new Random(5367));d.Pop();
            });
            int[] cuts={21,79,105,151,188,229,253,274,286,297,305,310,315,321,328,337,344,352,359,365,
                373,385,397,416,458,500,533,576,586,593,600,605,608,612,615,620,626,632,641,649,
                668,683,723,772,822,850,861,875,893,928,947,982,1042,1090,1111,1152,1188,1223,1258,1399};
            if(mode=="joints"){
                cuts=new[]{91,188,253,270,276,282,288,297,310,352,397,500,586,595,608,723,982,1111,1152,1258};
            }
            if(progress){
                cuts=new int[140];
                for(int i=0;i<140;i++)cuts[i]=i<20?62+3*i:i<60?230+5*(i-20):i<100?560+3*(i-60):i<120?922+3*(i-100):1074+3*(i-120);
            }
            if(flow){
                cuts=new[]{12,68,76,86,95,105,124,158,188,224,253,265,275,285,294,304,316,338,352,370,
                    381,388,395,402,409,416,424,433,442,451,462,469,475,482,491,500,512,529,572,621};
                if(mode=="joints")cuts=new[]{75,91,105,152,188,263,276,285,299,315,352,385,398,412,422,459,470,491,514,572};
            }
            int duration=flow?660:1470;
            var snapshots=new BitmapSource[cuts.Length];
            var clock=Stopwatch.StartNew();Process encoder=null;
            bool picture=sample||proof||progress;
            try{
                if(!picture){
                    var info=new ProcessStartInfo(mode,
                        "-hide_banner -loglevel error -nostdin -y -f rawvideo -pixel_format bgra -video_size "+filmW+"x"+filmH+
                        " -framerate 60 -i pipe:0 -an -vf scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=lanczos+accurate_rnd+full_chroma_int,format=yuv420p,setsar=1"+
                        " -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:v libx264 -preset fast -threads 5 -g 120 -crf 14 -movflags +faststart "+(flow?"Flow.mp4":"Greeting.mp4"));
                    info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardInput=true;
                    encoder=Process.Start(info);
                }
                double largest=0,closest=0;
                for(int f=0;f<duration;f++){
                    double t=f/60d;
                    if(flow)RehearseFlow(w,f);else Rehearse(w,f);
                    double x=18*Math.Sin(.94*t)-46*Hold(t,3.32,4.22,10.3,10.87),y=13*Math.Cos(.85*t)-8;
                    if(flow)x=18*Math.Sin(.94*t)-46*Hold(t,3.32,4.22,7.82,8.93);
                    m.Flight.GazeAt(160+x,Motion.EyeY+y);w.Step(t);m.Advance(t,x,y,0);
                    int id=Array.IndexOf(cuts,f);
                    if(picture && id<0)continue;
                    using(var d=film.RenderOpen()){
                        d.PushTransform(new ScaleTransform(Super,Super));
                        StageFriend(d,m,t,proof||progress,flow);d.Pop();
                    }
                    page.Clear();page.Render(film);page.CopyPixels(pixels,4*filmW,0);
                    if(f==151)Console.WriteLine("Live chin: "+m.Job.TracksChin);
                    if(m.Job.Pair.Active && (m.Job.Pair.Five?m.Job.Pair.Age>=.675 && m.Job.Pair.Age<=.739:m.Job.Pair.Age>=1.245 && m.Job.Pair.Age<=2.31))
                        largest=Math.Max(largest,m.Job.ContactError);
                    closest=Math.Max(closest,m.Job.ChinError);
                    if(encoder!=null)encoder.StandardInput.BaseStream.Write(pixels,0,pixels.Length);
                    if(id>=0){
                        var img=BitmapSource.Create(filmW,filmH,96,96,PixelFormats.Pbgra32,null,pixels,filmW*4);
                        img.Freeze();
                        snapshots[id]=Picture(360,210,delegate(DrawingContext d){d.DrawImage(img,new Rect(0,0,360,210));});
                        if(!progress && (picture || f==151 || f==352 || f==612 || flow))Save(img,(flow?"flow-":proof?"detail-":"frame-")+f+".png");
                    }
                    if(!picture && f%120==0)Console.WriteLine("{0}/{2}    {1:F1}s",f,clock.Elapsed.TotalSeconds,duration);
                }
                if(encoder!=null){
                    encoder.StandardInput.Close();encoder.WaitForExit();
                    if(encoder.ExitCode!=0)throw new IOException("Video encoding failed");
                }
                for(int i=0;i<cuts.Length/20;i++){
                    Save(Picture(1440,1050,delegate(DrawingContext d){
                        for(int j=0;j<20;j++)d.DrawImage(snapshots[i*20+j],new Rect(360*(j%4),210*(j/4),360,210));
                    }),(flow?"track-":progress?"motion-":proof?"inspect-":"film-")+i+".png");
                }
                Console.WriteLine("Greeting {0} / High five {1} / contact {2:f3} / jaw {3:f3}. Render time {4:f2}s",
                    m.Job.Pair.Welcomes,m.Job.Pair.Salutes,largest,closest,clock.Elapsed.TotalSeconds);
                return 0;
            }finally{if(encoder!=null){if(!encoder.HasExited)encoder.Kill();encoder.Dispose();}}
        }
    }
}
