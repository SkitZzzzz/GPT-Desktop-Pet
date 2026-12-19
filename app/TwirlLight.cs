using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // Two inclined rings of frost. Their motion is tied to the actual bearing
    // of the skirt. Split the arcs at the silhouette, before ordering layers.
    internal static class TwirlLight
    {
        const double Pi=Math.PI;
        static Brush Solid(string hex) {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
            b.Freeze();return b;
        }
        static Brush Fade(string a,string b){
            var g=new LinearGradientBrush(((SolidColorBrush)Solid(a)).Color,
                                          ((SolidColorBrush)Solid(b)).Color,27);
            g.Freeze();return g;
        }
        static Pen Edge(Brush brush,double width){
            var p=new Pen(brush,width){LineJoin=PenLineJoin.Round};p.Freeze();return p;
        }
        static readonly Brush Sky=Solid("DA68CFFF"),Iris=Solid("CC8D9BFB"),Inner=Solid("EDF6FFFF"),
            Air=Solid("2584DFFF"),Frost=Solid("51AAF7FF"),Mist=Solid("4290ABFA"),
            Deep=Solid("89508CDF"),Sea=Solid("923381DC");
        static readonly Pen Stroke=Edge(Solid("9CFFFFFF"),.6);
        static readonly Geometry Prism=Geometry.Parse("M-11,0 L-2,-2.9 L10,0 L-2,2.9 Z");
        static readonly Geometry Top=Geometry.Parse("M-11,0 L-2,-2.9 L10,0 L-2,0 Z");
        static readonly Geometry Tip=Geometry.Parse("M-2,0 L10,0 L-2,2.9 Z");
        static readonly Geometry Flare=Geometry.Parse(
            "M0,-9 C.9,-2 1.2,-.8 6.5,0 C1.2,.8 .9,2 0,9 C-.9,2 -1.2,.8 -6.5,0 C-1.2,-.8 -.9,-2 0,-9 Z");
        static readonly DrawingGroup Shard=Gem(false),Star=Gem(true);

        static DrawingGroup Gem(bool gleam){
            var group=new DrawingGroup();
            using(var d=group.Open()){
                if(gleam){
                    var halo=new RadialGradientBrush(Color.FromArgb(208,163,242,255),Color.FromArgb(0,107,172,251));
                    halo.GradientStops.Add(new GradientStop(Color.FromArgb(80,88,176,250),.42));
                    d.DrawEllipse(halo,null,new Point(),14,14);
                    d.DrawGeometry(Brushes.White,Edge(Solid("8E76CFFF"),1.04),Flare);
                }else{
                    d.DrawGeometry(Fade("B9A5C8FA","DC4289E2"),Stroke,Prism);
                    d.DrawGeometry(Fade("E486E6FF","F7FFFFFF"),null,Top);
                    d.DrawGeometry(Solid("CCC9FDFF"),null,Tip);
                    d.DrawLine(Stroke,new Point(-8,0),new Point(8,0));
                }
            }
            group.Freeze();return group;
        }
        static void Glint(DrawingContext d,Point p,double scale,double roll,bool star){
            if(scale<.055)return;
            var m=Matrix.Identity;
            m.Scale(scale,scale);m.Rotate(roll);m.Translate(p.X,p.Y);
            d.PushTransform(new MatrixTransform(m));d.DrawDrawing(star?Star:Shard);d.Pop();
        }

        struct Trail
        {
            internal bool Upper;
            internal double Radius,Height,Angle,Span,Incline,Size,Life;

            Point At(double u,out double depth){
                double a=Angle-Span*u;
                depth=Math.Cos(a);
                double perspective=1/(1-.084*depth),side=Math.Sin(a)*perspective;
                double r=Radius-(Upper?9:13)*u+2.8*Math.Sin(2*a-.5*Angle);
                return new Point(160+side*r,Height+u*(Upper?21:29)+depth*(Upper?20:25)*perspective+
                                 side*Incline+3.1*Math.Sin(2*a+.41*Angle));
            }
            internal void Draw(DrawingContext d,bool front){
                // The two drawing passes share the exact junction and its
                // derivative, even when the angular velocity changes.
                double u=0;
                while(u<1){
                    double a=Angle-u*Span;
                    double cut=(Math.Ceiling((a-Pi*.5)/Pi-1e-8)-1)*Pi+Pi*.5;
                    double end=Math.Min(1,(Angle-cut)/Span);
                    if(end<=u+1e-8)break;
                    if((Math.Cos(Angle-(u+end)*.5*Span)>=0)==front)Segment(d,u,end);
                    u=end;
                }
                double z;
                Point tip=At(0,out z);
                if((z>=0)==front)Glint(d,tip,Size*(.8+.12*z),Angle*20,true);
                for(int i=0;i<19;i++){
                    double f=.022+i*.0506,u1=f+.009*Math.Sin(Angle+5.2*i);
                    Point p=At(u1,out z);
                    if((z>=0)!=front)continue;
                    double speed=i*1.67+(Upper?.81:0);
                    double weight=.68+.3*Math.Sin(speed+Angle*1.17);
                    double delta=((i%2==0?-1:1)*(3+9*weight)+2.6*Math.Cos(Angle*1.8+speed))*Life;
                    double a=Angle-Span*u1;
                    p.Y+=delta;p.X+=.44*delta*Math.Sin(a);
                    double v=Size*(1-.69*u1)*(.47+.59*weight)*(.94+.16*z);
                    if(i%5==2)Glint(d,p,.67*v,Angle*27+speed*6,true);
                    else if(i%2==1){
                        Point q=At(u1+.003,out z);
                        double slope=Math.Atan2(q.Y-p.Y+delta,q.X-p.X+.44*delta*Math.Sin(a))*180/Pi;
                        Glint(d,p,(.68+.24*Math.Cos(speed))*v,slope+12*Math.Sin(speed+Angle),false);
                    }else{
                        d.DrawEllipse(Upper?Sky:Iris,null,p,1.45*v,1.54*v);
                        d.DrawEllipse(Brushes.White,null,p,v,v);
                    }
                }
            }

            void Segment(DrawingContext d,double from,double to){
                int steps=Math.Max(3,(int)Math.Ceiling((to-from)*Span*13));
                var mid=new Point[steps+1];var offsets=new Vector[steps+1];
                for(int j=0;j<=steps;j++){
                    double u=from+(to-from)*j/steps,z,other;
                    mid[j]=At(u,out z);
                    Vector tangent=At(u-.002,out other)-At(u+.002,out other);
                    Vector normal=new Vector(-tangent.Y,tangent.X);
                    if(normal.Length>.00001)normal.Normalize();
                    double w=(1-u)*(.085+.915*Motion.Ease(u/.07))*(1+.15*Math.Sin(18*u-.47*Angle));
                    double edge=1+.5*Math.Pow(Math.Max(0,Math.Sin(37*u+Angle*.64)),12);
                    offsets[j]=normal*(Size*w*(.85+.21*z)*edge);
                }
                Strip(d,mid,offsets,-8,8,Air);
                Strip(d,mid,offsets,-3.7,4.8,Upper?Frost:Mist);
                Strip(d,mid,offsets,-2.65,-.89,Upper?Sea:Deep);
                Strip(d,mid,offsets,-1.55,2.42,Upper?Sky:Iris);
                Strip(d,mid,offsets,-.59,.94,Inner);
                Strip(d,mid,offsets,3.2,3.83,Inner);
            }
            static void Strip(DrawingContext d,Point[] middle,Vector[] normals,double l,double r,Brush ink){
                var path=new StreamGeometry();
                using(var c=path.Open()){
                    c.BeginFigure(middle[0]+normals[0]*r,true,true);
                    for(int j=1;j<middle.Length;j++)c.LineTo(middle[j]+normals[j]*r,true,true);
                    for(int j=middle.Length-1;j>=0;j--)c.LineTo(middle[j]+normals[j]*l,true,true);
                }
                path.Freeze();d.DrawGeometry(ink,null,path);
            }
        }
        internal static void Draw(DrawingContext dc,double t,bool front){
            if(!(t>0 && t<1))return;
            double sweep=Puppet.Angle(t)/360, lift=Math.Sin(Pi*sweep);
            double energy=Motion.Ease((t-.064)/.157)*(1-Motion.Ease((t-.755)/.184));
            double phase=-1.37+2*Pi*(.85*sweep+.39*t);
            if(energy>.006){
                dc.PushOpacity(energy);
                var lower=new Trail {Radius=80+20*lift,Height=289-30*sweep-13*lift,
                    Angle=phase,Span=1.4+3.61*energy,Incline=-24-9*lift,Size=.92+.28*energy,Life=energy};
                var upper=new Trail {Upper=true,Radius=74+19*lift,Height=246-38*sweep-28*lift,
                    Angle=phase-2.71-.26*lift,Span=1.19+3.37*energy,Incline=-35-14*lift,
                    Size=.65+.22*energy,Life=energy};
                upper.Draw(dc,front);lower.Draw(dc,front);
                dc.Pop();
            }
            // The rings dissolve into suspended slivers rather than vanishing
            // together with the last frame of the turn.
            if(!front || t<.56)return;
            for(int i=0;i<14;i++){
                double u=(t-.56-.012*i)/.278;
                if(u<=0 || u>=1)continue;
                double side=i%2==0?1:-1;
                double fade=Motion.Ease(u/.21)*(1-Motion.Ease((u-.45)/.55));
                double x=160+side*(86+12*Math.Sin(i*4.6)+6*u+4*Math.Sin(4*u+i));
                double y=285-i%5*28-91*u+36*u*u;
                Glint(dc,new Point(x,y),(.34+.081*(i%4))*fade,side*(26+67*u+10*i),i%3==0);
            }
        }
    }
}
