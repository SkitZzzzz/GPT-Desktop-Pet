using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    // A small moonlit stage. The pet's pose and translation both come from
    // the desktop's Motion controller and Live2D mesh renderer.
    internal static partial class ShowWalk
    {
        const int Width=720,Height=420,Hz=60;
        const double Scale=1.095, Ground=393, Distance=185;
        const int Start=93, RestFrames=372;
        static int home=-1;
        static double pivot=Start/(double)Hz+WalkCycle.Prepare+6*WalkCycle.Period;
        const double Super=2;
        static readonly Geometry Diamond=Geometry.Parse(
            "M0,-10 C1,-2.9 1.6,-1.2 7.8,0 C1.6,1.2 1,2.9 0,10 C-1,2.9 -1.6,1.2 -7.8,0 C-1.6,-1.2 -1,-2.9 0,-10 Z");
        static readonly Brush Pearl=Fill("FFF4E6"),Frost=Fill("D2DEFF"),Light=Fill("D1BEFF");
        static readonly Brush Spark=Glow("9FADA1FF","009DA9FF"), Snow=Glow("C6E8DDFF","00EBDAFF");
        static readonly Brush Shade=Glow("AC100E28","00140F2D"), BaseShadow=Glow("D3110D28","0017102E");
        static BitmapSource sky;
        static readonly BitmapSource[] twinkle=new BitmapSource[2],drift=new BitmapSource[2];

        static Color ColorOf(string value) { return (Color)ColorConverter.ConvertFromString("#"+value); }
        static Brush BrushOf(Brush b) { b.Freeze(); return b; }
        static Brush Fill(string value) { return BrushOf(new SolidColorBrush(ColorOf(value))); }
        static Brush Glow(string a,string b)
        {
            var g=new RadialGradientBrush(ColorOf(a),ColorOf(b));
            g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(ColorOf(a).A*.34),
                ColorOf(a).R,ColorOf(a).G,ColorOf(a).B),.54));
            return BrushOf(g);
        }
        static LinearGradientBrush Tint(string a,string b)
        {
            var brush=new LinearGradientBrush(ColorOf(a),ColorOf(b),90);brush.Freeze();return brush;
        }
        static void Shape(DrawingContext d,Brush b,string p)
        {
            d.DrawGeometry(b,null,Geometry.Parse(p));
        }
        static void Star(DrawingContext d,double x,double y,double r,Brush ink,double opacity)
        {
            d.PushOpacity(opacity);
            d.DrawEllipse(Spark,null,new Point(x,y),r*1.9,r*1.9);
            d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(.1*r,.1*r));
            d.DrawGeometry(ink,null,Diamond);
            d.Pop();d.Pop();d.Pop();
        }

        static void Pine(DrawingContext d,double x,double y,double h,Brush ink,Random random)
        {
            // Narrow, uneven branch fans, denser down near the snowline.
            d.PushTransform(new TranslateTransform(x,y));
            d.PushTransform(new RotateTransform(random.NextDouble()*5-2.5));
            var tree=new StreamGeometry();
            using(var pen=tree.Open()){
                pen.BeginFigure(new Point(0,-h),true,true);
                for(int side=1;side>=-1;side-=2){
                    for(int n=0;n<7;n++){
                        int i=side>0?n:6-n;
                        double f=.16+.125*i,dx=side*h*(.018+.168*f)*(.77+.35*random.NextDouble());
                        double dy=(f-1)*h;
                        var inner=new Point(.37*dx,dy-.047*h);
                        var outer=new Point(dx,dy+.014*h);
                        pen.LineTo(side>0?outer:inner,true,false);
                        pen.LineTo(side>0?inner:outer,true,false);
                    }
                    if(side>0)pen.LineTo(new Point(0,.065*h),true,false);
                }
            }
            d.DrawGeometry(ink,null,tree); d.Pop();d.Pop();
        }

        static void StarsAndMoon(DrawingContext d,Random rng)
        {
            var p=new Point(628,69);
            d.DrawEllipse(Glow("6AFFDBD8","00D7BDFB"),null,p,115,115);
            d.DrawEllipse(Glow("91FFEDBB","00FFDEE3"),null,p,50,50);
            d.DrawEllipse(Fill("18F9D3FF"),null,p,29,29);
            var cut=Geometry.Combine(new EllipseGeometry(p,29,29),
                new EllipseGeometry(new Point(638,60),26.3,26.3),GeometryCombineMode.Exclude,null);
            d.DrawGeometry(Tint("FFFFEC","FFD9BA"),null,cut);
            d.DrawEllipse(null,new Pen(Fill("28FFE4C0"),.6),p,34.5,34.5);
            Star(d,638,60,6.3,Pearl,.98);
            Star(d,653,46,3,Pearl,.85);
            for(int n=0;n<152;n++){
                double x=Width*rng.NextDouble(),y=246*rng.NextDouble();
                if((new Point(x,y)-p).Length<42) continue;
                double z=rng.NextDouble(),r=.27+.81*z*z;
                d.PushOpacity(.16+.49*z);
                d.DrawEllipse(n%3==0?Pearl:Frost,null,new Point(x,y),r,r);
                d.Pop();
            }
        }
        static void Landscape(DrawingContext d,Random rng)
        {
            var skyBrush=new LinearGradientBrush();
            skyBrush.StartPoint=new Point(.5,0);skyBrush.EndPoint=new Point(.5,1);
            skyBrush.GradientStops.Add(new GradientStop(ColorOf("1C1D44"),0));
            skyBrush.GradientStops.Add(new GradientStop(ColorOf("41396F"),.43));
            skyBrush.GradientStops.Add(new GradientStop(ColorOf("735995"),.66));
            skyBrush.GradientStops.Add(new GradientStop(ColorOf("BA84A8"),.82));
            skyBrush.GradientStops.Add(new GradientStop(ColorOf("644F88"),1));
            d.DrawRectangle(skyBrush,null,new Rect(0,0,Width,Height));
            d.DrawEllipse(Glow("603AA7E6","0042A7E6"),null,new Point(36,137),250,208);
            d.DrawEllipse(Glow("48CFA1F5","008769D9"),null,new Point(543,135),303,215);
            // Two translucent folds of polar light.
            Shape(d,Tint("001CAFC9","2033E9E8"),
              "M-8,18 C113,-72 223,93 384,9 C205,142 112,63 -8,177 Z");
            Shape(d,Tint("009DBDFF","1744F6FF"),
              "M-12,64 Q42,29 199,38 C59,73 110,124 -12,153 Z");
            StarsAndMoon(d,rng);
            // Distant violet snow peaks, then a belt of mist and darker firs.
            Shape(d,Tint("8279B8","524D84"),
              "M-10,176 L42,204 L53,202 L119,237 L169,225 L201,231 L261,209 L323,249 L354,237 L410,255 L458,229 L479,234 L552,198 L592,220 L628,216 L677,187 L692,190 L734,172 V350 H-10 Z");
            Shape(d,Fill("32F4E1FF"),
              "M445,237 L458,229 L479,234 L552,198 L592,220 L568,216 L548,206 L536,220 L532,217 L496,236 L506,224 L475,239 Z M584,237 L677,187 L692,190 L734,172 L690,199 L676,192 L666,209 L665,203 Z M-10,176 L42,204 L53,202 L119,237 L60,213 L65,220 L35,208 L26,213 Z");
            Shape(d,Tint("544E85","675B8B"),
              "M-8,204 Q40,217 74,242 L107,247 L137,256 L170,251 Q260,276 336,289 L400,284 L458,256 L499,251 L551,260 Q622,241 665,228 L733,197 V345 H-8 Z");
            d.DrawEllipse(Glow("79F9CAEA","00D2ADE6"),null,new Point(330,295),552,60);
            for(int layer=0;layer<2;layer++){
                var ink=layer==0?Fill("5B4D82"):Fill("3F3B70");
                for(double x=-7;x<738;x+=1.8+rng.NextDouble()*4.2){
                    double edge=Math.Pow(Math.Abs(x-360)/360,1.8);
                    double y=309+layer*20-(37-layer*7)*edge+3*Math.Sin(.039*x+layer*2);
                    double h=(.3+.7*rng.NextDouble())*(10+44*edge+12*layer);
                    d.DrawRectangle(ink,null,new Rect(x-5,y-1,11,350-y));
                    Pine(d,x,y,h,ink,rng);
                }
                d.DrawEllipse(Glow("37222547","001F1E40"),null,new Point(352,325),537,62);
            }
            Shape(d,Tint("42386C","373158"),"M-8,301 Q63,315 132,322 C297,332 521,338 733,296 V355 H-8 Z");
            var near=Fill("393362");
            Pine(d,15,314,94,near,rng); Pine(d,43,318,61,near,rng);
            Pine(d,693,309,72,near,rng); Pine(d,718,305,103,near,rng);
            Shape(d,Tint("655889","3C3363"),"M-10,316 Q111,334 303,331 Q559,325 731,312 V425 H-10 Z");
            d.DrawEllipse(Glow("608F8BDB","00918ACE"),null,new Point(360,367),419,48);
            d.DrawEllipse(Glow("35FBD1D6","00FFD2D4"),null,new Point(623,338),143,22);
            for(int i=0;i<135;i++) {
                double x=rng.NextDouble()*Width,y=332+rng.NextDouble()*85;
                d.PushOpacity(rng.NextDouble()*.18+.025);
                d.DrawEllipse(i%4==0?Pearl:Light,null,new Point(x,y),1+Math.Pow(rng.NextDouble(),3)*31,.19+rng.NextDouble()*.59);
                d.Pop();
            }
            Shape(d,Tint("00282750","9B242045"),"M0,360 H720 V420 H0 Z");
            // Dark snowbanks frame the foreground without crossing the walk.
            Shape(d,Fill("393160"),"M0,376 Q37,375 73,392 T172,420 H0 Z M720,384 Q661,383 563,420 H720 Z");
            Shape(d,Fill("2D2952"),"M0,389 C69,388 89,415 184,420 H0 Z M720,396 Q683,392 632,406 T544,420 H720 Z");
        }

        static void Lights()
        {
            for(int i=0;i<2;i++){
                Brush hue=i==0?Pearl:Frost;
                twinkle[i]=Picture(64,64,delegate(DrawingContext d){
                    Star(d,32,32,16,hue,1);
                });
                drift[i]=Picture(32,32,delegate(DrawingContext d){
                    d.DrawEllipse(Snow,null,new Point(16,16),15,15);
                    d.DrawEllipse(hue,null,new Point(16,16),5,5);
                });
            }
        }
        static void Air(DrawingContext d,double t)
        {
            double[,] stars={{54,96,5.4},{102,46,3.8},{37,165,2.7},{170,97,4.3},{269,46,3.2},{393,86,4.8},{317,161,2.4},{521,99,4.5},{562,39,3},{677,130,5.5},{602,167,3.4},{646,113,2.3}};
            for(int i=0;i<stars.GetLength(0);i++){
                double strength=.64+.35*Math.Sin(t*(1.45+.083*i)+i*3.91);
                double radius=2*stars[i,2]*(.7+strength*.4);
                d.PushOpacity(strength);
                d.DrawImage(twinkle[i%3==0?0:1],new Rect(stars[i,0]-radius,stars[i,1]-radius,2*radius,2*radius));
                d.Pop();
            }
            for(int i=0;i<14;i++){
                double f=i*.025,q=t*(.043+.007*(i%5))+i*.61803399;
                q-=Math.Floor(q);
                double a=.48*Math.Pow(Math.Sin(Math.PI*q),2);
                double x=(i*271.73+41)%Width+9*Math.Sin(t*.7+i*3.11),y=387-204*q+13*Math.Cos(5*i);
                double r=.9+f+.33*Math.Cos(i*23.4);
                d.PushOpacity(a);
                d.DrawImage(drift[i%3==1?0:1],new Rect(x-r*3,y-r*3,6*r,6*r));
                d.Pop();
            }
        }
        static void Stage(DrawingContext d,double t,double cx,Motion m)
        {
            // Ease between an eye-level portrait and the full-body walk.
            // The actor always uses exactly the desktop model and its clock.
            double leading=1-Motion.Ease((t-Start/(double)Hz+.07)/1.45);
            double turn=.64*Motion.Pulse(t-pivot+1.04,1.07,2.68,3.89);
            double final=home<0?0:Motion.Ease((t-(home+197d)/Hz)/1.59);
            double z=leading+turn+final,zoom=1+2.29*z;
            double horizon=1+.075*z;
            d.PushTransform(new TranslateTransform((1-horizon)*Width*.5,(1-horizon)*158));
            d.PushTransform(new ScaleTransform(horizon,horizon));
            d.DrawImage(sky,new Rect(0,0,Width,Height));
            Air(d,t);
            d.Pop();d.Pop();
            double focus=Ground+(Motion.EyeY-381)*Scale;
            double px=cx*(1-z)+Width*.5*z-14*(leading+final)+14*turn;
            double py=focus*(1-z)+171*z;
            d.PushTransform(new TranslateTransform(px-zoom*cx,py-zoom*focus));
            d.PushTransform(new ScaleTransform(zoom,zoom));
            // The dress casts a broader shadow from the front. Weight the
            // trailing side during the turn, then bring each contact directly
            // under the profile sole, even while the hip moves past it.
            WalkCycle walk=m.Walk;
            double profile=Motion.Ease(walk.Profile), direction=walk.Direction*profile;
            double h=Ground-5-1.1*profile+.1*m.Breath;
            d.DrawEllipse(Shade,null,new Point(cx+2-11*direction,h),118-19*profile,13.4-1.3*profile);
            d.DrawEllipse(BaseShadow,null,new Point(cx-3*direction,h-1),69-13*profile,6.6);
            double shoe=Scale*WalkCycle.Reach;
            if(walk.Blend>0) {
                double nearX=cx+Scale*(-12*(1-profile)+10*direction)+shoe*walk.Front;
                double farX=cx+Scale*(8*(1-profile)+6*direction)+shoe*walk.Back;
                double nearY=Ground+(Dragon.SpriteTop+308-381)*Scale;
                double farY=Ground+(Dragon.SpriteTop+307-381)*Scale;
                d.PushOpacity(walk.Blend*(.73-.51*walk.BackLift));
                d.DrawEllipse(Shade,null,new Point(farX,farY),19+2*walk.BackLift,3.6+.55*walk.BackLift);
                d.Pop();
                d.PushOpacity(walk.Blend*(.86-.58*walk.FrontLift));
                d.DrawEllipse(BaseShadow,null,new Point(nearX,nearY),21+2*walk.FrontLift,3.9+.7*walk.FrontLift);
                d.Pop();
            }
            d.PushTransform(new TranslateTransform(cx-160*Scale,Ground-381*Scale));
            d.PushTransform(new ScaleTransform(Scale,Scale));
            Dragon.Draw(d,m,Math.Round((Scale*Super*zoom+.28)*8)/8,true);
            d.Pop();d.Pop();d.Pop();d.Pop();
        }

        static BitmapSource Picture(int width,int height,Action<DrawingContext> paint)
        {
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            using(var dc=visual.RenderOpen())paint(dc);
            var b=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            b.Render(visual);b.Freeze();return b;
        }
        static void Save(BitmapSource source,string name)
        {
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(source));
            using(var s=File.Create(name))enc.Save(s);
        }
        static void QueueSave(Task[] jobs,BitmapSource source,int index)
        {
            int slot=index%jobs.Length;
            if(jobs[slot]!=null)jobs[slot].Wait();
            jobs[slot]=Task.Factory.StartNew(delegate{
                Save(source,"frames/"+index.ToString("000")+".png");
            });
        }
        // Reuse the off-screen surface and copy only the final pixels to
        // each encoder. A console render has no WPF dispatcher loop to
        // retire hundreds of intermediate drawing surfaces.
        static readonly int filmW=(int)(Width*Super),filmH=(int)(Height*Super);
        static readonly DrawingVisual film=new DrawingVisual();
        static readonly RenderTargetBitmap page=new RenderTargetBitmap(filmW,filmH,96,96,PixelFormats.Pbgra32);
        static readonly byte[] pixels=new byte[4*filmW*filmH];
        static BitmapSource Scene(double t,double center,Motion actor)
        {
            using(var dc=film.RenderOpen()){
                dc.PushTransform(new ScaleTransform(Super,Super));
                Stage(dc,t,center,actor);dc.Pop();
            }
            page.Clear();
            page.Render(film);
            page.CopyPixels(pixels,4*filmW,0);
            var image=BitmapSource.Create(filmW,filmH,96,96,PixelFormats.Pbgra32,null,pixels,4*filmW);
            image.Freeze();return image;
        }
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            if(args.Length==2 && args[0]=="greetings")return ShowGreeting(args[1]);
            if(args.Length==2 && args[0]=="flow")return ShowGreeting(args[1],true);
            if(args.Length==2 && args[0]=="desktop-demo")return DesktopDemo(args[1]);
            if(args.Length==2 && args[0]=="work")return WorkFilm(args[1]);
            if(Array.IndexOf(args,"sheet")>=0){Sheet();return 0;}
            bool sample=Array.IndexOf(args,"contact")>=0;
            if(!sample)Directory.CreateDirectory("frames");
            var time=Stopwatch.StartNew();
            var actor=new Motion(new Gaze(911)){EnableIdle=false};
            // This camera already has sub-pixel precision.
            actor.Walk.PixelCorrection=0;
            RenderOptions.SetBitmapScalingMode(film,BitmapScalingMode.HighQuality);
            Lights();
            var twilight=Picture(Width*2,Height*2,delegate(DrawingContext d){
                d.PushTransform(new ScaleTransform(2,2));
                Landscape(d,new Random(5367));d.Pop();
            });
            sky=twilight;
            int end=int.MaxValue;
            double startX=(Width-Distance*Scale)/2;
            double center=startX;
            int landed=-1;
            double farthest=0;
            int change=(int)Math.Round(Hz*pivot);
            int[] cues={0,61,Start+19,Start+36,Start+72,Start+122,change-5,change+9,change+26,change+41,
                        change+55,change+74,change+96,change+148,change+219,change+296};
            var snapshots=new BitmapSource[cues.Length+2];
            var jobs=new Task[4];
            int frame=0;
            for(;frame<Hz*24 && frame<end;frame++){
                double t=frame/(double)Hz;
                double gaze=-128+272*Motion.Ease((t-.36)/.90)-230*Motion.Ease((t-4.06)/2.20)+86*Motion.Ease((t-8.54)/1.35);
                actor.Advance(t,gaze,-49*Math.Cos(1.97*t)*(1-Motion.Ease((t-9.7)/1.2)),0);
                if(frame==Start) {
                    if(!actor.StartWalk(Distance,true))throw new InvalidOperationException("Walk request refused.");
                    Console.WriteLine("Started a continuous return walk at frame {0}",frame);
                }
                if(frame>=Start && landed<0){
                    center=startX+actor.Walk.X*Scale;
                    farthest=Math.Max(farthest,actor.Walk.X);
                    if(!actor.Walk.Active) {
                        home=landed=frame;
                        end=frame+RestFrames;
                        Console.WriteLine("Turn at {0:F2} units, home at frame {1}, x={2:F2}",farthest,frame,center);
                    }
                }
                if(landed>=0 && frame==landed+33)actor.StartSpin();
                if(landed>=0 && frame==landed+211)actor.PlayNext(10);
                int slot=landed>=0 && frame==landed+110?cues.Length:
                    frame==end-88?cues.Length+1:Array.IndexOf(cues,frame);
                bool shot=slot>=0;
                if(!sample||shot){
                    var bitmap=Scene(t,center,actor);
                    if(!sample){
                        QueueSave(jobs,bitmap,frame);
                        if((frame+1)%32==0){
                            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(
                                System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(delegate{}));
                            GC.Collect();GC.WaitForPendingFinalizers();
                        }
                    }
                    if(shot){
                        snapshots[slot]=bitmap;
                        Save(bitmap,"sample"+slot+".png");
                    }
                }
            }
            foreach(var job in jobs)if(job!=null)job.Wait();
            if(landed<0 || frame<end || farthest<Distance-1 || Math.Abs(center-startX)>1)
                throw new InvalidOperationException("The return walk did not complete.");
            var contact=Picture(3*Width/2,Height*3,delegate(DrawingContext d){
                for(int i=0;i<snapshots.Length;i++)if(snapshots[i]!=null)
                    d.DrawImage(snapshots[i],new Rect(i%3*Width/2,i/3*Height/2,Width/2,Height/2));
            });
            Save(contact,"contact.png");
            Console.WriteLine("{0} frames at {1} fps, {2:F2}s, {3}x{4}. Render took {5:F2}s.",frame,Hz,frame/(double)Hz,Width*Super,Height*Super,time.Elapsed.TotalSeconds);
            return 0;
        }
    }
}
