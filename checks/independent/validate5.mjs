/*
 Independent read and evaluation check for Frostwing. Node 20+.
 Uses Mochi2D v0.24.1, commit c9076b1e1454332750061774a80dccf999231264,
 https://github.com/waifucave/Mochi2D, MIT.
 In an isolated dev folder install esbuild@0.28.2, pngjs@7 and fflate@0.8.3.
 Bundle with esbuild Mochi2D/src/lib/node.ts --bundle --format=esm --target=node20 --platform=node --external:playwright --outfile=mochi.mjs
 Then run node validate5.mjs path/to/Frostwing.model3.json [--render].
 This checks the exported data through a separate open source reader.
 It does not link to Cubism Core or use a native editor.
*/
import { readFileSync, writeFileSync } from "node:fs";
import { dirname, resolve, relative } from "node:path";
import { fileURLToPath } from "node:url";
import { strict as assert } from "node:assert";
import { loadModelFromDisk, validateMoc, ModelInstance } from "./mochi.mjs";
import pngjs from "pngjs";

const here = dirname(fileURLToPath(import.meta.url));
const modelFile = resolve(process.argv[2] ?? resolve(here, "../../Frostwing/Frostwing.model3.json"));
const dir = dirname(modelFile);
function resource(name) {
    assert.equal(typeof name, "string");
    const p = resolve(dir, name);
    assert(!relative(dir, p).startsWith(".."), "resource path escapes the model package");
    return readFileSync(p);
}
const settings = JSON.parse(readFileSync(modelFile, "utf8").replace(/^\uFEFF/, ""));
assert.equal(settings.Version, 3, "Expected model3 settings");
const refs = settings.FileReferences;
const binary = resource(refs.Moc);
const check = validateMoc(binary, {level:"strict"});
if(check.diagnostics.length) console.log("Mochi2D diagnostics:", check.diagnostics.slice(0,40));
assert(check.valid, "MOC3 strict validation");
console.log("Mochi2D strict pass. MOC3 version "+check.version+", "+binary.length+" bytes, "+check.diagnostics.length+" diagnostics.");
const textures = refs.Textures.map(f => {
    const texture = pngjs.PNG.sync.read(resource(f), {checkCRC:true});
    assert(texture.width>0 && texture.height>0);
    console.log("Texture",f,texture.width,texture.height);
    return texture;
});
assert(textures.length>0);
const motions = Object.values(refs.Motions??{}).flat();
const extras = [refs.Physics, refs.DisplayInfo, refs.Pose, refs.UserData,
    ...(refs.Expressions??[]).map(e=>e.File), ...motions.map(m=>m.File)].filter(Boolean);
