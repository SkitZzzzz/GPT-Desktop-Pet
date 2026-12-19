using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing
{
    // Time-stamped samples live in character space. A dragon that reverses
    // mid-flight leaves the previous sweep in place until it dissipates.
    internal sealed class HatchMist
    {
        const double Interval=1.0/64,Life=.472;
        const int Levels=24;
        struct Drop
        {
            internal double Time,X,Y,Fog,NX,NY,Seed;
            internal int Serial;
        }
        readonly Drop[] ribbon=new Drop[34];
        int count,first,serial;
        double time,next,lastX,lastY,previous;
        static readonly Brush[] Dust=new Brush[Levels+1],Fog=new Brush[Levels+1];
        static HatchMist()
        {
            for(int i=0;i<=Levels;i++){
                double f=(double)i/Levels;
                var haze=new RadialGradientBrush(Color.FromArgb((byte)(113*f),235,253,255),Color.FromArgb(0,141,188,255));
                haze.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(73*f),158,226,255),.31));
                haze.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(26*f),136,205,255),.67));
                haze.Freeze();Fog[i]=haze;
                var powder=new RadialGradientBrush(Color.FromArgb((byte)(245*f),253,255,255),Color.FromArgb(0,174,238,255));
                powder.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(203*f),223,251,255),.39));
                powder.Freeze();Dust[i]=powder;
            }
        }
        internal void Reset(int slot)
        {
            first=count=0;serial=slot*23;previous=double.NegativeInfinity;
        }
        internal void Record(double now,double x,double y,double rate)
        {
            if(now==previous)return;
            if(now<previous)first=count=0;
            time=now;
            while(count>0 && time-ribbon[first].Time>=Life){
                first=(first+1)%ribbon.Length;count--;
            }
            if(now<=previous || now-previous>.19){
                next=now;
            }else if(rate>.025){
                double dx=x-lastX,dy=y-lastY,length=Math.Sqrt(dx*dx+dy*dy);
                double speed=length/(now-previous);
                if(length>.001 && speed>6){
                    // A tight taper at landing prevents a stationary blob.
                    double gain=Motion.Unit(speed/104)*Motion.Ease(rate/.98);
                    for(;next<=now;next+=Interval){
                        double f=(next-previous)/(now-previous);
                        if(count==ribbon.Length){first=(first+1)%ribbon.Length;count--;}
                        int index=(first+count)%ribbon.Length;
                        ribbon[index]=new Drop{
                            Time=next,X=lastX+dx*f,Y=lastY+dy*f,Fog=gain,
                            NX=-dy/length,NY=dx/length,Serial=serial,Seed=serial*2.39996323
                        };
                        count++;serial++;
                    }
                }
            }
            if(next<now)next=now;
            previous=now;lastX=x;lastY=y;
        }
        internal void Draw(DrawingContext d)
        {
            for(int i=0;i<count;i++){
                Drop p=ribbon[(first+i)%ribbon.Length];
                double u=Motion.Unit((time-p.Time)/Life);
                double fade=p.Fog*Motion.Ease((1-u)*1.19);
                if(fade<.019)continue;
                double wave=4.52*Math.Sin(p.Serial*.392+u*2.28)*Math.Sin(u*Math.PI);
                double spread=3.5+7.9*u;
                double x=p.X+p.NX*wave,y=p.Y+p.NY*wave-3.73*u*u;
                int level=(int)Math.Round(Levels*fade);
                double width=5.85+4.39*u+1.53*Math.Sin(p.Seed);
                d.DrawEllipse(Fog[level],null,new Point(x,y),width,.87*width);
                double drift=(.57+.49*u)*spread*(.76*Math.Cos(p.Seed)+.32*Math.Sin(1.82*p.Seed));
                Point frost=new Point(x+p.NX*drift+1.26*Math.Sin(4.45*p.Seed),y+p.NY*drift-u*1.9+.77*Math.Cos(2.86*p.Seed));
                double size=(.96+.62*Math.Cos(p.Seed*1.34))*(1-.42*u);
                // A loose filament winds around the softer, wider wake.
                double wisp=3.77*Math.Sin(p.Serial*.263-u*3.16);
                d.DrawEllipse(Fog[(level+1)/2],null,new Point(x+p.NX*wisp,y+p.NY*wisp),width*.49,width*.53);
                d.DrawEllipse(Dust[level],null,frost,size,size);
                if(p.Serial%3==0){
                    var speck=new Point(x-p.NX*drift*.73+1.8*u,y-p.NY*drift*.73);
                    d.DrawEllipse(Dust[level],null,speck,.74*size,.74*size);
                }
                if(p.Serial%13==4)
                    HatchArt.Twinkle(d,frost.X,frost.Y,.283*fade*Math.Sin(Math.PI*u),22+29*u,false);
            }
        }
    }
}
