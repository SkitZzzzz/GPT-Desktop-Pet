using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // All coordinates here are on the 320 x 400 stage. The actual desktop
    // clips it to x=32..288. Type sizes stay legible on the miniature setting.
    internal sealed class WorkBanner
    {
        static Brush Paint(string hex){
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));b.Freeze();return b;
        }
        static Pen Line(Brush b,double width){
            var p=new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze();return p;
        }
        static Geometry Shape(string str){var g=Geometry.Parse(str);g.Freeze();return g;}
        static readonly Brush Ink=Paint("3C335A"), Mute=Paint("695F84"), Paper=Paint("FCFFFEFF"),
            Shade=Paint("201D174E"), Purple=Paint("7453BF"), Amber=Paint("B06414"),
            Rose=Paint("B64268"), Teal=Paint("167D77"), Ice=Paint("3A70B6"),
            Cloud=Paint("EFEAFF"), Hint=Paint("FFF0CB"), Pink=Paint("FFEAF1"),
            Dew=Paint("DCF6EF"), Blue=Paint("E4F1FF");
        static readonly Pen Outline=Line(Paint("D6CEF0"),1.05),Focus=Line(Paint("8672D5"),1.5),
            Arrow=Line(Mute,1.55),Div=Line(Paint("DFDBEC"),1);
        static readonly Pen[] Lines={Line(Purple,1.55),Line(Amber,1.65),Line(Rose,1.6),Line(Teal,1.8),Line(Ice,1.45)};
        static readonly Brush[] Tints={Cloud,Hint,Pink,Dew,Blue};
        static readonly Geometry[] Marks={
            Shape("M-6,-3 H6 M-6,0 H3 M-6,3 H5"),
            Shape("M0,-6 Q1,-1 6,0 Q1,1 0,6 Q-1,1 -6,0 Q-1,-1 0,-6 Z"),
            Shape("M-5,-3 L-1,0 -5,3 M1,4 H5"),
            Shape("M-6,-4 Q-3,-5 0,-3.5 Q3,-5 6,-4 V4 Q3,3 0,4.6 Q-3,3 -6,4 Z M0,-3.2 V4"),
            Shape("M-5,-3 L-8,0 -5,3 M5,-3 L8,0 5,3 M1.5,-5 L-1.5,5"),
            Shape("M-2,-6 H2 M-1,-5 V-2 L-5,4 Q-6,6 -3,6 H3 Q6,6 5,4 L1,-2 V-5 M-3,2 H3"),
            Shape("M-3,-3 A3.1,3.1 0 1,1 1,0 Q0,.5 0,1.6 M0,4.7 V5"),
            Shape("M0,-5 V1.5 M0,4.7 V5"),
            Shape("M-5,0 L-1.7,3.2 5,-4"),
            Shape("M-2.3,-4 V4 M2.3,-4 V4")
        };
        static readonly Geometry Chevron=Shape("M-2,-3 L1,0 -2,3");
        static readonly CultureInfo Chinese=CultureInfo.GetCultureInfo("zh-CN");
        static readonly Typeface Body=new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
        static readonly Typeface TimeFace=new Typeface(new FontFamily("Consolas, Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
        static int Accent(WorkKind k){
            if(k==WorkKind.Approve)return 1;
            if(k==WorkKind.Trouble || k==WorkKind.Interrupted)return 2;
            if(k==WorkKind.Done)return 3;
            if(k==WorkKind.Read||k==WorkKind.Test)return 4;
            return 0;
        }
        WorkKind kind,requested;
        string caption,nextCaption,clock,nextClock;
        FormattedText title,timer;
        bool wanted,swapping,pressed,armed;
        double shown=-10,exit=-10,exitAlpha,opacity,change=-10,hover,last,width;
        double oldFont,oldTimerWidth,offset,fade=1;
        Rect hit=Rect.Empty;
        internal bool Hover;
        internal bool Pressed {get{return pressed;}}
        internal Rect Bounds {get{return hit;}}
        internal bool IsVisible {get{return opacity>.03;}}
        internal bool Hit(double x,double y){
            return wanted && opacity>.25 && hit.Contains(x,y);
        }
        // The window clips a centred portion of the model. WPF gives mouse
        // positions in local DIPs at the current monitor DPI.
        internal static Point ToStage(Point local,double width,double height){
            return new Point(local.X*Motion.Width/Math.Max(1,width)+(Dragon.SpriteSize-Motion.Width)*.5,
                local.Y*Motion.Height/Math.Max(1,height));
        }
        internal bool Press(Point p){return armed=pressed=Hit(p.X,p.Y);}
        internal bool Release(Point p){
            bool open=armed && pressed && Hit(p.X,p.Y);
            Cancel();
            return open;
        }
        internal void Cancel(){armed=pressed=false;}
        internal void Show(WorkKind state,string line,string suffix,double t){
            requested=state;nextCaption=line;nextClock=suffix;
            if(!wanted){
                wanted=true;shown=t;
                if(opacity>.01)shown-=.22*opacity;
                if(opacity<.08)Assign();
            }
            if(!swapping&&(kind!=state||caption!=line)){
                swapping=true;change=t;
            } else if(!swapping && clock!=suffix){clock=suffix;timer=null;}
        }
        void Assign(){
            caption=nextCaption;clock=nextClock;kind=requested;
            title=timer=null;
        }
        internal void Hide(double t){
            if(!wanted)return;
            exit=t;exitAlpha=opacity;wanted=Hover=armed=false;swapping=false;
        }
        internal bool Step(double t){
            double dt=Math.Max(0,Math.Min(.2,t-last));last=t;
            opacity=wanted?Motion.Ease((t-shown)/.23):exitAlpha*(1-Motion.Ease((t-exit)/.165));
            if(opacity<=.001 && !wanted){width=0;hover=0;hit=Rect.Empty;return false;}
            hover+=((Hover?1:0)-hover)*(1-Math.Exp(-dt*20));
            offset=0;fade=1;
            if(swapping){
                double u=(t-change)/.23;
                // Never overlay two labels: a single text layer leaves and enters.
                if(u<.39){fade=1-Motion.Ease(u/.39);offset=-3.1*(1-fade);}
                else{
                    if(caption!=nextCaption||kind!=requested||clock!=nextClock)Assign();
                    fade=Motion.Ease((u-.39)/.61);offset=3.2*(1-fade);
                }
                if(u>=1)swapping=false;
            }
            return swapping || t-shown<.45 || !wanted || (hover>.01&&hover<.99);
        }
        internal void Draw(DrawingContext dc,double scale){
            if(opacity<.001 || String.IsNullOrEmpty(caption))return;
            double font=Math.Max(12.6,Math.Min(15.0,14.3/Math.Max(.5,Math.Sqrt(scale))));
            if(oldFont!=font){oldFont=font;title=timer=null;}
            if(timer==null){
                double prior=oldTimerWidth;
                timer=new FormattedText(clock,Chinese,FlowDirection.LeftToRight,TimeFace,font*.83,Mute,1.0);
                oldTimerWidth=timer.Width;
                if(Math.Abs(oldTimerWidth-prior)>.02)title=null;
            }
            if(title==null){
                title=new FormattedText(caption,Chinese,FlowDirection.LeftToRight,Body,font,Ink,1.0);
                double room=235-74-timer.Width;
                if(title.Width>room)title.SetFontSize(font*room/title.Width);
            }
            double target=Math.Max(157,Math.Min(239,74+title.Width+timer.Width));
            // Constant edges for each label; clocks use a tabular face.
            width=target;
            double h=33.6;
            double cx=160, cy=31+4*(1-opacity)-1.2*hover;
            double l=cx-width*.5,r=cx+width*.5;
            hit=new Rect(l,cy-.5*h,width,h);
            int tone=Accent(kind);
            dc.PushOpacity(opacity);
            dc.DrawRoundedRectangle(Shade,null,new Rect(l+.25,cy-.5*h+2.5,width,h),18,18);
            dc.DrawRoundedRectangle(pressed && Hover?Cloud:Paper,hover>.33?Focus:Outline,hit,17,17);
            dc.PushOpacity(fade);
            dc.PushTransform(new TranslateTransform(0,offset));
            dc.DrawEllipse(Tints[tone],null,new Point(l+17,cy),11.9,11.9);
            dc.PushTransform(new TranslateTransform(l+17,cy));
            dc.DrawGeometry(null,Lines[tone],Marks[(int)kind]);
            dc.Pop();
            dc.DrawText(title,new Point(l+34,cy-title.Height*.5-.55));
            double tx=r-24-timer.Width;
            dc.DrawLine(Div,new Point(tx-6.2,cy-5.5),new Point(tx-6.2,cy+5.5));
            dc.DrawText(timer,new Point(tx,cy-timer.Height*.5+.24));
            dc.PushTransform(new TranslateTransform(r-12+hover*1.9,cy));
            dc.DrawGeometry(null,Arrow,Chevron);
            dc.Pop();
            dc.Pop();dc.Pop();dc.Pop();
        }
    }
}
