using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal sealed partial class WorkPose
    {
        // The hand has its own local wrist joint. All outlines run from the
        // same narrow base. The bracelet follows the forearm, not the fingers.
        enum Shape { Rest, Chin, Book, Type, Cup, Wave, Stroke, Five, Offer, Uncurl }
        static class Palms
        {
            static readonly Pen light=Ink("DEFFFFFF",.308);
            static void Gloss(DrawingContext d,string path){PaintPath(d,null,light,path);}
            internal static readonly Drawing Band=Art(delegate(DrawingContext d){
                var metal=Silk(11,"746588","C0BADA","F6F4FF","FFFDFC","E4E1F9","958CB8","5E547D");
                PaintPath(d,metal,Ink("493753",.48),"M-3.72,2.19 L-3.36,-3.24 Q-1.64,-4.19 .03,-3.54 Q1.96,-4.44 3.45,-3.04 L3.77,2.18 Q.61,3.73 -3.72,2.19Z");
                PaintPath(d,Silk(63,"FAFAFF","D3D1EB","9B94C8"),Ink("796994",.306),
                    "M-3.43,-3.37 L-.52,-2.04 0,-2.88 .55,-2.1 3.44,-3.32 2.32,-1.46 .04,.13 -1.83,-.88Z");
                PaintPath(d,null,Ink("75678B",.35),"M-3.48,1.43 Q-.72,2.73 3.57,1.49 M-3.31,.01 L-.86,2.41 M3.38,-.23 L1.13,2.29");
                Gloss(d,"M-2.7,1.45 Q-.79,2.06 2.61,1.51 M-.1,.82 L-.36,-.77");
                PaintPath(d,Silk(43,"FAFFFF","B6ECFF","9484D5"),Ink("5A517B",.346),"M.1,-4.91 L1.33,-2.84 .08,-.77 -1.19,-2.83Z");
                Dot(d,Brushes.White,-.28,-3.04,.45);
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
                At(d,Palms.Band,0,0,-.96,.88,-149.42);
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