for(const f of extras) JSON.parse(resource(f).toString("utf8").replace(/^\uFEFF/,""));
const bundle = await loadModelFromDisk(modelFile, {animation:{random:()=>.65}});
const model = bundle.model;
const {parameters:p, meshes:m, canvas:c} = model;
if(model.loadWarnings.length||bundle.warnings?.length) console.log("Warnings",model.loadWarnings,bundle.warnings);
assert(p.ids.length>=2 && m.ids.length>=2);
for(const g of settings.Groups??[]) if(g.Target==="Parameter") for(const id of g.Ids) assert(p.ids.includes(id),g.Name+" references unknown parameter "+id);
for(const h of settings.HitAreas??[]) assert(m.ids.includes(h.Id),"unknown hit area "+h.Id);
assert(new Set(p.ids).size===p.ids.length,"duplicate parameter");
assert(new Set(m.ids).size===m.ids.length,"duplicate ArtMesh");
for(const idx of m.texture) assert(idx>=0 && idx<textures.length, "texture index outside package");
for(const [j,uv] of m.uvs.entries()) {
   assert(uv.every(v=>v>=-.00001&&v<=1.00001), "UV outside texture: "+m.ids[j]);
   assert(m.triangles[j].length>=3&&m.triangles[j].length%3===0,"bad index count: "+m.ids[j]);
}
const sum = a=>a.reduce((s,v)=>s+v,0);
const nVerts=sum(m.vertexCount);
const nTri=sum(m.triangles.map(t=>t.length))/3;
console.log(m.ids.length,"ArtMeshes,",model.parts.ids.length,"parts,",model.deformers.ids.length,"deformers,",nVerts,"vertices,",nTri,"triangles,",p.ids.length,"parameters.");
const inst=new ModelInstance(model,{kernels:"js"});
function enforce() {
  assert(inst.drawableVisible.some(v=>v!==0),"blank frame");
  assert(inst.drawableOpacity.every(v=>v>=0&&v<=1.00001),"opacity out of range");
  for(const a of inst.drawableVertices) assert(a.every(Number.isFinite),"non-finite vertex position");
}
const limits = {minX:Infinity,minY:Infinity,maxX:-Infinity,maxY:-Infinity};
for(const v of inst.drawableVertices) for(let j=0;j<v.length;j+=2) {
    let x=c.originX+v[j]*c.pixelsPerUnit;
    let y=c.originY+((c.flags&1)?1:-1)*v[j+1]*c.pixelsPerUnit;
    limits.minX=Math.min(x,limits.minX);limits.minY=Math.min(y,limits.minY);
    limits.maxX=Math.max(x,limits.maxX);limits.maxY=Math.max(y,limits.maxY);
}
console.log("Canvas",c.width,c.height,"neutral mesh bounds (pixels)",Object.values(limits).map(Math.round));
assert(limits.minX<c.width&&limits.maxX>0&&limits.minY<c.height&&limits.maxY>0,"model outside canvas");
enforce();
const rows=[];
for(const [i,id] of p.ids.entries()) {
  const special=id==="ParamEyeSmile"?{ParamEyeLOpen:0,ParamEyeROpen:0}:id==="ParamMouthForm"?{ParamMouthOpenY:1}:{};
  if(["ParamSpin","ParamPivot","ParamProfile"].includes(id)) {
    special.ParamOrbit=1;
    special.ParamSpin=id==="ParamPivot"?145:35;
  }
  if(["ParamStride","ParamBackStride","ParamFrontLift","ParamBackLift","ParamHem","ParamProfile"].includes(id))
      Object.assign(special,{ParamSpin:90,ParamPivot:1,ParamProfile:1,ParamHem:1});
  for(const [j,param] of p.ids.entries())inst.setParameter(j,special[param]??p.defaults[j]);
  inst.evaluate();
  const v0=inst.drawableVertices.map(v=>v.slice());
  const a0=inst.drawableOpacity.slice();
  const z0=inst.drawableRenderOrder.slice();
  const changed=new Set();
  let peak=0,alpha=0;
  for(const q of [0,.21,.47,.73,1]) {
      inst.setParameter(i,p.min[i]+q*(p.max[i]-p.min[i]));
      inst.evaluate();enforce();
      for(let j=0;j<m.ids.length;j++){
          const vv=inst.drawableVertices[j], a=Math.abs(inst.drawableOpacity[j]-a0[j]);
          let d=0;
          for(let k=0;k<vv.length;k++) d=Math.max(d,Math.abs(vv[k]-v0[j][k]));
          d*=c.pixelsPerUnit;
          if(d>.001 || a>.0001 || inst.drawableRenderOrder[j]!==z0[j]) changed.add(m.ids[j]);
          peak=Math.max(peak,d);alpha=Math.max(alpha,a);
      }
  }
  inst.setParameter(i,p.defaults[i]);inst.evaluate();
  rows.push({id,min:p.min[i],default:p.defaults[i],max:p.max[i],changed:[...changed],maxShift:peak,maxOpacityDelta:alpha});
  console.log(id.padEnd(25),String(changed.size).padStart(3),"mesh changes",peak.toFixed(2).padStart(7),"px peak",alpha.toFixed(3),"opacity");
}
const missing=rows.filter(x=>!x.changed.length).map(x=>x.id);
if(missing.length)console.log("Parameters without isolated visible effect:",missing.join(", "));
assert(rows.some(x=>x.maxShift>1),"no measurable vertex movement");
const heading=rows.find(r=>r.id==="ParamSpin");
for(const id of ["Head","Forelock","IrisR","ShoulderTurnL","Bodice","FrontPleat","SilkBinding","BeltFlowerR","NearStepL","ForwardShoe","MantleWingL","LowerTailR"])
   assert(heading.changed.includes("ArtMesh"+id),"Turn axis did not move "+id);
for(const name of ["ParamFaceYaw","ParamFacing","ParamTwist"])
   assert(!p.ids.includes(name),"secondary rotation in exported model");
