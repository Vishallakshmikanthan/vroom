import * as T from 'three'
import { paint, rng } from './art.js'
import { finish } from './race.js'

function grain() {
  const tex = paint(1024, 1024, (c, w, h) => {
    const rand = rng(423)
    const pixels = c.createImageData(w, h)
    for (let i = 0; i < w * h; i++) {
      const g = rand() * 255
      pixels.data.set([g, g, g, 255], i * 4)
    }
    c.putImageData(pixels, 0, 0)
  })
  tex.colorSpace = T.NoColorSpace
  tex.wrapS = tex.wrapT = T.RepeatWrapping
  tex.anisotropy = 8
  return tex
}

export function asphalt() {
  return new T.ShaderMaterial({
    uniforms: {
      grain: { value: grain() },
      car: { value: new T.Vector3() },
      angle: { value: 0 },
      gate: { value: 0 },
      station: { value: 0 },
      brake: { value: 0 },
    },
    vertexShader: `
 varying vec2 road;
 varying vec3 world;
 void main(){
 road=uv; world=position;
 gl_Position=projectionMatrix*viewMatrix*vec4(world,1.);
 }`,
    fragmentShader: `
 varying vec2 road;
 varying vec3 world;
 uniform sampler2D grain;
 uniform vec3 car;
 uniform float angle,gate,station,brake;
 float line(float a,float w){
 float f=max(fwidth(a)*.6,.002);
 return 1.-smoothstep(w-f,w+f,abs(a));
 }
 float beam(vec2 p){
 float l=length(p);
 return smoothstep(.79,.985,p.y/max(.001,l))*(1.-smoothstep(16.,46.,l))/(1.+l*l*.009);
 }
 void main(){
 float s=road.y,x=road.x;
 float dist=distance(world,cameraPosition);
 float grit=texture2D(grain,road*.158).r;
 float speckle=texture2D(grain,road*.014).r;
 float wet=texture2D(grain,road*vec2(.001,.002)).r;
 float r=grit*.72+speckle*.28-.5;
 float rough=.68+1.9*r+wet*.43;
 float smear=speckle*.37+grit*.37+wet*.26-.5;
 float u=x+smear*.66;
 vec2 relative=(world.xz-car.xz)*vec2(1,-1);
 vec2 p=mat2(cos(angle),-sin(angle),sin(angle),cos(angle))*relative;
 vec2 front=p-vec2(0,1.72);
 float head=(beam(front+vec2(.76,0))+beam(front-vec2(.76,0)))*(1.-smoothstep(34.,52.,abs(s-station)));
 float lane=line(abs(x)-4.54,.091);
 float yellow=line(abs(x)-.103,.054);
 vec3 base=mix(vec3(.095,.125,.18),vec3(.21,.23,.28),step(4.78,abs(x)));
 base=mix(base,vec3(.77,.85,.94),lane);
 base=mix(base,vec3(1.,.7,.14),yellow);
 if(abs(s-${finish}.0)<1.2)base=vec3(.045+.83*mod(floor(s*1.65)+floor(x*1.65),2.));
 vec3 light=vec3(.38,.46,.64)+vec3(.44,.57,.68)*head*2.05;
 vec3 spec=vec3(.06,.091,.16)*exp(-abs(u+1.8)*.54);
 for(int i=0;i<2;i++){
 float side=i==0?1.:-1.;
 float dz=mod(s-10.-float(i)*21.+21.,42.)-21.;
 float dx=x-3.5*side;
 float bulb=exp(-.028*(dx*dx+dz*dz));
 light+=vec3(1.85,1.22,.65)*bulb;
 float reflection=exp(-abs(u-3.58*side)*2.7-abs(dz+3.)*.21);
 spec+=vec3(1.,.57,.24)*reflection*.81;
 }
 float dg=s-gate;
 float frame=exp(-abs(dg)*.32);
 vec3 cyan=gate==${finish}.0?vec3(1.,.77,.26):vec3(.0,.84,1.);
 light+=cyan*frame*2.;
 spec+=cyan*(exp(-abs(abs(u)-4.46)*1.8)*exp(-abs(dg+3.)*.22)+frame*.28);
 spec+=cyan*line(dg,.084)*.8;
 float rear=(1.-smoothstep(3.,6.,abs(s-station)))*exp(-abs(p.y+2.55)*1.36-abs(abs(p.x+smear*.25)-.73)*3.6);
 spec+=vec3(1.,.022,.016)*rear*(.85+brake*.65);
 float shade=smoothstep(.84,1.26,max(abs(p.x)*.88,abs(p.y)*.40));
 vec3 col=base*light*rough+spec*(.14+1.69*max(0.,smear+.4));
 col*=.06+.94*shade;
 col*=1.-.22*smoothstep(4.68,5.6,abs(x));
 col=mix(col,vec3(.105,.16,.29),smoothstep(35.,235.,dist));
 gl_FragColor=vec4(col,1.);
 }`,
  })
}
