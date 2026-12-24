import * as T from 'three'
import { mesh, paint, rng } from './art.js'

// Render distant terrain and individual windows once. The ocean shader
// samples the same lights below the shoreline to keep reflections aligned.
function skyline() {
  return paint(8192, 768, (c, w, h) => {
    const random = rng(921)
    c.fillStyle = '#050d22'
    c.fillRect(0, 600, w, h)
    for (let j = 0; j < 3; j++) {
      c.fillStyle = ['#223971', '#142758', '#081630'][j]
      c.beginPath()
      c.moveTo(0, h)
      for (let x = 0; x <= w; x++) {
        const y =
          525 +
          33 * j -
          (62 +
            39 * Math.sin(x * 0.009 + j * 7) +
            39 * Math.cos(x * 0.021 + j) +
            11 * Math.sin(x * 0.072) +
            6 * Math.cos(x * 0.12 + j) +
            random() * 5) *
            (1 - 0.16 * j)
        c.lineTo(x, y)
      }
      c.lineTo(w, h)
      c.fill()
    }
    // The open bay sits under the moon, with towers clustered on headlands.
    const colors = [
      '#ffb95a',
      '#ffe3a1',
      '#ff8f46',
      '#fff2d6',
      '#ffcb87',
      '#92c7ff',
    ]
    for (let j = 0; j < 4; j++) {
      for (let x = 0; x < w;) {
        const u = (x - w / 2) / 1304
        const peak =
          Math.exp(-((u + 0.21) ** 2) / 0.008) +
          0.85 * Math.exp(-((u + 0.73) ** 2) / 0.012) +
          0.55 * Math.cos(u * 6) ** 10
        const width = 6 + random() * 20
        const base = 569 + j * 10
        const height =
          (10 + random() ** 2 * 145 * peak + random() * 30) * (1 - j * 0.19)
        const y = Math.round(base - height)
        c.fillStyle = ['#18274a', '#121d3a', '#09162e', '#070e21'][j]
        c.fillRect(x, y, width, height + 5)
        if (height > 75) {
          c.fillRect(x + width * 0.25, y - 6, width * 0.5, 8)
          c.fillRect(x + width * 0.5, y - 19, 1, 16)
          c.fillStyle = '#ff534b'
          c.fillRect(x + width * 0.5, y - 20, 2, 2)
        }
        const tone = colors[Math.floor(random() * 6)]
        for (let row = y + 3; row < base; row += 4) {
          for (let col = x + 2; col < x + width - 1; col += 3.5) {
            if (random() < 0.49) continue
            c.fillStyle =
              random() < 0.6 ? tone : colors[Math.floor(random() * 6)]
            c.globalAlpha = 0.34 + random() * 0.66
            c.fillRect(col, row, 1.8, 1.9)
          }
        }
        c.globalAlpha = 1
        x += width + random() * 6
      }
    }
    for (let i = 0; i < 11500; i++) {
      const x = random() * w,
        y = 600 - random() ** 2 * 48
      c.shadowColor = '#ff7924'
      c.shadowBlur = 6
      c.fillStyle = colors[i % 5]
      c.fillRect(x, y, random() * 4, random() * 2.8)
    }
    c.shadowBlur = 0
    const g = c.createLinearGradient(0, 420, 0, 604)
    g.addColorStop(0, '#ff884000')
    g.addColorStop(1, '#ff792422')
    c.globalCompositeOperation = 'source-atop'
    c.fillStyle = g
    c.fillRect(0, 390, w, 214)
  })
}
export function coast(scene) {
  const sky = new T.TextureLoader().load(import.meta.env.BASE_URL + 'sky.webp')
  sky.wrapS = T.MirroredRepeatWrapping
  const city = skyline()
  city.wrapS = T.RepeatWrapping
  const material = new T.ShaderMaterial({
    uniforms: {
      sky: { value: sky },
      city: { value: city },
      moonAzimuth: { value: 0.403 },
      time: { value: 0 },
    },
    side: T.BackSide,
    depthWrite: false,
    vertexShader: `
 varying vec3 ray;
 void main(){
 ray=position;
 gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
 }`,
    fragmentShader: `
 varying vec3 ray;
 uniform sampler2D sky,city;
 uniform float time,moonAzimuth;
 float rand(vec2 p){
 vec3 p3=fract(vec3(p.xyx)*.1031);
 p3+=dot(p3,p3.yzx+33.33);
 return fract((p3.x+p3.y)*p3.z);
 }
 float noise(vec2 p){
 vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
 return mix(mix(rand(i),rand(i+vec2(1,0)),f.x),mix(rand(i+vec2(0,1)),rand(i+1.),f.x),f.y);
 }
 vec4 harbor(float a,float e){
 return texture2D(city,vec2(.5+a/6.283185,.21875+e*1.69765));
 }
 void main(){
 vec3 dir=normalize(ray);
 float a=atan(dir.x,-dir.z),e=asin(dir.y),y=e+.082;
 float dx=a+moonAzimuth;
 vec3 col=texture2D(sky, vec2(.5+a*.47746,.06+max(0.,e+.038)*1.53)).rgb*.82;
 vec2 moon=vec2(dx*1.054,(e-.163)-dx*.075);
 float d=length(moon);
 col+=vec3(.23,.44,.92)*(.37*exp(-d*7.)+.68*exp(-d*28.)+1.4*exp(-d*66.));
 float detail=noise(moon*115.)*.55+noise(moon*240.)*.24+noise(moon*485.)*.21;
 col=mix(col,vec3(.94,1.,1.06)*(.65+.67*detail),1.-smoothstep(.035,.036,d));
 float mist=noise(vec2(a*9.+time*.04,y*43.))*.5+noise(vec2(a*21.+time*.08,y*98.))*.25;
 if(y>0.){
 vec4 land=harbor(a,y);
 col=mix(col,land.rgb,land.a);
 col+=vec3(.055,.085,.165)*mist*exp(-abs(y-.058)*19.);
 }else{
 float depth=-y;
 vec2 p=vec2(a*88.,190./(depth+.24));
 float wave=noise(p+vec2(.0,time*1.7))*.6+noise(p*2.1-time)*.4;
 float ripple=wave-.5;
 col=vec3(.006,.022,.065)*(.28+wave*wave*2.)*exp(-depth*4.);
 vec3 ref=harbor(a+ripple*.068,depth*(.4+ripple)+abs(ripple)*.06).rgb;
 col+=ref*smoothstep(.35,.8,wave)*exp(-depth*19.)*.9;
 col+=vec3(.42,.72,1.)*exp(-abs(dx+ripple*.28)*19.)*smoothstep(.41,.77,wave)*exp(-depth*5.);
 col+=vec3(.025,.055,.12)*mist*exp(-depth*16.);
 }
 gl_FragColor=vec4(col,1.);
 #include <colorspace_fragment>
 }`,
  })
  const sphere = mesh(scene, new T.SphereGeometry(700, 64, 36), material)
  // Let opaque terrain and the car fill depth before shading the distant bay.
  sphere.renderOrder = 10
  return (camera, t) => {
    sphere.position.copy(camera.position)
    material.uniforms.moonAzimuth.value = Math.min(0.403, camera.aspect * 0.45)
    material.uniforms.time.value = t
  }
}
