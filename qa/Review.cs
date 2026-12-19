using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
namespace Frostwing {
 internal static class Review {
    static LiveModel m;
    static MeshPainter painter;
    static void Save(DrawingVisual v,int w,int h,string file) {
        var pic=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);pic.Render(v);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(pic));
        using(var stream=File.Create(file+".png"))png.Save(stream);
        Console.WriteLine("{0}.png {1} x {2}",file,w,h);
    }
    static void Check(){
        var bad=new HashSet<string>();
        int count=0,visible=0;
        for(int i=0;i<=720;i++) {
            double a=i*.5,t=a*Math.PI/180;
            Puppet.Bearings(m,true,a);
            m.Set("ParamHairFront",.89*Math.Cos(5*t));m.Set("ParamHairBack",.74*Math.Cos(4*t));
            m.Set("ParamSkirt",.57*Math.Sin(5*t));m.Set("ParamSleeves",.47*Math.Sin(4*t));
            m.Set("ParamTail",.71*Math.Cos(3*t));m.Set("ParamTailCurl",.7*Math.Cos(3*t-.84));
            m.Set("ParamWings",.57*Math.Sin(2*t));m.Set("ParamArmL",.6*Math.Cos(3*t));m.Set("ParamArmR",.6*Math.Sin(3*t));
            m.Update();
            foreach(var part in m.Meshes)if(part.Alpha>.015){
                visible++;
                var xy=part.XY;var idx=part.Indices;
                for(int j=0;j<idx.Length;j+=3){
                    int l=idx[j]*2,b=idx[j+1]*2,c=idx[j+2]*2;
                    double d=(xy[b]-xy[l])*(xy[c+1]-xy[l+1])-(xy[b+1]-xy[l+1])*(xy[c]-xy[l]);
                    if(!(d>0)) {
                        if(bad.Add(part.Id))Console.WriteLine("Fold {0} at {1} degrees tri {2} area {3:F4}",part.Id,a,j/3,d*512*512);
                        count++;
                    }
                }
            }
        }
        Console.WriteLine("{0} meshes, 721 poses, {1} visible items, {2} mesh ids with {3} nonpositive triangles.",m.Meshes.Length,visible,bad.Count,count);
        if(count!=0)throw new InvalidDataException("Folded triangles found in a visible part.");
    }
    static void Speed(){
        Puppet.Load();
        var vis=new DrawingVisual();
        var timer=new System.Diagnostics.Stopwatch();
        foreach(double scale in new[]{1d,1.375,1.875,2.35}){
            var actor=new Motion(new Gaze(808)){EnableIdle=false};
            var surface=new MeshPainter(Puppet.Model);
            int frames=276;
            double[] cost=new double[frames],paint=new double[frames],rig=new double[frames];
            for(int i=-8;i<frames;i++){
                if(i==20)actor.StartSpin();
                if(i==178)actor.StartWalk(162,false);
                actor.Advance((i+8)/60.0,900*Math.Sin(.12*i),740*Math.Cos(.12*i),0);
                timer.Restart();Puppet.Drive(actor);
                double mid=timer.Elapsed.TotalMilliseconds;
                using(var d=vis.RenderOpen())surface.Draw(d,Puppet.Model,scale,true);
                timer.Stop();
                if(i>=0){
                    rig[i]=mid;cost[i]=timer.Elapsed.TotalMilliseconds;paint[i]=cost[i]-mid;
                }
            }
            Array.Sort(cost);Array.Sort(rig);Array.Sort(paint);
            Console.WriteLine("scale {0:F3} full median/p95/max {1:F2}/{2:F2}/{3:F2}  rig {4:F2}  draw {5:F2} ms.",
                scale,cost[frames/2],cost[frames*95/100],cost[frames-1],rig[frames/2],paint[frames/2]);
            surface=null;
            GC.Collect();GC.WaitForPendingFinalizers();
        }
    }
    static void Desktop(string mode,string file){
        bool gaze=mode=="focus";
        int cw=gaze?356:237,ch=gaze?330:353;
        int cols=gaze?3:5,count=gaze?9:15;
        double zoom=gaze?4.13:.894;
        var sheet=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(sheet,BitmapScalingMode.HighQuality);
        using(var d=sheet.RenderOpen()){
            d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(39,33,67),Color.FromRgb(100,122,166),16),null,new Rect(0,0,cols*cw,ch*3));
            for(int i=0;i<count;i++){
                var actor=new Motion(new Gaze(410)){EnableIdle=false};
                double dx=gaze?(i%3-1)*600:0;
                double dy=gaze?(i/3-1)*520:0;
                for(int n=0;n<65;n++)actor.Advance(n/60d,dx,dy,0);
                if(!gaze){
                    if(i<13)actor.PlayNext(i);
                    else{actor.Tap(true);if(i>13)actor.Tap(true);}
                    double length=i>=13?.31:Idle.Duration(i)*.42;
                    for(int f=0;f<length*60;f++)actor.Advance(actor.Time+1d/60,0,0,0);
                }
                d.PushTransform(new TranslateTransform(cw*(i%cols),ch*(i/cols)));
                d.PushClip(new RectangleGeometry(new Rect(0,0,cw,ch)));
                d.PushTransform(new TranslateTransform(cw/2-160*zoom,(gaze?ch*.5-105*zoom:-3)));
                d.PushTransform(new ScaleTransform(zoom,zoom));
                Dragon.Draw(d,actor,zoom*1.18);
                d.Pop();d.Pop();d.Pop();d.Pop();
            }
        }
        Save(sheet,cw*cols,ch*3,file==""?mode:file);
    }
    static void Render(string mode,string list,string set,string file){
        if(mode=="speed"){Speed();return;}
        if(mode=="focus" || mode=="actions"){Desktop(mode,file);return;}
        m=new LiveModel();
        if(mode=="geometry"){Check();return;}
        painter=new MeshPainter(m);
        int cw=352,ch=528,cols=4;double unit=.5,center=0,top=-12;
        double[] angles={0,30,55,90,110,135,160,180,-155,-126,-108,-90,-72,-47,-20,-5};
        switch(mode){
            case "mini":cw=225;ch=334;cols=4;unit=.317;top=-14;break;
            case "shoulder":cw=344;ch=376;unit=1;top=103;cols=4;angles=new[]{90d,100,110,120,130,140,150,180};break;
            case "key":angles=new[]{0d,-90,180};cw=655;ch=1056;cols=3;unit=1;top=-14;break;
            case "head":cw=355;ch=391;unit=1.5;top=-7;break;
            case "locks":cw=492;ch=534;unit=1.31;top=82;cols=3;angles=new[]{0d,40,70,-90,-110,180};break;
            case "fibers":cw=575;ch=611;unit=1.47;top=80;cols=3;angles=new[]{0d,-90,180};break;
            case "hair":cw=464;ch=558;unit=1.1;top=-7;cols=3;break;
            case "bust":cw=460;ch=543;unit=1;top=-11;cols=3;break;
            case "hem":cw=472;ch=554;unit=.78;top=340;cols=3;break;
            case "walk":angles=new[]{0d,1,2,3,4,5,6,7,8,9,10,11};cw=352;ch=535;unit=.505;break;
            case "detail":angles=new[]{0d};cw=800;ch=1080;unit=1;top=-21;break;
            case "face":cw=507;ch=570;unit=2.48;top=-8;cols=3;angles=new[]{0d,33,68,90,-90,-45};break;
            case "eyes":cw=432;ch=335;unit=3.33;top=83;cols=3;angles=new[]{0d,35,61,88,-90,-34};break;
            case "full":cw=545;ch=807;cols=3;unit=.76;top=-12;angles=new[]{0d,45,90,135,180,-125,-90,-60,-22};break;
        }
        if(list.Length>0)angles=Array.ConvertAll(list.Split(','),a=>double.Parse(a,CultureInfo.InvariantCulture));
        cols=Math.Min(cols,angles.Length);
        var v=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
        int w=cols*cw,h=(angles.Length+cols-1)/cols*ch;
        using(var d=v.RenderOpen()){
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(51,55,80)),null,new Rect(0,0,w,h));
            for(int i=0;i<angles.Length;i++){
                double a=angles[i];
                if(mode=="walk"){
                    double t=a/12*(2*WalkCycle.Period);
                    var g=new WalkCycle();g.Start(0,320,true);
                    for(int n=0;n<=45;n++)g.Update((WalkCycle.Prepare+2*WalkCycle.Period+t)*n/45);
                    g.Apply(m);
                }else{
                    Puppet.Bearings(m,true,a);
                    m.Set("ParamProfile",Math.Abs(a)==90?Math.Sign(a):0);
                }
                foreach(string s in set.Split(','))if(s.Length>0){
                    string[] pair=s.Split('=');
                    m.Set("Param"+pair[0],double.Parse(pair[1],CultureInfo.InvariantCulture));
                }
                m.Update();
                d.PushTransform(new TranslateTransform(cw*(i%cols),ch*(i/cols)));
                d.PushClip(new RectangleGeometry(new Rect(0,0,cw,ch)));
                double scale=unit*3.2;
                d.PushTransform(new TranslateTransform(cw*.5-160*scale-center*unit,-top*unit-66*scale));
                d.PushTransform(new ScaleTransform(scale,scale));painter.Draw(d,m,Math.Min(6,scale),false);d.Pop();d.Pop();
                d.Pop();d.Pop();
            }
        }
        Save(v,w,h,file==""?mode:file);
    }
    [STAThread]static int Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        try{Render(args[0],args[1].Substring(1),args[2].Substring(1),args[3].Substring(1));return 0;}
        catch(Exception ex){Console.Error.WriteLine(ex.Message+" "+ex.StackTrace);return 1;}
    }
 }
}
