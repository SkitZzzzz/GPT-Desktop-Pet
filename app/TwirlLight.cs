using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // Two comet trails wind around the dancer. The orbit is split at the
    // plane of the shoulders so the distant parts actually pass behind her.
    internal static class TwirlLight
    {
        const double Pi=Math.PI;
        static double Smooth(double x)
        {
            x=Math.Max(0,Math.Min(1,x));
            return x*x*(3-2*x);
        }

        static Brush Tint(string hex)
        {
            var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
            brush.Freeze();return brush;
        }
        static Pen Edge(Brush brush,double width)
        {
            var p=new Pen(brush,width) { LineJoin=PenLineJoin.Round };
            p.Freeze();return p;
        }
        static readonly Brush Violet=Tint("9675EB"), Ice=Tint("85C8FA"),
            Dusk=Tint("638362D6"), Mist=Tint("5681ACEC"),
            Silk=Tint("D6D6C0FF"), Moon=Tint("D3C6F3FF"),
            Thread=Tint("DEFFFFFF");
        static readonly Pen BlueEdge=Edge(Mist,1.8), VioletEdge=Edge(Dusk,1.8);
        static readonly Geometry Flare=Geometry.Parse(
            "M0,-10 Q1.4,-1.7 7.7,0 Q1.4,1.7 0,10 Q-1.4,1.7 -7.7,0 Q-1.4,-1.7 0,-10 Z");
        static readonly DrawingGroup LavenderStar=Gem(Violet), IceStar=Gem(Ice);

        static DrawingGroup Gem(Brush color)
        {
            var group=new DrawingGroup();
            using (DrawingContext g=group.Open()) {
                g.DrawEllipse(new RadialGradientBrush(Color.FromArgb(170,199,169,255),
                    Color.FromArgb(0,189,182,255)),null,new Point(),16,16);
                g.DrawGeometry(color,Edge(Brushes.White,3.4),Flare);
                g.DrawGeometry(color,Edge(color,1.3),Flare);
                g.PushTransform(new ScaleTransform(.49,.55));
                g.DrawGeometry(Brushes.White,null,Flare);
                g.Pop();
            }
            group.Freeze();return group;
        }

        static void Glint(DrawingContext d,Point p,double scale,double roll,bool blue)
        {
            if(scale<.04) return;
            var m=Matrix.Identity;
            m.Scale(scale,scale);m.Rotate(roll);m.Translate(p.X,p.Y);
            d.PushTransform(new MatrixTransform(m));
            d.DrawDrawing(blue?IceStar:LavenderStar);
            d.Pop();
        }

        struct Trail
        {
            public bool Blue;
            public double Radius, Height, Angle, Span, Slope, Size;

            // u=0 is the luminous tip. Older light remains lower in the spiral.
            public Point At(double u,out double depth)
            {
                double a=Angle-Span*u, x=Math.Sin(a);
                depth=Math.Cos(a);
                double k=1/(1-.092*depth);
                double r=Radius-(Blue?11:7)*u;
                return new Point(160+x*r*k,Height+u*(Blue?25:41)+depth*23*k+x*Slope);
            }

            public void Draw(DrawingContext d,bool front)
            {
                // Split analytically at each quarter-turn silhouette. Both
                // passes share their exact endpoints to avoid little gaps.
                double u=0;
                while(u<1) {
                    double a=Angle-u*Span;
                    double cut=(Math.Ceiling((a-Pi*.5)/Pi-1e-8)-1)*Pi+Pi*.5;
                    double end=Math.Min(1,(Angle-cut)/Span);
                    if(end<=u+1e-8) break;
                    if((Math.Cos(Angle-(u+end)*.5*Span)>=0)==front)
                        Segment(d,u,end,front);
                    u=end;
                }

                double z;
                Point tip=At(0,out z);
                if((z>=0)==front) {
                    Glint(d,tip,Size*(.92+.13*z),Angle*19,Blue);
                    d.DrawEllipse(Brushes.White,null,new Point(tip.X+6,tip.Y-7),1.8,1.8);
                }
                for(int i=0;i<6;i++) {
                    double s=.079+i*.146;
                    Point p=At(s,out z);
                    if((z>=0)!=front) continue;
                    p.Y+=(i%2==0?1:-1)*(5+8*s)+3*Math.Sin(Angle*1.7+2.2*i);
                    double v=Size*(1-.62*s)*(.91+.19*Math.Cos(3.0*Angle+i*1.63));
                    if(i==1 || i==4) Glint(d,p,.61*v,Angle*32+i*11,!Blue);
                    else d.DrawEllipse(Brushes.White,Blue?BlueEdge:VioletEdge,p,2.3*v,2.3*v);
                }
            }

            void Segment(DrawingContext d,double from,double to,bool front)
            {
                int steps=Math.Max(2,(int)Math.Ceiling((to-from)*Span*16));
                var mid=new Point[steps+1];
                var offsets=new Vector[steps+1];
                for(int j=0;j<=steps;j++){
                    double u=from+(to-from)*j/steps;
                    double z; mid[j]=At(u,out z);
                    // The streak swells just behind the star, then narrows to a point.
                    double w=(1-u)*(1-u*.30)*(.35+.65*Smooth(u/.085));
                    double a=Angle-Span*u;
                    double horizontal=Math.Cos(a)-.092;
                    double vertical=-.204*Math.Sin(a)+Slope/Radius*Math.Cos(a);
                    Vector normal=new Vector(-vertical,horizontal);
                    if(normal.Length>.001) normal.Normalize();
                    offsets[j]=normal*(Size*w*(.89+.16*z));
                }
                if(!front) d.PushOpacity(.70);
                Strip(d,mid,offsets,5.25,Blue?Mist:Dusk);
                Strip(d,mid,offsets,2.68,Blue?Moon:Silk);
                Strip(d,mid,offsets,1.28,Thread);
                if(!front) d.Pop();
            }

            static void Strip(DrawingContext d,Point[] mid,Vector[] offsets,double width,Brush brush)
            {
                var path=new StreamGeometry();
                using(var c=path.Open()){
                    c.BeginFigure(mid[0]+offsets[0]*width,true,true);
                    for(int j=1;j<mid.Length;j++) c.LineTo(mid[j]+offsets[j]*width,true,true);
                    for(int j=mid.Length-1;j>=0;j--) c.LineTo(mid[j]-offsets[j]*width,true,true);
                }
                path.Freeze();
                d.DrawGeometry(brush,null,path);
            }
        }

        internal static void Draw(DrawingContext dc,double progress,bool front)
        {
            if(!(progress>0 && progress<1)) return;
            double t=progress;
            double sweep=Puppet.Angle(t)/360;
            double lift=Math.Sin(Pi*sweep);
            double r=79+22*lift;
            double y=297-37*lift-36*sweep;
            double angle=-1.42+2*Pi*(.88*sweep+.41*t);
            double energy=Smooth((t-.036)/.15)*(1-Smooth((t-.749)/.196));
            if(energy>.008){
                dc.PushOpacity(energy);
                var main=new Trail { Radius=r,Height=y,Angle=angle,Span=1.75+1.62*lift,
                    Slope=-16+8*sweep, Size=.82+.32*energy };
                var echo=new Trail { Blue=true,Radius=r-6,Height=y-29,Angle=angle-2.86,
                    Span=1.35+1.19*lift,Slope=12-7*sweep,Size=.63+.19*energy };
                echo.Draw(dc,front);
                main.Draw(dc,front);
                dc.Pop();
            }
            // A few flecks peel off at the sides and float up after the dress settles.
            if(!front || t<.61) return;
            for(int i=0;i<6;i++) {
                double u=(t-.61-.025*i)/.26;
                if(u<=0 || u>=1) continue;
                double side=(i%2==0?1:-1);
                double fade=Smooth(u/.23)*(1-Smooth((u-.51)/.49));
                double x=160+side*(88+9*Math.Sin(i*4.6)+7*u);
                double py=252-(i%3)*28-86*u+17*u*u;
                Glint(dc,new Point(x,py),(.46+.10*(i%3))*fade,side*(20+56*u),i%3==0);
            }
        }
    }
}
