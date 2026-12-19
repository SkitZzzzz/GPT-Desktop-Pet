using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // All positions are in the unscaled 320 x 400 character canvas.
    internal static class Effects
    {
        internal const int None=0, Sleep=1, Crystal=2, Hearts=3, Glint=4, Snow=5,
            Curious=6, Firefly=7, Sneeze=8;

        static double Unit(double x) { return Math.Min(1, Math.Max(0,x)); }
        static double Phase(double x) { return x-Math.Floor(x); }
        static double Fade(double p) { return Unit(p*5)*Unit((1-p)*4); }
        static Brush Paint(string rgb)
        {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+rgb));
            b.Freeze(); return b;
        }
        static Pen Line(Brush b,double width)
        {
            var p=new Pen(b,width) { StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round };
            p.Freeze(); return p;
        }
        static DrawingGroup Art(Action<DrawingContext> render)
        {
            var g=new DrawingGroup();
            using(var d=g.Open()) render(d);
            g.Freeze(); return g;
        }
        static DrawingGroup Mark(string path,Brush color,double width)
        {
            return Art(delegate(DrawingContext d) {
                Geometry g=Geometry.Parse(path);
                d.DrawGeometry(null,Line(Brushes.White,width+4.6),g);
                d.DrawGeometry(null,Line(color,width),g);
            });
        }
        static DrawingGroup Twinkle(Brush color)
        {
            return Art(delegate(DrawingContext d) {
                Geometry g=Geometry.Parse("M0,-11 Q1,-2 9,0 Q1,2 0,11 Q-1,2 -9,0 Q-1,-2 0,-11 Z");
                d.DrawGeometry(color,Line(Brushes.White,3),g);
                d.DrawGeometry(color,Line(color,1.1),g);
                d.DrawEllipse(Brushes.White,null,new Point(),1.7,2.1);
            });
        }
        static DrawingGroup Halo(Color c)
        {
            return Art(delegate(DrawingContext d) {
                var b=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
                d.DrawEllipse(b,null,new Point(),24,24);
            });
        }

        static readonly Brush Lilac=Paint("7753BF"), Ice=Paint("699CDC");
        static readonly DrawingGroup Zed=Mark("M-6,-6 L5,-6 L-5,6 L6,6",Lilac,4.2);
        static readonly DrawingGroup Question=Art(delegate(DrawingContext d) {
            d.DrawDrawing(Mark("M-8,-7 C-8,-19 10,-18 8,-7 C7,-1 0,-3 0,4",Lilac,5.5));
            d.DrawEllipse(Lilac,Line(Brushes.White,2.4),new Point(0,13),4.3,4.3);
        });
        static readonly DrawingGroup GoldStar=Twinkle(Paint("F2A636")), VioletStar=Twinkle(Paint("9970ED"));
        static readonly DrawingGroup Glow=Halo(Color.FromArgb(199,188,139,255));
        static readonly DrawingGroup Heart=Art(delegate(DrawingContext d) {
            var h=Geometry.Parse("M0,10 C-4,7 -11,2 -11,-4 C-11,-11 -4,-12 0,-7 C4,-12 11,-11 11,-4 C11,2 4,7 0,10 Z");
            var pink=new LinearGradientBrush(Color.FromRgb(255,168,197),Color.FromRgb(242,92,152),90);
            d.DrawGeometry(pink,Line(Brushes.White,5),h);
            d.DrawGeometry(pink,Line(Paint("CB538D"),1.3),h);
            d.DrawGeometry(null,Line(Brushes.White,2.3),Geometry.Parse("M-7,-3 Q-7,-6 -4,-6"));
        });
        static readonly DrawingGroup Flake=Art(delegate(DrawingContext d) {
            var branch=Geometry.Parse("M0,0 L0,-11 M-3.4,-8.8 L0,-5.5 L3.4,-8.8");
            foreach(Pen p in new Pen[]{Line(Brushes.White,5),Line(Ice,2.25)}) {
                for(int n=0;n<6;n++) {
                    d.PushTransform(new RotateTransform(n*60));
                    d.DrawGeometry(null,p,branch); d.Pop();
                }
            }
            d.DrawEllipse(Brushes.White,null,new Point(),1.9,1.9);
        });
        static readonly DrawingGroup Wisp=Art(delegate(DrawingContext d) {
            d.DrawDrawing(Halo(Color.FromArgb(240,255,204,87)));
            d.DrawEllipse(Paint("FFE792"),Line(Brushes.White,2.2),new Point(),6.1,6.1);
            d.DrawEllipse(Brushes.White,null,new Point(-1,-1.5),3.2,3.2);
        });

        // Orthographic projection of a spinning, six-sided double pyramid.
        // One sixth of a turn repeats. The 32 fixed drawings avoid rebuilding
        // facet geometry on each animation frame.
        static class Prism
        {
            internal static readonly DrawingGroup[] Frames=new DrawingGroup[32];
            static Prism()
            {
                for(int n=0;n<Frames.Length;n++) Frames[n]=Make((double)n/Frames.Length);
            }
            static Geometry Polygon(params Point[] pts)
            {
                var g=new StreamGeometry();
                using(var s=g.Open()) {
                    s.BeginFigure(pts[0],true,true);
                    for(int n=1;n<pts.Length;n++) s.LineTo(pts[n],true,false);
                }
                g.Freeze(); return g;
            }
            static DrawingGroup Make(double phase)
            {
                return Art(delegate(DrawingContext d) {
                    var a=new Point(0,-15); var b=new Point(0,15);
                    var p=new Point[4];
                    for(int n=0;n<4;n++) {
                        double r=(n-2+phase)*Math.PI/3;
                        p[n]=new Point(11*Math.Sin(r),2*Math.Cos(r));
                    }
                    var hull=Polygon(a,p[3],b,p[0]);
                    d.DrawGeometry(Lilac,Line(Brushes.White,5.2),hull);
                    for(int n=0;n<3;n++) {
                        double l=.5+.5*Math.Cos((n-1.5+phase)*Math.PI/3+.81);
                        var top=Color.FromRgb((byte)(110+104*l),(byte)(67+143*l),255);
                        var bottom=Color.FromRgb((byte)(195-87*l),(byte)(152-98*l),(byte)(255-43*l));
                        d.DrawGeometry(new SolidColorBrush(top),null,Polygon(a,p[n],p[n+1]));
                        d.DrawGeometry(new SolidColorBrush(bottom),null,Polygon(b,p[n],p[n+1]));
                    }
                    d.DrawGeometry(null,Line(Lilac,1.6),hull);
                    d.DrawLine(Line(Brushes.White,1.8),new Point(-6.2,-3.6),new Point(-2,-10));
                });
            }
        }

        static void Place(DrawingContext d,DrawingGroup art,double x,double y,double scale,double angle,double opacity)
        {
            if(scale<.01 || opacity<.01) return;
            Matrix m=Matrix.Identity;
            m.Scale(scale,scale); m.Rotate(angle); m.Translate(x,y);
            d.PushTransform(new MatrixTransform(m));
            if(opacity<1) d.PushOpacity(opacity);
            d.DrawDrawing(art);
            if(opacity<1) d.Pop();
            d.Pop();
        }

        static void Magic(DrawingContext d,double t,double power)
        {
            double x=233+2*Math.Sin(3*t),y=208-13*power+2.3*Math.Cos(5*t);
            double size=.38+.39*power;
            Place(d,Glow,x,y,1.26*size,0,1);
            Place(d,Prism.Frames[(int)(Phase(t*1.3)*32)],x,y,size,7*Math.Sin(4*t),1);
            for(int i=0;i<3;i++) {
                double phase=t*3.6+i*2*Math.PI/3;
                double light=.5+.5*Math.Cos(phase);
                Place(d,i==0?GoldStar:VioletStar,x+21*Math.Cos(phase),y+13*Math.Sin(phase),
                    .31+.32*light,phase*30,.55+.45*light);
            }
        }

        internal static void Draw(DrawingContext dc,int kind,double t,double weight,double abundance,
            double headX,double headY,double lookX=0,double lookY=0)
        {
            double strength=Unit(Math.Min(weight,abundance));
            if(kind==None || strength<.015 || t<0) return;
            dc.PushOpacity(strength);
            switch(kind)
            {
                case Sleep:
                    for(int i=0;i<3;i++) {
                        double p=Phase(.53*t+i/3.0);
                        Place(dc,Zed,headX+110-24*p+4*Math.Sin(7*p),headY+108-55*p,
                            .42+.32*p,-12+15*Math.Sin(5*p),Fade(p));
                    }
                    break;
                case Crystal:
                    Magic(dc,t,strength);
                    break;
                case Hearts:
                    for(int i=0;i<3;i++) {
                        double p=Phase(t*.61+i/3.0);
                        double s=i==1 ? -1 : 1;
                        Place(dc,Heart,headX+160+s*(49+17*p+5*Math.Cos(7*p)),headY+117-52*p,
                            .43+.31*Math.Sin(Math.PI*p),s*(9+10*Math.Sin(5*p)),Fade(p));
                    }
                    break;
                case Glint:
                    for(int i=0;i<3;i++) {
                        double b=.5+.5*Math.Sin(7*t-2*i);
                        Place(dc,i==1?VioletStar:GoldStar,headX+103+12*i,headY+(i==0?91:i==1?72:56),
                            .31+.47*b,20*Math.Cos(4*t+i),.57+.43*b);
                    }
                    break;
                case Snow:
                    for(int i=0;i<6;i++) {
                        double p=Phase(.35*t+i*.16667), s=(i%2==0)?-1:1;
                        Place(dc,i%3==2?VioletStar:Flake,160+s*(65+21*p+10*Math.Sin(6*p+i)),72+221*p,
                            .59+.15*(i%3),s*(i*23+88*p),Fade(p));
                    }
                    break;
                case Curious:
                    Place(dc,Question,headX+212,headY+92-6*strength+2*Math.Sin(t*5),
                        .38+.35*strength,12+9*Math.Sin(t*4),1);
                    break;
                case Firefly:
                    double x=160+74*lookX,y=106+56*lookY;
                    double flicker=.5+.5*Math.Cos(t*10);
                    Place(dc,Wisp,x,y,.84+.21*flicker,0,1);
                    Place(dc,GoldStar,x+10,y-9,.38+.28*(1-flicker),t*80,1);
                    break;
                case Sneeze:
                    double q=Unit((t-1.02)/.68), wave=1-Math.Pow(1-q,3);
                    for(int i=0;i<3;i++) {
                        double a=(i-1)*.71-.28;
                        Place(dc,i==1?Flake:VioletStar,headX+196+40*wave*Math.Cos(a),
                            headY+107+40*wave*Math.Sin(a)+20*q*q,.92-.31*q,85*wave+i*17,Fade(q));
                    }
                    break;
            }
            dc.Pop();
        }
    }
}
