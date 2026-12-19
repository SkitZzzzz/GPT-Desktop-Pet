using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    // A single per-pixel-alpha surface. Everything outside the drawing stays clear.
    internal sealed class DragonSurface : FrameworkElement
    {
        readonly Motion m;
        internal DragonSurface(Motion state)
        {
            m=state;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        }
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if (ActualWidth<=0 || ActualHeight<=0) return;
            dc.PushTransform(new ScaleTransform(ActualWidth / Motion.Width, ActualHeight / Motion.Height));
            dc.PushTransform(new TranslateTransform((Motion.Width-Dragon.SpriteSize)*.5,0));
            Dragon.Draw(dc,m,ActualWidth/Motion.Width*VisualTreeHelper.GetDpi(this).DpiScaleX,true);
            dc.Pop(); dc.Pop();
        }
    }

    internal static partial class Dragon
    {
        internal const double SpriteSize=320, SpriteTop=66;
        internal const double Factor=SpriteSize/1024;
        static Color ColorOf(string hex) { return (Color)ColorConverter.ConvertFromString("#" + hex); }
        static Brush Solid(string hex)
        {
            var b=new SolidColorBrush(ColorOf(hex)); b.Freeze(); return b;
        }
        static Pen Line(Brush b,double width)
        {
            var p=new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze(); return p;
        }
        static Geometry G(string d) { Geometry g=Geometry.Parse(d); g.Freeze(); return g; }

        static readonly Brush White=Brushes.White,
            Coral=Solid("FF87AE"),
            Violet=Solid("9D80F8"), Gold=Solid("FFD778"), Shadow=Solid("350C0826"),
            BubbleBg=Solid("FAFFFFFF"), TextInk=Solid("43375D"), BubbleEdge=Solid("C5B7ED");
        static readonly Pen Pale=Line(White,2.3), Edge=Line(BubbleEdge,1.6);
        static readonly Geometry Star=G("M0,-12 Q1.5,-1.5 10,0 Q1.5,1.5 0,12 Q-1.5,1.5 -10,0 Q-1.5,-1.5 0,-12 Z");
        static readonly Geometry Heart=G("M0,10 C-4,7 -12,1 -11,-5 C-10,-11 -3,-12 0,-7 C4,-12 11,-11 11,-5 C12,1 5,7 0,10 Z");
        static void Particles(DrawingContext dc, Motion m)
        {
            if (m.Mood<0) return;
            for (int n=0;n<7;n++)
            {
                double p=Motion.Unit((m.Reaction-(n%3)*.075)/1.03);
                if (p<=0 || p>=1) continue;
                double life=Motion.Unit(p*8)*Motion.Unit((1-p)*3.6);
                bool heart=m.Mood==0 && n%2==0;
                double side=n%2==0 ? 1 : -1;
                double x=n==0?198+17*p:160+side*(46+6*(n%3)+p*31);
                double y=n==0?123-50*p:146+(n%3)*22-93*p+10*Math.Cos(n);
                dc.PushOpacity(life);
                dc.PushTransform(new TranslateTransform(x,y));
                dc.PushTransform(new RotateTransform(side*(heart?15:40)*p));
                double scale=(n==0?.77:.4+(n%3)*.095)*(.45+life*.55);
                dc.PushTransform(new ScaleTransform(scale,scale));
                dc.DrawGeometry(heart?Coral:(n%3==0?Violet:Gold),Pale,heart?Heart:Star);
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
        }

        static readonly Typeface FaceFont = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        static readonly Geometry Tip=G("M-9,-1 L0,7 L9,-1 Z");
        static string lastLabel;
        static double lastFont;
        static FormattedText text;
        static void Bubble(DrawingContext dc, Motion m,double scale)
        {
            if (m.BubbleAlpha<=.001 || string.IsNullOrEmpty(m.Message)) return;
            double fs=Math.Min(15,Math.Max(10.4,14.1/scale));
            if (text==null || lastLabel!=m.Message || lastFont!=fs) {
                lastLabel=m.Message;lastFont=fs;
                text=new FormattedText(lastLabel,CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight,FaceFont,fs,TextInk,1.0);
            }
            double w=text.Width+30,h=Math.Max(26,fs*2.02);
            dc.PushOpacity(m.BubbleAlpha);
            dc.PushTransform(new TranslateTransform(160,48-h+4*(1-m.BubbleAlpha)));
            dc.DrawRoundedRectangle(Shadow,null,new Rect(-w/2,3,w,h),h/2,h/2);
            dc.DrawRoundedRectangle(BubbleBg,Edge,new Rect(-w/2,0,w,h),h/2,h/2);
            dc.PushTransform(new TranslateTransform(0,h));
            dc.DrawGeometry(White,Edge,Tip);
            dc.DrawRectangle(White,null,new Rect(-9,-3,18,3));
            dc.Pop();
            dc.DrawText(text,new Point(-text.Width/2,(h-text.Height)/2-1));
            dc.Pop(); dc.Pop();
        }

        internal static void Draw(DrawingContext dc,Motion m,double scale,bool interactive=false)
        {
            double p=m.Reaction;
            double hop=m.Mood>=0 ? -2.6*Motion.Pulse(p,.062,.07,.15)+
                (m.Mood==0?17:m.Mood==1?10:13)*Motion.Pulse(p-.06,.17,.18,.43)
                -1.55*Motion.Pulse(p-.48,.075,.076,.26) : 0;
            double wave=.14*m.Breath+.075*Math.Sin(m.Time*3.2);
            double settle=m.Released<.62?5.7*Math.Sin(m.Released*14.5)*Math.Exp(-6.3*m.Released):0;
            double angle=.42*m.Lean+m.Tilt+m.Job.Lean+.66*m.Rest.BodyTilt+(m.Mood==1?2.8*Motion.Pulse(p,.26,.38,.94):0);
            double x=.73*m.Rest.BodyX+.57*m.Reach+.47*m.Sway+2.94*(angle-m.Tilt);
            double y=wave-hop+settle+.86*m.Rest.BodyY+(m.Pressed&&!m.Held?2.4:0);
            double free=1-m.Walk.Blend;
            x=x*free+m.Walk.PixelCorrection; y*=free; angle*=free;
            if(m.Spinning){
                TwirlLight.Draw(dc,m.Spin,false);
                y+=Puppet.Lift(m.Spin);
                angle-=4.5*Motion.Pulse(m.Spin,.079,.083,.18);
                angle+=3.5*Motion.Pulse(m.Spin-.74,.07,.09,.216);
            }
            m.Flight.Draw(dc,false,scale,interactive);
            m.Job.Draw(dc,m,false);
            Puppet.Draw(dc,m,scale,interactive,x,y,angle);
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new RotateTransform(angle,160,200));
            m.Job.Draw(dc,m,true);
            if (!m.Spinning){Particles(dc,m);Puppet.Ambient(dc,m);}
            dc.Pop(); dc.Pop();
            if(m.Spinning) TwirlLight.Draw(dc,m.Spin,true);
            m.Flight.Draw(dc,true,scale,interactive);
            m.Job.DrawPalms(dc,true,scale);
            m.Ribbon.Draw(dc,scale);
            Bubble(dc,m,scale);
        }
    }
}
