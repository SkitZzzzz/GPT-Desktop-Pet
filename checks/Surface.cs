using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing {
    // Exercise the exact WPF element and context-menu bindings without
    // placing a window on the desktop or modifying any user preferences.
    internal static class Surface
    {
        static int fired;
        static Action Handler(int n) {return delegate{fired=n;};}
        static void Commands(){
            var menu=PetMenu.Create(1,true,false,true,true,
                delegate(int n){fired=n;},Handler(4),Handler(5),Handler(6),Handler(7),
                Handler(8),Handler(9),Handler(10),Handler(11),Handler(12),Handler(13),Handler(14),Handler(15));
            if(menu.Items.Count!=16)throw new Exception("Missing context menu commands.");
            for(int i=0;i<menu.Items.Count;i++){
                var item=(MenuItem)menu.Items[i];
                bool expected=i==1||i==4||i==6||i==7;
                if(item.IsChecked!=expected)throw new Exception("Unexpected selection "+i);
                fired=-1;item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,item));
                if(fired!=i)throw new Exception("Command mismatch "+i);
            }
        }
        static int margin,views;
        static void Frame(DragonSurface view,RenderTargetBitmap target,byte[] plane,int w,int h,string name){
            view.InvalidateVisual();view.UpdateLayout();
            target.Clear();target.Render(view);target.CopyPixels(plane,w*4,0);
            int opaque=0,closest=Math.Min(w,h);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=(y*w+x)*4+3;
                if(plane[i]<24)continue;
                opaque++;
                if(x<closest)closest=x;
                if(y<closest)closest=y;
                if(w-1-x<closest)closest=w-1-x;
                if(h-1-y<closest)closest=h-1-y;
            }
            if(opaque<w*h*.065||opaque>w*h*.81)throw new Exception("Incorrect coverage "+name+" "+opaque);
            if(closest<1)throw new Exception("Clipped "+name);
            margin=Math.Min(margin,closest);views++;
        }
        static void Capture(double scale) {
            int w=(int)Math.Round(Motion.Width*scale),h=(int)Math.Round(Motion.Height*scale);
            var m=new Motion(new Gaze(7)){EnableIdle=false};
            var v=new DragonSurface(m);
            v.Measure(new Size(w,h));v.Arrange(new Rect(0,0,w,h));v.UpdateLayout();
            var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            byte[] data=new byte[4*w*h];
            margin=w;views=0;
            for(int f=0;f<901;f++){
                m.Advance(f/60d,-450+180*Math.Sin(f*.13),490*Math.Cos(f*.073),0);
                if(f==28)m.Tap(true);
                if(f==112)m.StartSpin();
                if(f==290)m.StartWalk(172,true);
                if(f==803)m.PlayNext(10);
                if(f%12==0||f==148||f==179||f==223)Frame(v,b,data,w,h,"frame="+f);
            }
            for(int f=0;f<Idle.Count;f++){
                m.PlayNext(f);
                for(int q=0;q<34;q++)m.Advance(m.Time+Idle.Duration(f)/81d,0,0,0);
                Frame(v,b,data,w,h,"idle="+Idle.Names[f]);
            }
            Console.WriteLine("{0} x {1}, {2} rendered WPF poses. Closest ink to window border: {3}px.",w,h,views,margin);
        }
        [STAThread] static int Main(){
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try{
                Commands();Console.WriteLine("All 16 menu actions passed.");
                foreach(double k in new[]{.84375,1,1.375,1.875})Capture(k);
                return 0;
            } catch(Exception e){Console.Error.WriteLine(e.ToString());return 1;}
        }
    }
}
