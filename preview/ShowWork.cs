using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    // Render the desktop's own tagged, synthetic demo. There is no hook
    // registration, network access or screen capture in this preview.
    internal static partial class ShowWalk
    {
        static double Ramp(double t,double start,double end) {
            double x=Motion.Unit((t-start)/(end-start));
            return x*x*x*(10+x*(-15+6*x));
        }
        static double Hold(double t,double a,double b,double c,double d){
            return Ramp(t,a,b)*(1-Ramp(t,c,d));
        }
        static void WorkStage(DrawingContext d,Motion actor,double t){
            double move=Hold(t,.52,2.36,23.53,25.93);
            double three=Hold(t,3.26,5.44,10.84,12.0);
            double detail=Hold(t,10.86,12.39,22.05,23.61);
            double close=Hold(t,11.42,12.92,13.54,14.99);
            double zoom=1.027+.702*move-.296*three+.474*detail+.47*close;
            double pan=14*Hold(t,4.23,5.48,6.06,7.69)-24*Hold(t,7.53,8.26,9.69,10.68);
            double offset=7*(1-move)-zoom*52*detail;
            double backdrop=1+.085*(zoom-1);
            d.PushTransform(new TranslateTransform((1-backdrop)*Width*.5+pan*.13,(1-backdrop)*151));
            d.PushTransform(new ScaleTransform(backdrop,backdrop));
            d.DrawImage(sky,new Rect(0,0,Width,Height));
            Air(d,t);d.Pop();d.Pop();
            d.PushTransform(new TranslateTransform(Width*.5+pan-160*zoom,offset));
            d.PushTransform(new ScaleTransform(zoom,zoom));
            if(380*zoom+offset<Height+26) {
                double shadow=1-.49*Motion.Pulse(actor.Spin,.21,.69,.97)*(actor.Spinning?1:0);
                d.PushOpacity(shadow);
                d.DrawEllipse(Shade,null,new Point(160,379),114,12.4);
                d.DrawEllipse(BaseShadow,null,new Point(155,379),65,6.9);
                d.Pop();
            }
            // Use a constant sampling grid so the camera can dolly without
            // changing the desktop meshes' raster scale from frame to frame.
            Dragon.Draw(d,actor,4.5,true);
            d.Pop();d.Pop();
        }
        static int WorkFilm(string output){
            bool sample=output=="contact";
            var actor=new Motion(new Gaze(911)){EnableIdle=false};
            var service=new WorkDirector(actor);
            RenderOptions.SetBitmapScalingMode(film,BitmapScalingMode.HighQuality);
            Lights();
            sky=Picture(filmW,filmH,delegate(DrawingContext d){
                d.PushTransform(new ScaleTransform(Super,Super));
                Landscape(d,new Random(5367));d.Pop();
            });
            service.StartDemo(0);
            int frames=(int)Math.Round(WorkDirector.DemoLength*Hz);
            int[] cuts={35,107,181,250,306,367,447,506,587,658,742,788,872,941,1030,1086,
                1173,1248,1320,1359,1410,1450,1519,1541,1570,1606,1624,1648,1679,1694,1715,1850};
            var snapshots=new BitmapSource[cuts.Length];
            var timer=Stopwatch.StartNew();
            Process encoder=null;
            try{
                if(!sample){
                    var info=new ProcessStartInfo(output,
                        "-hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size "+filmW+"x"+filmH+
                        " -framerate "+Hz+" -i pipe:0 -an -c:v libx264 -preset fast -crf 14 -pix_fmt yuv420p -movflags +faststart Frostwing-Codex.mp4");
                    info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardInput=true;
                    encoder=Process.Start(info);
                }
                for(int f=0;f<frames;f++){
                    double t=f/(double)Hz;
                    double glance=Hold(t,6.08,7.37,8.04,9.17);
                    double pointerX=-125+205*glance+26*Math.Sin(.67*t),pointerY=44-50*glance+28*Math.Cos(.33*t);
                    actor.Flight.GazeAt(160+pointerX,Motion.EyeY+pointerY);
                    if(f==402 && !service.Inspect("preview|02",t))throw new InvalidOperationException("Missing helper");
                    service.ShowBanner=t<9.95 || (t>23.77 && t<26.0);
                    service.Step(t);
                    actor.Advance(t,pointerX,pointerY,0);
                    int index=Array.IndexOf(cuts,f);
                    if(sample && index<0)continue;
                    using(var d=film.RenderOpen()){
                        d.PushTransform(new ScaleTransform(Super,Super));WorkStage(d,actor,t);d.Pop();
                    }
                    page.Clear();page.Render(film);page.CopyPixels(pixels,4*filmW,0);
                    if(encoder!=null)encoder.StandardInput.BaseStream.Write(pixels,0,pixels.Length);
                    if(index>=0){
                        var img=BitmapSource.Create(filmW,filmH,96,96,PixelFormats.Pbgra32,null,pixels,filmW*4);
                        img.Freeze();
                        snapshots[index]=Picture(360,210,delegate(DrawingContext d){
                            d.DrawImage(img,new Rect(0,0,360,210));
                        });
                        if(f==367||f==742||f==1248||f==1359||f==1648)Save(img,"work-"+f+".png");
                    }
                    if(!sample && f%240==0)Console.WriteLine("Frame {0}/{1}, {2:F1}s",f,frames,timer.Elapsed.TotalSeconds);
                }
                if(encoder!=null){
                    encoder.StandardInput.Close();
                    encoder.WaitForExit();
                    if(encoder.ExitCode!=0)throw new IOException("Encoder failed: "+encoder.ExitCode);
                }
                for(int p=0;p<2;p++){
                    Save(Picture(1440,840,delegate(DrawingContext d){
                        for(int j=0;j<16;j++)d.DrawImage(snapshots[16*p+j],new Rect(360*(j%4),210*(j/4),360,210));
                    }),"work-check-"+p+".png");
                }
                Console.WriteLine("Complete. {0} frames at {1} Hz. {2:F1}s",sample?cuts.Length:frames,Hz,timer.Elapsed.TotalSeconds);
                return 0;
            }finally{
                if(encoder!=null){if(!encoder.HasExited)encoder.StandardInput.Close();encoder.Dispose();}
            }
        }
    }
}
