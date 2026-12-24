import * as T from 'three'
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js'
import { mesh, strip, paint as canvas, flat, glow } from './art.js'

// Real-time paint uses a horizon, luminous strip reflections and grazing clear coat.
// Keep the shader compatible with instance matrices used for other road users.
export function enamel(tint, glass = false) {
  const material = new T.MeshStandardMaterial({
    color: tint,
    roughness: glass ? 0.15 : 0.27,
    metalness: glass ? 0.48 : 0.32,
  })
  material.onBeforeCompile = (s) => {
    s.fragmentShader = s.fragmentShader.replace(
      '#include <opaque_fragment>',
      `
 vec3 R=reflect(-normalize(vViewPosition),normal);
 float edge=pow(1.-abs(dot(normal,normalize(vViewPosition))),3.);
 float horizon=exp(-abs(R.y-.13-.12*sin(R.x*6.))*14.);
 float glint=pow(max(dot(R,normalize(vec3(-.72,.57,.19))),0.),27.);
 vec3 shine=vec3(.58,.79,1.)*(.24*edge+.19*horizon+.5*glint);
 float sunlit=clamp(length(hemisphereLights[0].skyColor),.25,1.);
 outgoingLight+=(diffuseColor.rgb*(.18+.25*smoothstep(-.35,.8,R.y))+shine*${glass ? 1.15 : 0.77})*sunlit;
 #include <opaque_fragment>`,
    )
  }
  material.customProgramCacheKey = () =>
    glass ? 'automotive-glass' : 'automotive-coat'
  return material
}
export function rounded(group, m, w, h, d, x, y, z, r = 0.046) {
  return mesh(
    group,
    new RoundedBoxGeometry(w, h, d, 2, Math.min(w / 2, h / 2, d / 2, r)),
    m,
    x,
    y,
    z,
  )
}
export function tube(group, m, size, points) {
  const path = new T.CatmullRomCurve3(points.map((p) => new T.Vector3(...p)))
  return mesh(
    group,
    new T.TubeGeometry(path, Math.max(4, points.length * 3), size, 6),
    m,
  )
}
export function badge(
  group,
  text,
  x,
  y,
  z,
  width,
  height,
  back = '#111c28',
  ink = '#fff3d4',
) {
  const texture = canvas(384, 96, (c) => {
    c.fillStyle = back
    c.fillRect(0, 0, 384, 96)
    c.strokeStyle = ink
    c.lineWidth = 3
    c.strokeRect(4, 4, 376, 88)
    c.fillStyle = ink
    c.textAlign = 'center'
    c.font = 'italic 900 73px Arial'
    c.fillText(text, 192, 74, 356)
  })
  return mesh(
    group,
    new T.PlaneGeometry(width, height),
    flat(0xffffff, { map: texture }),
    x,
    y,
    z,
  )
}
// Loft a closed skin through rounded cross-sections rather than stacking blocks.
export function shell(group, m, rows, segments = 24) {
  const rings = rows.map(([z, w, low, high, shape = 0.45, x = 0]) =>
    Array.from({ length: segments + 1 }, (_, k) => {
      const a = (k * Math.PI * 2) / segments
      const curve = (v) => Math.sign(v) * Math.pow(Math.abs(v), shape)
      return [
        x + w * curve(Math.cos(a)),
        (low + high) * 0.5 + (high - low) * 0.5 * curve(Math.sin(a)),
        z,
      ]
    }),
  )
  for (const end of [0, rows.length - 1]) {
    const [z, , low, high, , x = 0] = rows[end]
    const center = Array.from({ length: segments + 1 }, () => [
      x,
      (low + high) / 2,
      z,
    ])
    if (!end) rings.unshift(center)
    else rings.push(center)
  }
  return strip(group, m, rings)
}
