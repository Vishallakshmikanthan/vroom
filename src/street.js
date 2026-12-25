import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'
import { coachwork, enamel } from './coachwork.js'
import { hasKit } from './sunset.js'
import * as T from 'three'
import { height } from './valley.js'
import { flat } from './art.js'
// Batch moving parts by geometry and material. One draw per batch regardless of population.
export function street(scene) {
  const frame = new T.Object3D(),
    part = new T.Object3D(),
    matrix = new T.Matrix4(),
    color = new T.Color()
  const solid = new T.MeshStandardMaterial({ roughness: 0.52, metalness: 0.15 })
  const cube = new T.BoxGeometry()
  const batches = {}
  function batch(id, shape, mat, count) {
    const obj = new T.InstancedMesh(shape, mat, count)
    obj.instanceMatrix.setUsage(T.DynamicDrawUsage)
    obj.frustumCulled = false
    obj.castShadow = !mat.isMeshBasicMaterial
    obj.receiveShadow = true
    scene.add(obj)
    batches[id] = obj
  }
  batch('body', cube, solid, 1024)
  batch(
    'tyre',
    new T.CylinderGeometry(0.34, 0.34, 0.23, 14).rotateZ(Math.PI / 2),
    solid,
    192,
  )
  batch('head', new T.SphereGeometry(1, 8, 6), solid, 128)

  function put(id, tint, x, y, z, w, h, d, pitch = 0) {
    const obj = batches[id]
    if (obj.count >= obj.instanceMatrix.count) return
    part.position.set(x, y, z)
    part.scale.set(w, h, d)
    part.rotation.set(pitch, 0, 0)
    part.updateMatrix()
    matrix.multiplyMatrices(frame.matrix, part.matrix)
    obj.setMatrixAt(obj.count, matrix)
    obj.setColorAt(obj.count++, color.set(tint))
  }
  const jackets = [0xc65133, 0x187d9a, 0xe6ae39, 0x32365e, 0x96507f, 0x448567]
  const paints = [
    0xc14c39, 0xf6e9d1, 0xa1abb4, 0x1b434f, 0xffb240, 0x21334e, 0x5598cb,
  ]
  // Bake the same formed panels used by the garage into material batches.
  for (const id of ['sedan', 'hatch', 'van']) {
    const car = new T.Group(),
      big = id === 'van'
    const materials = {
      paint: enamel(0xffffff),
      glass: enamel(0x17253a, true),
      trim: solid,
      rubber: solid,
      lamp: flat(0xff2a1b),
      beam: flat(0xfff2d5),
    }
    coachwork({
      car,
      spec: { id },
      ...materials,
      radius: 0.365,
      length: 4.34,
      width: 1.89,
      big,
      short: false,
      traffic: true,
    })
    const chunks = { paint: [], glass: [], black: [], lamp: [], beam: [] }
    for (const o of car.children) {
      o.updateMatrix()
      const g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry
      g.applyMatrix4(o.matrix)
      g.deleteAttribute('uv')
      const key = Object.keys(materials).find(
        (k) => materials[k] === o.material,
      )
      chunks[
        ['paint', 'glass', 'lamp', 'beam'].includes(key) ? key : 'black'
      ].push(g)
    }
    for (const [k, geos] of Object.entries(chunks))
      batch(id + k, mergeGeometries(geos), materials[k] ?? solid, 24)
  }
  return (r, rear) => {
    for (const obj of Object.values(batches)) obj.count = 0
    const forwardX = Math.sin(r.heading),
      forwardZ = -Math.cos(r.heading)
    for (const a of r.actors) {
      if (a.rival && hasKit()) continue
      const { x, z, heading, id } = a
      if (!rear && !r.tow && (x - r.x) * forwardX + (z - r.z) * forwardZ < -28)
        continue
      if ((x - r.x) ** 2 + (z - r.z) ** 2 > (a.walk ? 150 : 285) ** 2) continue
      const dx = Math.sin(heading),
        dz = -Math.cos(heading)
      const slope = (height(x + dx, z + dz) - height(x - dx, z - dz)) * 0.5
      frame.position.set(x, height(x, z) + 0.025, z)
      frame.rotation.set(a.walk ? 0 : Math.atan(slope), -heading, 0, 'YXZ')
      frame.updateMatrix()
      if (a.walk) {
        const swing = 0.52 * Math.sin(a.p * 2.8),
          coat = jackets[id % jackets.length],
          skin = [0xba7851, 0x824b37, 0xe1ab78][id % 3]
        put('body', coat, 0, 1.12, 0, 0.43, 0.65, 0.27)
        put('head', skin, 0, 1.62, -0.02, 0.154, 0.192, 0.149)
        put('head', 0x392c29, 0, 1.72, 0.006, 0.167, 0.12, 0.16)
        for (const s of [-1, 1]) {
          put(
            'body',
            0x273547,
            s * 0.112,
            0.45,
            s * swing * 0.36,
            0.17,
            0.83,
            0.19,
            -s * swing,
          )
          put(
            'body',
            0x212431,
            s * 0.112,
            0.095,
            s * swing * 0.74 - 0.04,
            0.182,
            0.14,
            0.29,
          )
          put(
            'body',
            coat,
            s * 0.274,
            1.124,
            -s * swing * 0.29,
            0.135,
            0.61,
            0.19,
            s * swing,
          )
          put(
            'head',
            skin,
            s * 0.274,
            0.82,
            -s * swing * 0.57,
            0.081,
            0.109,
            0.087,
          )
        }
        continue
      }
      const model = id % 4 === 0 ? 'van' : id % 3 === 0 ? 'hatch' : 'sedan'
      for (const [key, tint] of [
        ['paint', paints[id % paints.length]],
        ['glass', 0xffffff],
        ['black', 0x1b232c],
        ['lamp', a.braking ? 0xffffff : 0xb8685d],
        ['beam', 0xffffff],
      ]) {
        put(model + key, tint, 0, 0, 0, 1, 1, 1)
      }
      for (const s of [-1, 1]) {
        for (const b of [-1, 1]) {
          put('tyre', 0x101217, 0.893 * s, 0.36, b * 1.45, 1, 1, 1)
          put('tyre', 0xaab3c1, 1.006 * s, 0.36, b * 1.45, 1, 0.58, 0.58)
        }
      }
    }
    for (const obj of Object.values(batches)) {
      obj.instanceMatrix.needsUpdate = true
      if (obj.instanceColor) obj.instanceColor.needsUpdate = true
    }
  }
}
