using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Frostwing
{
    // A small skinned mesh for the two helper atlases. Coordinates below are
    // local to the shoulder. Rasterize into premultiplied body and grip surfaces,
    // so adjacent triangles share exactly one edge even with translucent ice.
    internal sealed class HatchMesh
    {
        readonly double Left,Top,Width,Height;
        internal HatchMesh(double left=78,double top=80,double width=138,double height=142)
        {
            Left=left;Top=top;Width=width;Height=height;
        }
        const ulong SplitMask=0x00ff00ff00ff00ffUL;
        const MethodImplOptions Inline=MethodImplOptions.AggressiveInlining;
        [MethodImpl(Inline)] static ulong Split(uint p)
        {
            return (p|((ulong)p<<24))&SplitMask;
        }
        [MethodImpl(Inline)] static uint Pack(ulong p)
        {
            p&=SplitMask;
            return (uint)(p|(p>>24));
        }
        internal sealed class Atlas
        {
            internal readonly BitmapSource Image;
            internal Atlas(string name)
            {
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
                    if(stream==null)throw new InvalidOperationException("Missing resource "+name);
                    var image=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    Image=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
                    Image.Freeze();
                }
            }
        }

        internal sealed class Mip
        {
            internal readonly uint[] Values;
            internal readonly int Width,Height;
            internal Mip(int w,int h)
            {
                Values=new uint[w*h];Width=w;Height=h;
            }
            internal Mip(Mip high):this(high.Width/2,high.Height/2)
            {
                int width=high.Width;
                uint[] a=high.Values;
                for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
                    int i=(y*width+x)*2;
                    ulong c=Split(a[i])+Split(a[i+1])+Split(a[i+width])+Split(a[i+width+1]);
                    Values[y*Width+x]=Pack((c+0x0002000200020002UL)>>2);
                }
            }
        }

        internal struct Node
        {
            internal double X,Y,U,V;
        }
        internal sealed class Part
        {
            internal readonly Mip[] Levels;
            internal readonly Node[] Base;
            internal readonly int[] Tri;
            internal readonly double Scale;
            // The reference pixel coordinates keep the joints and pivots
            // explicit. Empty cells outside the part are culled once on load.
            internal Part(Atlas a,int left,int top,int w,int h,double px,double py,double scale,int cx,int cy)
                :this(a,left,top,w,h,px,py,scale,Uniform(w,cx),Uniform(h,cy)){}
            static double[] Uniform(int length,int divisions)
            {
                var result=new double[divisions+1];
                for(int i=0;i<=divisions;i++)result[i]=(double)i*length/divisions;
                return result;
            }
            internal Part(Atlas a,int left,int top,int w,int h,double px,double py,double scale,double[] xs,double[] ys)
            {
                int cx=xs.Length-1,cy=ys.Length-1;
                Scale=scale;
                int levels=Math.Max(1,Math.Min(6,(int)Math.Log(Math.Min(w,h)/8.0,2)));
                Levels=new Mip[levels];
                Mip first=Levels[0]=new Mip(w,h);
                a.Image.CopyPixels(new Int32Rect(left,top,w,h),first.Values,w*4,0);
                for(int i=1;i<levels;i++)Levels[i]=new Mip(Levels[i-1]);
                int stride=cx+1;
                Base=new Node[stride*(cy+1)];
                for(int y=0;y<=cy;y++)for(int x=0;x<=cx;x++){
                    double u=xs[x],v=ys[y];
                    Base[y*stride+x]=new Node{X=(u+left-px)*scale,Y=(v+top-py)*scale,U=u,V=v};
                }
                var indices=new int[cx*cy*6];
                int count=0;
                Mip visibility=Levels[Math.Min(3,levels-1)];
                for(int y=0;y<cy;y++)for(int x=0;x<cx;x++){
                    int i0=Math.Max(0,(int)(xs[x]*visibility.Width/w)-2);
                    int i1=Math.Min(visibility.Width,(int)(xs[x+1]*visibility.Width/w)+3);
                    int j0=Math.Max(0,(int)(ys[y]*visibility.Height/h)-2);
                    int j1=Math.Min(visibility.Height,(int)(ys[y+1]*visibility.Height/h)+3);
                    bool active=false;
                    for(int j=j0;j<j1 && !active;j++)for(int i=i0;i<i1;i++)
                        if(visibility.Values[j*visibility.Width+i]!=0){active=true;break;}
                    if(!active)continue;
                    int p=y*stride+x;
                    indices[count++]=p;indices[count++]=p+stride;indices[count++]=p+1;
                    indices[count++]=p+1;indices[count++]=p+stride;indices[count++]=p+stride+1;
                }
                Array.Resize(ref indices,count);Tri=indices;
            }
        }
        internal struct Joint
        {
            internal double X,Y,XX,XY,YX,YY;
            internal Joint(double x,double y,double sx,double sy,double angle)
            {
                double a=angle*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
                X=x; Y=y; XX=c*sx; XY=-s*sy; YX=s*sx; YY=c*sy;
            }
        }
        internal delegate void Warp(double u,double v,ref double x,ref double y);

        uint[] buffer;
        byte[] silhouette;
        WriteableBitmap frame;
        Node[] grid;
        int stride,rows;
        double density;
        bool live;
        internal void Start(double device,bool interactive)
        {
            live=interactive;
            density=interactive && device<4.2?Math.Max(.68,Math.Min(1.72,.245+device*.576)):Math.Max(1.85,Math.Min(4,device*1.12));
            int w=(int)Math.Ceiling(Width*density),h=(int)Math.Ceiling(Height*density);
            if(stride!=w || rows!=h){
                stride=w;rows=h;buffer=new uint[w*h];silhouette=new byte[w*h];frame=null;
            }else Array.Clear(buffer,0,buffer.Length);
        }
        internal void Layer(Part part,Joint transform,Warp warp=null)
        {
            int mip=0;
            while(mip+1<part.Levels.Length && part.Scale*density*(1<<mip)<.476)mip++;
            Mip tex=part.Levels[mip];
            double uv=1.0/(1<<mip);
            var src=part.Base;
            if(grid==null || grid.Length<src.Length)grid=new Node[src.Length];
            double cx=(Left+transform.X)*density-.5,cy=(Top+transform.Y)*density-.5;
            for(int i=0;i<src.Length;i++){
                double x=src[i].X,y=src[i].Y;
                if(warp!=null)warp(src[i].U,src[i].V,ref x,ref y);
                grid[i].X=cx+(transform.XX*x+transform.XY*y)*density;
                grid[i].Y=cy+(transform.YX*x+transform.YY*y)*density;
                grid[i].U=src[i].U*uv-.5;
                grid[i].V=src[i].V*uv-.5;
            }
            int[] tri=part.Tri;
            for(int j=0;j<tri.Length;j+=3){
                int a=tri[j],b=tri[j+1],c=tri[j+2];
                if(grid[a].Y>grid[b].Y){int t=b;b=a;a=t;}
                if(grid[b].Y>grid[c].Y){int t=c;c=b;b=t;}
                if(grid[a].Y>grid[b].Y){int t=b;b=a;a=t;}
                Triangle(tex,ref grid[a],ref grid[b],ref grid[c]);
            }
        }
        // A fine cool shadow separates white fur from a light desktop. Match
        // hit testing to the unshadowed silhouette, including the curling tip.
        void Silhouette()
        {
            for(int i=0;i<buffer.Length;i++)silhouette[i]=(byte)(buffer[i]>>24);
            // A thin, cool rim protects the white tufts on light desktops.
            // Feather out the border. Leave the existing alpha mask intact
            // so a translucent rim or a spark never intercepts a pointer.
            int r=Math.Max(1,(int)Math.Round(density*1.06));
            int line=r*stride;
            const ulong violet=0x00FF003D00500080UL;
            int gain=Width<80?116:179;
            for(int i=line+r,last=buffer.Length-line-r;i<last;i++){
                int a=silhouette[i];
                if(a>235)continue;
                int side=Math.Max(silhouette[i-r],silhouette[i+r]);
                int vertical=Math.Max(silhouette[i-line],silhouette[i+line]);
                int high=Math.Max(side,vertical);
                if(high<42)continue;
                int diagonal=Math.Max(Math.Max(silhouette[i-line-r],silhouette[i+line+r]),
                                      Math.Max(silhouette[i-line+r],silhouette[i+line-r]));
                int reach=(high*3+diagonal+2)>>2;
                uint delta=(uint)((reach*(255-a)*gain)>>16);
                buffer[i]+=Pack((violet*delta)>>8);
            }
        }
        internal bool HasFrame{get{return silhouette!=null;}}
        internal bool Contains(double x,double y)
        {
            if(silhouette==null)return true;
            int u=(int)((x+Left)*density),v=(int)((y+Top)*density);
            int radius=(int)Math.Ceiling(2.7*density);
            int right=Math.Min(stride,u+radius+1),bottom=Math.Min(rows,v+radius+1);
            for(int j=Math.Max(0,v-radius);j<bottom;j++)
                for(int i=Math.Max(0,u-radius);i<right;i++)
                    if(silhouette[j*stride+i]>=69)return true;
            return false;
        }
        BitmapSource overlay;
        internal void Overlay(DrawingContext d){
            if(overlay!=null)d.DrawImage(overlay,new Rect(-Left,-Top,stride/density,rows/density));
        }
        internal void Finish(DrawingContext d,bool show=true)
        {
            Silhouette();
            BitmapSource image;
            if(live){
                if(frame==null)frame=new WriteableBitmap(stride,rows,96,96,PixelFormats.Pbgra32,null);
                frame.WritePixels(new Int32Rect(0,0,stride,rows),buffer,stride*4,0);
                image=frame;
            }else{
                image=BitmapSource.Create(stride,rows,96,96,PixelFormats.Pbgra32,null,buffer,stride*4);
                image.Freeze();
            }
            overlay=show?null:image;
            if(show)d.DrawImage(image,new Rect(-Left,-Top,stride/density,rows/density));
        }
        [MethodImpl(Inline)] static uint Sample(uint[] data,int i,int w,uint tx,uint ty)
        {
            ulong upper=(Split(data[i])*(256-tx)+Split(data[i+1])*tx)>>8;
            ulong lower=(Split(data[i+w])*(256-tx)+Split(data[i+w+1])*tx)>>8;
            return Pack((((upper&SplitMask)*(256-ty)+(lower&SplitMask)*ty)+0x0080008000800080UL)>>8);
        }
        void Triangle(Mip tex,ref Node a,ref Node b,ref Node c)
        {
            int y0=Math.Max(0,(int)Math.Ceiling(a.Y)),end=Math.Min(rows,(int)Math.Ceiling(c.Y));
            if(y0>=end)return;
            double bx=b.X-a.X,by=b.Y-a.Y,cx=c.X-a.X,cy=c.Y-a.Y;
            double det=bx*cy-by*cx;
            if(Math.Abs(det)<1e-7)return;
            double du=((b.U-a.U)*cy-(c.U-a.U)*by)/det;
            double dv=((b.V-a.V)*cy-(c.V-a.V)*by)/det;
            int w=tex.Width;uint[] data=tex.Values;
            for(int y=y0;y<end;y++){
                double t=(y-a.Y)/cy;
                double p=a.X+cx*t;
                double q=y<b.Y?a.X+bx*((y-a.Y)/by):b.X+(c.X-b.X)*((y-b.Y)/(c.Y-b.Y));
                int x0=Math.Max(0,(int)Math.Ceiling(Math.Min(p,q)));
                int x1=Math.Min(stride,(int)Math.Ceiling(Math.Max(p,q)));
                double u=a.U+t*(c.U-a.U)+(x0-p)*du;
                double v=a.V+t*(c.V-a.V)+(x0-p)*dv;
                for(int i=y*stride+x0,stop=y*stride+x1;i<stop;i++,u+=du,v+=dv){
                    if(u<0 || v<0 || u>=w-1 || v>=tex.Height-1)continue;
                    int ix=(int)u,iy=(int)v;
                    uint color=Sample(data,iy*w+ix,w,(uint)((u-ix)*256),(uint)((v-iy)*256));
                    uint alpha=color>>24;
                    if(alpha==0)continue;
                    if(alpha<255 && buffer[i]!=0){
                        ulong background=Split(buffer[i])*(alpha<128?256-alpha:255-alpha);
                        color+=Pack((background+0x0080008000800080UL)>>8);
                    }
                    buffer[i]=color;
                }
            }
        }
    }
}
