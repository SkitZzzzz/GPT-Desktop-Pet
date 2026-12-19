using System;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Frostwing {
    // Exercise the visible puppet without sparkles and the text bubble.
    // Offscreen WPF rendering uses the desktop's exact sampling path.
    internal static class Silhouette {
        static int Detached(byte[] rgba,bool[] seen,int[] queue,int[] offsets,int width){
            int count=seen.Length;
            for(int i=0;i<count;i++)seen[i]=rgba[4*i+3]<64;
            int largest=0,second=0;
            for(int i=0;i<count;i++)if(!seen[i]){
                queue[0]=i;seen[i]=true;int n=1;
                for(int j=0;j<n;j++){
                    int k=queue[j];
                    if(k<width || k>=count-width || k%width==0 || k%width==width-1)
                        throw new Exception("Puppet touched the window edge.");
                    foreach(int d in offsets)if(!seen[k+d]){
                        queue[n++]=k+d;seen[k+d]=true;
                    }
                }
                if(n>largest){second=largest;largest=n;}else if(n>second)second=n;
            }
            if(largest<count*.06)throw new Exception("Missing silhouette.");
            return second;
        }
        static void Inspect(double zoom){
            int w=(int)Math.Round(Motion.Width*zoom),h=(int)Math.Ceiling(Motion.Height*zoom);
            int peak=0,count=0;
            byte[] rgba=new byte[4*w*h];
            bool[] seen=new bool[w*h];
            int[] queue=new int[w*h], offsets={-1,1,-w,w,-w-1,-w+1,w-1,w+1};
            var target=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            var vis=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(vis,BitmapScalingMode.HighQuality);
            foreach(int sign in new[]{0,-1,1}){
                var m=new Motion(new Gaze(236)){EnableIdle=false};
                for(int j=0;j<=60;j++)m.Advance(j/60d,0,0,0);
                if(sign==0)m.StartSpin();else m.StartWalk(160*sign,true);
                double start=sign==0?0:m.Walk.OutboundEnd;
                int frames=(int)Math.Round(60*(sign==0?Motion.SpinSeconds:WalkCycle.TurnTime));
                for(int j=1;j<start*60-.01;j++)m.Advance(1+j/60d,0,0,0);
                for(int j=0;j<=frames;j++){
                    m.Advance(1+start+j/60d,0,0,0);
                    using(var d=vis.RenderOpen()){
                        d.PushTransform(new ScaleTransform(zoom,zoom));
                        d.PushTransform(new TranslateTransform((Motion.Width-Dragon.SpriteSize)*.5,0));
                        Puppet.Draw(d,m,zoom,true);
                        d.Pop();d.Pop();
                    }
                    target.Clear();target.Render(vis);target.CopyPixels(rgba,w*4,0);
                    int area=Detached(rgba,seen,queue,offsets,w);
                    if(area>Math.Max(6,6*zoom*zoom))throw new Exception(
                        "Disconnected area "+area+" at "+Puppet.Model.SpinDegrees+" degrees, scale "+zoom);
                    peak=Math.Max(peak,area);
                    // Sample through the chin, high collar and shoulder line.
                    for(int y=(int)((66+152*Dragon.Factor)*zoom);y<(66+201*Dragon.Factor)*zoom;y++)
                        if(rgba[(y*w+w/2)*4+3]<190)
                            throw new Exception("Open neckline at "+Puppet.Model.SpinDegrees+" degrees.");
                    count++;
                }
            }
            Console.WriteLine("{0} x {1}: {2} full motion frames, neck connected, largest isolated area {3} px.",w,h,count,peak);
        }
        [STAThread]static int Main(){
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try{
                Puppet.Load();
                foreach(double s in new[]{.84375,1,1.375,1.875})Inspect(s);
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
