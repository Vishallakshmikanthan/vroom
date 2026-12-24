import * as T from 'three'
import { rng } from './art.js'
// Space colonisation. Each surviving attraction point pulls its nearest growing tip.
export function orchard() {
  const rand = rng(4920),
    up = new T.Vector3(0, 1, 0)
  const root = new T.Vector3(0, 0.34, 0)
  const nodes = [root],
    edges = [[new T.Vector3(0, -0.056, 0), root]]
  let points = Array.from({ length: 31 }, () => {
    const a = rand() * 6.28,
      r = Math.sqrt(rand()) * 0.31
    return new T.Vector3(
      r * Math.cos(a),
      0.66 + rand() * 0.28 - r * 0.45,
      r * Math.sin(a),
    )
  })
  for (let n = 0; n < 10; n++) {
    const pulls = new Map()
    points = points.filter((q) => {
      let nearest = root
      for (const p of nodes)
        if (p.distanceToSquared(q) < nearest.distanceToSquared(q)) nearest = p
      if (q.distanceTo(nearest) < 0.106) return false
      if (!pulls.has(nearest)) pulls.set(nearest, new T.Vector3())
      pulls.get(nearest).add(q.clone().sub(nearest).normalize())
      return true
    })
    for (const [p, force] of pulls) {
      const next = p.clone().addScaledVector(force.normalize(), 0.084)
      nodes.push(next)
      edges.push([p, next])
    }
  }
  const pos = [],
    colors = []
  function add(shape, color) {
    const g = shape.index ? shape.toNonIndexed() : shape
    const c = new T.Color(color)
    pos.push(...g.attributes.position.array)
    for (let k = 0; k < g.attributes.position.count; k++)
      colors.push(c.r, c.g, c.b)
  }
  for (const [p, q] of edges) {
    const v = q.clone().sub(p),
      w = 0.026 * (1 - q.y)
    const geo = new T.CylinderGeometry(w, w * 1.35, v.length() + 0.012, 5)
    geo.applyQuaternion(
      new T.Quaternion().setFromUnitVectors(up, v.normalize()),
    )
    add(
      geo.translate((p.x + q.x) / 2, (p.y + q.y) / 2, (p.z + q.z) / 2),
      0x51342a,
    )
    if (q.y < 0.48 || edges.some(([start]) => start === q)) continue
    add(
      new T.IcosahedronGeometry(0.115 + rand() * 0.06)
        .scale(1, 0.79, 1)
        .translate(...q.toArray()),
      rand() > 0.5 ? 0xff9fba : 0xe97996,
    )
    for (let k = 0; k < 9; k++) {
      const a = k * 2.4
      add(
        new T.OctahedronGeometry(0.029 + rand() * 0.03).translate(
          q.x + 0.127 * Math.cos(a),
          q.y + rand() * 0.17 - 0.04,
          q.z + 0.127 * Math.sin(a),
        ),
        rand() > 0.4 ? 0xffdece : 0xff9bb5,
      )
    }
  }
  const g = new T.BufferGeometry()
  g.setAttribute('position', new T.Float32BufferAttribute(pos, 3))
  g.setAttribute('color', new T.Float32BufferAttribute(colors, 3))
  g.computeVertexNormals()
  const mat = new T.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.85,
    side: T.DoubleSide,
  })
  // Thin petals transmit warm backlight. Keep the bark opaque.
  mat.onBeforeCompile = (s) => {
    s.fragmentShader = s.fragmentShader.replace(
      '#include <opaque_fragment>',
      `
 #if NUM_DIR_LIGHTS > 0
 float back=pow(max(0.,dot(-normal,directionalLights[0].direction)),1.6);
 outgoingLight+=directionalLights[0].color*diffuseColor.rgb*step(.28,diffuseColor.r)*(.065+.16*back);
 #endif
 #include <opaque_fragment>`,
    )
  }
  return [g, mat]
}
