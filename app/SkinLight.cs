using System;

namespace Frostwing
{
    // Shared material for the exposed shoulder, arm and hands. The front
    // dress and profile arms have different baked light directions. Resolve
    // them into the portrait palette once, before filtering the textures.
    static class SkinLight
    {
        static readonly int[] keys={0,51,104,144,171,190,204,218,231,242,255};
        static readonly uint[] shades={
            0x20172b,0x543c53,0x805065,0xb27583,0xd69da7,0xefc3c7,
            0xf8d6d6,0xfce0df,0xfee7e5,0xffecea,0xfff4f1};
        static readonly uint[] ramp=Build();
        internal static uint PalmTone(int light){return ramp[Math.Min(255,Math.Max(0,light))];}
        static uint BuildColor(double r,double g,double b){
            return ((uint)(r+.5)<<16)|((uint)(g+.5)<<8)|(uint)(b+.5);
        }
        static uint Between(uint a,uint b,double t){
            double p=1-t;
            return BuildColor((a>>16)*p+(b>>16)*t,((a>>8)&255)*p+((b>>8)&255)*t,
                              (a&255)*p+(b&255)*t);
        }
        static uint[] Build(){
            var map=new uint[256];
            for(int i=1;i<keys.Length;i++)
                for(int n=keys[i-1];n<=keys[i];n++)
                    map[n]=Between(shades[i-1],shades[i],(n-keys[i-1])/(double)(keys[i]-keys[i-1]));
            return map;
        }
        static double Rise(double t,double start,double end){
            double u=Math.Max(0,Math.Min(1,(t-start)/(end-start)));
            return u*u*(3-2*u);
        }
        enum Surface { Bodice, Upper, Arm, Profile }
        static uint Light(uint texel,Surface part,double u,double v){
            int a=(int)(texel>>24);
            if(a<=4)return texel;
            int r=(int)(texel>>16)&255,g=(int)(texel>>8)&255,b=(int)texel&255;
            if(a!=255){
                r=Math.Min(255,(r*255+a/2)/a);g=Math.Min(255,(g*255+a/2)/a);
                b=Math.Min(255,(b*255+a/2)/a);
            }
            int l=(2*r+5*g+b+4)/8;
            uint value=ramp[l];
            double weight=1;
            if(part==Surface.Bodice){
                // Only the two bare crescents next to the halter. Taper at
                // the armpit and keep lace, hair, face and neckline intact.
                if(v<.2 || v>.433 || u>.348 && u<.655 || r<=b || r-g<3)return texel;
                double y=Rise(v,.206,.239)*(1-Rise(v,.375,.433));
                double neck=Rise(.391-Math.Abs(u-.5),0,.15);
                double baseLight=243-9*Rise(v,.317,.395)-neck*(6+10*(1-Rise(v,.246,.336)));
                value=ramp[(int)baseLight];
                weight=y*Rise(r-g,2,10)*Rise(r-b,0,7)*Rise(l,76,124);
            }else if(part==Surface.Upper){
                if(r<=b || r-g<3)return texel;
                double soft=Rise(l,180,231)*Rise(v,.243,.42);
                value=ramp[Math.Max(0,l-(int)(5*soft))];
                weight=Rise(r-g,3,11)*Rise(r-b,0,9);
            }else if(part==Surface.Arm){
                // Keep the slight reflected pink at the cuff, but avoid a
                // red cap at the point where the forearm leaves the sleeve.
                double reflected=9*Rise(l,151,188)*(1-Rise(l,205,232))*(1-Rise(v,.34,.65));
                value=ramp[Math.Min(255,l+(int)reflected)];
            }
            uint rgb=weight>=1?value:Between((uint)(r<<16|g<<8|b),value,weight);
            if(a<255)rgb=BuildColor((rgb>>16)*(a/255d),((rgb>>8)&255)*(a/255d),(rgb&255)*(a/255d));
            return ((uint)a<<24)|rgb;
        }
        internal static void Apply(LiveModel model,int page,uint[] texels,int size){
            // Mirrored limbs and all spin layers share these UV islands.
            // Visit exactly one representative per island, including seams.
            foreach(var shape in model.Meshes){
                if(shape.Texture!=page)continue;
                Surface material;
                switch(shape.Id){
                    case "ArtMeshBodiceGround":material=Surface.Bodice;break;
                    case "ArtMeshShoulderBaseL":material=Surface.Upper;break;
                    case "ArtMeshRadiusFrontL":material=Surface.Arm;break;
                    case "ArtMeshFingersFrontL":material=Surface.Profile;break;
                    default:continue;
                }
                float[] uv=shape.UV;
                double x0=size,x1=0,y0=size,y1=0;
                for(int i=0;i<uv.Length;i+=2){
                    double x=size*uv[i],y=size*uv[i+1];
                    x0=Math.Min(x0,x);x1=Math.Max(x1,x);
                    y0=Math.Min(y0,y);y1=Math.Max(y1,y);
                }
                if(x1-x0<1 || y1-y0<1)continue;
                int left=Math.Max(0,(int)Math.Floor(x0)),top=Math.Max(0,(int)Math.Floor(y0));
                int right=Math.Min(size,(int)Math.Ceiling(x1)),bottom=Math.Min(size,(int)Math.Ceiling(y1));
                if(material==Surface.Profile){
                    WorkPose.TurnHand(texels,size,left,top,right-left,bottom-top);
                    continue;
                }
                for(int y=top;y<bottom;y++)for(int x=left;x<right;x++){
                    int p=y*size+x;
                    texels[p]=Light(texels[p],material,(x+.5-x0)/(x1-x0),(y+.5-y0)/(y1-y0));
                }
            }
        }
    }
}