const compare=new ModelInstance(model,{kernels:"auto",incremental:false});
let worst=0;
for(let frame=0;frame<181;frame++){
  for(let i=0;i<p.ids.length;i++){
    let value=p.min[i]+(.5+.5*Math.sin(frame*.035*(1+i*.19)+.6*i))*(p.max[i]-p.min[i]);
    inst.setParameter(i,value);compare.setParameter(i,value);
  }
  inst.evaluate();compare.evaluate();enforce();
  for(let j=0;j<m.ids.length;j++) {
    const x=inst.drawableVertices[j],y=compare.drawableVertices[j];
    worst=Math.max(worst,Math.abs(inst.drawableOpacity[j]-compare.drawableOpacity[j]));
    for(let k=0;k<x.length;k++)worst=Math.max(worst,Math.abs(x[k]-y[k]));
  }
}
assert(worst<.00003,"evaluator disagreement");
console.log("181 simultaneous poses, incremental JS vs full "+compare.backend+" max delta",worst);
for(const [group,entries] of Object.entries(refs.Motions??{})) for(const [i,entry] of entries.entries()) {
  // Inspect authored turn channels independently of Mochi2D's built-in
  // head sine wave. The general playback test below also runs with it on.
  const actor=await loadModelFromDisk(modelFile,{animation:{random:()=>.65,...(group==="Turnaround"?{breath:[]}: {})}});
  const playing=await actor.startMotion(group,i);
  assert(playing,"Motion rejected: "+entry.File);
  let event={},last=null;
  const norm=x=>x>180?x-360:x;
  const frames=Math.round(60*JSON.parse(resource(entry.File).toString("utf8")).Meta.Duration);
  for(let n=0;n<Math.max(150,frames+5);n++){
      actor.update(1/60);
      if(group==="Turnaround" && n<frames-1){
        const d=i?-1:1, get=x=>actor.getParameter("Param"+x);
        const body=norm(get("Spin"))*d;
        assert(Math.abs(get("AngleX"))<.001, "secondary head yaw during turn");
        assert(Math.abs(get("Pivot")-Math.sin(get("Spin")*Math.PI/180))<.002, "pivot out of sync");
        assert(get("Orbit")>.99 && get("EyeLOpen")>.9 && get("EyeROpen")>.9,"no sleepy or blank turn");
        const on=actor.instance.drawableOpacity;
        const pupil=Math.max(on[m.ids.indexOf("ArtMeshIrisL")],on[m.ids.indexOf("ArtMeshIrisR")]);
        assert(pupil>.95,"iris disappeared");
        if(get("EyeBallX")*d<-.8)event.sight??=n+1;
        if(body<89)event.body??=n+1;
        if(last) {
           assert(Math.abs(body-last.body)<5.55 && body<=last.body+.003, "body discontinuity");
        }
        last={body};
      }
  }
  if(group==="Turnaround") {
     const clock=await loadModelFromDisk(modelFile,{animation:{random:()=>.65}});
     await clock.startMotion(group,i);
     let prior=90;
     for(let step=1;step<frames*2;step++){
        clock.update(1/120);
        const now=norm(clock.getParameter("ParamSpin"))*(i?-1:1);
        assert(now<=prior+.001 && prior-now<2.6,"wrap discontinuity at "+step);
        // update #1 samples t=0, so #100 samples t=.825.
        if(step===100)assert(Math.abs(now)<.025,"midpoint should still face front");
        prior=now;
     }
     assert(prior<-89.99,"turn did not finish at 120Hz");
     console.log("Turn gaze and whole-body frames",event.sight,event.body);
     assert(event.sight+2<event.body && last.body<-89.99,"turn sequence");
  }
  console.log("Motion played",entry.File);
}
if(p.ids.includes("ParamSpin")){
  const {checkSpin}=await import("./spin5.mjs");
  await checkSpin(modelFile,model,here,process.argv.includes("--render")?textures:null);
}
writeFileSync(resolve(here,"report5.json"),JSON.stringify({name:refs.Moc,check,limits,rows,nVerts,nTri,meshIDs:m.ids,worst},null,2));
if(process.argv.includes("--render")){
  const {render}=await import("./contact.mjs");
  render(model,inst,textures,resolve(here,"poses5.png"));
}
console.log("Validation finished.");
