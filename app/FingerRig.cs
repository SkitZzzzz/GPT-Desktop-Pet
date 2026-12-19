using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Frostwing {
    internal sealed partial class WorkPose {
        // Each digit has a root at the metacarpal and three independently
        // directed bones. X points towards the little finger on the back of
        // the right hand, Y up from the bracelet, Z towards the viewer.
        struct Phalanx {
            internal double X,Y,Z;
            internal Phalanx(double x,double y,double z){X=x;Y=y;Z=z;}
            public static Phalanx operator +(Phalanx a,Phalanx b){
                return new Phalanx(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
            }
            public static Phalanx operator -(Phalanx a,Phalanx b){
                return new Phalanx(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
            }
            public static Phalanx operator *(Phalanx a,double k){
                return new Phalanx(a.X*k,a.Y*k,a.Z*k);
            }
        }
        static class FingerKeys {
            // Projections for the illustrated poses, in model units. The
            // wrist stays at (0,0) in every key. The thumb has a separate
            // saddle joint and the little finger starts below the others.
            internal sealed class Key {
                internal Phalanx[] P=new Phalanx[22];
                internal double Mid,Width,Back,Roll;
                internal Key(){}
                internal Key(double mx,double my,double mid,double nx,double ny,double width,double back,double roll,
                    params double[] data){
                    P[0]=new Phalanx(mx,my,0);P[1]=new Phalanx(nx,ny,0);
                    Width=width;Back=back;Roll=roll;Mid=mid;
                    for(int j=0;j<5;j++){
                        int a=j*9;double z=data[a];
                        for(int k=0;k<4;k++){
                            int p=2+j*4+k;
                            P[p]=new Phalanx(data[a+1+2*k],data[a+2+2*k],z*(k==0?.53:k==1?.87:1));
                        }
                    }
                }
                internal Key Mirror(){
                    var x=(Key)MemberwiseClone();
                    x.P=(Phalanx[])P.Clone();
                    for(int j=0;j<P.Length;j++)x.P[j].X=-P[j].X;
                    x.Roll=-Roll;return x;
                }
            }
            internal static readonly Key Chin=new Key(-1.38,5.68,2.87,-4.63,11.28,2.66,.63,1,
                1.54, -2,6.7, -2.94,10.02, -3.04,13.76, -2.39,16.31,
                1.27, -5.38,12.22, -4.68,17.45, -2.43,19.05, .37,20.54,
                .10, -6.13,12.12, -4.93,18.18, -2.64,20.79, -.61,22.02,
                -.88, -5.16,11.22, -4.50,16.47, -3.28,18.54, -.86,20.30,
                -1.46, -4.40,10.91, -3.84,15.59, -2.6,17.38, -.58,18.68);
            // The palm settles across the forelock. The thumb tucks along
            // the index and the fingertips follow the curve of the crown.
            internal static readonly Key Stroke=new Key(1.17,5.66,2.92,3.89,11.11,3.10,.66,-.86,
               -1.41, 1.70,6.32, 2.48,9.81, 2.89,13.27, 2.55,15.93,
                1.22, 4.76,11.95, 4.46,16.99, 2.54,19.01, .33,20.39,
                 .17, 5.86,11.91, 4.96,17.74, 2.63,20.53, .29,22.06,
                -.77, 4.03,11.16, 3.33,15.72, 1.65,17.99, -.37,19.08,
               -1.46, 2.98,10.63, 2.44,14.05, 1.14,16.08, -.28,17.31);
            internal static readonly Key Rest=new Key(.52,5.6,2.98,2.55,10.05,2.90,.49,-.86,
                -.44, .03,5.7, .38,9.2, 1.23,12.08, 1.62,14.41,
                .84, 2.43,11.06, 2.66,15.97, 1.31,18.96, -.12,21.04,
                .49, 4.31,10.93, 3.77,16.32, 2.31,19.63, .67,22.15,
                -.84, 4.34,10.79, 3.67,15.76, 2.40,18.71, .85,20.87,
                -1.42, 3.57,10.36, 2.96,14.68, 1.61,16.96, .31,18.1).Mirror();
            internal static readonly Key Book=new Key(.6,6.3,3.84,1.21,10.10,4.18,1,.06,
                .10, -1.04,6.2, -3.04,9.08, -3.19,12.47, -3.52,14.99,
                .19, -1.17,11.71, -.70,15.88, -.84,18.69, -1.15,20.71,
                .14, .71,11.86, .82,16.64, .46,19.45, .01,21.19,
                .07, 2.74,11.09, 2.48,15.96, 2.26,17.74, 1.88,19.6,
                -.09, 4.52,10.50, 4.37,14.08, 4.36,15.8, 3.87,17.33);
            internal static readonly Key Type=new Key(.08,5.83,3.94,.38,9.35,4.34,1,-.12,
                .13, -2.1,6.73, -3.9,8.72, -4.34,11.7, -4.75,14.49,
                .29, -2.14,10.06, -1.2,15.14, -1.09,17.77, -.04,20.88,
                .64, -.24,10.95, .78,15.52, 1.34,17.74, 2,18.03,
                1.03, 1.79,10.28, 3.02,14, 3.46,15.59, 3.68,16.10,
                .87, 3.78,9.26, 5.09,12.69, 5.46,13.87, 5.46,14.13);
            internal static readonly Key Cup=new Key(1.78,5.14,3.75,1.19,9.28,4.35,0,.42,
                .72, 3.4,5.72, 5.41,9.02, 5.19,12.34, 5.48,14.26,
                1.11, 1.23,10.3, -.06,15.08, .44,17.47, 1.47,19.89,
                .38, -.42,11.11, -1.36,15.79, -.84,19.16, -.18,22.11,
                -.38, -1.95,10.06, -2.93,14.59, -2.12,18.52, -1.78,20.67,
                -.98, -2.46,9.34, -3.32,13.56, -2.68,16.38, -2.06,17.37);
            internal static readonly Key Wave=new Key(.15,5.30,4.55,-.66,9.76,5.04,0,0,
                1.2, 2.95,5.29, 5.21,9.03, 6.72,13.25, 8.53,14.91,
                .03, 1.49,11.45, 1.06,16.87, .73,19.89, -.02,22.77,
                .05, -.92,12.09, -2.94,17.42, -4.12,20.39, -5.09,22.43,
                -.1, -3.08,11.27, -5.57,15.26, -7.11,18.03, -8.30,19.76,
                -.25, -5.01,10.06, -7.62,12.64, -9.13,14.18, -10.13,15.08);
            internal static readonly Key Five=new Key(.43,5.66,4.10,.82,9.46,4.76,0,.06,
                1, 2.65,5.2, 5.89,8.2, 7.94,12.22, 10.13,13.47,
                .39, 3.33,11.27, 2.64,15.94, 2.39,18.76, 1.95,21.43,
                .1, 1.23,11.86, .76,17.74, .31,20.62, -.04,22.85,
                -.04, -.83,11.45, -1.24,16.96, -1.33,19.44, -1.51,21.44,
                -.27, -2.75,10.21, -2.87,14.71, -2.87,16.67, -2.78,18.26);
            // Relaxed three-quarter view on the way past the shoulder.
            // The thumb rides the radial edge. The index leads and the
            // little finger trails without folding across the ring finger.
            internal static readonly Key OpenCurl=new Key(.09,5.76,3.58,.17,10.46,3.92,.91,-.19,
                -.98, -1.76,5.86, -3.31,9.32, -4.13,12.14, -4.37,14.76,
                 .67, -2.32,11.36, -2.69,16.23, -2.17,19.12, -1.51,21.22,
                 .32, -.48,11.86, -.82,17.16, -.29,20.20, .42,22.16,
                -.14, 1.37,11.23, 1.10,15.95, 1.56,18.57, 2.20,20.23,
                -.66, 3.16,10.31, 2.97,14.24, 3.24,16.36, 3.88,17.98);
            // At the end of a high five the thumb folds in first, while
            // the other four fingers are still travelling as a loose fan.
            internal static readonly Key Release=new Key(-.56,5.78,3.43,-1.63,10.45,3.73,.27,.53,
                1.30, 1.75,5.84, 2.63,9.66, 2.58,12.52, 1.74,15.48,
                 .96, .42,11.54, .82,16.29, 1.25,19.16, 2.02,21.05,
                 .28, -1.28,11.92, -.92,17.05, -.52,20.01, .36,22.22,
                -.45, -2.98,11.37, -2.61,16.17, -1.94,18.75, -1.02,20.61,
               -1.23, -4.49,10.66, -4.42,14.77, -3.77,16.88, -2.98,18.43);
            internal static Key Get(Shape s){
                switch(s){
                    case Shape.Chin:return Chin;
                    case Shape.Stroke:return Stroke;
                    case Shape.Book:return Book;
                    case Shape.Type:return Type;
                    case Shape.Uncurl:return OpenCurl;
                    case Shape.Release:return Release;
                    case Shape.Wave:return Wave;
                    case Shape.Five:return Five;
                    case Shape.Cup:case Shape.Offer:return Cup;
                    default:return Rest;
                }
            }
        }
    }
}
