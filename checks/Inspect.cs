using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Frostwing
{
    static class Inspect
    {
        static void Ensure(bool test) { if (!test) throw new Exception("Assertion failed."); }

        static void Tests()
        {
            var g=new DragGesture();
            g.Start(new Point(-500,0),4,4);
            g.Update(new Point(-497,-2));
            Ensure(g.Finish(false));
            g.Start(new Point(50,50),4,4);
            g.Update(new Point(55,49)); g.Update(new Point(50,50));
            Ensure(g.Moved && !g.Finish(false));
            g.Start(new Point(),4,4); Ensure(!g.Finish(true));
            var rand=new Random(1234);
            for(int n=0;n<2000;n++){
                var v=new Vector(rand.Next(-4000,4000),rand.Next(-4000,4000));
                var gaze=Motion.Target(v.X,v.Y);
                Ensure(gaze.Length<=1.00001 && Vector.Multiply(gaze,v)>=0);
            }
            Motion state=new Motion();
            state.Advance(.1,300,0,0); state.Tap(true); state.Advance(.25,0,0,0);
            Ensure(state.Mood==0 && state.BubbleAlpha>.9);
            state.PickUp(); state.Advance(.3,10,30,2); Ensure(state.Held && state.BubbleAlpha==0);
            state.Drop(); state.Advance(.4,20,-1,0); Ensure(!state.Held && state.Mood<0);
            Console.WriteLine("Gesture, gaze and reaction tests passed.");
        }
        static byte[] Render(int w,int h,Action<DrawingContext> draw)
        {
            var dv=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(dv,BitmapScalingMode.HighQuality);
            using (var dc=dv.RenderOpen()) { draw(dc); }
            var target=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            target.Render(dv);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(target));
            using (var ms=new MemoryStream()) {
                encoder.Save(ms); return ms.ToArray();
            }
        }

        static void Icon()
        {
            var sizes=new int[] {16,20,24,32,40,48,64,128,256};
            var pngs=new List<byte[]>();
            foreach(int s in sizes) {
                pngs.Add(Render(s,s,delegate(DrawingContext dc) {
                    dc.PushClip(new EllipseGeometry(new Point(s*.5,s*.5),s*.5,s*.5));
                    dc.DrawEllipse(new LinearGradientBrush(Color.FromRgb(74,63,130),Color.FromRgb(188,169,218),64),null,new Point(s*.5,s*.5),s*.5,s*.5);
                    double k=s/(s<=32?52:70);
                    dc.PushTransform(new ScaleTransform(k,k));
                    dc.PushTransform(new TranslateTransform(-160.5+s*.5/k,-(s<=32?101:99)+s*.5/k));
                    Dragon.Draw(dc,new Motion{Released=1},k);
                    dc.Pop();dc.Pop();dc.Pop();
                }));
            }
            File.WriteAllBytes("checks/portrait.png",pngs[pngs.Count-1]);
            using (var b=new BinaryWriter(File.Create("app/Frost.ico")))
            {
                b.Write((short)0); b.Write((short)1); b.Write((short)sizes.Length);
                int offset=6+16*sizes.Length;
                for(int i=0;i<sizes.Length;i++){
                    b.Write((byte)sizes[i]);b.Write((byte)sizes[i]);b.Write((short)0);
                    b.Write((short)1); b.Write((short)32);
                    b.Write(pngs[i].Length); b.Write(offset); offset+=pngs[i].Length;
                }
                foreach(var p in pngs) b.Write(p);
            }
        }

        static void Sheet()
        {
            File.WriteAllBytes("checks/eyes.png",Render(1080,800,delegate(DrawingContext d){
                d.DrawRectangle(Brushes.SlateGray,null,new Rect(0,0,1080,800));
                for (int i=0;i<10;i++){
                    var m=new Motion {LookX=i==1?-1:i==2?1:0,LookY=i==3?-1:i==4?1:0,Blink=i==5?1:i==6?.56:0,
                        Reaction=.25, Mood=i>=7?i-7:-1,Released=1};
                    d.PushClip(new RectangleGeometry(new Rect(i%2*540,i/2*160,540,160)));
                    d.PushTransform(new TranslateTransform(i%2*540+270,i/2*160+83));
                    d.PushTransform(new ScaleTransform(8,8));
                    d.PushTransform(new TranslateTransform(-160-(i==8?7:0),-107+(i>=7?i==7?16:i==8?10:13:0)));
                    Dragon.Draw(d,m,8);
                    d.Pop();d.Pop();d.Pop();d.Pop();
                }
            }));
            File.WriteAllBytes("checks/desktop.png",Render(1112,762,delegate(DrawingContext d){
                d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(25,24,51),Color.FromRgb(118,147,190),0),null,new Rect(0,0,1112,762));
                int x=14;
                foreach(double k in new double[]{1,1.375,1.875}){
                    var m=new Motion(new Gaze(993)){EnableIdle=false};
                    for(int n=0;n<75;n++)m.Advance(n/60d,k<1.1?500:k<1.5?-110:0,k<1.5?-90:0,0);
                    if(k==1.375){m.Tap(true);m.Advance(1.48,-110,-90,0);}
                    d.PushTransform(new TranslateTransform(x,762-k*400));
                    d.PushTransform(new ScaleTransform(k,k));
                    d.PushClip(new RectangleGeometry(new Rect(0,0,Motion.Width,400)));
                    d.PushTransform(new TranslateTransform(-32,0));
                    Dragon.Draw(d,m,k,true);
                    d.Pop();d.Pop();d.Pop();d.Pop(); x+=(int)(k*Motion.Width);
                }
            }));
            File.WriteAllBytes("checks/clear.png",Render(320,400,delegate(DrawingContext d){Dragon.Draw(d,new Motion{Released=1},1);}));
        }

        [STAThread] static void Main(string[] args) {
            Tests(); Sheet(); Icon();
        }
    }
}
