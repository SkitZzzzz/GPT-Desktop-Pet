using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // Reusable hand props and light effects in each helper’s shoulder frame.
    internal static class HatchArt
    {
        static Brush Ink(string color)
        {
            var p=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+color));
            p.Freeze();return p;
        }
        static Brush Ramp(string top,string middle,string bottom,double angle=90)
        {
            var a=(Color)ColorConverter.ConvertFromString("#"+top);
            var b=(Color)ColorConverter.ConvertFromString("#"+middle);
            var c=(Color)ColorConverter.ConvertFromString("#"+bottom);
            var p=new LinearGradientBrush(a,c,angle);
            p.GradientStops.Add(new GradientStop(b,.58));p.Freeze();return p;
        }
        static Pen Line(Brush b,double size)
        {
            var p=new Pen(b,size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze();return p;
        }
        static DrawingGroup Piece(Action<DrawingContext> draw)
        {
            var g=new DrawingGroup();
            using(var d=g.Open()) draw(d);
            g.Freeze();
            return g;
        }
        static void Path(DrawingContext d,string shape,Brush fill,Pen stroke=null)
        {
            var g=Geometry.Parse(shape);
            g.Freeze();d.DrawGeometry(fill,stroke,g);
        }
        static void Spot(DrawingContext d,Brush fill,Pen stroke,double x,double y,double w,double h)
        {
            d.DrawEllipse(fill,stroke,new Point(x,y),w,h);
        }
        internal static void Push(DrawingContext d,double x,double y,double sx,double sy,double angle)
        {
            var m=Matrix.Identity;m.Scale(sx,sy);m.Rotate(angle);m.Translate(x,y);
            d.PushTransform(new MatrixTransform(m));
        }
        static void Stamp(DrawingContext d,DrawingGroup piece,double x,double y,double sx=1,double sy=1,double angle=0)
        {
            Push(d,x,y,sx,sy,angle);d.DrawDrawing(piece);d.Pop();
        }


        static readonly Brush Light=Brushes.White,Sky=Ink("99E1FF"),
            Gold=Ramp("FFFFED","FFF1C9","FFDDAC",111),
            Cover=Ramp("EBF7FF","A9A8E4","827DBC",76),
            Leaf=Ramp("FFFFFF","F8FAFE","D1CDED",87),
            Opal=Ramp("FFFFFF","B4EEFF","A6A9E7",62),
            Violet=Ramp("F4E9FF","B5ABEC","7F70B1",99),
            GemBlue=Ramp("EAFBFF","B6E6FF","968CD2",117);
        static readonly Pen Edge=Line(Ink("887BB8"),.47),Ridge=Line(Ink("9387B7"),.42),
            Trim=Line(Ink("E1DDFF"),.48),Silver=Line(Ink("EDFAFF"),.52);
        static readonly DrawingGroup Gem=Piece(delegate(DrawingContext d){
            Path(d,"M0,-7 L5.2,-1 1,7 -5,-1 Z",Violet,Edge);
            Path(d,"M0,-6.5 L4,-1 1,6.3 -3.4,-1 Z",Opal);
            Path(d,"M-4,-1 L0,0 4,-1 M0,0 L1,6 M-1,-5 L-.5,-1",null,Silver);
            Spot(d,Light,null,-1,-2,1.13,1.09);
        });
        static readonly DrawingGroup Book=Piece(delegate(DrawingContext d){
            Path(d,"M-12.4,-6 Q-4,-7 0,-3 Q4,-7 11,-8.5 L12,3 Q4,4 0,8 Q-6,5 -12,6 Z",Cover,Edge);
            Path(d,"M-11,-7 Q-5,-9 0,-4.5 Q5,-9 10.3,-9.5 L11,-6 Q5,-5 0,-1 Q-4,-5 -11,-4 Z",Leaf,Ridge);
            Path(d,"M-10,-6 Q-5,-7 0,-3.5 Q4,-7 10,-8",null,Silver);
            Path(d,"M-12,-4.5 Q-5,-5 0,-1 Q5,-5 11.9,-6.6 L12,3 Q4,4 0,8 Q-6,5 -12,6 Z",Cover,Edge);
            Path(d,"M-10,-3 Q-5,-3 -1,-.5 L-1,6 Q-6,4 -10,4 Z M2,-1 Q6,-4 10,-5 L10,2 Q6,3 2,6 Z",null,Trim);
            Path(d,"M0,-1 L0,8",null,Silver);
            Path(d,"M6,-3 L7,-1 9,-1 7,.3 6,2 5,.3 3.4,.1 5,-1 Z",Opal);
        });
        static readonly DrawingGroup Quill=Piece(delegate(DrawingContext d){
            Path(d,"M1,-3 Q1,-7 6,-11 L5,-9 Q8,-13 13,-14 Q17,-15 20,-17 Q19,-13 14,-11 L16,-11 Q13,-8 10,-7 L12,-7 Q9,-4 5,-3 Z",Opal,Edge);
            Path(d,"M2,-3.5 Q6,-9 12,-12 L19,-16 14,-12 10,-10 11,-9 8,-8 9,-7 Z",Violet);
            Path(d,"M3,-5 L5,-9 M6,-7 L8,-11 M9,-10 L11,-13 M10,-9 L14,-10 M13,-11 L15,-12",null,Silver);
            Path(d,"M-3.7,9.7 Q-2,0 4,-6 L11,-11 Q2,-3 -1,7.5 Z",Violet,Ridge);
            Path(d,"M-3.7,9.7 L-3.4,5.7 -1,6.5 Z",Gold);
            Path(d,"M-2.2,4.75 Q4,-8 18,-15",null,Silver);
            Path(d,"M-3,4 L-.7,5 M-3.5,5.3 L-1.3,6",null,Line(Ink("CFB282"),.41));
        });
        static readonly DrawingGroup Wand=Piece(delegate(DrawingContext d){
            Path(d,"M0,-11 L3,-4 L10,0 L3,4 L0,11 L-3,4 L-10,0 L-3,-4 Z",Opal,Edge);
            Path(d,"M0,-7 L2,0 L0,6 L-2,0 Z",Light);
        });
        static readonly DrawingGroup Ask=Piece(delegate(DrawingContext d){
            Path(d,"M-3,-14 Q0,-17 3,-14 L2,-4 Q0,0 -2,-4 Z",Opal,Edge);
            Spot(d,Opal,Edge,0,4,3.2,3.2);
        });
        static readonly DrawingGroup Spark=Piece(delegate(DrawingContext d){
            Path(d,"M0,-11 Q1,-2 8,0 Q2,1 0,11 Q-1,2 -8,0 Q-2,-1 0,-11 Z",Gold,Line(Brushes.White,2.4));
        });
        static readonly DrawingGroup Frost=Piece(delegate(DrawingContext d){
            Path(d,"M0,-10 Q1,-2 7,0 Q2,1 0,10 Q-1,2 -7,0 Q-2,-1 0,-10 Z",Sky,Line(Brushes.White,2.4));
        });
        static readonly DrawingGroup Halo=Piece(delegate(DrawingContext d){
            var wash=new RadialGradientBrush(Color.FromArgb(235,248,250,255),Color.FromArgb(0,137,106,252));
            wash.GradientStops.Add(new GradientStop(Color.FromArgb(124,185,221,255),.45));
            Spot(d,wash,null,0,0,21,21);
        });
        internal static void Twinkle(DrawingContext d,double x,double y,double size,double angle,bool warm)
        {
            if(size>.02)Stamp(d,warm?Spark:Frost,x,y,size,size,angle);
        }
        internal static void Flash(DrawingContext d,double x,double y,double size)
        {
            if(size>.02)Stamp(d,Halo,x,y,size,size,0);
        }

        internal static void Tool(DrawingContext d,WorkKind kind,double power,double t,double gripX,double gripY)
        {
            if(power<.006)return;
            double r=Math.Sin(t*5.7),bob=(gripY-16)*.47;
            d.PushOpacity(Math.Min(1,power*1.7));
            double s=.58+.42*power;
            switch(kind){
                case WorkKind.Read:
                    Stamp(d,Book,gripX+7.8,gripY+1.64+.19*r,.83*s,.84*s,-6+1.8*r);break;
                case WorkKind.Write:
                    Stamp(d,Quill,gripX+.64,gripY+.68,.98*s,.97*s,14+6*Math.Sin(t*7));
                    Twinkle(d,gripX-5.15,gripY+8.77,.154*s*Motion.Unit(1-r),9,false);break;
                case WorkKind.Test:
                    double v=t*4;
                    Stamp(d,Wand,24.1,14.9+r+bob,.78*s,.78*s,14*r);
                    Spot(d,Light,Ridge,24.1+8.7*Math.Cos(v),14.9+3.6*Math.Sin(v)+r+bob,1.38,1.38);break;
                case WorkKind.Approve:
                case WorkKind.Trouble:
                    Stamp(d,Ask,47,-33-2*r,.92*s,.92*s,7+3*r);break;
                case WorkKind.Done:
                    Twinkle(d,44,7,.73*s,7,true);Twinkle(d,48,-33,.44*s,0,false);break;
                case WorkKind.Think:
                    Stamp(d,Gem,24.1,14.9+r+bob,s,s,12*r);break;
            }
            d.Pop();
        }

    }
}
