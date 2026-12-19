using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal sealed partial class WorkPose
    {
        // The static ink, glass and metalwork is frozen once. Keep only the
        // flexible page, key response, moving lights and crystal facets live.
        static Color Hex(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
        static Brush Paint(string hex){
            var b=new SolidColorBrush(Hex(hex));b.Freeze();return b;
        }
        static Brush Gradient(string top,string bottom,double angle=90){
            var b=new LinearGradientBrush(Hex(top),Hex(bottom),angle);b.Freeze();return b;
        }
        static Brush Silk(double angle,params string[] colors){
            var stops=new GradientStopCollection();
            for(int i=0;i<colors.Length;i++)
                stops.Add(new GradientStop(Hex(colors[i]),i/(colors.Length-1d)));
            var b=new LinearGradientBrush(stops,angle);b.Freeze();return b;
        }
        static Brush Glow(string hex){
            Color c=Hex(hex);
            var g=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
            g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(c.A*.36),c.R,c.G,c.B),.46));
            g.Freeze();return g;
        }
        static Pen Stroke(Brush b,double width){
            var p=new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze();return p;
        }
        static Pen Ink(string color,double width){return Stroke(Paint(color),width);}
        static DrawingGroup Art(Action<DrawingContext> f){
            var a=new DrawingGroup();
            using(var d=a.Open())f(d);
            a.Freeze();return a;
        }
        static Geometry Path(string spec){
            Geometry g=Geometry.Parse(spec);g.Freeze();return g;
        }
        static void PaintPath(DrawingContext d,Brush b,Pen p,string spec){d.DrawGeometry(b,p,Path(spec));}
        static void Line(DrawingContext d,Pen p,double x,double y,double u,double v){
            d.DrawLine(p,new Point(x,y),new Point(u,v));
        }
        static void Dot(DrawingContext d,Brush b,double x,double y,double r){
            d.DrawEllipse(b,null,new Point(x,y),r,r);
        }
        static void At(DrawingContext d,Drawing x,double px,double py,double sx=1,double sy=1,double angle=0){
            if(Math.Abs(sx)<.001 || Math.Abs(sy)<.001)return;
            Matrix matrix=Matrix.Identity;
            matrix.Scale(sx,sy);
            if(angle!=0)matrix.Rotate(angle);
            matrix.Translate(px,py);
            var placement=new MatrixTransform(matrix);
            placement.Freeze();
            d.PushTransform(placement);d.DrawDrawing(x);d.Pop();
        }

        // Static decoration has hundreds of ink strokes. Resolve it once
        // at four samples per unit on each axis for the desktop compositor.
        // Still renders can directly sample the original vector paths.
        static Drawing Plate(Drawing ink) {
            Rect box=ink.Bounds;box.Inflate(1,1);
            const double scale=4;
            int w=(int)Math.Ceiling(box.Width*scale),h=(int)Math.Ceiling(box.Height*scale);
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                dc.PushTransform(new ScaleTransform(scale,scale));
                dc.PushTransform(new TranslateTransform(-box.X,-box.Y));
                dc.DrawDrawing(ink);
                dc.Pop();dc.Pop();
            }
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bitmap.Render(v);bitmap.Freeze();
            var image=new ImageDrawing(bitmap,new Rect(box.X,box.Y,w/scale,h/scale));
            image.Freeze();return image;
        }
        static class Cache {
            internal static readonly Lazy<Drawing> Book=new Lazy<Drawing>(()=>Plate(Tome)),
                Keyboard=new Lazy<Drawing>(()=>Plate(Keys)),
                Dial=new Lazy<Drawing>(()=>Plate(Emblems.Clock)),
                Rose=new Lazy<Drawing>(()=>Plate(Emblems.Compass)),
                Snow=new Lazy<Drawing>(()=>Plate(Emblems.Snow));
        }
        static readonly Brush Pearl=Paint("FFFFF4"), Warm=Paint("FFDC9B"), Ice=Paint("ADF7FF"),
              Orchid=Paint("DCC7FF"),
              GoldLight=Glow("EDFFDCA0"), FrostLight=Glow("D185EBFF"), Amethyst=Glow("B2926FED"),
              Bloom=Glow("DCFFFFFF"), Shadow=Glow("927BA6C9");
        static readonly Pen Fine=Stroke(Pearl,.48),Frost=Stroke(Ice,.73);
        static readonly Drawing WarmFlare=Flare("F7AC6E",Warm,GoldLight);
        static readonly Drawing FrostFlare=Flare("62BDDF",Ice,FrostLight);
        static readonly Drawing VioletFlare=Flare("A48AE1",Orchid,Amethyst);
        static Drawing Flare(string edge,Brush fill,Brush aura){
            return Art(delegate(DrawingContext d){
                Dot(d,aura,0,0,8);
                var diamond=Path("M0,-5 Q .48,-.52 4,0 Q .5,.5 0,5 Q-.5,.5 -4,0 Q-.48,-.5 0,-5 Z");
                d.DrawGeometry(fill,Ink(edge,.75),diamond);
                PaintPath(d,Pearl,null,"M0,-3 Q .42,-.35 2.7,0 Q .38,.44 0,3 Q-.45,.46 -2.7,0 Q-.52,-.49 0,-3Z");
            });
        }

        double Light(WorkKind k){
            var c=clips[(int)k];
            return c.Active?E(c.Light.X,.40,.93)*(1-E(Pair.Hold,.02,.65)):0;
        }
        double Age(WorkKind k){return clips[(int)k].Age;}

        internal void DrawObject(DrawingContext d,bool live){
            if(!moving || left==null)return;
            double book=Light(WorkKind.Read),keys=Light(WorkKind.Write),dial=Light(WorkKind.Test);
            if(Math.Max(book,Math.Max(keys,dial))<=.001)return;
            // Measure the same live elbows that drive the hands; the prop
            // shares body sway and never drifts when she shifts her weight.
            double x=(left.Elbow.X+right.Elbow.X)*.5;
            double y=(left.Elbow.Y+right.Elbow.Y)*.5-165.4;
            d.PushTransform(new TranslateTransform(x,y));
            if(book>.001)Book(d,Age(WorkKind.Read),book,live);
            if(keys>.001)Keyboard(d,Age(WorkKind.Write),keys,x,y,live);
            if(dial>.001)Orrery(d,Age(WorkKind.Test),dial,live);
            d.Pop();
        }

        // Fine gold tooling on curved leather. The warm edge of the paper
        // sits high above the cover and catches the light as the leaf rises.
        static readonly Drawing Tome=Art(delegate(DrawingContext d){
            d.DrawEllipse(Shadow,null,new Point(1,5),46,34);
            d.DrawEllipse(FrostLight,null,new Point(0,-5),43,30);
            var edge=Ink("7893B0",.82);
            var gold=Silk(37,"BD8854","FFF2AC","D1A658","FFF5CD","CE9450");
            var gild=Stroke(gold,.76);
            var goldLine=Ink("D1A55E",.42);
            var paper=Silk(96,"FFFBEC","FFFEF8","FFF6E2","F8E7C4");
            var cover=Silk(52,"86A9CF","D3EBF7","EDF7FC","BCD9F2","D5E7F9");
            var glass=Silk(36,"FAFFFF","AFE6F8","9BB5E3","D7FEFF");
            for(int i=0;i<2;i++){
                d.PushTransform(new ScaleTransform(i==0?-1:1,1));
                // Several loose folded leaves and a continuous gilt fore edge.
                PaintPath(d,Gradient("B2D0E9","8CA9C8"),edge,
                    "M0,-8 Q18,-19 36,-15 L31.7,16 Q14,18 0,23Z");
                PaintPath(d,paper,Ink("CAB087",.59),
                    "M0,-4 Q14,-18 30,-19 L32,-16 L34,-15 L32,4 L0,10Z");
                PaintPath(d,gold,null,"M0,-4 C10,-12 17,-16 34,-15 L32,-6 L0,7Z");
                PaintPath(d,Gradient("FFF9E8","F9E0B0",25),Ink("C7A77A",.48),
                    "M0,-6 Q10,-20 27,-23 L31,-17 Q16,-15 0,-4Z");
                PaintPath(d,paper,Ink("B69D80",.67),
                    "M0,-6 C5,-15 16,-25 29,-22 L32.2,-15.5 Q16,-13.5 0,-5Z");
                PaintPath(d,Silk(110,"FFFCED","FFFEF9","F6E2BF"),Ink("CEAE75",.49),
                    "M0,-6 C7,-13.5 15,-21 31,-20 L32.6,-16 Q14,-13.2 0,-4Z");
                PaintPath(d,paper,Ink("CFA765",.48),
                    "M0,-6 Q15,-19 33,-18 L33.5,-13 L0,2Z");
                PaintPath(d,null,goldLine,"M2,-6 Q15,-16 32,-16 M4,-5 Q16,-15 33,-14.6");
                PaintPath(d,null,Fine,"M1,-5 Q16,-16 33,-15.4");
                // Beveled corners and a blue white gleam over the embossed panel.
                PaintPath(d,Gradient("B6D8ED","85A9C8"),edge,
                    "M0,-2 Q15,-11 35.5,-11 L31.6,16.3 Q14,17 0,23 Z");
                PaintPath(d,cover,Ink("5983AC",.65),
                    "M.5,-3.5 Q17.2,-12.7 35,-12 L31.2,15 Q15,16 .5,21.7Z");
                PaintPath(d,null,Stroke(Pearl,.93),
                    "M2,-2.9 Q16,-11 34.2,-11 M33.7,-10 L30.4,14 Q13.4,15.5 2,20");
                PaintPath(d,null,gild,"M2,-1.9 Q16,-10 33.1,-10 L29.7,13.3 Q13,14.6 2,19.1Z");
                PaintPath(d,null,goldLine,
                    "M5.4,.3 Q16,-6.9 30.6,-7.1 L28.1,11.1 Q14,12 5.4,16Z");
                PaintPath(d,glass,Stroke(gold,.68),
                    "M35,-12 Q28,-12 24,-11 Q29,-9 30,-7 Q32,-4 33.8,-3Z M31,15 L32.2,6 Q30,8 28.5,11.3 Q26.5,13.2 21.4,16Z");
                PaintPath(d,Pearl,null,
                    "M33.7,-11 L29.1,-10.7 L33.3,-7Z M31.1,9.7 L28,13.9 L30.1,13.7Z");
                PaintPath(d,null,goldLine,
                    "M5,6 Q7,-1 11.7,-1 C8.9,-.9 9.7,2.6 7.7,2.1 Q7.1,1.2 8.2,.6 M6,10 Q8,14.3 12.2,12 Q9.2,13 9,10.6 Q8.8,9 7.7,10 M28,-3 Q27,-7 22,-4 Q26.4,-4 25.4,-1.6 Q25,-.3 26.6,-1.6 M23.4,10 Q28,7 26,5.1 Q24.8,6.6 23.1,6 Q24,8 23.4,10");
                // Six-petal ice flower, inlaid in a teardrop of pale gold.
                d.PushTransform(new TranslateTransform(17.4,3.6));
                d.PushTransform(new RotateTransform(-12));
                PaintPath(d,null,Stroke(gold,.61),
                    "M0,-8 C2.1,-3.8 6.3,-4.3 6.4,.1 Q5.9,3.7 0,8 C-3,5.6 -6.6,4.1 -6.4,.1 Q-6.2,-3.2 0,-8Z");
                d.DrawEllipse(null,Ink("F6FAFE",.52),new Point(),5.3,5.1);
                for(int j=0;j<6;j++){
                    d.PushTransform(new RotateTransform(60*j));
                    PaintPath(d,Gradient("FFFFF2","9FD1E9"),Ink("C4995D",.4),
                        "M0,-5.7 Q2.8,-2.5 0,0 Q-2.8,-2.5 0,-5.7Z");
                    Line(d,Fine,0,-4.6,0,-2.1);
                    d.Pop();
                }
                d.DrawEllipse(Gradient("E4FBFF","689BCE"),gild,new Point(),1.65,1.65);
                Dot(d,Pearl,-.5,-.6,.57);
                d.Pop();d.Pop();d.Pop();
            }
            PaintPath(d,Silk(0,"729ABD","B9DDED","EEF8F9","A9C9EA","85A7CB"),
                Ink("7592AC",.67),"M-3,-5 Q0,-3.4 3,-5 L2.4,21.4 Q0,23.8 -2.4,21.4 Z");
            PaintPath(d,null,gild,"M-2.7,-4.4 Q0,-2.8 2.7,-4.4 L2.3,21 Q0,23.4 -2.3,21 Z M-2.6,-1.9 Q0,-.6 2.6,-1.9 M-2.3,17.6 Q0,19 2.3,17.6");
            PaintPath(d,glass,Stroke(gold,.74),"M0,2.1 L2.2,7.8 L0,14 L-2.2,7.8Z");
            PaintPath(d,Pearl,null,"M0,4.3 L.4,7.6 L-.4,11.1 L-1.1,7.7Z");
            d.DrawEllipse(Bloom,null,new Point(0,-9),27,10);
        });
        static readonly Drawing Ribbon=Art(delegate(DrawingContext d){
            PaintPath(d,Gradient("89BDDF","CDEEF9"),Ink("7797BB",.51),
                "M-2,17 Q-2.6,24 -7.2,29 L-4,28.5 L-2.1,31 L2,19Z");
            PaintPath(d,null,Ink("F3CF86",.55),"M-2.1,20 Q-3,25 -6,28.4 M.6,20 L-2.1,29.6");
        });
        static readonly Brush PageFace=Gradient("FFFDF1","F6E1BA",58),
            PageBack=Gradient("FFFEF8","FBEED5",137);
        static readonly Pen PageEdge=Ink("BF9D70",.53),PageRim=Ink("F9DA8A",.81),
            PageInk=Ink("CAAD79",.43);
        static readonly Drawing PageWisp=Art(delegate(DrawingContext d){
            PaintPath(d,null,Ink("8070CEFF",1.22),
                "M-18,1 C-10,-5 5,-8 8,-12 S11,-18 2,-17");
            PaintPath(d,null,Ink("EAF5FFFF",.45),
                "M-18,1 C-10,-5 5,-8 8,-12 S11,-18 2,-17");
            PaintPath(d,null,Ink("BA8CC8EE",.37),
                "M-8,1 C-2,-6 13,-5 15,-12 Q16,-15 14,-16");
            Dot(d,FrostLight,8,-12,7);
            At(d,FrostFlare,8,-12,.53,.66,18);
        });
        // The bound edge rises first. The free corner lags and curls back,
        // so the leaf still has thickness when seen exactly edge-on.
        static void TurnLeaf(DrawingContext d,double run,double lift){
            Point binding=new Point(0,-6.1);
            Point tip=new Point(27*run-7*lift,-22-15.5*lift);
            var sheet=new StreamGeometry();
            using(var path=sheet.Open()) {
                path.BeginFigure(binding,true,true);
                path.BezierTo(new Point(1.3*run+5.7*lift,-18.1-11*lift),
                    new Point(12.2*run+11.4*lift,-23.6-17.1*lift),tip,true,true);
                path.LineTo(new Point(31*run-3.5*lift,-12-15.6*lift),true,true);
                path.BezierTo(new Point(18.8*run+7.2*lift,-13-16*lift),
                    new Point(4.7*run+3.8*lift,-9-16*lift),binding,true,true);
            }
            sheet.Freeze();
            d.PushOpacity(E(lift,0,.38));
            d.DrawGeometry(PageFace,PageEdge,sheet);
            if(run<.22){
                d.PushOpacity(E(-run,-.22,.19));
                d.DrawGeometry(PageBack,null,sheet);d.Pop();
            }
            var rim=new StreamGeometry();
            using(var path=rim.Open()){
                path.BeginFigure(binding,false,false);
                path.BezierTo(new Point(1.3*run+5.7*lift,-18.1-11*lift),
                    new Point(12.2*run+11.4*lift,-23.6-17.1*lift),tip,true,true);
            }
            rim.Freeze();
            d.DrawGeometry(null,PageRim,rim);
            d.PushClip(sheet);
            var writing=new StreamGeometry();
            using(var p=writing.Open()){
                for(int i=0;i<2;i++){
                    p.BeginFigure(new Point((6+i)*run+5*lift,-13-13*lift+i),false,false);
                    p.QuadraticBezierTo(new Point(13*run+9*lift,-21-17*lift+1.8*i),
                        new Point((23+1.4*i)*run-4*lift,-19-15.5*lift+1.88*i),true,true);
                }
            }
            writing.Freeze();d.DrawGeometry(null,PageInk,writing);
            d.Pop();d.Pop();
        }
        static void Book(DrawingContext d,double t,double w,bool live){
            d.PushOpacity(w);
            d.PushTransform(new TranslateTransform(0,171.4+PageBob(t)+(1-w)*8));
            d.PushTransform(new RotateTransform(1.32*S(1.51*t+.35)+1.6*PageTurn(t)));
            d.PushTransform(new ScaleTransform(.68+.32*w,.57+.43*w));
            double page=E(Loop(t,4.1),2.96,3.99),lift=S(Pi*page);
            double run=C(Pi*page);
            if(lift>.001)TurnLeaf(d,run,lift);
            d.PushTransform(new RotateTransform(5.7*S(1.61*t-1.17)+6.7*PageTurn(t-.21),0,17));
            d.DrawDrawing(Ribbon);d.Pop();
            d.DrawDrawing(live?Cache.Book.Value:Tome);
            d.DrawEllipse(FrostLight,null,new Point(0,-15),23+3*lift,7+11*lift);
            if(lift>.02){
                d.PushOpacity(.93*lift);
                At(d,PageWisp,-2-5*run,-13-5*lift,1.08,.74+.43*lift,12*run);
                d.Pop();
            }
            for(int i=0;i<8;i++){
                double u=Loop(.65*t+.137*i,1),k=S(Pi*u);
                double x=24*C(i*2.37)+2*S(t*3+.8*i),y=-14-22*u-3*C(2.1*i);
                At(d,FrostFlare,x,y,.38*k,.54*k,20*C(t+i));
            }
            At(d,FrostFlare,27*run-7*lift,-22-15.5*lift,.79*lift,.99*lift,30*page);
            d.Pop();d.Pop();d.Pop();d.Pop();
        }

        // A fixed perspective deck with individually addressed illuminated keys.
        static double Span(double y){return 1+y*.0051;}
        static Point KeyPoint(double x,double y){return new Point(Span(y)*x,y);}
        static Geometry Keycap(double x,double y,double w,double h){
            Point l=KeyPoint(x,y),r=KeyPoint(x+w,y),a=KeyPoint(x+w,y+h),b=KeyPoint(x,y+h);
            var geo=new StreamGeometry();
            using(var c=geo.Open()){
                c.BeginFigure(l,true,true);
                c.LineTo(r,true,false);c.LineTo(a,true,false);c.LineTo(b,true,false);
            }
            geo.Freeze();return geo;
        }
        static readonly Drawing Keys=Art(delegate(DrawingContext d){
            // Light bends around the narrow glass contours. There is no
            // opaque base underneath the projection, even at full brightness.
            d.DrawEllipse(Glow("A16BAFE9"),null,new Point(0,1.3),69,24);
            d.DrawEllipse(Glow("B0BDFDFF"),null,new Point(0,-5),63,17);
            var silver=Silk(16,"B884CFFF","E8FBFFFF","D1C8F9FF","FFFFFFF7","C9A4DCFF");
            var border=Stroke(silver,.79);
            var blue=Ink("C75897C9",.73);
            var face=Silk(74,"7285D4F5","4599CCE7","6786AFD2","6ABDFFF8");
            var frame=Path("M-45,-11.7 L45,-11.7 L47.1,-10 L52.5,8.9 L50.9,11.1 L-50.9,11.1 L-52.5,8.9 L-47.1,-10Z");
            d.DrawGeometry(face,Ink("968CDAFF",2.76),frame);
            d.DrawGeometry(null,blue,frame);
            PaintPath(d,null,border,"M-44,-11 L44,-11 L46.6,-9.6 L51.4,8.7 L49.9,10.3 H-49.9 L-51.4,8.7 L-46.6,-9.6Z");
            PaintPath(d,null,Ink("D36FC8F5",.48),
                "M-54,6 L-49,-10 L-45,-13 L-28,-13 M28,-13 H45 L49,-10 L54,6 M-48,13 H-25 M-17,13 H17 M25,13 H48");
            PaintPath(d,null,Ink("DAFFFFFF",.66),
                "M-45,-12 H-19 M-11,-12 H12 M26,-12 H40 M-49,11.2 H-13 M4,11.2 H38 M-54,7 L-50,-5 M50,-5 L54,7");
            // Each key is a little floating sliver of blue and silver.
            var glass=Silk(65,"C8EBFFFF","8CC5F3FC","3D83BEF6","97A4E0FF");
            var high=Silk(94,"E1FBFFFF","778BCCFA","9AB6F8FF");
            var shade=Ink("CC609BC7",.56);
            var top=Ink("F4FFFFFF",.61);
            var edge=Ink("DCE1FFFF",.32);
            var glyph=Ink("AE5789BD",.42);
            for(int j=0;j<4;j++){
                double y=-9.1+j*4.68,stagger=j==1?1.05:j==2?-.48:0;
                for(int i=0;i<12;i++){
                    if(j==3 && i>3 && i<8)continue;
                    double x=-44.6+7.45*i+stagger,w=j==3&&i==3?36.3:6.43;
                    Geometry key=Keycap(x,y,w,3.63);
                    d.DrawGeometry((i==0||i==11||j==0)?high:glass,shade,key);
                    d.DrawLine(top,KeyPoint(x+.17,y+.34),KeyPoint(x+w-.17,y+.34));
                    d.DrawLine(edge,KeyPoint(x+.18,y+.5),KeyPoint(x+.18,y+3.17));
                    d.DrawLine(edge,KeyPoint(x+.35,y+3.21),KeyPoint(x+w-.42,y+3.21));
                    if(j<3){
                        d.DrawLine(glyph,KeyPoint(x+2.35,y+1.74),KeyPoint(x+3.57,y+1.74));
                        if((i+j)%3==0)d.DrawLine(glyph,KeyPoint(x+3.57,y+1.74),KeyPoint(x+3.57,y+2.42));
                    }else if(i==3)d.DrawLine(top,KeyPoint(-8,y+2.23),KeyPoint(8,y+2.23));
                }
            }
            for(int i=0;i<2;i++){
                d.PushTransform(new ScaleTransform(i==0?1:-1,1));
                PaintPath(d,null,border,"M32,13 H47.7 L54,9 L55,5 M49,-11 L45,-14.4 H34");
                PaintPath(d,null,Ink("BC5EABDA",.54),"M43,13.8 L47.7,13.8 L54.7,9.6 M45,-14.6 H33");
                PaintPath(d,Paint("B4F0FFFF"),Ink("A576BCE9",.56),"M51.8,-4.2 L54.3,-1 L52.9,2.2 L50.8,-1Z");
                Dot(d,FrostLight,53,-1,7.3);
                Dot(d,Pearl,52.8,-1,.78);
                Dot(d,Ice,29.8,-14,.75);
                Dot(d,Pearl,26.9,-14,.51);
                d.Pop();
            }
            PaintPath(d,Silk(17,"00F0FFFF","56FAFEFF","00FBFFFF"),null,
                "M-20,-11 L-4,-11 L-24,10 L-39,10Z M17,-11 L24,-11 L4,10 L-6,10Z");
            PaintPath(d,null,Ink("CFD8FFFF",.66),"M-10,12.8 H-3 L0,15 L3,12.8 H10");
        });
        static readonly Pen RippleBlue=Ink("DF69C5EE",1.17),RippleWhite=Ink("F0FFFFFF",.49);
        static readonly Brush LitKey=Silk(69,"D7F8FF","FFFFFF","7CE2FF");
        // A ripple remains on the struck key as the finger lifts away.
        static Point KeyOrigin(double beat,int side){
            int i=((int)Math.Floor(beat)+(side>0?5:0))&15;
            int row=1+rows[i];
            double y=-9.1+4.68*row;
            double shift=row==1?1.05:row==2?-.48:0;
            double x=side*(columns[i]-1.7);
            int col=(int)((x/Span(y)+44.8-shift)/7.45);
            return new Point(-44.6+7.45*col+shift,y);
        }
        static void KeyRipple(DrawingContext d,double t,int side,double alpha){
            double phase=KeyClock(t,side)-.24;
            double u=Loop(phase,1);
            double radius=2.7+11.1*(1-(1-u)*(1-u));
            double a=alpha*Window(u,0,.14,.27,.95)*(1-Window(Loop(t,3.95),2.73,2.96,3.48,3.91));
            if(a<.015)return;
            Point key=KeyOrigin(phase,side);
            double x=KeyPoint(key.X+3.215,key.Y).X,y=key.Y+1.81;
            d.PushOpacity(a);
            d.DrawEllipse(FrostLight,RippleBlue,new Point(x,y),radius,.52*radius);
            d.DrawEllipse(null,RippleWhite,new Point(x,y),radius,.52*radius);
            d.DrawEllipse(null,Frost,new Point(x,y),radius*.67,radius*.35);
            d.Pop();
        }

        void Keyboard(DrawingContext d,double t,double w,double x,double y,bool live){
            double bob=.73*S(2.03*t-.7);
            d.PushOpacity(w);
            d.PushTransform(new TranslateTransform(0,203.75+bob+(1-w)*7));
            d.PushTransform(new ScaleTransform(.73+.27*w,.47+.53*w));
            d.DrawDrawing(live?Cache.Keyboard.Value:Keys);
            for(int i=-1;i<=1;i+=2) {
                var hand=i<0?left:right;
                double q=AtKeys*E(KeyPress(t,i),.23,.97);
                Point tip=Inked?hand.Fingers.Digit(hand,1):hand.Finger;
                double u=tip.X-x,v=tip.Y-y-203.75-bob;
                if(AtKeys<.001 || Math.Abs(u)>47 || v< -15 || v>9)continue;
                d.PushOpacity(AtKeys);
                d.DrawEllipse(FrostLight,null,new Point(u,v),9.5+2*q,5.7+4*q);
                d.Pop();
                KeyRipple(d,t,i,AtKeys);
                if(q>.001){
                    Point key=KeyOrigin(KeyClock(t,i),i);
                    d.PushOpacity(q);
                    d.DrawGeometry(LitKey,Fine,Keycap(key.X,key.Y+.32,6.43,3.66));
                    Dot(d,Bloom,u,v,6.5);
                    d.Pop();
                }
            }
            d.Pop();d.Pop();d.Pop();
        }
    }
}
