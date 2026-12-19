/*
 Print a compact cross-runtime check of each active mesh. Coordinates in
 the texture artist's source canvas, +x right and +y down. Use with
 node reference5.mjs [model3.json] > cross-runtime.tsv
*/
import {dirname,resolve} from "node:path";
import {fileURLToPath} from "node:url";
import {loadModelFromDisk,ModelInstance} from "./mochi.mjs";
const root=dirname(fileURLToPath(import.meta.url));
const {model}=await loadModelFromDisk(process.argv[2]??resolve(root,"../../Frostwing/Frostwing.model3.json"));
const {parameters:p,meshes:m,canvas:c}=model;
const inst=new ModelInstance(model);
const tests=[{}, {ParamAngleX:-23.1,ParamAngleY:15.3,ParamAngleZ:7.6,ParamEyeBallX:-.8,ParamEyeBallY:.6,ParamEyeLOpen:.45,ParamEyeROpen:.85,ParamBreath:.67,ParamSleeves:-.8,ParamSkirt:.86},
{ParamAngleX:25.5,ParamAngleY:-13,ParamAngleZ:-8.2,ParamMouthOpenY:.77,ParamMouthForm:1,ParamEyeROpen:0,ParamEyeSmile:1,ParamBreath:.32,ParamHairBack:.54,ParamWings:.65},
{ParamHem:1,ParamTravel:.97,ParamRise:.67,ParamStride:-.34,ParamBackStride:.44,ParamFrontLift:.82,ParamArmR:.43,ParamArmL:-.62,ParamSleeves:.51,ParamSkirt:-.64,ParamTail:.64,ParamTailCurl:-.26,ParamBalance:.17},
{ParamHem:.72,ParamTravel:-.84,ParamRise:-.28,ParamStride:.65,ParamBackStride:-.77,ParamBackLift:.34,ParamArmR:-.55,ParamArmL:.66,ParamSleeves:-.31,ParamSkirt:-.48,ParamBalance:-.36},
{ParamProfile:1,ParamStride:-.73,ParamBackStride:.62,ParamFrontLift:.41,ParamArmL:.44,ParamArmR:-.32,ParamHairBack:-.27,ParamNod:.33,ParamTail:.5,ParamTailCurl:-.12,ParamHem:1,ParamSkirt:.7,ParamSleeves:-.68,ParamAngleZ:1.3,ParamEyeLOpen:.69,ParamRise:.42},
{ParamProfile:-1,ParamStride:.45,ParamBackStride:-.44,ParamBackLift:.71,ParamArmL:-.66,ParamArmR:.76,ParamTail:.77,ParamTailCurl:.33,ParamWings:.28,ParamHem:1,ParamEyeROpen:.52,ParamBalance:.32,ParamRise:-.215},
{ParamSpin:32.8,ParamPivot:.56},{ParamSpin:271.7,ParamProfile:-.83,ParamPivot:-1},
{ParamSpin:5.2},{ParamSpin:87.6,ParamPivot:0},{ParamSpin:164.2,ParamPivot:0},{ParamSpin:229.4,ParamPivot:0},{ParamSpin:311,ParamPivot:0},{ParamSpin:138.5},{ParamSpin:273.4},{ParamSpin:355},{ParamSpin:180,ParamHairBack:.88,ParamTail:.84,ParamTailCurl:-.52},{ParamSpin:116,ParamTailCurl:.42,ParamSleeves:-.63},{ParamSpin:219.1,ParamWristL:.23,ParamArmR:.84,ParamBreath:.45},{ParamSpin:59.3,ParamHairFront:-.87},{ParamSpin:33.4,ParamWristR:.44,ParamArmR:.83,ParamBalance:.47}];
for(let n=0;n<tests.length;n++){
 const fields=tests[n];
 if('ParamSpin' in fields || fields.ParamProfile){
   fields.ParamOrbit=1;
   fields.ParamSpin??=fields.ParamProfile===1?90:270;
   fields.ParamPivot??=Math.sin(fields.ParamSpin*Math.PI/180);
   fields.ParamEyeBallX=n%2?-.87:.76;
   fields.ParamEyeBallY=.2;
 }
 console.log(["pose",n,...Object.entries(fields).flat()].join("\t"));
 for(const [i,id] of p.ids.entries())inst.setParameter(i,fields[id]??p.defaults[i]);
 inst.evaluate();
 for(const [i,id] of m.ids.entries()){
   if(!inst.drawableVisible[i])continue;
   const coords=inst.drawableVertices[i];
   const values=[i,id,inst.drawableOpacity[i],inst.drawableRenderOrder[i]];
   for(const j of [0,Math.floor(coords.length/4),coords.length/2-1]) values.push(j,c.originX+coords[j*2]*c.pixelsPerUnit,c.originY-coords[j*2+1]*c.pixelsPerUnit);
   console.log(values.join("\t"));
 }
}
