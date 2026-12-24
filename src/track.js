import * as T from 'three'
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js'
import {flat,lit,paint,mesh,box,strip,glow,rng} from './art.js'
import {gates,finish,road} from './race.js'
import {asphalt} from './asphalt.js'

function at(group,s,x,y=0){
 const p=road(s,x)
 const g=new T.Group()
 g.position.set(p.x,p.y+y,p.z);g.rotation.y=-p.heading;group.add(g)
 return g
}
// Combine stationary details by material within each section for mobile GPUs.
function batch(group){
 group.updateMatrixWorld()
 const buckets=new Map()
 group.traverse(obj=>{
 if(!obj.isMesh)return
 const geometry=obj.geometry.index?obj.geometry.toNonIndexed():obj.geometry
 geometry.applyMatrix4(obj.matrixWorld)
 if(!buckets.has(obj.material))buckets.set(obj.material,[])
 buckets.get(obj.material).push(geometry)
 })
 group.clear()
 for(const [material,parts] of buckets)mesh(group,mergeGeometries(parts),material)
}
function pineTexture(){
 return paint(256,512,c=>{
 const random=rng(234)
 c.fillStyle='#060e1a';c.fillRect(124,12,8,500)
 for(let i=0;i<290;i++){
 const y=12+random()*410,sign=random()>.5?1:-1,w=(random()*.65+.32)*y*.29
 c.beginPath();c.moveTo(128,y-15)
 for(let x=0;x<1;x+=.026){
 c.lineTo(128+sign*w*x,y+(.29*x+random()*.22-.2)*w)
 }
 c.lineTo(128,y+w*.28);c.fill()
 }
 })
}
function signTexture(){
 return paint(128,170,c=>{
 c.fillStyle='#ffbe2b';c.fillRect(0,0,128,170)
 c.strokeStyle='#11151a';c.lineWidth=41;c.beginPath();c.moveTo(25,-5);c.lineTo(101,85);c.lineTo(25,175);c.stroke()
 })
}
function makeGate(scene,s){
 const g=at(scene,s,0)
 const end=s===finish,color=end?0xffd555:0x24faff
 const white=flat(0xe4ffff),dark=lit(0x0b1524),neon=flat(color)
 const haze=flat(color,{map:paint(128,2,c=>{
 const gr=c.createLinearGradient(0,0,128,0)
 for(const u of [0,.25,.43,.5,.57,.75,1])gr.addColorStop(u,'rgba(255,255,255,'+Math.pow(1-Math.abs(u-.5)*2,4)+')')
 c.fillStyle=gr;c.fillRect(0,0,128,2)
 }),transparent:true,blending:T.AdditiveBlending,opacity:.72,depthWrite:false})
 for(const side of [-1,1]){
 box(g,dark,.4,5.35,.45,side*5.1,2.675,0)
 box(g,neon,.19,5.34,.48,side*4.87,2.67,0)
 box(g,white,.053,5.29,.5,side*4.82,2.65,0)
 box(g,neon,.065,5.32,.47,side*5.26,2.66,0)
 mesh(g,new T.PlaneGeometry(2.8,5.5),haze,side*4.88,2.7,.28)
 glow(g,side*4.83,.26,.33,3,2,color,1)
 glow(g,side*4.83,5.24,.33,3,3,color,1)
 for(let i=0;i<3;i++){
 box(g,neon,.31,.13,.5,side*5.12,.6+i*.31,0).rotation.z=side*.38
 }
 }
 box(g,dark,10.6,.44,.45,0,5.39,0)
 box(g,neon,10.6,.18,.5,0,5.22,0)
 box(g,white,9.7,.055,.51,0,5.16,0)
 box(g,neon,10.6,.075,.5,0,5.62,0)
 mesh(g,new T.PlaneGeometry(2.8,10.5),haze,0,5.21,.28).rotation.z=Math.PI/2
 const title=paint(1024,192,c=>{
 c.font='italic 900 113px Arial';c.textAlign='center';c.fillStyle='#efffff';c.shadowColor='#00edff';c.shadowBlur=18
 c.fillText(end?'FINISH':'CHECKPOINT',512,132)
 })
 mesh(g,new T.PlaneGeometry(9.5,1.78),flat(0xffffff,{map:title,transparent:true,depthWrite:false}),0,6.47,.1)
 for(const y of [4.25,3.78])for(const side of [-1,1]){
 box(g,neon,1,.14,.12,side*.46,y,0).rotation.z=side*.36
 }
 return g
}
export function track(scene){
 const random=rng(3949), pavement=asphalt()
 const stone=new T.TextureLoader().load(import.meta.env.BASE_URL+'slate.webp')
 stone.wrapS=stone.wrapT=T.RepeatWrapping
 stone.colorSpace=T.SRGBColorSpace
 const rock=lit(0xb8c6de,{map:stone,flatShading:true})
 const trees=flat(0xffffff,{map:pineTexture(),alphaTest:.48,side:T.DoubleSide})
 const rail=lit(0x65778e),edge=lit(0xb5c8db),shadow=lit(0x253044),bulb=flat(0xfff2c5),amber=flat(0xffac38)
 const arrow=flat(0xffffff,{map:signTexture(),side:T.DoubleSide})
 const lamps=Array.from({length:5},()=>{
 const light=new T.PointLight(0xffab55,38,13,1.8)
 scene.add(light)
 return light
 })
 const sections=[]
 for(let start=-42;start<finish+216;start+=84){
 const chunk=new T.Group(),details=new T.Group()
 const row=(s,x,h)=>{const p=road(s,x);return [p.x,p.y+h,p.z,x,s]}
 const rows=fn=>Array.from({length:43},(_,i)=>fn(start+i*2))
 // Split the carriageway down the middle to handle rapid elevation changes.
 strip(chunk,pavement,rows(s=>[-5.48,0,5.48].map(x=>row(s,x,0))))
 strip(details,rock,rows(s=>{
 const jitter=rng((s+124)*10773)
 const height=11+4.8*Math.sin(s*.058)+2.2*Math.sin(s*.124)
 return [[5.5,-.44],[6.3,1.8],[6.8,4],[8,6.4],[10,9],[13,13],[18,16]].map(([x,h],j)=>{
 const v=h*height/14
 const p=row(s,x+(jitter()-.27)*(j?2.65:.48),v+(j?jitter()*1.4:0))
 return [...p.slice(0,3),s/12,(v+x*.4)/12]
 })
 }))
 // The seaward face carries the tarmac down to the water on switchbacks.
 strip(details,rock,rows(s=>[[-5.41,.04],[-5.5,-1.4],[-4.6,-9],[-3,-45]].map(([x,h])=>{
 const p=row(s,x,h)
 return [...p.slice(0,3),s/12,h/12]
 })))
 for(let s=start;s<start+84;s+=3){
 const h=5+random()*9
 const tree=at(details,s+random()*2,10+random()*6,5+3*Math.sin(s*.058))
 mesh(tree,new T.PlaneGeometry(h*.54,h),trees,0,h/2,0).rotation.y=-.79
 }
 for(const side of [-1,1]){
 strip(details,shadow,rows(s=>[[4.99,0],[4.99,.17],[5.5,.17],[5.5,-.2]].map(([x,h])=>row(s,side*x,h))))
 strip(details,rail,rows(s=>[[5.16,.42],[5.09,.49],[5.15,.595],[5.09,.68],[5.11,.73],[5.28,.73]].map(([x,h])=>row(s,side*x,h))))
 strip(details,edge,rows(s=>[row(s,side*5.09,.72),row(s,side*5.09,.751)]))
 for(let s=start;s<start+84;s+=3){
 const post=at(details,s,side*5.23)
 box(post,rail,.14,.81,.13,0,.41,0)
 if(s%6===0){
 box(post,amber,.12,.105,.07,-side*.147,.78,.07)
 box(post,bulb,.108,.024,.055,-side*.13,.785,.085)
 }
 }
 }
 for(let s=start;s<start+84;s+=6){
 const bend=road(s).curve
 if(Math.abs(bend)>.009&&s%12===0){
 const side=Math.sign(bend)
 const sign=at(details,s,-side*5.49)
 sign.rotation.y+=side*.43
 box(sign,rail,.065,1.7,.07,0,.9,0)
 mesh(sign,new T.PlaneGeometry(.9*side,1.15),arrow,0,1.69,.07)
 }
 }
 for(let s=start+10;s<start+84;s+=21){
 const side=(s-10)%42===0?1:-1
 const pole=at(details,s,5.48*side)
 box(pole,rail,.145,7,.145,0,3.5,0)
 box(pole,shadow,.26,1,.26,0,.5,0)
 box(pole,rail,2.02,.108,.115,-side*.93,7.18,0).rotation.z=-side*.22
 box(pole,shadow,1,.19,.44,-side*2,7.37,0)
 box(pole,bulb,.91,.095,.41,-side*2,7.25,0)
 const light=at(chunk,s,3.48*side,7.23)
 glow(light,0,0,.17,5.8,5.8,0xff9e44,.78)
 glow(light,0,0,.19,2.25,1.55,0xffcb76,1.2)
 glow(light,0,0,.26,5,.18,0xffc577,.56)
 glow(light,0,-2.5,0,6,10,0xffaa57,.16)
 }
 batch(details)
 chunk.add(details);scene.add(chunk)
 sections.push({start,chunk})
 }
 const arches=[...gates,finish].map(s=>({s,group:makeGate(scene,s)}))
 return (r,car,braking)=>{
 for(const {chunk,start} of sections)chunk.visible=start-r.s<260&&start-r.s>-104
 for(const {s,group} of arches)group.visible=s-r.s<250&&s-r.s>-14
 const firstLamp=Math.floor((r.s-10)/21)
 lamps.forEach((light,i)=>{
 const n=firstLamp+i
 const p=road(n*21+10,n%2===0?3.48:-3.48)
 light.position.set(p.x,p.y+7.15,p.z)
 })
 const uniforms=pavement.uniforms
 uniforms.station.value=r.s;uniforms.brake.value=braking?1:0
 uniforms.car.value.copy(car.position);uniforms.angle.value=-car.rotation.y
 uniforms.gate.value=arches.reduce((a,b)=>Math.abs(a.s-r.s)<Math.abs(b.s-r.s)?a:b).s
 }
}
