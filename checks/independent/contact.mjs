/* Small software renderer for QA only. Inputs are exported texture data and
   evaluated render order, vertices, opacity, masks and UVs from Mochi2D. */
import pngjs from "pngjs";
import {writeFileSync} from "node:fs";

export function render(model,inst,textures,path,options={}) {
 const {parameters:p, meshes:m, canvas:c}=model;
 const side=options.side??352, N=side*2, cols=options.cols??3,rows=options.rows??2;
 const out=new pngjs.PNG({width:side*cols,height:side*rows});
 const poses=options.poses??[
   {ParamAngleX:-30,ParamEyeBallX:-1,ParamHairFront:.5},
   {},
   {ParamAngleX:30,ParamEyeBallX:1,ParamHairFront:-.5},
   {ParamEyeLOpen:0,ParamEyeROpen:0,ParamEyeSmile:1,ParamMouthOpenY:.6,ParamMouthForm:1,ParamAngleY:-15},
   {ParamEyeROpen:0,ParamEyeSmile:1,ParamMouthOpenY:1,ParamMouthForm:1,ParamAngleZ:12,ParamAngleX:-10,ParamEyeBallX:-.65,ParamEyeBallY:.35},
   {ParamEyeBallY:1,ParamEyeBallX:.55,ParamAngleX:15,ParamAngleY:25,ParamWings:1,ParamSkirt:.8,ParamHairBack:.8},
 ];
 const scale=.93*N/Math.max(c.width,c.height);
 const mulX=c.pixelsPerUnit*scale, mulY=mulX*((c.flags&1)?1:-1);
 const ox=N/2+scale*(c.originX-c.width/2),oy=N/2+scale*(c.originY-c.height/2);
 for(let pose=0;pose<poses.length;pose++){
   for(const [i,id] of p.ids.entries())inst.setParameter(i,poses[pose][id]??p.defaults[i]);
   inst.evaluate();
   const pix=new Uint8ClampedArray(N*N*3), bg=options.background??(pose%2?[53,48,78]:[39,34,62]);
   for(let k=0;k<N*N;k++)pix.set(bg,k*3);
   const masks=new Map(),maskUsers=new Set(m.masks.flatMap(x=>[...x]));
   const order=m.ids.map((id,i)=>i).sort((a,b)=>inst.drawableRenderOrder[a]-inst.drawableRenderOrder[b]);
   const done=new Int32Array(N*N).fill(-1);
   let visiblePixels=0;
   for(const j of order) {
     const opacity=inst.drawableOpacity[j];
     if(!inst.drawableVisible[j]||opacity<.00001)continue;
     const tex=textures[m.texture[j]], tri=m.triangles[j], uv=m.uvs[j], verts=inst.drawableVertices[j], clip=m.masks[j];
     const x=[],y=[],u=[],v=[];
     const mask=maskUsers.has(j)?new Uint8ClampedArray(N*N):null;
     if(mask)masks.set(j,mask);
     for(let k=0;k<verts.length;k+=2){
       x.push(ox+mulX*verts[k]); y.push(oy+mulY*verts[k+1]);
       u.push(uv[k]*tex.width); v.push(uv[k+1]*tex.height);
     }
     for(let k=0;k<tri.length;k+=3){
       let a=tri[k],b=tri[k+1],d=tri[k+2];
       let dx=x[b]-x[a],dy=y[b]-y[a],ex=x[d]-x[a],ey=y[d]-y[a];
       let area=dx*ey-dy*ex;
       if(Math.abs(area)<1e-8||(area<0&&!(m.flags[j]&4)))continue;
       let loX=Math.max(0,Math.floor(Math.min(x[a],x[b],x[d]))),hiX=Math.min(N-1,Math.ceil(Math.max(x[a],x[b],x[d])));
       let loY=Math.max(0,Math.floor(Math.min(y[a],y[b],y[d]))),hiY=Math.min(N-1,Math.ceil(Math.max(y[a],y[b],y[d])));
       for(let py=loY;py<=hiY;py++)for(let px=loX;px<=hiX;px++){
         const ix=py*N+px,rx=px+.5-x[a],ry=py+.5-y[a];
         if(done[ix]===j)continue;
         const s=(rx*ey-ry*ex)/area,t=(dx*ry-dy*rx)/area,w=1-s-t;
         if(s<-.000001||t<-.000001||w<-.000001)continue;
         done[ix]=j;
         const tx=Math.floor(w*u[a]+s*u[b]+t*u[d]),ty=Math.floor(w*v[a]+s*v[b]+t*v[d]);
         if(tx<0||tx>=tex.width||ty<0||ty>=tex.height)continue;
         let address=4*(tx+ty*tex.width);
         let alpha=opacity*tex.data[address+3]/255;
         if(mask)mask[ix]=alpha*255;
         if(clip.length){
           let visible=0;
           for(const source of clip)visible=Math.max(visible,masks.get(source)?.[ix]??0);
           alpha*=((m.flags[j]&8)?255-visible:visible)/255;
         }
         if(alpha<=.00001)continue;
         visiblePixels++;
         for(let channel=0;channel<3;channel++){
            let index=ix*3+channel;
            pix[index]+=alpha*(tex.data[address+channel]-pix[index]);
         }
       }
     }
   }
   if(visiblePixels<N*N*.01)throw Error("Unexpectedly little rendered area on pose "+pose);
   let sx=pose%cols*side,sy=Math.floor(pose/cols)*side;
   for(let y=0;y<side;y++)for(let x=0;x<side;x++){
     const at=((sy+y)*out.width+sx+x)*4,first=(2*y*N+2*x)*3;
     for(let channel=0;channel<3;channel++){
       let addr=first+channel;
       out.data[at+channel]=(pix[addr]+pix[addr+3]+pix[addr+3*N]+pix[addr+3*N+3]+2)>>2;
     }
     out.data[at+3]=255;
   }
 }
 if(path)writeFileSync(path,pngjs.PNG.sync.write(out));
 return out;
}
