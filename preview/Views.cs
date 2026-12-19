using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal static partial class ShowWalk
    {
        static void Label(DrawingContext d,string title,string font,double size,Brush ink,double x,double y,double align)
        {
            var face=new Typeface(new FontFamily(font),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
            var text=new FormattedText(title,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,face,size,ink,1);
            d.DrawText(text,new Point(x-align*text.Width,y-text.Height/2));
        }
        static void Sheet(){
            const int width=1920,height=1280;
            double[] pivots={332,868,1588};
            double[] angles={0,-90,180};
            var m=new LiveModel();var ink=new MeshPainter(m);
            var image=Picture(width,height,delegate(DrawingContext d){
                var night=new LinearGradientBrush();
                night.StartPoint=new Point(.46,0);night.EndPoint=new Point(.51,1);
                night.GradientStops.Add(new GradientStop(ColorOf("191B38"),0));
                night.GradientStops.Add(new GradientStop(ColorOf("343858"),.4));
                night.GradientStops.Add(new GradientStop(ColorOf("44476D"),.71));
                night.GradientStops.Add(new GradientStop(ColorOf("282843"),1));
                d.DrawRectangle(night,null,new Rect(0,0,width,height));
                d.DrawEllipse(Glow("393C8DC9","003C8DC9"),null,new Point(24,340),963,890);
                d.DrawEllipse(Glow("386C559C","006C559C"),null,new Point(1687,346),990,900);
                Shape(d,Tint("0028CEEF","0A8CE3FF"),"M-1,76 Q450,86 1024,-40 C696,114 355,57 -1,335 Z");
                Shape(d,Tint("047F45A4","0DA5AAF6"),"M1080,0 Q1460,161 1920,64 L1920,293 Q1790,119 1080,0 Z");
                var rng=new Random(147);
                for(int j=0;j<162;j++){
                    double starX=50+1820*rng.NextDouble();
                    double starY=135+970*rng.NextDouble();
                    double r=.45+1.9*Math.Pow(rng.NextDouble(),4);
                    d.PushOpacity(.15+.28*rng.NextDouble());
                    d.DrawEllipse(Frost,null,new Point(starX,starY),r,r);d.Pop();
                }
                double[,] lights={{78,202},{542,325},{712,163},{1117,253},{1384,349},{1799,175},{1843,836},{768,701},{98,748}};
                for(int j=0;j<lights.GetLength(0);j++){
                    double x=lights[j,0],y=lights[j,1];
                    d.DrawEllipse(Glow("53499CCF","005E8CCF"),null,new Point(x,y),21,21);
                    Star(d,x,y,5.6+2.5*(j%2),Frost,.68);
                }
                Pen satin=new Pen(Fill("55DADAFB"),1);
                Pen rule=new Pen(Fill("37D5D3F4"),1);
                Pen gilt=new Pen(Fill("98EBD7BE"),1.2);
                Brush gold=Fill("F1D5AF"),ice=Fill("ECF0FF");
                d.DrawLine(satin,new Point(66,107.5),new Point(width-66,107.5));
                d.DrawLine(satin,new Point(66,1182.5),new Point(width-66,1182.5));
                for(int j=1;j<3;j++){
                    double x=18.5+j*628;
                    d.DrawLine(rule,new Point(x,151),new Point(x,1148));
                    for(int n=0;n<41;n++){
                        double h=153.5+n*24.8,w=n%10==0?7:2;
                        d.DrawLine(rule,new Point(x-w,h),new Point(x+w,h));
                    }
                }
                Star(d,88,59,17,gold,1);Star(d,68,47,5.8,ice,.82);
                Star(d,105,76,4.8,ice,.88);
                Label(d,"小霜","STKaiti, KaiTi, STSong",58,ice,127,62,0);
                d.DrawLine(gilt,new Point(260.5,44),new Point(260.5,79));
                Label(d,"F R O S T W I N G","Georgia",21,gold,292,63,0);
                Label(d,"白龙助手   ·   角色三视图","Microsoft YaHei UI Light, Microsoft YaHei UI",26,ice,1854,61,1);
                for(int j=0;j<3;j++){
                    double center=332+j*628;
                    double baseX=center+(j==1?13:0);
                    d.DrawEllipse(Shade,null,new Point(baseX,1138),296,35);
                    d.DrawEllipse(BaseShadow,null,new Point(baseX,1139),225,19);
                    d.DrawEllipse(Glow("39D3C6FF","00DDD3FF"),null,new Point(baseX,1141),290,17);
                    Label(d,new[]{"正  面","侧  面","背  面"}[j],"Microsoft YaHei UI Light, Microsoft YaHei UI",29,ice,center,1228,.5);
                    d.DrawLine(gilt,new Point(center-133,1228),new Point(center-77,1228));
                    d.DrawLine(gilt,new Point(center+77,1228),new Point(center+133,1228));
                    Star(d,center-73,1228,5.1,gold,.87);Star(d,center+73,1228,5.1,gold,.87);
                    double yaw=angles[j];
                    Puppet.Bearings(m,true,yaw);m.Set("ParamProfile",j==1?-1:0);m.Update();
                    const double scale=3.2;
                    d.PushTransform(new TranslateTransform(pivots[j]-160*scale,132-66*scale));
                    d.PushTransform(new ScaleTransform(scale,scale));
                    ink.Draw(d,m,scale,false);d.Pop();d.Pop();
                }
            });
            Save(image,"Views.png");
            var half=Picture(1152,768,delegate(DrawingContext d){d.DrawImage(image,new Rect(0,0,1152,768));});
            Save(half,"ViewsSmall.png");
        }
    }
}
