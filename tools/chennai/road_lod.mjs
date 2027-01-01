// Work per material. The simplifier must never interpolate a window into paint.
import fs from 'node:fs';
import {MeshoptSimplifier as reduce} from '../../.local/node_modules/meshoptimizer/index.js';
await reduce.ready;
const bytes=fs.readFileSync(process.argv[2]);
const n=bytes.readUInt32LE(0);
const positions=new Float32Array(bytes.buffer,bytes.byteOffset+4,3*n);
const attrs=new Float32Array(bytes.buffer,bytes.byteOffset+4+12*n,5*n);
let cursor=4+32*n;
const out=fs.openSync(process.argv[3],'w');
while(cursor<bytes.length){
    const size=bytes.readUInt32LE(cursor), count=bytes.readUInt32LE(cursor+4);
    cursor+=8;
    const faces=new Uint32Array(bytes.buffer,bytes.byteOffset+cursor,size);
    cursor+=size*4;
    let result=faces;
    if(size>count){
        [result]=reduce.simplifyWithAttributes(faces,positions,3,attrs,5,[.018,.018,.018,.05,.05],null,count,.012,["Prune","Permissive","RegularizeLight"]);
    }
    fs.writeSync(out,result);
}
fs.closeSync(out);
