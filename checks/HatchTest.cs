using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal static class HatchTest
    {
        static int samples;
        static double peakSpeed,peakScale,peakTilt;
        static void Require(bool pass,string reason){if(!pass)throw new InvalidOperationException(reason);}

        static void Flight(int slot,int hz,double reversal)
        {
            var b=new Hatchlings.Flier(slot);
            b.Begin("one",WorkKind.Think,0,0);
            double dt=1.0/hz,oldX=b.X,oldY=b.Y,oldScale=0,oldBank=0;
            bool retired=false,resumed=false,seenBlink=false,seenClick=false;
            for(int i=0;i<=10*hz;i++){
                double now=i*dt;
                if(!retired && now>=reversal){b.End(now);retired=true;}
                if(!resumed && now>=reversal+.305){b.Request(WorkKind.Read,now);resumed=true;}
                if(i==3*hz)b.Touch(now);
                if(i>4*hz && i<9*hz && i%(hz/6)==0)
                    b.Request((WorkKind)(1+(i/5)%7),now);
                if(i==9*hz)b.End(now);
                b.Step(now,dt,6*Math.Sin(2.3*now),160+125*Math.Sin(now),220+127*Math.Cos(2*now));
                samples++;
                Require(b.Phase>=-.00001 && b.Phase<=1.00001,"Invalid journey parameter");
                Require(b.Blink>=0 && b.Blink<=1 && b.Size>=0 && b.Size<.505,"Invalid pose");
                if(b.Blink>.88)seenBlink=true;
                if(b.Petting>.95)seenClick=true;
                if(b.Size>.007){
                    double x=Math.Min(b.X,320-b.X),top=b.Y-73*b.Size,bottom=b.Y+54*b.Size;
                    double inner=x+54*b.Size;
                    Require(x-74*b.Size>33.95,"Outer wing struck window edge");
                    Require(top>57,"Flight in bubble area");
                    Require(bottom<76 || top>129 || inner<=130,"Flight in eye area");
                    Require(bottom<141 || top>238 || inner<=98,"Flight over work prop");
                    if(b.Size>.18 && !b.Retiring)Require(b.Matches(b.X,b.Y),"Missed body click");
                }
                double speed=hz*Math.Sqrt((b.X-oldX)*(b.X-oldX)+(b.Y-oldY)*(b.Y-oldY));
                peakSpeed=Math.Max(peakSpeed,speed);
                peakScale=Math.Max(peakScale,Math.Abs(b.Size-oldScale)*hz);
                peakTilt=Math.Max(peakTilt,Math.Abs(b.Bank-oldBank)*hz);
                Require(speed<=362 && Math.Abs(b.Size-oldScale)*hz<4 && Math.Abs(b.Bank-oldBank)*hz<210,
                        "Jump at "+now+" slot "+slot+" "+speed);
                oldX=b.X;oldY=b.Y;oldScale=b.Size;oldBank=b.Bank;
            }
            Require(seenBlink && seenClick,"Click response missing");
        }

        static void Fleet(int hz)
        {
            var g=new Hatchlings();
            var ids=new[]{"A","B","C","D","E"};
            double dt=1.0/hz;
            Require(!g.Update(0,dt,0) && g.VisibleCount==0,"Empty fleet refreshing");
            for(int i=0;i<5;i++)g.Set(ids[i],WorkKind.Start,0);
            for(int i=0;i<2*hz;i++)g.Update(i*dt,dt,0);
            Require(g.VisibleCount==4,"Fleet limit");
            foreach(string id in new[]{"A","B","C","D"}){
                Require(Find(g,id),"Missing "+id);
                g.Pet(id,2);g.Set(id,WorkKind.Test,2);
            }
            Require(!Find(g,"E"),"Excess helper visible");
            Require(g.Hit(160,100)==null && g.Hit(160,211)==null,"Body clicks intercepted");
            g.Retire("B",2);
            g.Set("E",WorkKind.Think,2);
            g.Set("E",WorkKind.Read,2);
            Require(!Find(g,"B"),"Returning helper clickable");
            for(int i=2*hz;i<6*hz;i++){
                double t=i*dt;
                g.GazeAt(252,103);
                g.Update(t,dt,3*Math.Sin(t));
            }
            Require(g.VisibleCount==4 && Find(g,"E") && !Find(g,"B"),"Slot reuse failed");
            g.Retire("C",6.0);
            g.Set("B",WorkKind.Approve,6.0);
            g.Set("C",WorkKind.Read,6.0);
            g.Retire("D",6.0);
            for(int i=6*hz;i<9*hz;i++)g.Update(i*dt,dt,0);
            Require(Find(g,"B") && Find(g,"C") && !Find(g,"D"),"Resume stranded a queued helper");
            g.Clear(9);
            for(int i=9*hz;i<11*hz;i++)g.Update(i*dt,dt,0);
            Require(g.VisibleCount==0 && !g.Update(11,dt,0),"Old helpers retained");
            g.Set("new",WorkKind.Start,12);
            g.Retire("new",12);
            for(int i=12*hz;i<14*hz;i++)g.Update(i*dt,dt,0);
            Require(g.VisibleCount==0,"Stale helper after quick completion");
        }
        static double CenterY(Hatchlings family,string key) {
            double sy=0;int n=0;
            for(int x=34;x<=286;x+=4)
                for(int y=57;y<=339;y+=4)
                    if(family.Hit(x,y)==key){sy+=y;n++;}
            return n==0?double.NaN:sy/n;
        }

        static void Migration(int hz){
            // Briefly occupied upper slots, with a new arrival on the same
            // side halfway through the next helper's climb.
            var g=new Hatchlings();
            for(int i=0;i<4;i++)g.Set(""+i,WorkKind.Think,0);
            double dt=1.0/hz;
            for(int i=0;i<3*hz;i++)g.Update(i*dt,dt,0);
            Require(CenterY(g,"2")>215 && CenterY(g,"3")>205,"Lower stations missing");
            g.Retire("0",3);g.Retire("1",3);
            bool joining=false;
            for(int i=3*hz;i<=8*hz;i++){
                double t=i*dt;
                if(!joining && t>=4.64){
                    g.Set("again",WorkKind.Write,t);joining=true;
                }
                g.Update(t,dt,0);
            }
            Require(CenterY(g,"2")<145 && CenterY(g,"3")<145,"Shoulder ascent failed");
            Require(CenterY(g,"again")>199,"Reused an occupied shoulder");
            g.Retire("2",8);
            for(int i=8*hz;i<=12*hz;i++)g.Update(i*dt,dt,0);
            Require(CenterY(g,"again")<150 && g.VisibleCount==2,"Second ascent failed");
            // Explicitly sample a climb interrupted by a recall at each rate.
            for(int j=0;j<8;j++){
                var b=new Hatchlings.Flier(2);
                b.Begin("watch",WorkKind.Read,0,0);
                bool back=false; double lastY=b.Y,lastX=b.X;
                for(int i=0;i<=hz*6;i++){
                    double t=i*dt;
                    if(i==hz*2)b.Rise(t);
                    if(t>=2.02+.24*j && !back){b.End(t);back=true;}
                    b.Step(t,dt,0);
                    double dx=b.X-lastX,dy=b.Y-lastY;
                    Require(Math.Sqrt(dx*dx+dy*dy)*hz<330,"Recall speed exceeded");
                    if(b.Size>.05){
                        Require(b.Y-73*b.Size>57 && b.X-74*b.Size>33.95,"Clipped climbing helper");
                        Require(b.Y+54*b.Size<141 || b.Y-73*b.Size>238 || b.X+54*b.Size<=98,"Ascent over tools");
                    }
                    lastX=b.X;lastY=b.Y;
                }
            }
        }
        static bool Find(Hatchlings family,string id)
        {
            for(int i=34;i<=286;i+=3)
                for(int j=57;j<361;j+=3)
                    if(family.Hit(i,j)==id)return true;
            return false;
        }

        static double FogWeight(HatchMist fog)
        {
            const int w=160,h=260;
            var v=new DrawingVisual();
            using(var d=v.RenderOpen())fog.Draw(d);
            var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            image.Render(v);
            uint[] pixels=new uint[w*h];
            image.CopyPixels(pixels,4*w,0);
            double alpha=0;
            for(int i=0;i<pixels.Length;i++){
                uint a=pixels[i]>>24;
                if(a>25)Require(i%w>32 && i%w<128 && i/w>57,"Wake obstruction");
                alpha+=a/255.0;
            }
            return alpha;
        }
        static void Dissolve(int hz)
        {
            var fog=new HatchMist();
            fog.Reset(0);
            for(int i=0;i<=hz/2;i++){
                double t=(double)i/hz;
                fog.Record(t,95-30*Math.Sin(3*t),204-166*t,1.3);
                fog.Record(t,95-30*Math.Sin(3*t),204-166*t,1.3);
            }
            double full=FogWeight(fog);
            fog.Record(.762,65,121,0);
            double fading=FogWeight(fog);
            fog.Record(1,65,121,0);
            Require(full>55 && fading>0 && fading<full*.7 && FogWeight(fog)==0,"Wake failed to dissipate");
        }
        static void Raster(double scale)
        {
            var g=new Hatchlings();
            var kinds=new[]{WorkKind.Read,WorkKind.Write,WorkKind.Test,WorkKind.Approve};
            for(int i=0;i<4;i++)g.Set(i.ToString(),kinds[i],0);
            int w=(int)Math.Ceiling(320*scale),h=(int)Math.Ceiling(400*scale);
            var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            var v=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
            uint[] pixels=new uint[w*h];
            for(int frame=0;frame<=330;frame++){
                g.Update(frame/60.0,1.0/60,6*Math.Sin(frame*.056));
                if(frame<135 || frame%65!=5)continue;
                bool live=frame<300;
                using(var d=v.RenderOpen()){
                    d.PushTransform(new ScaleTransform(scale,scale));
                    g.Draw(d,false,scale,live);
                    g.Draw(d,true,scale,live);
                    d.Pop();
                }
                image.Clear();image.Render(v);image.CopyPixels(pixels,w*4,0);
                int[] hits=new int[4];
                for(int i=0;i<pixels.Length;i++){
                    uint a=pixels[i]>>24;
                    if(a<110)continue;
                    double x=(i%w+.5)/scale,y=(i/w+.5)/scale;
                    Require(x>32 && x<288 && y>57 && y<396,"Clipped flier");
                    Require(y<76 || y>129 || x<130 || x>190,"Face obstruction");
                    Require(y<141 || y>238 || x<98 || x>222,"Work obstruction");
                    if(a>205){
                        string key=g.Hit(x,y);
                        if(key!=null)hits[key[0]-'0']++;
                    }
                }
                foreach(int n in hits)Require(n>=90*scale*scale,"Small or unclickable silhouette");
                Require(g.Hit(160,105)==null && g.Hit(160,191)==null,"Intercepted character click");
            }
        }
        [STAThread] static int Main()
        {
            try{
                foreach(int hz in new[]{30,60,144}){
                    for(int slot=0;slot<4;slot++)
                        foreach(double change in new[]{.091,.367,.512,.781,1.015,1.402})
                            Flight(slot,hz,change);
                    Fleet(hz);Migration(hz);Dissolve(hz);
                }
                foreach(double scale in new[]{.84375,1,1.375,1.875})Raster(scale);
                Console.WriteLine("{0} helper poses at 30/60/144 Hz. Peak travel {1:F1} units/s, scale rate {2:F2}/s, bank rate {3:F1} degrees/s. Hit, cap, interruptions, shoulder ascent, reuse, wake fade and rendering at all four sizes passed.",samples,peakSpeed,peakScale,peakTilt);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
        }
    }
}
