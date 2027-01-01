// Offline mesh reduction. Referenced vertices keep the source normals, UVs and
// colours. Preserve UV boundaries when collapsing edges within each primitive.
import fs from 'node:fs';
import {MeshoptSimplifier as simplify} from '../../.local/node_modules/meshoptimizer/index.js';
await simplify.ready;
const data=fs.readFileSync(process.argv[2]);
const output=fs.openSync(process.argv[3],"w");
let p=0;
while(p<data.length){
    const nv=data.readUInt32LE(p), ni=data.readUInt32LE(p+4), target=data.readUInt32LE(p+8);
    p+=12;
    const v=new Float32Array(data.buffer,data.byteOffset+p,nv*3);p+=nv*12;
    const a=new Float32Array(data.buffer,data.byteOffset+p,nv*5);p+=nv*20;
    const f=new Uint32Array(data.buffer,data.byteOffset+p,ni);p+=ni*4;
    let r=f;
    if(target<ni){
        [r]=simplify.simplifyWithAttributes(f,v,3,a,5,[.035,.035,.035,.06,.06],null,target,.012,["RegularizeLight"]);
        if(r.length>target*1.5)
            [r]=simplify.simplifyWithAttributes(r,v,3,a,5,[.022,.022,.022,.06,.06],null,target,.022,["Prune","Permissive"]);
    }
    fs.writeSync(output,new Uint32Array([r.length]));
    fs.writeSync(output,r);
}
fs.closeSync(output);
