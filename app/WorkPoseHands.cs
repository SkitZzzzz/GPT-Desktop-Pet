using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing
{
    internal sealed partial class WorkPose
    {
        // The shoulder and the draping sleeve use the MOC's existing channels.
        // The forearm can also fold towards the camera. Drive that second axis
        // in angle and projected length, never by blending two silhouettes.
        // Neutral joint sampled from the extended forearm in the 6.0 rig.
        // Work targets stay in stage units so the page and keys stay fixed.
        const double ArmX=30.41,ArmY=169.46;
        struct Bend
        {
            internal double Arm,Hand,Fore,Reach,A,H,Shift,Lift,Spread;
            // X measures distance from the center line. An angle of zero
            // hangs down. Keep the wave's wrist angle continuous past pi.
            internal static Bend Arc(double x,double y,double a,double r,double h,double q,
                double lift,double hand,double spread=0){
                return new Bend{
                    A=lift,H=hand,Arm=a*lift,Fore=r*lift,Hand=h*hand,Reach=q*hand,
                    Shift=(x-ArmX)*lift,Lift=(ArmY-y)*lift,Spread=spread*lift
                };
            }
            internal static Bend Toward(double wristX,double wristY,double tipX,double tipY,
                double elbowX=30.3,double elbowY=165.4,double lift=1,double hand=1,double spread=9.7)
            {
                double x=wristX-elbowX,y=wristY-elbowY;
                double u=tipX-wristX,v=tipY-wristY;
                return Arc(elbowX,elbowY,Math.Atan2(x,y),Math.Sqrt(x*x+y*y),
                    Math.Atan2(u,v),Math.Sqrt(u*u+v*v),lift,hand,spread);
            }
            internal void Add(Bend b,double a,double h){
                Arm+=b.Arm*a; Fore+=b.Fore*a; A+=b.A*a;
                Hand+=b.Hand*h; Reach+=b.Reach*h; H+=b.H*h;
                Shift+=b.Shift*a;Lift+=b.Lift*a;Spread+=b.Spread*a;
            }
        }

        sealed class Limb
        {
            readonly int s;
            internal readonly LiveModel.Shape Arm,Hand,Fan,Upper,Face;
            internal Point Elbow, Wrist, Finger;
            internal readonly HandMotion Fingers=new HandMotion();
            internal double Front;
            internal float HandAlpha;
            internal bool Valid;
            internal Limb(LiveModel model,int side){
                s=side;
                string suffix=side<0?"L":"R";
                foreach(var mesh in model.Meshes) {
                    if(mesh.Id=="ArtMeshRadiusFront"+suffix)Arm=mesh;
                    if(mesh.Id=="ArtMeshFingersFront"+suffix)Hand=mesh;
                    if(mesh.Id=="ArtMeshFanOutside"+suffix)Fan=mesh;
                    if(mesh.Id=="ArtMeshShoulderBase"+suffix)Upper=mesh;
                    if(mesh.Id=="ArtMeshHead")Face=mesh;
                }
            }
            Point Sample(LiveModel.Shape m,double u,double v){
                var xy=m.XY;
                // First triangle in each regular UV grid is (0,1,cols+1).
                int stride=m.Indices[2],rows=xy.Length/(2*stride)-1;
                double x=(s>0?1-u:u)*(stride-1),y=v*rows;
                int i=(int)x,j=(int)y;
                double du=x-i,dv=y-j;
                int p=2*(j*stride+i),q=p+2*stride;
                return new Point(
                    160+160*((1-dv)*((1-du)*xy[p]+du*xy[p+2])+dv*((1-du)*xy[q]+du*xy[q+2])),
                    226+160*((1-dv)*((1-du)*xy[p+1]+du*xy[p+3])+dv*((1-du)*xy[q+1]+du*xy[q+3])));
            }

            // Local coordinates run from the original proximal joint to its
            // child. Shortening occurs along the limb, not across the cuff.
            Point Fold(LiveModel.Shape mesh,Point from,Point to,Point root,double angle,double length,double mix){
                Vector v=to-from;
                double r=v.Length;
                if(r<1)return to;
                double theta=Math.Atan2(s*v.X,v.Y);
                double turn=angle-mix*theta;
                double next=theta+turn;
                double distance=r*(1-mix)+length-8.3*mix*(1-mix)*Math.Min(2,Math.Abs(turn));
                // A soft stop as the arm foreshortens toward the observer.
                double floor=.44*r,gap=distance-floor;
                if(gap<2)distance=floor+(gap<=-2?0:(2+gap)*(2+gap)/8);
                Vector axis=v/r,aim=new Vector(s*S(next),C(next));
                bool fore=mesh==Arm;
                double left=(from.X-160)/160,top=(from.Y-226)/160;
                double ox=(root.X-160)/160,oy=(root.Y-226)/160;
                float[] xy=mesh.XY;
                for(int i=0;i<xy.Length;i+=2) {
                    double x=xy[i]-left,y=xy[i+1]-top;
                    double u=(x*axis.X+y*axis.Y)*160/r;
                    double along=u*distance/160,across=axis.X*y-axis.Y*x;
                    if(fore){
                        // Retain the taper at the bracelet. The elbow and
                        // back of the arm round out as she turns her palm.
                        across*=1+mix*(.019+.069*(1-E(u,.16,1.03)));
                        across+=.0026*mix*aim.X*Window(u,0,.43,.58,1);
                    }
                    xy[i]=(float)(ox+along*aim.X-across*aim.Y);
                    xy[i+1]=(float)(oy+along*aim.Y+across*aim.X);
                }
                return root+distance*aim;
            }
            // Fit a two-bone chain to the live shoulder. A point on the arm's
            // axis keeps its relative distance to the elbow. Normal offsets
            // keep the original arm width even when the joint turns forward.
            void Sleeve(LiveModel.Shape mesh,Bend b,double lag,Point shoulder,Point oldJoint)
            {
                if(mesh==null || mesh.Alpha<=.01)return;
                Vector old=oldJoint-shoulder,now=Elbow-shoulder;
                Vector a=old/Math.Max(.1,old.Length),n=now/Math.Max(.1,now.Length);
                Vector move=now-old;
                float[] xy=mesh.XY;
                for(int i=0;i<xy.Length;i+=2){
                    double x=xy[i]*160+160,y=xy[i+1]*160+226;
                    Vector z=new Point(x,y)-shoulder;
                    double u=Vector.Multiply(z,a)/old.Length,v=Vector.CrossProduct(a,z);
                    // Rotate the entire shoulder cap about its own centre.
                    // Taper only the axial stretch, never the rotation. This
                    // keeps the contour round when lifting the upper arm.
                    double set=E(u,-.08,.64);
                    Vector delta=(n-a)*(u*old.Length)+new Vector(a.Y-n.Y,n.X-a.X)*v;
                    delta+=n*((now.Length-old.Length)*u*set);
                    if(mesh==Fan){
                        // The short fitted section and the hanging folds share
                        // an attachment but the hem keeps pointing down.
                        double fall=E(y,oldJoint.Y-11,oldJoint.Y+18);
                        double swing=E(y,oldJoint.Y+2,oldJoint.Y+55)*(1-E(y,237,301));
                        Vector hanging=move*(1-.75*E(y,oldJoint.Y+15,289));
                        hanging.X+=s*(.28*b.Spread*(1-E(y,191,265))+lag*swing);
                        delta+=(hanging-delta)*fall;
                    }
                    xy[i]+=(float)(delta.X/160);
                    xy[i+1]+=(float)(delta.Y/160);
                }
            }
            internal Point Chin(){
                if(Face==null || Face.Alpha<.85)return new Point(159,120);
                // Lowest point of the skinned chin on the FacePearl curve.
                return Sample(Face,47/95.0,105.1/111);
            }
            void Aim(ref Bend b,Target goal,bool outward)
            {
                if(goal.Amount<=.00005)return;
                Vector fore=goal.Wrist-goal.Elbow,tip=goal.Tip-goal.Wrist;
                double orient=Math.Atan2(s*fore.X,fore.Y);
                double hand=Math.Atan2(s*tip.X,tip.Y);
                if(outward){
                    if(orient< -Math.PI*.5)orient+=2*Math.PI;
                    if(hand< -Math.PI*.5)hand+=2*Math.PI;
                } else {
                    if(orient>Math.PI*.5)orient-=2*Math.PI;
                    if(hand>Math.PI*.5)hand-=2*Math.PI;
                }
                Bend aim=Bend.Arc(ArmX+s*(goal.Elbow.X-Elbow.X),ArmY+goal.Elbow.Y-Elbow.Y,
                    orient,fore.Length,hand,tip.Length,1,1,goal.Outside?1.7:0);
                b.Add(aim,goal.Amount,goal.Amount);
            }
            internal void Place(Bend b,double lag,Target chin,Target greeting,bool sweep)
            {
                Front=0;Valid=false;
                if(Arm==null || Hand==null || Arm.Alpha<=.05 || Hand.Alpha<=.05)return;
                Valid=true;HandAlpha=Hand.Alpha;
                Elbow=Sample(Arm,67.0/92,26.0/129);
                Wrist=Sample(Hand,69.0/99,25.0/109);
                Finger=Sample(Hand,21.0/99,101.0/109);
                Point oldJoint=Elbow;
                Point shoulder=Upper!=null && Upper.Alpha>.1?Sample(Upper,.5,.176):new Point(160+s*19,134);
                // Keep the same unwrapped angle when moving between two
                // raised poses. This traces the short arc above the elbow.
                Aim(ref b,chin,false);
                Aim(ref b,greeting,!sweep);
                if(s<0 && chin.Amount>0){
                    // Passing the sternum, the elbow travels a little toward
                    // the viewer. Keep the hand on this side of the far arm.
                    double passing=4*chin.Amount*Motion.Unit(1-b.A);
                    b.Fore-=7.85*passing;
                    b.Shift+=1.37*passing;
                    b.Lift+=1.16*passing;
                    b.Reach-=1.67*passing;
                }
                if(sweep && greeting.Amount>0 && chin.Amount>0){
                    // The palm first comes off the jaw, then passes the cheek
                    // on a lower arc. Shorten the projected radius as the
                    // elbow moves forward. The fingertips trail the wrist.
                    double u=greeting.Amount, arc=4*u*chin.Amount;
                    b.Fore-=arc*(7.86-2.46*u);
                    b.Reach-=3.54*arc;
                    b.Shift+=arc*2.45;
                    b.Lift-=arc*1.87;
                    b.Hand+=arc*(.182-.202*u);
                }
                bool fold=b.A>=.00005 || b.H>=.00005;
                if(!fold && Math.Abs(lag)<.005)return;
                if(fold) {
                    Point start=Elbow;
                    Elbow+=new Vector(s*b.Shift,-b.Lift);
                    Point w=Fold(Arm,start,Wrist,Elbow,b.Arm,b.Fore,b.A);
                    Finger=Fold(Hand,Wrist,Finger,w,b.Hand,b.Reach,b.H);
                    Wrist=w;
                }
                Sleeve(Upper,b,lag,shoulder,oldJoint);
                Sleeve(Fan,b,lag,shoulder,oldJoint);
                Front=E(b.A,.03,.50);
            }
        }
        LiveModel contactModel;
        Limb left,right;
        internal bool HasContact {
            get {return moving && left!=null && (left.Front>0 || right.Front>0) &&
                (Light(WorkKind.Read)>.001 || Light(WorkKind.Write)>.001 || Light(WorkKind.Test)>.001);}
        }
        internal double LeftContact {get{return left.Front;}}
        internal double RightContact {get{return right.Front;}}
        internal Point Joint(bool rightSide,bool wrist){
            var limb=rightSide?right:left;
            return body.Transform(wrist?limb.Wrist:limb.Elbow);
        }
        internal void PoseHands(LiveModel r,Motion m,double dx,double dy,double tilt){
            if(contactModel!=r){
                contactModel=r;
                left=new Limb(r,-1);right=new Limb(r,1);
            }
            ResolvePalms(m,dx,dy,tilt);
            if(moving)ReleaseStars();
        }
    }

    sealed partial class MeshPainter
    {
        // Reuse the exact projected triangles and antialiasing of the main
        // pass. Only the two folded arms cross in front of the held object.
        // Existing poses take no extra pass, resolution change or allocation.
        Rect frameRect;
        readonly int[] contactLayers={-1,-1};
        WriteableBitmap handDisplay;
        void BindHand(int index,string id){
            if(id=="ArtMeshFingersFrontL")contactLayers[0]=index;
            if(id=="ArtMeshFingersFrontR")contactLayers[1]=index;
        }
        internal void Hands(DrawingContext dc,double left,double right,bool interactive){
            // Only the working area can occlude a finger. Crop on integral
            // source pixels to avoid resampling the tips a second time or
            // uploading a full second window on a high-DPI desktop.
            double pixel=frameRect.Height/rows;
            int x0=Math.Max(0,(int)Math.Floor((82-frameRect.X)/pixel));
            int x1=Math.Min(dim,(int)Math.Ceiling((238-frameRect.X)/pixel));
            int lo=Math.Max(0,(int)Math.Floor((118-frameRect.Y)/pixel));
            int hi=Math.Min(rows,(int)Math.Ceiling((242-frameRect.Y)/pixel));
            bool multi=interactive && display.PixelWidth*2==dim;
            if(multi){lo-=lo%2;hi+=hi%2;x0-=x0%2;x1+=x1%2;}
            Array.Clear(surface,lo*dim,(hi-lo)*dim);
            for(int j=0;j<contactLayers.Length;j++) {
                int id=contactLayers[j];
                double strength=(j&1)==0?left:right;
                if(id<0 || strength<.002)continue;
                Layer l=layers[id];
                if(l.alpha==0)continue;
                var v=l.v;var idx=l.indices;
                uint saved=l.alpha;
                l.alpha=(uint)Math.Round(strength*saved);
                for(int i=0;i<idx.Length;i+=3)
                    Raster(v[idx[i]],v[idx[i+1]],v[idx[i+2]],l,lo,hi);
                l.alpha=saved;
            }
            int w=multi?(x1-x0)/2:x1-x0,h=multi?(hi-lo)/2:hi-lo;
            BitmapSource image;
            if(interactive){
                if(handDisplay==null || handDisplay.PixelWidth!=w || handDisplay.PixelHeight!=h)
                    handDisplay=new WriteableBitmap(w,h,96,96,PixelFormats.Pbgra32,null);
                if(multi){
                    for(int y=0;y<h;y++){
                        int p=(lo+2*y)*dim+x0,index=y*w;
                        for(int x=0;x<w;x++,p+=2) {
                            uint a=surface[p],b=surface[p+1],c=surface[p+dim],d=surface[p+dim+1];
                            resolved[index++]=(a|b|c|d)==0?0:Box(a,b,c,d);
                        }
                    }
                }
                handDisplay.WritePixels(new Int32Rect(0,0,w,h),multi?resolved:surface,(multi?w:dim)*4,multi?0:lo*dim+x0);
                image=handDisplay;
            } else {
                var pixels=new uint[w*h];
                for(int y=0;y<h;y++)Array.Copy(surface,(lo+y)*dim+x0,pixels,y*w,w);
                image=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels,w*4);
                image.Freeze();
            }
            dc.DrawImage(image,new Rect(frameRect.X+x0*pixel,frameRect.Y+lo*pixel,(x1-x0)*pixel,(hi-lo)*pixel));
        }
    }
}
