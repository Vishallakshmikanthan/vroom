import * as T from 'three'
import { hasKit } from './sunset.js'
import { build } from './models.js'
import { fleet } from './fleet.js'
import { flat, glow, mesh, box } from './art.js'
import { badge } from './panels.js'
import { height } from './valley.js'

// Allocate only during a pursuit. Reuse the detailed garage rigs and keep
// independent suspension / lights per slot when reinforcements arrive.
function interceptor(scene, id) {
  const rig = build(scene, fleet[id])
  const { car } = rig
  const air = id === 'policeHeli',
    heavy = id === 'armored'
  const equipped = id === 'patrol' && hasKit()
  const y = air ? 1.84 : heavy ? 2.733 : 1.63
  const light = []
  for (const s of [-1, 1]) {
    const color = s > 0 ? 0xff143f : 0x156aff
    const beacon = glow(car, s * 0.365, y + 0.12, 0, 4.3, 2.84, color)
    const strobe = glow(
      car,
      s * 0.261,
      air ? 0.24 : 0.64,
      air ? -2.81 : heavy ? -2.64 : -2.46,
      2.32,
      1.71,
      color,
    )
    if (equipped) beacon.visible = false
    light.push([beacon, strobe])
    if (!air && !equipped) {
      const sign = badge(
        car,
        'POLICE',
        0,
        0.784,
        0,
        1.21,
        0.273,
        '#f4f5fa',
        '#0e1930',
      )
      sign.rotation.y = (s * Math.PI) / 2
      sign.position.x = s * (heavy ? 1.12 : 0.959)
      box(
        car,
        flat(0x111725),
        0.067,
        0.575,
        0.14,
        s * 0.489,
        0.49,
        heavy ? -2.58 : -2.461,
      )
    }
  }
  if (!air && !equipped)
    box(
      car,
      flat(0x14191f),
      1.34,
      0.071,
      0.15,
      0,
      0.561,
      heavy ? -2.638 : -2.525,
    )
  const bar = new T.Group()
  scene.add(bar)
  box(bar, flat(0x101522), 1, 0.088, 0.014)
  const hp = mesh(
    bar,
    new T.PlaneGeometry(0.95, 0.051),
    flat(0xff4152),
    0,
    0,
    0.011,
  )
  const motion = {
    climate: null,
    suspension: Array.from({ length: 4 }, () => ({ travel: 0 })),
    steer: 0,
    wheelAngle: 0,
  }
  return {
    car,
    bar,
    move(r, u, camera, reduced) {
      const { x, z, heading } = u
      const dx = Math.sin(heading),
        dz = -Math.cos(heading)
      const grade = air
        ? -0.09
        : Math.atan((height(x + dx, z + dz) - height(x - dx, z - dz)) * 0.5)
      car.position.set(x, u.y - (air ? 0 : 0.89), z)
      car.rotation.set(grade, -heading, 0, 'YXZ')
      motion.climate = r.climate
      motion.reduced = reduced || u.stun > 0
      motion.wheelAngle = (x * dx + z * dz) / 0.37
      rig.update(motion)
      light.forEach((pair, i) => {
        const brightness = u.stun
          ? 0.06
          : reduced
            ? 0.84
            : Math.sin(r.climate.elapsed * 15 + i * Math.PI + u.id) > 0.06
              ? 1.76
              : 0.19
        for (const sprite of pair) sprite.material.opacity = brightness
      })
      bar.position.set(x, u.y + (air ? 3.46 : heavy ? 2.68 : 1.7), z)
      bar.quaternion.copy(camera.quaternion)
      bar.scale.setScalar(
        Math.max(1.51, bar.position.distanceTo(camera.position) * 0.064),
      )
      hp.scale.x = Math.max(0, u.hp / u.max)
      hp.position.x = (hp.scale.x - 1) * 0.475
      hp.material.color.set(u.stun ? 0x40eaff : 0xff4557)
    },
  }
}
export function interceptors(scene) {
  const pools = { patrol: [], policeHeli: [], armored: [] }
  return (r, camera, reduced) => {
    for (const pool of Object.values(pools))
      for (const rig of pool) rig.car.visible = rig.bar.visible = false
    for (const u of r.combat.units) {
      if (u.hp <= 0) continue
      const id = u.air ? 'policeHeli' : u.heavy ? 'armored' : 'patrol'
      const pool = pools[id]
      let rig = pool.find((rig) => !rig.car.visible)
      if (!rig) {
        rig = interceptor(scene, id)
        pool.push(rig)
      }
      rig.car.visible = rig.bar.visible = true
      rig.move(r, u, camera, reduced)
    }
  }
}
