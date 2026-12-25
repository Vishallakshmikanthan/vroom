import * as T from 'three'
import { mesh, rng } from './art.js'
export function atmosphere(scene, sun, ambient) {
  const alps = new T.TextureLoader().load(
    import.meta.env.BASE_URL + 'alps.webp',
  )
  alps.colorSpace = T.SRGBColorSpace
  alps.wrapS = T.MirroredRepeatWrapping
  const uniforms = {
    alps: { value: alps },
    day: { value: 1 },
    haze: { value: scene.fog.color },
    cloud: { value: 0 },
    time: { value: 0 },
    sunDir: { value: new T.Vector3() },
  }
  const dome = mesh(
    scene,
    new T.SphereGeometry(750, 56, 32),
    new T.ShaderMaterial({
      side: T.BackSide,
      depthWrite: false,
      uniforms,
      vertexShader: `varying vec3 dir;
 void main(){dir=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
      fragmentShader: `uniform sampler2D alps;
 uniform float time,cloud,day;
 uniform vec3 sunDir,haze;
 varying vec3 dir;
 float rand(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
 float noise(vec2 p){vec2 a=floor(p),f=fract(p);f=f*f*(3.-2.*f);
 return mix(mix(rand(a),rand(a+vec2(1,0)),f.x),mix(rand(a+vec2(0,1)),rand(a+1.),f.x),f.y);}
 void main(){
 vec3 ray=normalize(dir);
 float az=atan(ray.x,-ray.z),e=asin(ray.y);
 vec3 panorama=texture2D(alps,vec2(.44+az*.31831,.134+e*1.29)).rgb;
 float noon=smoothstep(.08,.64,sunDir.y);
 vec3 sky=mix(vec3(.009,.018,.055),mix(vec3(.77,.36,.22),vec3(.13,.37,.77),noon),day);
 panorama=mix(panorama,vec3(.165,.342,.52),day*smoothstep(-.01,.27,e)*.84);
 vec3 col=mix(panorama*mix(vec3(.018,.047,.13),vec3(1.),day),sky,smoothstep(.13,.54,e));
 vec2 stars=vec2(az,e)*246.;
 col+=smoothstep(.994,1.,rand(floor(stars)))*(1.-smoothstep(.025,.28,length(fract(stars)-.5)))*(1.-day)*smoothstep(.08,.22,e);
 vec3 light=sunDir.y<0.?-sunDir:sunDir;
 float d=length(ray-light);
 vec3 glow=sunDir.y<0.?vec3(.45,.6,1.):mix(vec3(1.,.44,.09),vec3(1.,.91,.72),noon);
 col+=glow*(.32*exp(-5.*d)+1.2*exp(-23.*d)+6.*(1.-smoothstep(.024,.026,d)));
 vec2 p=ray.xz/max(.04,ray.y)*1.5+time*vec2(.013,.006);
 float n=.5*noise(p)+.3*noise(p*2.5)+.2*noise(p*6.);
 vec3 overcast=mix(haze*.46,haze*1.7,n);
 col=mix(col,overcast,cloud*(.58+.42*smoothstep(.16,.66,n))*smoothstep(.02,.2,e));
 col=mix(haze,col,smoothstep(-.094,.04,e));
 gl_FragColor=vec4(col,1.);
 #include <colorspace_fragment>
 }`,
    }),
  )
  dome.renderOrder = 10
  const rand = rng(92),
    lines = new Float32Array(1400 * 6)
  for (let i = 0; i < lines.length; i += 6) {
    const x = rand() * 48 - 24,
      y = rand() * 25 - 10,
      z = rand() * 48 - 24
    lines.set([x, y, z, x - 0.076, y + 0.53, z + 0.07], i)
  }
  const initial = lines.slice()
  const geo = new T.BufferGeometry()
  geo.setAttribute('position', new T.BufferAttribute(lines, 3))
  const drops = new T.LineSegments(
    geo,
    new T.LineBasicMaterial({
      color: 0xd3e6ff,
      transparent: true,
      depthWrite: false,
    }),
  )
  scene.add(drops)
  const dayFog = new T.Color(0xbfcfd7),
    nightFog = new T.Color(0x172b4a),
    stormFog = new T.Color(0x7b8d9f)
  const gold = new T.Color(0xffcf8e)
  const warm = new T.Color(0xffb150),
    white = new T.Color(0xfff5e8),
    moon = new T.Color(0x91baff)
  sun.shadow.radius = 2.5
  return (c, camera, reduced) => {
    const a = ((c.hour - 6) * Math.PI) / 12
    const dir = uniforms.sunDir.value
      .set(0.58 * Math.cos(a), Math.sin(a), 0.82 * Math.cos(a))
      .normalize()
    const day = T.MathUtils.smoothstep(dir.y, -0.16, 0.16)
    const flash = reduced ? 0 : c.flash
    uniforms.day.value = day
    uniforms.cloud.value = c.cloud
    uniforms.time.value = c.elapsed
    dome.position.copy(camera.position)
    drops.visible = c.rain > 0.01
    drops.position.set(camera.position.x, camera.position.y, camera.position.z)
    if (drops.visible) {
      const attr = geo.attributes.position
      for (let i = 0; i < attr.count; i += 2) {
        const y =
          ((initial[i * 3 + 1] + 50 - ((c.elapsed * 19) % 25) + 10) % 25) - 10
        attr.setY(i, y)
        attr.setY(i + 1, y + 0.53)
      }
      drops.position.y = camera.position.y
      attr.needsUpdate = true
      drops.material.opacity = c.rain * 0.49
    }
    scene.fog.color
      .copy(nightFog)
      .lerp(dayFog, day)
      .lerp(stormFog, c.cloud * day * 0.8)
      .multiplyScalar(1 + flash)
    scene.fog.color.lerp(
      gold,
      day * (1 - c.cloud) * Math.max(0, 1 - dir.y * 1.5),
    )
    scene.fog.density = 0.00295 + c.mist * 0.014 + c.cloud * 0.0011
    sun.position
      .copy(sun.target.position)
      .addScaledVector(dir, dir.y < 0 ? -114 : 114)
    sun.position.y = Math.max(sun.target.position.y + 23, sun.position.y)
    sun.color
      .copy(warm)
      .lerp(white, Math.max(0, dir.y))
      .lerp(moon, 1 - day)
    sun.intensity = (0.35 + day * 2.64) * (1 - 0.81 * c.cloud) + flash * 2
    ambient.intensity = 0.42 + day * 0.93 + flash * 2
    ambient.color.set(0x829ed8).lerp(dayFog, day)
    return day
  }
}
