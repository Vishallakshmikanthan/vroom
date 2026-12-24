import * as T from 'three'
import {flat,lit,mesh,strip,box,paint,glow} from './art.js'

function finishPaint(glass=false){
 // A gloss coat reflecting a strip of sky, the horizon and passing lamps.
 return new T.ShaderMaterial({
 uniforms:{glass:{value:glass},s:{value:0}},
 vertexShader:`
 varying vec3 n,v;
 void main(){
 n=normalMatrix*normal;
 vec4 at=modelViewMatrix*vec4(position,1.);
 v=-at.xyz;
 gl_Position=projectionMatrix*at;
 }`,
 fragmentShader:`
 varying vec3 n,v;
 uniform bool glass;
 uniform float s;
 void main(){
 vec3 N=normalize(n),V=normalize(v);
 N=faceforward(N,-V,N);
 vec3 R=reflect(-V,N);
 float rim=pow(1.-abs(dot(N,V)),3.);
 float sky=smoothstep(-.08,.83,R.y);
 float band=exp(-abs(R.y-.1-.08*sin(R.x*8.))*18.);
 float side=exp(-abs(R.x+.68)*8.);
 vec3 coat=mix(vec3(.034,.075,.16),vec3(.17,.38,.67),smoothstep(-.4,.8,N.y+N.x*(-.46)));
 vec3 col=coat*(.56+.46*sky)+sky*vec3( .1,.17,.24)+side*vec3(.14,.17,.21);
 if(glass)col=vec3(.015,.028,.061)+sky*vec3(.04,.092,.155);
 col+=(glass?.14:.53)*vec3(.8,.91,1.)*(band+rim);
 float lamp=mod(s+11.,42.)-21.;
 vec3 direction=normalize(vec3(3.5,6.,lamp));
 col+=vec3(1.,.83,.58)*pow(max(0.,dot(R,direction)),80.);
 col+=vec3(.76,.85,1.)*pow(max(0.,dot(R,normalize(vec3(-5.,6.,-3.)))),42.);
 gl_FragColor=vec4(col,1.);
 }`
 })
}

