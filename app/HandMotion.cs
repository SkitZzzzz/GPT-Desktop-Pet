using System;
using System.Windows;
using System.Windows.Media;

namespace Frostwing {
    internal sealed partial class WorkPose {
        sealed class HandMotion {
            readonly double[] weights=new double[(int)Shape.Release+1];
            readonly FingerKeys.Key pose=new FingerKeys.Key();
            HandSurface surface;
            double crossing;
            double Rotation,Width,Length;
            internal double BandAngle {get;private set;}
            internal Point BandPoint {get;private set;}
            internal Shape Dominant;
            internal double Confidence;
            internal Point Digit(Limb arm,int j){
                Phalanx p=pose.P[5+j*4];
                return Project(arm,p.X,p.Y);
            }
            internal Point Project(Limb arm,double x,double y){
                double a=Rotation*Pi/180;
                return arm.Wrist+new Vector(Width*x*C(a)+Length*y*S(a),Width*x*S(a)-Length*y*C(a));
            }
            internal void Begin(double chin,double book,double lift,double five){
                Array.Clear(weights,0,weights.Length);
                Add(Shape.Chin,chin);Add(Shape.Book,book);
                Add(Shape.Stroke,lift*(1-five));
                Add(Shape.Five,lift*five);
            }
            internal void Add(Shape k,double weight){
                weights[(int)k]+=weight;
            }
            double Value(Shape k){return weights[(int)k];}
            void PassThrough(Shape to,Shape via){
                double chin=Value(Shape.Chin),dest=Value(to),pair=chin+dest;
                if(pair<.0001 || chin<=0 || dest<=0)return;
                double u=dest/pair;
                double enter=Greeting.Glide(u,.012,.495);
                double leave=Greeting.Glide(u,.502,.971);
                weights[(int)Shape.Chin]=pair*(1-enter);
                weights[(int)via]=pair*(enter-leave);
                weights[(int)to]=pair*leave;
            }
            internal void Aim(Limb arm,int side){
                Vector tip=arm.Finger-arm.Wrist,v=arm.Wrist-arm.Elbow;
                double palm=Math.Atan2(tip.X,-tip.Y)*180/Pi;
                double fore=Math.Atan2(v.X,-v.Y)*180/Pi;
                double opened=0;
                for(int i=1;i<weights.Length;i++)opened+=weights[i];
                if(opened>1)for(int i=1;i<weights.Length;i++)weights[i]/=opened;
                opened=Motion.Unit(opened);weights[0]=1-opened;
                // The two side views put the fingertips on opposite sides
                // of the wrist. Pass through a real open hand, keeping the
                // two side views out of one another's interpolation interval.
                PassThrough(Shape.Stroke,Shape.Uncurl);
                PassThrough(Shape.Five,Shape.Release);
                Confidence=0;crossing=.5;
                for(int i=0;i<weights.Length;i++){
                    crossing-=.5*weights[i]*weights[i];
                    if(weights[i]>Confidence){Dominant=(Shape)i;Confidence=weights[i];}
                }
                double relaxed=Value(Shape.Rest),five=Value(Shape.Five),wave=Value(Shape.Wave),
                    book=Value(Shape.Book),type=Value(Shape.Type);
                double h=22.4+1.3*relaxed-.90*book-1.05*type+wave+five;
                double angle=(palm-fore+540)%360-180;
                double limit=Math.Max(-23,Math.Min(23,angle))*.72;
                Rotation=fore+limit+(angle-limit)*E(opened,.073,.72);
                BandAngle=fore;
                BandPoint=OnForearm(arm.Wrist,fore*Pi/180);
                double narrow=2*crossing;
                Width=-side*(1-.24*five-.09*wave-.035*type-.102*Value(Shape.Uncurl)-.126*Value(Shape.Release))*(1-.105*narrow);
                Length=Math.Max(.693+.039*relaxed,Math.Min(1.12-.12*relaxed,Math.Min(24.2,tip.Length)/h));
            }
            void FoldJoint(int root,int last,double bend,double turn){
                // Each distal joint carries all the smaller ones with it.
                // Rotate in depth first, then across the plane of the palm.
                Phalanx a=pose.P[root];
                double cf=C(bend),sf=S(bend),ct=C(turn),st=S(turn);
                for(int i=root+1;i<=last;i++){
                    Phalanx p=pose.P[i]-a;
                    double y=p.Y*cf-p.Z*sf;
                    pose.P[i]=a+new Phalanx(p.X*ct-y*st,y*ct+p.X*st,p.Z*cf+p.Y*sf);
                }
            }
            internal void Curl(WorkPose task,int side){
                Array.Clear(pose.P,0,pose.P.Length);
                double back=0,palm=0;
                pose.Roll=pose.Width=pose.Mid=pose.Back=0;
                for(int j=0;j<weights.Length;j++){
                    double w=weights[j];if(w<.000001)continue;
                    var key=FingerKeys.Get((Shape)j);
                    pose.Width+=w*key.Width;pose.Mid+=w*key.Mid;
                    pose.Back+=w*key.Back;pose.Roll+=w*key.Roll;
                    if(key.Back>.72)back+=w;
                    if(key.Back<.32)palm+=w;
                    for(int k=0;k<pose.P.Length;k++)pose.P[k]+=key.P[k]*w;
                }
                // Roll onto the edge between a dorsal and a palm view. The
                // thumb passes in front as the little finger tucks behind.
                double turn=Math.Min(1,4*back*palm);
                pose.Width-=1.05*turn;
                double think=Value(Shape.Chin),write=Value(Shape.Type),read=Value(Shape.Book),
                    wave=Value(Shape.Wave),stroke=Value(Shape.Stroke);
                double typing=task.Age(WorkKind.Write);
                double press=KeyPress(typing,side),book=PageTurn(task.Age(WorkKind.Read));
                double idle=task.Age(WorkKind.Think),sway=task.Age(WorkKind.Approve);
                for(int j=0;j<5;j++){
                    int i=2+j*4;
                    double lag=.24*j;
                    for(int k=0;k<4;k++){
                        double f=k/3.0;
                        pose.P[i+k].Z+=turn*((2.24-j)*.81+f*.47);
                        pose.P[i+k].X+=crossing*(j-2)*(.21+.19*f)+(.57-lag)*turn;
                        pose.P[i+k].Y-=(.74+.46*j)*f*f*crossing;
                    }
                    double w=S(8.82*sway+.21*S(3.61*sway)-.96-.17*j);
                    double flex=(.18-.115*Value(Shape.Uncurl))*crossing+.038*wave*(w+1);
                    double roll=wave*(.02*w+.012*(2-j));
                    if(j>0){
                        // Touch the key with the index. Let its neighbours
                        // relax on different beats as the hand travels.
                        flex+=write*(j==1?.36*(1-press):.12+.075*S(6.13*typing-.71*j+side));
                        flex+=read*(side==1?.168*book:.022*S(2.65*idle+.23*j));
                        double squeeze=task.Pair.Rub-.54*task.Pair.Nuzzle;
                        roll+=think*(.037*S(2.04*idle-.31*j)-.024)
                            +stroke*(.076*squeeze+.023*task.Pair.Stroke)
                            +write*.03*(j==1?1-press:S(5.86*typing-j*.24));
                        roll+=(j-2.2)*crossing*.063;
                    } else {
                        roll+=.055*read*book+.089*write*(1-press)+.049*think*S(1.62*idle);
                        flex*=.32;
                    }
                    FoldJoint(i,i+3,flex*.62,roll*.45);
                    FoldJoint(i+1,i+3,flex,roll);
                    FoldJoint(i+2,i+3,flex*.58,.65*roll);
                }
            }
            internal void Draw(DrawingContext d,Limb arm,int side,double scale){
                int samples=scale<=1.22?4:scale<=2.4?5:scale<=3.9?7:9;
                if(surface==null || surface.Samples!=samples)surface=new HandSurface(samples);
                double x=arm.Wrist.X,y=arm.Wrist.Y;
                Matrix m=Matrix.Identity;
                m.Scale(Width,Length);m.Rotate(Rotation);m.Translate(x,y);
                d.PushTransform(new MatrixTransform(m));
                surface.Draw(d,pose,(Rotation-BandAngle)*Pi/180,Width,Length);
                d.Pop();
                At(d,Palms.Band,BandPoint.X,BandPoint.Y,side,1,BandAngle);
            }
        }
        void Fingers(Limb arm,int s,double goal,double lift){
            var hand=arm.Fingers;
            hand.Begin(s<0?goal:0,s>0?goal:0,lift,Pair.TurnPalm);
            if(moving){
                double allow=handCover*Pair.Free(s);
                for(int i=(int)WorkKind.Read;i<clips.Length;i++){
                    var c=clips[i];if(!c.Active)continue;
                    double f=c.Fingers.X*allow;
                    switch((WorkKind)i){
                        case WorkKind.Read:hand.Add(Shape.Book,f);break;
                        case WorkKind.Write:hand.Add(Shape.Type,f);break;
                        case WorkKind.Test:hand.Add(Shape.Cup,f);break;
                        case WorkKind.Approve:
                            if(s==1){
                                double t=Loop(c.Age,5.9);
                                hand.Add(Shape.Wave,f*Greeting.Glide(t,.027,.769)*(1-Greeting.Glide(t,2.271,3.158)));
                            }
                            break;
                        case WorkKind.Done:hand.Add(Shape.Offer,f*Window(c.Age,.13,.69,.975,1.622));break;
                    }
                }
            }
            hand.Aim(arm,s);
            hand.Curl(this,s);
        }
    }
}
