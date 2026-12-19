using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal sealed partial class WorkPose
    {
        // Distances in stage units from the flexion crease toward the elbow.
        // The arm and hand surfaces meet underneath the metal, leaving a
        // visible span of bare wrist between the distal rim and the palm.
        internal const double BandSetback=4.72;
        internal const double ArmSeam=BandSetback-.32;
        static Point OnForearm(Point joint,double fore){
            return joint+new Vector(-S(fore),C(fore))*BandSetback;
        }
        enum Shape { Rest, Chin, Book, Type, Cup, Wave, Stroke, Five, Offer, Uncurl, Release }
        static class Palms
        {
            static readonly Pen light=Ink("DEFFFFFF",.308);
            static void Gloss(DrawingContext d,string path){PaintPath(d,null,light,path);}
            internal static readonly Drawing Band=Art(delegate(DrawingContext d){
                var metal=Silk(3,"655979","AFA7C9","F1EEFF","FFFDFC","E4E1F9","958CB8","61577F");
                PaintPath(d,Paint("45A65B73"),null,"M-3,1.42 Q0,2.38 3,1.42 L2.94,2 Q0,3.27 -3,2Z");
                PaintPath(d,metal,Ink("4F405C",.398),
                    "M-3.51,-1.78 Q0,-.79 3.51,-1.78 L3.69,1.61 Q0,2.91 -3.69,1.61Z");
                PaintPath(d,Silk(52,"ECEBFF","FFFEFF","AFABD6"),Ink("74648B",.258),
                    "M-3.42,-1.68 L-.08,-.22 3.45,-1.69 2.28,-.24 .01,1.28 -2.27,-.26Z");
                PaintPath(d,null,Ink("6C628A",.282),"M-3.54,1.04 Q-.2,2.18 3.54,1.04 M-3.22,.07 L-1.83,1.36 M3.22,.07 L1.83,1.36");
                Gloss(d,"M-3.03,1.51 Q-.54,2.26 2.59,1.55 M-2.97,-1.08 L-1.26,-.26");
                PaintPath(d,Silk(41,"FFFFFF","D2D7FD","8172AD"),Ink("564B73",.285),
                    "M0,-2.49 L1.66,-.68 .03,1.12 -1.67,-.68Z");
                PaintPath(d,Silk(60,"FFFFFF","8EE6FF","867FD7"),Ink("605084",.216),
                    "M0,-1.98 L.97,-.7 0,.56 -.98,-.7Z");
                Dot(d,Brushes.White,-.26,-.97,.295);
            });
        }

        // When the torso turns, hand occlusion belongs to the model's near
        // and far layers. Give those layers the same neutral grip, cuff and
        // attachment used by the live finger solver on the front view.
        internal static void TurnHand(uint[] texture,int size,int x,int y,int w,int h){
            const int samples=4;
            double sx=w/99d,sy=h/109d;
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            using(var d=visual.RenderOpen()){
                d.PushTransform(new ScaleTransform(samples*sx,samples*sy));
                d.PushTransform(new TranslateTransform(69,25));
                d.PushTransform(new ScaleTransform(1/Dragon.Factor,1/Dragon.Factor));
                d.PushTransform(new RotateTransform(-148.86));
                new HandSurface().Draw(d,FingerKeys.Rest);
                d.Pop();
                Point seat=OnForearm(new Point(),-149.42*Pi/180);
                At(d,Palms.Band,seat.X,seat.Y,-1,1,-149.42);
                d.Pop();d.Pop();d.Pop();
            }
            var render=new RenderTargetBitmap(w*samples,h*samples,96,96,PixelFormats.Pbgra32);
            render.Render(visual);
            var high=new HatchMesh.Mip(w*samples,h*samples);
            render.CopyPixels(high.Values,w*samples*4,0);
            var low=new HatchMesh.Mip(new HatchMesh.Mip(high));
            for(int r=0;r<h;r++)Array.Copy(low.Values,r*w,texture,(r+y)*size+x,w);
        }
    }
}