export function sportsCar(scene){
 const car=new T.Group()
 scene.add(car)
 const body=finishPaint(),glass=finishPaint(true)
 const black=flat(0x060911),trim=lit(0x1d2630),rubber=flat(0x080910)
 const chrome=lit(0x697788),lamp=flat(0xff092b),hot=flat(0xffd0ce),lens=flat(0x800018)
 const wheels=[],flares=[],trails=[]
 function pipe(points,r,mat){
 const path=new T.CatmullRomCurve3(points.map(p=>new T.Vector3(...p)))
 return mesh(car,new T.TubeGeometry(path,Math.max(10,points.length*4),r,6),mat)
 }
 // Width, shoulder height and centre-deck height at each body station.
 const stations=[[-2.29,.72,.42,.43],[-2.18,.94,.55,.54],[-1.92,1.02,.69,.61],[-1.5,1.055,.81,.69],[-1.12,1.04,.85,.72],[-.58,.99,.79,.75],[.25,1,.79,.76],[.89,1.064,.9,.79],[1.42,1.1,.94,.83],[1.91,1.075,.89,.84],[2.12,1.01,.85,.855],[2.19,.87,.84,.845]]
 for(const side of [-1,1]){
 strip(car,body,stations.map(([z,w,h,c])=>[
 [0,c,z],[side*w*.63,c+.015,z],[side*w*.84,h+.01,z],[side*w*.94,h,z],[side*w,h-.07,z],[side*w*1.008,h-.16,z],[side*w*.97,.34,z],[side*w*.914,.18,z]
 ]))
 pipe(stations.map(([z,w,h])=>[side*w*.94,h+.004,z]),.009,body)
 box(car,trim,.15,.105,3.74,side*.94,.177,0)
 for(const z of [-1.46,1.43]){
 const wheel=new T.Group()
 car.add(wheel);wheel.position.set(side*.936,.354,z)
 mesh(wheel,new T.CylinderGeometry(.354,.354,.32,40),rubber).rotation.z=Math.PI/2
 mesh(wheel,new T.CylinderGeometry(.257,.257,.334,36),trim).rotation.z=Math.PI/2
 for(let j=0;j<6;j++)box(wheel,chrome,.012,.036,.48,.17*side,0,0).rotation.x=j*Math.PI/6
 wheels.push(wheel)
 }
 // Side glass and pillars
 strip(car,glass,[[-1.25,.74,.75],[-.5,.63,1.214],[-.28,.64,1.276],[.41,.63,1.275],[.64,.64,1.224],[1.47,.76,.857]].map(([z,w,h])=>[[side*w,h,z],[side*.897,.765,z]]))
 pipe([[side*.78,.75,-1.28],[side*.65,1.232,-.5],[side*.661,1.28,-.25],[side*.652,1.28,.41],[side*.675,1.23,.64],[side*.78,.859,1.54]],.044,body)
 pipe([[side*.89,.83,-.67],[side*1.09,.96,-.72]],.033,trim)
 const mirror=mesh(car,new T.SphereGeometry(1,24,12),body,side*1.142,.991,-.73)
 mirror.scale.set(.176,.072,.111)
 const inset=mesh(car,new T.SphereGeometry(1,20,10),glass,side*1.145,.99,-.674)
 inset.scale.set(.15,.056,.067)
 }
 const canopy=(mat,stations)=>strip(car,mat,stations.map(([z,h,w])=>Array.from({length:17},(_,i)=>{
 const u=i/8-1
 return [u*w,h-.056*u*u,z-.036*u*u]
 })))
 canopy(glass,[[-1.33,.74,.82],[-.86,1.085,.73],[-.48,1.29,.65]])
 canopy(body,[[-.51,1.28,.67],[-.37,1.325,.68],[-.13,1.353,.686],[.38,1.34,.678],[.56,1.309,.67]])
 canopy(glass,[[.54,1.31,.659],[.7,1.27,.66],[1.33,.976,.762],[1.65,.868,.79]])
 for(let i=0;i<8;i++){
 const z=.84+i*.09
 pipe([[-.57,1.233-(z-.8)*.449-.036,z],[0,1.236-(z-.8)*.449,z],[.57,1.233-(z-.8)*.449-.036,z]],.003,trim)
 }
 // Recessed full-width tail panel, lower bumper and rear diffuser.
 const face=(mat,rows)=>strip(car,mat,rows.map(([h,w,z])=>[-1,-.94,-.74,-.4,0,.4,.74,.94,1].map(u=>[u*w,h+.025*u*u,z-.117*u**4])))
 face(black,[[.135,.91,2.11],[.29,1.019,2.17],[.54,1.045,2.2],[.79,1.051,2.21],[.84,.995,2.19]])
 face(body,[[.756,1.04,2.216],[.812,1.045,2.22],[.86,.997,2.214],[.875,.97,2.15],[.854,.97,2.08]])
 face(body,[[.265,.965,2.21],[.364,1.031,2.244],[.496,1.056,2.24],[.546,1.04,2.221]])
 face(trim,[[.112,.941,2.221],[.16,.984,2.28],[.275,.988,2.224],[.334,.823,2.25]])
 for(let i=-3;i<=3;i++)box(car,trim,.026,.166,.215,i*.151,.188,2.225).rotation.x=-.22
 for(let i=0;i<4;i++)box(car,trim,1.68,.009,.012,0,.566+i*.036,2.211)
 for(const side of [-1,1]){
 const beam=new T.SpotLight(0xcdeaff,360,47,.405,.71,1.86)
 beam.position.set(side*.81,.64,-2.24)
 beam.target.position.set(side*1.6,-.33,-21)
 car.add(beam,beam.target)
 const curve=pts=>pts.map(([x,y,z])=>[side*x,y,z])
 const blade=curve([[.135,.704,2.228],[.45,.712,2.224],[.836,.726,2.19],[.969,.724,2.149],[.893,.627,2.181],[.644,.618,2.22],[.482,.622,2.225]])
 pipe(blade,.041,lens);pipe(blade.map(([x,y,z])=>[x,y,z+.022]),.028,lamp)
 pipe(blade.map(([x,y,z])=>[x,y+.004,z+.043]),.009,hot)
 const flare=glow(car,.69*side,.69,2.278,1.75,.41,0xff0018,1.25)
 flares.push(flare)
 glow(car,.73*side,.692,2.28,1.75,.094,0xff0018,1.4)
 glow(car,.81*side,.598,2.295,.85,.69,0xff0011,.41)
 pipe(curve([[.24,.507,2.259],[.74,.49,2.239],[.977,.528,2.168],[1.044,.632,2.093],[1.04,.788,2.08]]),.035,body)
 pipe(curve([[.682,.391,2.25],[.92,.419,2.2]]),.019,lens)
 for(const x of [.657,.857]){
 mesh(car,new T.CylinderGeometry(.082,.082,.086,32),chrome,side*x,.262,2.253).rotation.x=Math.PI/2
 mesh(car,new T.CircleGeometry(.068,32),black,side*x,.262,2.297)
 }
 for(const [w,a] of [[.028,.65],[.127,.28]]){
 const mat=flat(0xff0b24,{side:T.DoubleSide,transparent:true,opacity:a,depthWrite:false,blending:T.AdditiveBlending,map:paint(4,128,(c)=>{
 const g=c.createLinearGradient(0,0,0,128)
 g.addColorStop(0,'#ffffff00');g.addColorStop(1,'white');c.fillStyle=g;c.fillRect(0,0,4,128)
 })})
 const trail=mesh(car,new T.PlaneGeometry(w,1).translate(0,.5,0),mat,.847*side,.706,2.28)
 trail.rotation.x=Math.PI/2;trails.push(trail)
 }
 }
 box(car,black,.514,.168,.046,0,.445,2.25)
 const plate=paint(256,72,c=>{
 c.fillStyle='#121629';c.fillRect(0,0,256,72)
 c.strokeStyle='#9caed7';c.lineWidth=4;c.strokeRect(2,2,252,68)
 c.fillStyle='white';c.font='italic 900 51px Arial';c.textAlign='center';c.fillText('VROOM',128,55)
 })
 mesh(car,new T.PlaneGeometry(.443,.129),flat(0xffffff,{map:plate}),0,.446,2.275)
 box(car,lamp,.43,.018,.022,0,.906,1.62)
 return {car,update(r,braking){
 body.uniforms.s.value=glass.uniforms.s.value=r.s
 for(const wheel of wheels)wheel.rotation.x=-r.s/.354
 for(const flare of flares)flare.material.opacity=braking?2:1.14
 for(const trail of trails){trail.scale.y=Math.max(.001,(r.speed-12)*.047);trail.visible=r.speed>12}
 }}
}
