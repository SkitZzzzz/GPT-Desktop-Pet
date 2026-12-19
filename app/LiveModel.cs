using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Reflection;

namespace Frostwing
{
    // Reads the embedded Live2D model. This player supports our fixed v3
    // profile (nested bilinear warps, normal drawables, one mask, no glue).
    // It is deliberately not a general loader for arbitrary external files.
    internal sealed class LiveModel
    {
        static Stream Data(string id)
        {
            Stream data=Assembly.GetExecutingAssembly().GetManifestResourceStream(id);
            if (data==null) throw new InvalidDataException("Missing model component "+id);
            return data;
        }
        sealed class Sections
        {
            readonly byte[] file;
            readonly int[] offsets=new int[112];
            internal Sections()
            {
                using (Stream stream=Data("Frostwing.moc3"))
                using(var reader=new BinaryReader(stream)) file=reader.ReadBytes((int)stream.Length);
                if (Encoding.ASCII.GetString(file,0,4)!="MOC3" || file[4]!=3 || file[5]!=0)
                    throw new InvalidDataException("Unexpected Frostwing model version.");
                Buffer.BlockCopy(file,64,offsets,0,offsets.Length*4);
                if(file[offsets[1]+20]!=0 || I(0,3)!=0)
                    throw new InvalidDataException("Model contains unsupported features.");
            }
            internal float[] ArrayF(int section,int count,int index=0)
            {
                float[] a=new float[count];
                Buffer.BlockCopy(file,offsets[section]+4*index,a,0,4*count); return a;
            }
            internal ushort[] ArrayU(int section,int count,int index)
            {
                ushort[] a=new ushort[count];
                Buffer.BlockCopy(file,offsets[section]+2*index,a,0,2*count);return a;
            }
            internal string Name(int section,int i){return Encoding.ASCII.GetString(file,offsets[section]+64*i,64).TrimEnd('\0');}
            internal int I(int section,int i){return BitConverter.ToInt32(file,offsets[section]+4*i);}
            internal float F(int section,int i){return BitConverter.ToSingle(file,offsets[section]+4*i);}
        }
        internal sealed class Channel
        {
            internal float Min,Max,Value;
            internal void Set(double v) {Value=(float)Math.Min(Max,Math.Max(Min,v));}
        }
        sealed class Band
        {
            internal Channel Channel;
            internal float[] Keys;
            internal int Low;
            internal float Mix;
            internal void Select()
            {
                float t=Channel.Value; int i=0;
                while(i<Keys.Length-2 && t>=Keys[i+1]) i++;
                // Every parameter in this model is authored at three
                // decimals. Snap to a key within one unit of its precision,
                // before interpolating a child deformer on that grid.
                const float eps=.001f;
                Low=i;
                if(t<Keys[i]+eps)Mix=0;
                else if(t>Keys[i+1]-eps)Mix=1;
                else Mix=(t-Keys[i])/(Keys[i+1]-Keys[i]);
            }
        }
        sealed class Binding
        {
            internal Band[] Axes;
            internal int[] Offset;
            internal float[] Weights;
            internal int Count;
            internal void Select()
            {
                Count=1;Weights[0]=1;Offset[0]=0;
                int stride=1;
                foreach(Band b in Axes) {
                    int j=b.Low*stride;
                    float t=b.Mix;
                    for(int i=0;i<Count;i++) {
                        Offset[i]+=j;
                        if(t>=1) Offset[i]+=stride;
                        else if(t>0) {
                            Offset[i+Count]=Offset[i]+stride;
                            Weights[i+Count]=Weights[i]*t;
                            Weights[i]*=1-t;
                        }
                    }
                    if(t>0 && t<1) Count*=2;
                    stride*=b.Keys.Length;
                }
            }
        }
        internal sealed class Shape
        {
            internal string Id;
            internal float[] XY,UV;
            internal ushort[] Indices;
            internal int Texture,Mask=-1,Cols,Rows;
            internal bool IsMask;
            internal float Alpha;
            internal Shape Parent;
            internal int BindingIndex,KeyStart;
            internal bool Warp;
            // Boundary extension for nested warps. Interpolate from the
            // edge to an affine frame derived from all four corners.
            // Based on Mochi2D's MIT-licensed warp-map.ts, see docs/licenses/LICENSE-Mochi2D.txt.
            struct BandCell {
                internal int a,b;
                internal float t;
                internal BandCell(float u,int count) {
                    if(u<=0) { a=-1; b=0; t=.5f*(u+2); }
                    else if(u>=1) { a=count; b=count+1; t=.5f*(u-1); }
                    else { float x=u*count; a=Math.Min((int)x,count-1); b=a+1; t=x-a; }
                }
            }
            static float Coordinate(int i,int count) {
                return i<0?-2:i>count?3:(float)i/count;
            }
            readonly float[] basis=new float[6];
            void Affine(){
                int along=2*Cols,down=2*Rows*(Cols+1);
                for(int i=0;i<2;i++){
                    float a=XY[i],b=XY[along+i],c=XY[down+i],d=XY[along+down+i];
                    basis[i]=(a+b+c+d)*.25f-(d-a)*.5f;
                    basis[i+2]=((d-a)+(b-c))*.5f;
                    basis[i+4]=((d-a)-(b-c))*.5f;
                }
            }
            float Boundary(int x,int y,int k) {
                if((uint)x<=(uint)Cols && (uint)y<=(uint)Rows)return XY[2*(y*(Cols+1)+x)+k];
                return basis[k]+Coordinate(x,Cols)*basis[k+2]+Coordinate(y,Rows)*basis[k+4];
            }
            void Outside(float u,float v,float[] verts,int i) {
                if(u<=-2 || u>=3 || v<=-2 || v>=3) {
                    for(int k=0;k<2;k++)verts[i+k]=basis[k]+u*basis[k+2]+v*basis[k+4];
                    return;
                }
                BandCell col=new BandCell(u,Cols),row=new BandCell(v,Rows);
                float x=col.t,y=row.t;
                for(int k=0;k<2;k++){
                    float first=Boundary(col.b,row.a,k),second=Boundary(col.a,row.b,k);
                    if(x+y<=1){
                        float corner=Boundary(col.a,row.a,k);
                        verts[i+k]=corner+x*(first-corner)+y*(second-corner);
                    }else {
                        float corner=Boundary(col.b,row.b,k);
                        verts[i+k]=corner+(1-x)*(second-corner)+(1-y)*(first-corner);
                    }
                }
            }
            internal void Children(float[] verts)
            {
                int step=2*(Cols+1);
                float[] xy=XY;
                bool affine=false;
                for(int i=0;i<verts.Length;i+=2) {
                    if(verts[i]<0 || verts[i]>1 || verts[i+1]<0 || verts[i+1]>1) {
                        if(!affine){Affine();affine=true;}
                        Outside(verts[i],verts[i+1],verts,i);
                        continue;
                    }
                    float u=verts[i]*Cols,v=verts[i+1]*Rows;
                    int x=Math.Min(Cols-1,(int)u),y=Math.Min(Rows-1,(int)v);
                    u-=x; v-=y;
                    int n=y*step+2*x;
                    float a=(1-u)*(1-v),b=u*(1-v),c=(1-u)*v,d=u*v;
                    verts[i]=a*xy[n]+b*xy[n+2]+c*xy[n+step]+d*xy[n+step+2];
                    verts[i+1]=a*xy[n+1]+b*xy[n+3]+c*xy[n+step+1]+d*xy[n+step+3];
                }
            }
        }
        readonly Dictionary<string,Channel> byName=new Dictionary<string,Channel>();
        readonly Band[] bands;
        readonly Binding[] bindings;
        readonly Shape[] warps;
        internal readonly Shape[] Meshes;
        readonly float[] points;
        readonly int[] keys,warpKeys;
        readonly float[] alphas,warpAlphas;
        internal readonly bool HasTurn;
        internal double SpinDegrees {get {return HasTurn?byName["ParamSpin"].Value:0;}}
        internal double Orbit {get {return byName["ParamOrbit"].Value;}}
        internal double Get(string id){return byName[id].Value;}
        internal double Profile {get {return Math.Abs(byName["ParamProfile"].Value);}}
        internal LiveModel()
        {
            var r=new Sections();
            points=r.ArrayF(71,r.I(0,10));
            alphas=r.ArrayF(68,r.I(0,9));keys=new int[alphas.Length];
            warpAlphas=r.ArrayF(59,r.I(0,7));warpKeys=new int[warpAlphas.Length];
            for(int i=0;i<keys.Length;i++) keys[i]=r.I(70,i);
            for(int i=0;i<warpKeys.Length;i++) warpKeys[i]=r.I(60,i);
            bands=new Band[r.I(0,13)];
            for(int i=0;i<r.I(0,5);i++) {
                var c=new Channel{Min=r.F(52,i),Max=r.F(51,i),Value=r.F(53,i)};
                byName.Add(r.Name(50,i),c);
                for(int j=0;j<r.I(57,i);j++) {
                    int k=r.I(56,i)+j;
                    bands[k]=new Band{Channel=c,Keys=r.ArrayF(77,r.I(76,k),r.I(75,k))};
                }
            }
            HasTurn=byName.ContainsKey("ParamSpin");
            bindings=new Binding[r.I(0,12)];
            for(int i=0;i<bindings.Length;i++){
                int len=r.I(74,i);
                var b=bindings[i]=new Binding{Axes=new Band[len],Offset=new int[1<<len],Weights=new float[1<<len]};
                for(int j=0;j<len;j++) b.Axes[j]=bands[r.I(72,r.I(73,i)+j)];
            }
            warps=new Shape[r.I(0,2)];
            for(int i=0;i<warps.Length;i++){
                int parent=r.I(16,i);
                warps[i]=new Shape{Id=r.Name(11,i),Warp=true,BindingIndex=r.I(19,i),KeyStart=r.I(20,i),
                  Parent=parent<0?null:warps[parent],XY=new float[2*r.I(22,i)],Rows=r.I(23,i),Cols=r.I(24,i)};
            }
            Meshes=new Shape[r.I(0,4)];
            for(int i=0;i<Meshes.Length;i++){
                int n=2*r.I(43,i),parent=r.I(40,i);
                var s=Meshes[i]=new Shape{Id=r.Name(33,i),BindingIndex=r.I(34,i),KeyStart=r.I(35,i),Texture=r.I(41,i),
                     Parent=parent<0?null:warps[parent],XY=new float[n],UV=r.ArrayF(78,n,r.I(44,i)),Indices=r.ArrayU(79,r.I(46,i),r.I(45,i))};
                if(r.I(48,i)>0){s.Mask=r.I(80,r.I(47,i));Meshes[s.Mask].IsMask=true;}


            }
        }
        internal bool Uses(Shape shape,string id)
        {
            Channel c=byName[id];
            for(Shape p=shape;p!=null;p=p.Parent)
                foreach(var axis in bindings[p.BindingIndex].Axes)
                    if(axis.Channel==c)return true;
            return false;
        }
        internal void Set(string id,double x){byName[id].Set(x);}
        internal void Mix(string id,double x,double weight)
        {
            Channel c=byName[id];
            c.Set(c.Value+(x-c.Value)*weight);
        }
        void Evaluate(Shape s)
        {
            Binding b=bindings[s.BindingIndex];
            int start=s.KeyStart;
            float parent=s.Parent==null?1:s.Parent.Alpha;
            if(parent<=0){s.Alpha=0;return;}
            float[] opacity=s.Warp?warpAlphas:alphas;
            int[] table=s.Warp?warpKeys:keys;
            float alpha=0;
            for(int i=0;i<b.Count;i++) alpha+=b.Weights[i]*opacity[start+b.Offset[i]];
            s.Alpha=alpha*parent;
            if (s.Alpha<=.0001) return;
            float[] a=s.XY;
            for(int i=0;i<b.Count;i++) {
                int p=table[start+b.Offset[i]];
                float w=b.Weights[i];
                if (i==0) for(int j=0;j<a.Length;j++) a[j]=w*points[p+j];
                else for(int j=0;j<a.Length;j++) a[j]+=w*points[p+j];
            }
            if(s.Parent!=null)s.Parent.Children(a);
        }
        internal void Update()
        {
            foreach(var b in bands)b.Select();
            foreach(var b in bindings)b.Select();
            foreach(var s in warps)Evaluate(s);
            foreach(var s in Meshes)Evaluate(s);
        }
    }
}
