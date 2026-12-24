import * as T from 'three'
import { rng, flat } from './art.js'
export function debris(scene) {
  const random = rng(315)
  const chips = new T.InstancedMesh(
    new T.OctahedronGeometry(1),
    flat(0xffffff),
    82,
  )
  const clouds = new T.InstancedMesh(
    new T.IcosahedronGeometry(1, 1),
    new T.MeshLambertMaterial({
      transparent: true,
      opacity: 0.58,
      depthWrite: false,
    }),
    20,
  )
  const fire = new T.PointLight(0xff7228, 0, 19)
  scene.add(chips, clouds, fire)
  chips.frustumCulled = clouds.frustumCulled = false
  const seeds = Array.from({ length: 82 }, () => [
    random() * 6.28,
    random(),
    random(),
    random(),
  ])
  const point = new T.Object3D(),
    c = new T.Color()
  function emit(pool, x, y, z, size, tint, k = 1) {
    point.position.set(x, y, z)
    point.scale.set(size * k, size, size)
    point.rotation.set(x, y, z)
    point.updateMatrix()
    pool.setMatrixAt(pool.count, point.matrix)
    pool.setColorAt(pool.count++, c.set(tint))
  }
  return (r, reduced) => {
    const fx = r.impactFx
    fire.intensity = chips.count = clouds.count = 0
    if (!fx || fx.age > 4.2) return
    const { x, y, z, age: t, strength, blast } = fx
    const duration = blast ? 2 : 0.8
    if (t < duration) {
      fire.position.set(x, y + 1.5, z)
      fire.intensity =
        (reduced ? 0 : 1) * (blast ? 920 : 64) * strength * Math.exp(-5 * t)
      for (let i = 0; i < (blast ? 82 : 27); i++) {
        const [a, b, h, f] = seeds[i]
        const d = (0.4 + t * (4 + 12 * b)) * strength
        const altitude = 1 + t * h * (blast ? 14 : 6) - 9.81 * t * t * 0.5
        if (altitude < 0) continue
        const size = (blast ? 0.06 : 0.027) * (1 - t / duration) * (1 + f)
        emit(
          chips,
          x + Math.cos(a) * d,
          y + altitude,
          z + Math.sin(a) * d,
          size,
          i % 3 === 0 ? 0x383737 : f > 0.5 ? 0xff6418 : 0xffd95d,
          3,
        )
      }
    }
    if (blast) {
      for (let i = 0; i < 20; i++) {
        const [a, b, h, f] = seeds[i]
        const d = 0.44 + b * t * 1.6
        const size =
          Math.min(1, t * 5 + 0.12) * (1.08 + b) * Math.max(0, 1 - t * 0.24)
        const tint =
          t < 0.38 + h * 0.51
            ? f > 0.4
              ? 0xff6b16
              : 0xffce40
            : f > 0.4
              ? 0x363741
              : 0x565158
        emit(
          clouds,
          x + Math.cos(a) * d + t * 0.7,
          y + 0.8 + t * (1.4 + h * 3),
          z + Math.sin(a) * d,
          size,
          tint,
        )
      }
    }
    for (const o of [chips, clouds]) {
      o.instanceMatrix.needsUpdate = true
      if (o.instanceColor) o.instanceColor.needsUpdate = true
    }
  }
}
