using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Frostwing {
internal static partial class Studio {
    const string Dark="2B2033", InkBlue="433652", InkRose="612E50", Blue="614279", Mulberry="512358";
    static Brush FadeLine(double x,double y,double xx,double yy,params string[] hues) {
        var g=new LinearGradientBrush{StartPoint=new Point(x,y),EndPoint=new Point(xx,yy),MappingMode=BrushMappingMode.Absolute};
        for(int i=0;i<hues.Length;i++)g.GradientStops.Add(new GradientStop(Col(hues[i]),i/(hues.Length-1.0)));
        return g;
    }
    static Brush Halo(double x,double y,double w,double h,params string[] hues) {
        var g=new RadialGradientBrush{Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=w,RadiusY=h,MappingMode=BrushMappingMode.Absolute};
        for(int i=0;i<hues.Length;i++)g.GradientStops.Add(new GradientStop(Col(hues[i]),i/(hues.Length-1.0)));
        return g;
    }
    static void Patch(DrawingContext d,Brush fill,string color,double width,string path) {
        d.DrawGeometry(fill,color==null?null:Ink(color,width),Geometry.Parse(path));
    }
    static void Tile(DrawingContext d,string color,string path){
        d.DrawGeometry(ColorInk(color),null,Geometry.Parse(path));
    }
    static void Line(DrawingContext d,string color,double weight,string path){
        TracePath(d,color,weight,path);
    }
    static void Clip(DrawingContext d,string path){d.PushClip(Geometry.Parse(path));}
    static void Glint(DrawingContext d,double x,double y,double w,double h,double angle) {
        d.PushTransform(new RotateTransform(angle,x,y));
        d.DrawEllipse(ColorInk("DFFFFFFF"),null,new Point(x,y),w,h);d.Pop();
    }
    static BitmapSource Read(string path) {
        using(var file=File.OpenRead(path)){
            var src=BitmapFrame.Create(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            var bmp=new FormatConvertedBitmap(src,PixelFormats.Pbgra32,null,0);bmp.Freeze();return bmp;
        }
    }
    static RenderTargetBitmap Pic(int w,int h,Action<DrawingContext> op){
        var vis=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(vis,BitmapScalingMode.HighQuality);
        using(var d=vis.RenderOpen()){op(d);}
        var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        b.Render(vis);b.Freeze();return b;
    }
    static Color Col(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
    static Brush ColorInk(string hex){return new SolidColorBrush(Col(hex));}
    static Pen Ink(string hex,double weight){return new Pen(ColorInk(hex),weight){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};}
    static void Fill(DrawingContext d,Brush b,string path){d.DrawGeometry(b,null,Geometry.Parse(path));}
    static void TracePath(DrawingContext d,string col,double w,string path){d.DrawGeometry(null,Ink(col,w),Geometry.Parse(path));}
    static void Save(BitmapSource bitmap, string file) {
        var e=new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(bitmap));
        using(var s=File.Create(file)) e.Save(s);
    }

    static BitmapSource art,source;
    static Rect whole=new Rect(0,0,1536,1024);

    // Estimate the unpainted paper from the connected outside only.
    // Interior whites (the dress, hair, wings and highlights) are opaque.
    // Convert the antialiased ink contour to premultiplied coverage.
    static BitmapSource PaperMask(BitmapSource image) {
        int w=image.PixelWidth,h=image.PixelHeight;
        uint[] p=new uint[w*h];
        image.CopyPixels(p,w*4,0);
        var air=new bool[p.Length];
        var pending=new Queue<int>();
        Action<int> visit=i=>{
            if(air[i])return;
            int r=(int)(p[i]>>16)&255,g=(int)(p[i]>>8)&255,b=(int)p[i]&255;
            bool floor=i/w>=943;
            int limit=floor?166:222;
            if(r<limit||g<limit||b<limit||Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))>(floor?54:20))return;
            air[i]=true; pending.Enqueue(i);
        };
        for(int j=0;j<w;j++){visit(j);visit(j+(h-1)*w);}
        for(int j=0;j<h;j++){visit(j*w);visit(j*w+w-1);}
        // Enclosed openings: curls, wing struts, loops of the tail and train.
        // Probe only pure paper so that a stroke at a seed remains intact.
        int[] holes={
            210,116,207,137,204,143,186,189,173,226,151,241,165,237,154,291,127,352,137,343,115,390,124,383,
            354,115,357,131,354,142,357,164,366,173,373,203,385,231,387,238,401,242,397,281,416,345,428,383,425,379,436,390,
            446,743,64,922,
            778,102,784,110,781,128,792,126,782,161,797,176,797,177,797,181,821,216,828,239,847,253,
            865,390,867,397,845,395,848,401,844,408,822,409,837,433,866,438,852,712,
            1180,114,1176,128,1182,142,1178,165,1169,172,1163,203,1146,233,1134,243,
            1319,114,1323,120,1324,137,1323,111,1326,138,1342,189,1343,189,1357,225,1382,241,1397,347,1400,348,1406,352,1404,382,1437,845
        };
        for(int t=0;t<holes.Length;t+=2) {
            int i=holes[t]+w*holes[t+1];
            int r=(int)(p[i]>>16)&255,g=(int)(p[i]>>8)&255,b=(int)p[i]&255;
            if(r>=239 && g>=239 && b>=239 && Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<=5)visit(i);
        }
        while(pending.Count>0) {
            int i=pending.Dequeue();
            if(i>=w)visit(i-w);if(i+w<p.Length)visit(i+w);
            if(i%w>0)visit(i-1);if(i%w<w-1)visit(i+1);
        }
        for(int i=0;i<p.Length;i++){
            int x=i%w;
            bool boundary=(i>=w && air[i-w]!=air[i]) || (i+w<p.Length && air[i+w]!=air[i])
                || (x>0 && air[i-1]!=air[i]) || (x<w-1 && air[i+1]!=air[i]);
            if(!boundary){if(air[i])p[i]=0;continue;}
            int r=(int)(p[i]>>16)&255,g=(int)(p[i]>>8)&255,b=(int)p[i]&255;
            int v=Math.Min(r,Math.Min(g,b));
            if(air[i] && v>=(i/w>=943?166:246)){p[i]=0;continue;}
            int paper=Math.Max(0,Math.Min(v,(v-34)*255/221));
            p[i]=(uint)(((255-paper)<<24)|((r-paper)<<16)|((g-paper)<<8)|(b-paper));
        }
        var mat=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,p,w*4);
        mat.Freeze();
        return mat;
    }
    static void Sample(DrawingContext d,string path=null){
        if(path!=null)Clip(d,path); d.DrawImage(art,whole); if(path!=null)d.Pop();
    }
    static void Raw(DrawingContext d,string path=null){
        if(path!=null)Clip(d,path); d.DrawImage(source,whole); if(path!=null)d.Pop();
    }
    class Fragment{
        internal BitmapSource Pic;internal int X,Y,W,H,Tx,Ty,Scale;
        internal string Name;
    }
    static List<Fragment> sheet=new List<Fragment>();
    static void Piece(string name,int x,int y,int w,int h,Action<DrawingContext> draw) {
        PieceHigh(name,x,y,w,h,draw,1);
    }
    static void PieceHigh(string name,int x,int y,int w,int h,Action<DrawingContext> draw,int scale=3){
        if(sheet.Exists(a=>a.Name==name))throw new Exception("Duplicate "+name);
        var pic=Pic(w*scale,h*scale,delegate(DrawingContext d){
            d.PushTransform(new MatrixTransform(scale,0,0,scale,-x*scale,-y*scale));
            draw(d);d.Pop();
        });
        uint[] p=new uint[pic.PixelWidth*pic.PixelHeight];
        int width=pic.PixelWidth;pic.CopyPixels(p,width*4,0);
        int cut=0;
        for(int i=0;i<p.Length;i++) if((i<width||i>=p.Length-width||i%width==0||i%width==width-1)&&(p[i]>>24)>40)cut++;
        if(cut>0) Console.WriteLine("Check edge {0} ({1} texels)",name,cut);
        sheet.Add(new Fragment{Name=name,Pic=pic,X=x,Y=y,W=w,H=h,Scale=scale});
    }
    static void Pack(string id){
        const int size=2048;
        sheet.Sort(delegate(Fragment a,Fragment b){
            int c=(b.Pic.PixelHeight*b.Pic.PixelWidth).CompareTo(a.Pic.PixelHeight*a.Pic.PixelWidth);
            return c!=0?c:String.CompareOrdinal(a.Name,b.Name);
        });
        // Export the pristine pieces separately. User-painted replacements
        // live under Overrides, so rebuilding never overwrites an edit.
        string directory=Path.Combine("Pieces",id);
        Directory.CreateDirectory(directory);
        foreach(var item in sheet){
            string leaf=item.Name+".png";
            Save(item.Pic,Path.Combine(directory,leaf));
            string revision=Path.Combine("Overrides",id,leaf);
            if(!File.Exists(revision))continue;
            BitmapSource edited=Read(revision);
            if(edited.PixelWidth!=item.Pic.PixelWidth || edited.PixelHeight!=item.Pic.PixelHeight)
                throw new InvalidDataException("Different canvas size for "+revision);
            item.Pic=edited;
            Console.WriteLine("Using "+revision);
        }
        var filled=new List<Int32Rect>();int bottom=0;
        foreach(var item in sheet){
            int width=(item.Pic.PixelWidth+11)/4*4,height=(item.Pic.PixelHeight+11)/4*4;
            int xx=0,yy=int.MaxValue;
            for(int x=0;x+width<=size;x+=4){
                int z=0,last;
                do {
                    last=z;
                    foreach(var box in filled){
                        if(x<box.X+box.Width && box.X<x+width && z<box.Y+box.Height && box.Y<z+height)
                            z=box.Y+box.Height;
                    }
                } while(z>last && z<yy);
                if(z<yy){xx=x;yy=z;}
            }
            if(yy==int.MaxValue||yy+height>size)throw new Exception("Full atlas at "+item.Name);
            item.Tx=xx+4;item.Ty=yy+4;
            filled.Add(new Int32Rect(xx,yy,width,height));bottom=Math.Max(bottom,yy+height);
        }
        var atlas=Pic(size,size,d=>{
            foreach(var item in sheet)
                d.DrawImage(item.Pic,new Rect(item.Tx,item.Ty,item.Pic.PixelWidth,item.Pic.PixelHeight));
        });
        Save(atlas,id+".png");
        using(var writer=new StreamWriter(id+".tsv",false,System.Text.Encoding.ASCII)){
            foreach(var f in sheet)
                writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}",f.Name,f.X,f.Y,f.W,f.H,f.Tx,f.Ty,f.Scale);
        }
        Console.WriteLine("{0}: {1} parts on {2} rows.",id,sheet.Count,bottom);
    }
    [STAThread] static int Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;CultureInfo.CurrentUICulture=CultureInfo.InvariantCulture;
        try{
            source=Read("Views.png");art=PaperMask(source);
            if(args[0]=="Proof"){Save(art,"../qa/paper.png");return 0;}
            typeof(Studio).GetMethod(args[0],System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
            Pack(args[0]);return 0;
        }catch(Exception ex){
            var problem=ex.InnerException??ex;
            Console.Error.WriteLine(problem.GetType().Name+" "+problem.Message+" "+problem.StackTrace);return 1;
        }
    }
}
}
