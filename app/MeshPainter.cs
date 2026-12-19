using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Threading;

namespace Frostwing
{
    // Software triangle renderer for the transparent WPF window. All textures
    // and the working buffer are in premultiplied BGRA, including the mips.
    sealed class MeshPainter
    {
        sealed class Atlas
        {
            internal readonly uint[][] Mip;
            internal readonly int Edge;
            internal Atlas(string name,int levels)
            {
                Mip=new uint[levels][];
                using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
                    var src=BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    var image=new FormatConvertedBitmap(src,PixelFormats.Pbgra32,null,0);
                    int w=Edge=image.PixelWidth;
                    Mip[0]=new uint[w*w];image.CopyPixels(Mip[0],w*4,0);
                    for(int i=1;i<levels;i++){
                        w/=2;
                        uint[] small=Mip[i]=new uint[w*w],old=Mip[i-1];
                        for(int y=0;y<w;y++) for(int x=0;x<w;x++) {
                            int p=4*y*w+2*x;
                            small[y*w+x]=Box(old[p],old[p+1],old[p+2*w],old[p+2*w+1]);
                        }
                    }
                }
            }
        }
        readonly Atlas[] tex;

        // UVs are constant. Cull empty regions once on load, accounting
        // for the broadest possible bilinear and anisotropic footprint.
        // Work at the smallest mip so the coverage test stays inexpensive.
        static ushort[] Prune(LiveModel.Shape part,Atlas source)
        {
            float[] uv=part.UV;
            ushort[] ids=part.Indices;
            var visible=new ushort[ids.Length];
            int count=0;
            uint[] mip=source.Mip[2];
            int n=source.Edge>>2;
            for(int i=0;i<ids.Length;i+=3){
                int a=ids[i]*2,b=ids[i+1]*2,c=ids[i+2]*2;
                int x0=(int)(Math.Min(uv[a],Math.Min(uv[b],uv[c]))*n);
                int y0=(int)(Math.Min(uv[a+1],Math.Min(uv[b+1],uv[c+1]))*n);
                int x1=(int)(Math.Max(uv[a],Math.Max(uv[b],uv[c]))*n);
                int y1=(int)(Math.Max(uv[a+1],Math.Max(uv[b+1],uv[c+1]))*n);
                x0=Math.Max(x0-2,0);y0=Math.Max(y0-2,0);
                x1=Math.Min(x1+2,n-1);y1=Math.Min(y1+2,n-1);
                bool found=false;
                for(int y=y0;y<=y1 && !found;y++)
                    for(int j=y*n+x0,end=y*n+x1;j<=end;j++)
                        if(mip[j]!=0){found=true;break;}
                if(!found)continue;
                visible[count++]=ids[i]; visible[count++]=ids[i+1]; visible[count++]=ids[i+2];
            }
            if(count==ids.Length)return ids;
            Array.Resize(ref visible,count);
            return visible;
        }
        int dim,rows;
        uint[] surface,resolved;
        byte[] mask;
        WriteableBitmap display;
        struct Vertex { internal double X,Y,U,V; }
        sealed class Layer
        {
            internal Vertex[] v;
            internal ushort[] indices;
            internal Atlas atlas;
            internal uint alpha;
            internal int material,top,bottom;
            internal Layer stencil;
        }
        readonly Layer[] layers;
        readonly int[] edges;
        readonly int workers;
        sealed class Worker
        {
            internal readonly AutoResetEvent Ready = new AutoResetEvent(false);
            internal readonly WaitCallback Run;
            internal Exception Failure;
            internal Worker(MeshPainter painter, int idx)
            {
                Run=delegate(object unused) {
                    Failure=null;
                    try { painter.DrawStrip(idx); }
                    catch(Exception ex) { Failure=ex; }
                    finally { Ready.Set(); }
                };
            }
        }
        readonly Worker[] jobs;
        // One projection, independent horizontal strips. The strips keep
        // the same layer order and meet at half-open scanline boundaries.
        // Each strip also owns its section of the iris coverage mask.
        void DrawStrip(int job)
        {
            int lo=edges[job],hi=edges[job+1];
            if(lo>=hi)return;
            foreach(Layer layer in layers){
                if(layer.alpha==0 || layer.top>=hi || layer.bottom<=lo)continue;
                // Only touch rows the eye can cover. Sample the very same
                // row interval when using this mask for an iris or glint.
                int first=lo,last=hi;
                if(layer.material==1){
                    first=Math.Max(first,layer.top);
                    last=Math.Min(last,layer.bottom);
                    if(first>=last)continue;
                    Array.Clear(mask,first*dim,(last-first)*dim);
                } else if(layer.material==2){
                    var eye=layer.stencil;
                    if(eye.alpha==0)continue;
                    first=Math.Max(first,eye.top);last=Math.Min(last,eye.bottom);
                    if(first>=last)continue;
                }
                var v=layer.v;var idx=layer.indices;
                for(int i=0;i<idx.Length;i+=3){
                    int p=idx[i],q=idx[i+1],r=idx[i+2];
                    if((v[p].Y<=first+.5 && v[q].Y<=first+.5 && v[r].Y<=first+.5) ||
                       (v[p].Y>last-.5 && v[q].Y>last-.5 && v[r].Y>last-.5))continue;
                    Raster(v[p],v[q],v[r],layer,first,last);
                }
            }
        }
        internal MeshPainter(LiveModel model)
        {
            int pages=0;
            foreach(var piece in model.Meshes)pages=Math.Max(pages,piece.Texture+1);
            tex=new Atlas[pages];
            for(int j=0;j<pages;j++)tex[j]=new Atlas("atlas"+j+".png",3);
            int cores=Environment.ProcessorCount;
            workers=cores>=8?4:cores>=5?3:cores>=3?2:1;
            edges=new int[workers+1];
            jobs=new Worker[workers-1];
            for(int i=0;i<jobs.Length;i++)jobs[i]=new Worker(this,i+1);
            layers=new Layer[model.Meshes.Length];
            for(int i=0;i<model.Meshes.Length;i++) {
                var m=model.Meshes[i];
                Atlas page=tex[m.Texture];
                Layer layer=layers[i]=new Layer{atlas=page,indices=Prune(m,page),
                    v=new Vertex[m.XY.Length/2],material=m.IsMask?1:m.Mask>=0?2:0};
                if(m.Mask>=0)layer.stencil=layers[m.Mask];
                for(int p=0;p<layer.v.Length;p++){
                    layer.v[p].U=m.UV[2*p]*page.Edge-.5;
                    layer.v[p].V=m.UV[2*p+1]*page.Edge-.5;
                }
            }
        }
        const ulong Lanes=0x00FF00FF00FF00FFUL;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static ulong Split(uint x) {return (x|((ulong)x<<24))&Lanes;}
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static uint Combine(ulong x) {x&=Lanes;return (uint)(x|(x>>24));}
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static uint Mix(uint a,uint b,uint t)
        {
            ulong x=Split(a);
            return Combine(((x<<8)+(Split(b)-x)*t)>>8);
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static uint Fade(uint c,uint t){return Combine((Split(c)*t)>>8);}
        static uint Footprint(uint[] src,int stride,int u,int v,int limit)
        {
            if((uint)u>=(uint)limit || (uint)v>=(uint)limit)return 0;
            int n=(v>>16)*stride+(u>>16);
            uint x=((uint)u>>8)&255,y=((uint)v>>8)&255;
            return Mix(Mix(src[n],src[n+1],x),Mix(src[n+stride],src[n+stride+1],x),y);
        }
        // First covered sample centre. All writable rows and columns
        // are nonnegative; keep the half-open convention at a shared edge.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static int Begin(double x) {
            if(x<=.5)return 0;
            x-=.5;
            int n=(int)x;
            return n+(n<x?1:0);
        }
        // Split each triangle into half-open scan lines. Fixed-point texture
        // coordinates avoid accumulating a floating point error across a row.
        void Raster(Vertex p,Vertex q,Vertex r,Layer layer,int lo,int hi)
        {
            Vertex tmp;
            if(p.Y>q.Y){tmp=p;p=q;q=tmp;}
            if(q.Y>r.Y){tmp=q;q=r;r=tmp;}
            if(p.Y>q.Y){tmp=p;p=q;q=tmp;}
            double ax=q.X-p.X,ay=q.Y-p.Y,bx=r.X-p.X,by=r.Y-p.Y;
            double det=ax*by-ay*bx;
            if(Math.Abs(det)<.000001)return;
            int end=Math.Min(hi,Begin(r.Y));
            int start=Math.Max(lo,Begin(p.Y));
            if(start>=end)return;
            double inv=1/det;
            double ux=((q.U-p.U)*by-(r.U-p.U)*ay)*inv;
            double uy=((r.U-p.U)*ax-(q.U-p.U)*bx)*inv;
            double vx=((q.V-p.V)*by-(r.V-p.V)*ay)*inv;
            double vy=((r.V-p.V)*ax-(q.V-p.V)*bx)*inv;

            // As a lock turns edge-on, several texels span the same pixel
            // horizontally, while the vertical pen stroke remains legible.
            // Integrate in the long direction only. Capping the footprint
            // keeps it inside the padding of the smallest mip.
            double alongX=ux*ux+vx*vx,alongY=uy*uy+vy*vy;
            double major=Math.Max(alongX,alongY),minor=Math.Min(alongX,alongY);
            // Select the mip per triangle: the inked detail layers and the
            // source illustration have different texel densities.
            int level=minor>12.9?2:minor>3.52?1:0;
            Atlas current=layer.atlas;
            int mode=layer.material;
            uint alpha=layer.alpha;
            int size=current.Edge>>level,limit=(size-1)<<16;
            if(level>0){
                double f=level==1?.5:.25;
                ux*=f;uy*=f;vx*=f;vy*=f;
                p.U=(p.U+.5)*f-.5;p.V=(p.V+.5)*f-.5;
                major*=f*f;minor*=f*f;
            }
            int du=(int)Math.Round(ux*65536),dv=(int)Math.Round(vx*65536);
            int offU=0,offV=0;
            bool edge=major>4.35 && major>minor*2.15;
            if(edge){
                double offset=8192*Math.Min(1,(size/285.0)/Math.Sqrt(major));
                offU=(int)Math.Round((alongX>alongY?ux:uy)*offset);
                offV=(int)Math.Round((alongX>alongY?vx:vy)*offset);
            }
            uint[] src=current.Mip[level],dst=surface;
            double longEdge=bx/by,before=ay>0?ax/ay:0,after=r.Y>q.Y?(r.X-q.X)/(r.Y-q.Y):0;
            for (int y=start;y<end;y++) {
                double yy=y+.5,dy=yy-p.Y;
                double a=p.X+dy*longEdge;
                double b=yy<q.Y?p.X+dy*before:q.X+(yy-q.Y)*after;
                int left=Begin(a<b?a:b);
                int right=Math.Min(dim,Begin(a>b?a:b));
                if (left>=right) continue;
                double dx=left+.5-p.X;
                int u=(int)((p.U+dx*ux+dy*uy)*65536);
                int v=(int)((p.V+dx*vx+dy*vy)*65536);
                int stop=y*dim+right;
                for(int k=y*dim+left;k<stop;k++,u+=du,v+=dv) {
                    if((uint)u>=(uint)limit || (uint)v>=(uint)limit)continue;
                    uint c;
                    if(edge){
                        c=Box(Footprint(src,size,u-offU,v-offV,limit),
                              Footprint(src,size,u+offU,v+offV,limit),
                              Footprint(src,size,u-offU*3,v-offV*3,limit),
                              Footprint(src,size,u+offU*3,v+offV*3,limit));
                        if(c==0)continue;
                    }else{
                        int ix=(v>>16)*size+(u>>16);
                        uint c00=src[ix],c10=src[ix+1],c01=src[ix+size],c11=src[ix+size+1];
                        if((c00|c10|c01|c11)==0) continue;
                        uint fx=((uint)u>>8)&255, fy=((uint)v>>8)&255;
                        ulong a0=Split(c00),a1=Split(c01);
                        ulong b0=(((a0<<8)+(Split(c10)-a0)*fx)>>8)&Lanes;
                        ulong b1=(((a1<<8)+(Split(c11)-a1)*fx)>>8)&Lanes;
                        c=Combine(((b0<<8)+(b1-b0)*fy)>>8);
                    }
                    uint gain=alpha;
                    // The iris already inherits socket opacity. The mask
                    // stores geometric coverage without squaring that fade.
                    if(mode==1)mask[k]=(byte)(c>>24);
                    if(mode==2)gain=(gain*(mask[k]+1U))>>8;
                    if(gain<256)c=Fade(c,gain);
                    uint opacity=c>>24;
                    if(opacity==0)continue;
                    if(opacity>=255 || dst[k]==0)dst[k]=c;
                    else dst[k]=c+Fade(dst[k],256-opacity);
                }
            }
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static uint Box(uint a,uint b,uint c,uint d){
            return Combine((Split(a)+Split(b)+Split(c)+Split(d)+0x0002000200020002UL)>>2);
        }
        void Resolve(int side,int h){
            for(int y=0;y<h;y++){
                int p=y*dim*2,index=y*side;
                for(int x=0;x<side;x++,p+=2){
                    uint a=surface[p],b=surface[p+1],c=surface[p+dim],d=surface[p+dim+1];
                    resolved[index++]=(a|b|c|d)==0?0:Box(a,b,c,d);
                }
            }
        }
        internal void Draw(DrawingContext dc,LiveModel model,double scale,bool interactive,double dx=0,double dy=0,double angle=0)
        {
            // Bake the last pose transform into the mesh itself so the
            // desktop compositor receives a stationary pixel-aligned bitmap.
            // Four subpixel samples resolve fine strokes at desktop scales.
            double device=Math.Min(7,Math.Max(.2,scale));
            int side=(int)Math.Ceiling((interactive?Motion.Width:402)*device);
            int height=(int)Math.Ceiling(402*device);
            double left=Math.Round(160*device-side*.5),top=Math.Round(219*device-height*.5);
            bool multi=interactive && device<=1.43;
            double step=multi?2:(interactive?Math.Max(1,Math.Min(1.46,866/(320*device))):Math.Max(1,Math.Min(1.34,1280/(320*device))));
            int extent=(int)Math.Round(side*step);
            step=extent/(double)side;
            int tall=(int)Math.Round(height*step);
            if(dim!=extent || rows!=tall){
                dim=extent;rows=tall;surface=new uint[dim*rows];mask=new byte[dim*rows];
                display=null;resolved=null;
            }else Array.Clear(surface,0,surface.Length);
            double z=step*device,half=z*160;
            double c=Math.Cos(angle*Math.PI/180),s=Math.Sin(angle*Math.PI/180);
            double cx=(160+dx-26*s)*z-left*step,cy=(200+dy+26*c)*z-top*step;
            double cosine=c*half,sine=s*half;
            for(int index=0;index<model.Meshes.Length;index++) {
                LiveModel.Shape part=model.Meshes[index];
                Layer layer=layers[index];
                layer.alpha=(uint)Math.Min(256,Math.Round(256*part.Alpha));
                if(layer.alpha==0)continue;
                var xy=part.XY; var projected=layer.v;
                double min=rows,max=0;
                for(int i=0;i<projected.Length;i++) {
                    double u=xy[2*i],v=xy[2*i+1];
                    projected[i].X=cx+cosine*u-sine*v;
                    double y=cy+sine*u+cosine*v;
                    projected[i].Y=y;
                    min=y<min?y:min;max=y>max?y:max;
                }
                layer.top=Begin(min);layer.bottom=Begin(max);
            }
            edges[workers]=rows;
            if(workers==1)DrawStrip(0);
            else {
                // The horn, hair and sleeve layers are denser near the shoulders.
                if(workers==4){edges[1]=rows*274/1000;edges[2]=rows*383/1000;edges[3]=rows*56/100;}
                if(workers==3){edges[1]=rows*31/100;edges[2]=rows*49/100;}
                if(workers==2)edges[1]=rows*40/100;
                // Run the crown strip on the UI thread. Workers notify
                // completion without polling other cores during each frame.
                for(int k=0;k<jobs.Length;k++) {
                    if(!ThreadPool.QueueUserWorkItem(jobs[k].Run))jobs[k].Run(null);
                }
                try { DrawStrip(0); }
                finally { foreach(var job in jobs)job.Ready.WaitOne(); }
                foreach(var job in jobs)if(job.Failure!=null)throw new InvalidOperationException("Cannot draw layer",job.Failure);
            }
            BitmapSource frame;
            if(interactive){
                int w=multi?side:dim,h=multi?height:rows;
                if(display==null || display.PixelWidth!=w || display.PixelHeight!=h)
                    display=new WriteableBitmap(w,h,96,96,PixelFormats.Pbgra32,null);
                if(multi){
                    if(resolved==null||resolved.Length!=w*h)resolved=new uint[w*h];
                    Resolve(w,h);
                }
                display.WritePixels(new Int32Rect(0,0,w,h),multi?resolved:surface,w*4,0);
                frame=display;
            } else {
                frame=BitmapSource.Create(dim,rows,96,96,PixelFormats.Pbgra32,null,surface,dim*4);
                frame.Freeze();
            }
            dc.DrawImage(frame,new Rect(left/device,top/device,side/device,rows/z));
        }
    }
}
