import {loadModelFromDisk, ModelInstance} from "./mochi.mjs";
import {strict as assert} from "node:assert";
import {writeFileSync} from "node:fs";
import {resolve} from "node:path";
import {render} from "./contact.mjs";
export async function checkSpin(modelFile,model,here,textures) {
  const turns=model.meshes.ids.map((x,i)=>[x,i]).filter(([x])=>/^ArtMesh(Body|Shoulders|.*SBody|.*Train|.*Over|.*Wing|.*Step|Head|Plait|Hinter)/.test(x)).map(([,i])=>i);
  console.log("Turn layers",turns.length);
  const results=[];
  const runtime=await loadModelFromDisk(modelFile,{animation:{random:()=>.5}});
  for(const fps of [60,60,30,120]){
    const playback=await runtime.startMotion("Spin",0);
    assert(playback,"spin did not start");
    const angles=[],steps=[],coverage=[],poses=[];
    const inst=runtime.instance;
    let middle=0,frames=0;
    for(let frame=0;frame<fps*2.95;frame++) {
        runtime.update(1/fps);
        const angle=runtime.getParameter("ParamSpin");
        const framePose=Object.fromEntries(model.parameters.ids.map(id=>[id,runtime.getParameter(id)]));
        if(framePose.ParamOrbit>.99){
          assert(framePose.ParamEyeLOpen>.91 && framePose.ParamEyeROpen>.91,"timed blink in spin");
          poses.push(framePose);
        }
        assert(angle>=0&&angle<=360);
        const last=angles.at(-1);
        if(last!==undefined) steps.push((angle-last+540)%360-180);
        angles.push(angle);
        if(angle>.25&&angle<359.75) {
          const opacity=turns.map(i=>inst.drawableOpacity[i]).filter(a=>a>.00001);
          middle+=opacity.length>=2?1:0;
          assert(opacity.length>0,"No visible layers at angle "+angle);
          coverage.push(1-opacity.reduce((v,x)=>v*(1-x),1));
          frames++;
        }
    }
    const moved=steps.filter(d=>Math.abs(d)>.0001);
    const pause=steps.filter((d,i)=>angles[i]>.25&&angles[i]<359.75&&Math.abs(d)<.0001);
    const data={fps,movingSteps:moved.length,overlap:middle,samples:frames,arc:moved.reduce((a,v)=>a+v,0),minimum:Math.min(...moved),maximum:Math.max(...moved),holds:pause.length,minimumOpaqueOverlap:Math.min(...coverage),last:angles.at(-1)};
    assert(poses.length>fps*1.35);
    results.push({data,angles,poses});
    console.log("Spin "+fps+" Hz, "+moved.length+" angle changes, "+data.arc.toFixed(3)+" degrees total. Min/max "+data.minimum.toFixed(2)+"/"+data.maximum.toFixed(2)+" degrees, "+pause.length+" holds and "+middle+" blended samples. Min composite overlap opacity "+data.minimumOpaqueOverlap.toFixed(3)+", ends at "+data.last);
    assert.equal(pause.length,0,"unexpected hold in turn");
    assert(data.minimum>0 && Math.abs(data.arc-360)<.001,"unexpected spin direction or length");
  }
  writeFileSync(resolve(here,"spin5.json"),JSON.stringify(results,null,2));
  if(textures) {
    const inst=new ModelInstance(model,{kernels:"js"});
    const options={side:228,cols:5,rows:4};
    const samples=results[0].poses;
    const sample=(angle)=>samples.reduce((x,y)=>Math.abs(x.ParamSpin-angle)<Math.abs(y.ParamSpin-angle)?x:y);
    options.poses=[0,1,5,10,15,30,35,40,45,50,85,90,95,135,180,225,270,315,355,359].map(sample);
    render(model,inst,textures,resolve(here,"spin5.png"),options);
    const angles=samples.map(p=>p.ParamSpin);
    const delta=[];
    let previous=null;
    for(const [index,a] of angles.entries()){
        const {data}=render(model,inst,textures,null,{side:116,background:[34,31,54],cols:1,rows:1,poses:[samples[index]]});
        if(previous){
          let d=0;
          for(let p=0;p<data.length;p++)d+=Math.abs(data[p]-previous[p]);
          delta.push(d/(116*116*3));
        }
        previous=data;
    }
    const sorted=delta.slice().sort((a,b)=>a-b),peak=sorted.at(-1),worst=delta.indexOf(peak)+1;
    console.log("60Hz software frames:",angles.length,"unique consecutive frames:",1+delta.filter(d=>d>.01).length,
        "RGB delta min/median/max",sorted[0].toFixed(2),sorted[sorted.length>>1].toFixed(2),peak.toFixed(2),
        "largest at",angles[worst].toFixed(2),"degrees");
    writeFileSync(resolve(here,"visual-deltas5.json"),JSON.stringify({angles,delta},null,2));
  }
}
