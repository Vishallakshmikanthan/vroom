import * as T from 'three'
import { regionsNear } from './network.js'
import { waterLevel } from './valley.js'

// A single depth-aware composite keeps the valley's extra lighting passes off the race.
const fragmentShader = `
uniform sampler2D colorBuffer,depthBuffer,grain;
uniform mat4 unproject,viewToWorld;
uniform vec2 pixel;
uniform vec3 eye,lightDir,haze,head,forward;
uniform vec4 lakes[4];
uniform float levels[4],day,weather,time;
varying vec2 vUv;
vec3 viewPoint(vec2 uv){
 float z=texture2D(depthBuffer,uv).r;
 vec4 v=unproject*vec4(uv*2.-1.,z*2.-1.,1.);
 return v.xyz/v.w;
}
float field(vec2 p){
 return texture2D(grain,p*.001953125).r;
}
vec3 water(vec3 ray,float range,vec3 col){
 if(ray.y>=-.001)return col;
 for(int i=0;i<4;i++){
   float d=(levels[i]-eye.y)/ray.y;
   if(d<0.||d>range||d>390.)continue;
   vec3 surface=eye+ray*d;
   vec2 p=surface.xz;
   vec2 offset=(p-lakes[i].xy)/lakes[i].zw;
   float radius=length(offset)+.037*sin(p.x/9.+p.y/11.)+.043*cos(p.x/13.-p.y/7.);
   if(radius>1.)continue;
   float depth=min(5.,(1.-radius)*14.);
   float swell=field(p*.63+time*.48);
   float ripples=sin(p.y*6.+time*2.3+sin(p.x*2.)+swell*7.)+sin(p.x*2.+p.y*14.-time*3.+field(p*2.3)*4.);
   vec3 normal=normalize(vec3(.045*sin(p.x*3.+time+7.*swell)+.02*ripples,1.,.043*ripples));
   float fresnel=.035+.965*pow(1.-max(0.,dot(normal,-ray)),5.);
   vec3 transmitted=refract(ray,normal,.752);
   vec2 uv=vUv+(transmitted.xz-ray.xz)*.025+normal.xz*.095;
   vec3 bed=texture2D(colorBuffer,clamp(uv,.001,.999)).rgb;
   float pattern=sin(3.*p.x+time+sin(p.y*5.))+sin(4.*p.y-time+cos(p.x*3.));
   float caustic=pow(1.-abs(pattern)*.5,9.)*.51*day;
   vec3 teal=vec3(.012,.156,.174)*(.14+.86*day);
   vec3 base=mix(bed*(.74+caustic),teal,1.-exp(-depth*.84));
   vec3 R=reflect(ray,normal);
   float sun=pow(max(0.,dot(R,lightDir)),195.);
   vec3 sky=mix(haze,vec3(.11,.39,.7)*(.17+.83*day),smoothstep(0.,.52,R.y));
   vec3 lake=mix(base,sky,fresnel)+sun*vec3(2.1,1.66,1.22)+.018*ripples*day;
   lake=mix(lake,haze,smoothstep(70.,390.,d));
   return mix(col,lake,smoothstep(0.,.25,depth));
 }
 return col;
}
void main(){
 vec3 v=viewPoint(vUv);
 vec3 ray=normalize(mat3(viewToWorld)*v);
 float range=min(length(v),760.);
 vec3 col=texture2D(colorBuffer,vUv).rgb;
 vec3 N=normalize(cross(dFdx(v),dFdy(v)));
 float ao=0.;
 vec3 bloom=vec3(0.);
 vec2 dir=vec2(1.,0.);
 for(int i=0;i<8;i++){
  vec2 uv=vUv+dir*pixel*(2.+float(i)*1.6);
  vec3 delta=viewPoint(uv)-v;
  float len=length(delta);
  ao+=max(0.,dot(N,delta)/max(.001,len)-.15)*(1.-smoothstep(.06,1.56,len));
  vec3 c=texture2D(colorBuffer,uv).rgb;
  bloom+=c*smoothstep(.73,1.65,max(c.r,max(c.g,c.b)));
  dir=mat2(-.737,.676,-.676,-.737)*dir;
 }
 col*=1.-min(.45,ao*.127);
 col=water(ray,range,col);
 col+=min(bloom,vec3(13.))*.032;
 // Integrate drifting low mist and headlight scattering along the visible ray.
 float fog=0.,beam=0.;
 float span=min(range,156.);
 for(int i=0;i<6;i++){
  vec3 p=eye+ray*span*(float(i)+.45)/6.;
  float density=field(p.xz*.069+vec2(.16*time,p.y*.06));
  fog+=density*exp(-max(0.,p.y-eye.y+1.)*.073);
  vec3 delta=p-head;
  float front=dot(delta,forward);
  vec3 lateral=delta-forward*front;
  beam+=smoothstep(0.,3.,front)*(1.-smoothstep(4.,33.,front))*exp(-dot(lateral,lateral)/(.15+.043*front*front));
 }
 float scattering=fog*span*(.000105+.00058*weather);
 float shafts=pow(max(0.,dot(ray,lightDir)),20.)*day;
 col=mix(col,haze+vec3(.74,.46,.24)*shafts,min(.62,scattering));
 col+=vec3(.44,.64,1.)*beam*min(span,36.)*(.0018+.004*weather)*(1.-day*.85);
 // Low sun warms the highlights. Lift the toe in shaded city streets.
 float amber=day*(1.-smoothstep(.2,.66,abs(lightDir.y)));
 col+=vec3(.16,.084,.024)*amber*shafts;
 col=mix(col,vec3(dot(col,vec3(.22,.7,.08))),.105);
 col*=mix(vec3(1.),vec3(1.04,1.01,.89),amber);
 col+=vec3(.005,.006,.007)*day;
 vec2 deltaUV=vUv-.5;
 col*=1.-.79*dot(deltaUV,deltaUV);
 gl_FragColor=vec4(col,1.);
 #include <tonemapping_fragment>
 #include <colorspace_fragment>
}
`
export function effects(renderer, scene, grain) {
  const size = new T.Vector2()
  const hdr = renderer.extensions.has('EXT_color_buffer_float')
  const target = new T.WebGLRenderTarget(1, 1, {
    type: hdr ? T.HalfFloatType : T.UnsignedByteType,
    depthTexture: new T.DepthTexture(1, 1),
    samples: matchMedia('(pointer: coarse)').matches ? 0 : 2,
  })
  const screen = new T.Scene(),
    lens = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1)
  const uniforms = {
    colorBuffer: { value: target.texture },
    depthBuffer: { value: target.depthTexture },
    grain: { value: grain },
    unproject: { value: null },
    viewToWorld: { value: null },
    pixel: { value: new T.Vector2() },
    eye: { value: null },
    lightDir: { value: new T.Vector3() },
    head: { value: new T.Vector3() },
    forward: { value: new T.Vector3() },
    haze: { value: scene.fog.color },
    day: { value: 1 },
    time: { value: 0 },
    weather: { value: 0 },
    lakes: { value: Array.from({ length: 4 }, () => new T.Vector4()) },
    levels: { value: new Float32Array(4) },
  }
  const material = new T.ShaderMaterial({
    uniforms,
    depthTest: false,
    depthWrite: false,
    vertexShader: `varying vec2 vUv;void main(){vUv=uv;gl_Position=vec4(position.xy,0.,1.);}`,
    fragmentShader,
  })
  screen.add(new T.Mesh(new T.PlaneGeometry(2, 2), material))
  return (camera, r, day, sun, car) => {
    renderer.getDrawingBufferSize(size)
    target.setSize(size.x, size.y)
    uniforms.pixel.value.set(1 / size.x, 1 / size.y)
    uniforms.day.value = day
    uniforms.weather.value = r.climate.mist
    uniforms.time.value = r.climate.elapsed
    uniforms.unproject.value = camera.projectionMatrixInverse
    uniforms.viewToWorld.value = camera.matrixWorld
    uniforms.eye.value = camera.position
    uniforms.lightDir.value
      .subVectors(sun.position, sun.target.position)
      .normalize()
    uniforms.forward.value.set(0, 0, -1).applyQuaternion(car.quaternion)
    uniforms.head.value
      .copy(car.position)
      .addScaledVector(uniforms.forward.value, 2.2).y += 0.62
    let i = 0
    uniforms.levels.value.fill(-10000)
    regionsNear(r.x, r.z, 490, ({ lake: l }) => {
      if (!l || i >= 4 || Math.hypot(r.x - l.x, r.z - l.z) > 510) return
      uniforms.lakes.value[i].set(l.x, l.z, l.rx, l.rz)
      uniforms.levels.value[i++] = waterLevel(l)
    })
    renderer.setRenderTarget(target)
    renderer.render(scene, camera)
    renderer.setRenderTarget(null)
    renderer.render(screen, lens)
  }
}
