import { equipment } from './equipment.js'
import { airMarine } from './airMarine.js'
import { chassis, bespoke } from './chassis.js'
import { enamel, rounded, tube, badge, coachwork } from './coachwork.js'
import * as T from 'three'
import { mesh, box, flat, glow } from './art.js'
import { fleet } from './fleet.js'
import { height } from './valley.js'
import { sportsCar } from './car.js'

function build(scene, spec) {
  const { id, kind, color, scale } = spec
  const car = new T.Group()
  scene.add(car)
  const metal = (color, roughness = 0.46) =>
    new T.MeshStandardMaterial({ color, roughness, metalness: 0.23 })
  const paint = enamel(color),
    rubber = metal(0x10121a, 0.85),
    glass = enamel(0x17253a, true),
    trim = metal(0xb7c2c6),
    stripe = metal(0xf2ede0),
    lamp = flat(0xff3218),
    beam = flat(0xfff1c1)
  const part = (m, ...args) => rounded(car, m, ...args)
  function oval(m, x, y, z, w, h, d) {
    const g = mesh(car, new T.SphereGeometry(1, 20, 12), m, x, y, z)
    g.scale.set(w, h, d)
    return g
  }
  const wheels = [],
    blinks = []
  let rotor
  const bike = kind === 'bike',
    big = kind === 'truck',
    water = kind === 'boat',
    air = kind === 'air'
  const monster = id.startsWith('monster') || id === 'mine'
  const radius = monster ? 0.68 : id === 'tractor' ? 0.71 : big ? 0.445 : 0.365
  const length =
    {
      bus: 7.3,
      limo: 6.3,
      mini: 3.74,
      hatch: 4.04,
      classic: 4.93,
      rally: 4.17,
      sedan: 4.66,
      patrol: 4.79,
      taxi: 4.6,
      formula: 4.79,
      buggy: 4.16,
      tractor: 3.78,
      rocket: 4.88,
      hotrod: 4.2,
      van: 4.8,
      parcel: 5.42,
      rcTruck: 4.54,
    }[id] ?? (big ? 5.05 : 4.34)
  const width = big
    ? 2.24
    : ['sport', 'racer', 'formula', 'rocket'].includes(id)
      ? 2.08
      : 1.89
  const cab = big ? 2.48 : 1.47
  const high = radius * 1.67
  const short = [
    'tank',
    'pickup',
    'monster',
    'mine',
    'rcTruck',
    'tractor',
    'truck',
    'fire',
  ].includes(id)
  if (air || water) {
    rotor = airMarine({
      id,
      car,
      paint,
      glass,
      trim,
      stripe,
      rubber,
      lamp,
      beam,
      part,
      oval,
      water,
    })
  } else {
    const slim = bike ? 0.42 : width
    for (const side of id === 'tank' ? [] : bike ? [0] : [-1, 1]) {
      for (const k of [-1, 1]) {
        const x = side * (slim * 0.5 - 0.043),
          z = k * (bike ? 0.91 : length * 0.328)
        const pivot = new T.Group()
        const size =
          id === 'tractor' && k < 0 ? 0.64 : id === 'hotrod' && k > 0 ? 1.26 : 1
        pivot.scale.setScalar(size)
        pivot.position.set(x, radius * size, z)
        car.add(pivot)
        wheels.push(pivot)
        const wide = bike
          ? 0.23
          : monster || id === 'tractor'
            ? 0.59
            : id === 'formula' && k > 0
              ? 0.49
              : 0.33
        for (const [rad, w, m] of [
          [radius, wide, rubber],
          [radius * 0.62, wide + 0.024, trim],
          [radius * 0.36, wide + 0.039, glass],
        ]) {
          mesh(pivot, new T.CylinderGeometry(rad, rad, w, 24), m).rotation.z =
            Math.PI / 2
        }
        for (const face of side ? [side] : [-1, 1]) {
          const rim = mesh(
            pivot,
            new T.TorusGeometry(radius * 0.62, 0.02, 7, 28),
            trim,
            face * (wide * 0.5 + 0.021),
            0,
            0,
          )
          rim.rotation.y = Math.PI / 2
          if (monster || id === 'tractor' || id === 'buggy' || id === 'trail')
            for (let k = 0; k < 24; k++) {
              const theta = (k * Math.PI) / 12
              box(
                pivot,
                rubber,
                wide * 1.03,
                0.036,
                0.072,
                0,
                Math.cos(theta) * radius,
                Math.sin(theta) * radius,
              ).rotation.x = theta
            }
        }
        for (let n = 0; n < 5; n++)
          box(pivot, trim, wide + 0.052, 0.055, radius * 0.91).rotation.x =
            (n * Math.PI) / 5
      }
    }
    if (bike) {
      for (const s of [-1, 1]) {
        tube(car, trim, 0.042, [
          [s * 0.118, 0.368, -0.91],
          [s * 0.136, 0.84, -0.79],
          [s * 0.306, 1.22, -0.62],
        ])
        tube(car, rubber, 0.041, [
          [s * 0.147, 0.421, 0.86],
          [s * 0.188, 0.531, 0.07],
          [s * 0.153, 0.71, -0.62],
        ])
        tube(car, trim, 0.069, [
          [s * 0.194, 0.483, 0.11],
          [s * 0.24, 0.51, 0.62],
          [s * 0.248, 0.674, 1.049],
        ])
        oval(rubber, s * 0.25, 0.68, 1.091, 0.063, 0.064, 0.071)
        oval(glass, s * 0.428, 1.29, -0.789, 0.102, 0.047, 0.061)
      }
      badge(car, 'VROOM', 0, 0.772, 1.131, 0.312, 0.089)
      glow(car, 0, 0.9, 0.849, 1.21, 0.42, 0xff1431, 0.89)
      oval(paint, 0, 0.66, 0, 0.32, 0.39, 0.88)
      part(rubber, 0.41, 0.18, 0.88, 0, 0.98, 0.24)
      part(paint, 0.43, 0.68, 0.38, 0, 0.82, -0.79).rotation.x = 0.33
      part(beam, 0.35, 0.16, 0.1, 0, 0.97, -1)
      part(lamp, 0.34, 0.12, 0.17, 0, 0.91, 0.78)
      oval(rubber, 0, 1.32, -0.12, 0.309, 0.49, 0.29).rotation.x = -0.39
      oval(paint, 0, 1.81, -0.34, 0.237, 0.252, 0.26)
      oval(glass, 0, 1.84, -0.434, 0.241, 0.143, 0.194)
      for (const s of [-1, 1]) {
        part(rubber, 0.148, 0.18, 0.72, s * 0.305, 1.41, -0.39).rotation.x =
          -0.36
        part(glass, 0.17, 0.71, 0.28, s * 0.339, 0.86, 0.12).rotation.x = 0.4
      }
    } else if (bespoke.has(id)) {
      chassis({
        id,
        car,
        paint,
        glass,
        trim,
        stripe,
        rubber,
        lamp,
        beam,
        part,
        oval,
        length,
      })
    } else {
      coachwork({
        car,
        spec,
        paint,
        trim,
        glass,
        rubber,
        lamp,
        beam,
        radius,
        length,
        width,
        short,
        big,
      })
    }
  }
  if (['policeHeli', 'policeBike', 'fire', 'rescue'].includes(id)) {
    for (const side of [-1, 1]) {
      const y = air || water ? 1.71 : bike ? 1.05 : high + cab - 0.18
      const tint = side > 0 ? 0x267dff : 0xff2525
      part(flat(tint), 0.41, 0.17, 0.29, side * 0.23, y, -0.17)
      blinks.push(glow(car, side * 0.23, y + 0.13, -0.17, 2, 2, tint))
    }
  }
  if (air || bike || water)
    equipment({ car, id, paint, rubber, trim, glass, lamp, beam, oval, part })
  car.scale.setScalar(scale)
  car.traverse((o) => {
    if (o.isMesh) o.castShadow = true
  })
  return {
    car,
    update(r) {
      if (rotor) rotor(r.climate.elapsed)
      wheels.forEach((w, i) => {
        w.position.y = radius * w.scale.y + r.suspension[i].travel / scale
        w.rotation.set(
          -r.wheelAngle / w.scale.y,
          w.position.z < 0 ? -r.steer * 0.38 : 0,
          0,
          'YXZ',
        )
      })
      blinks.forEach(
        (b, i) =>
          (b.material.opacity =
            Math.sin(r.climate.elapsed * 10 + Math.PI * i) > 0 ? 1.54 : 0),
      )
      lamp.color.set(r.brakeForce ? 0xff6444 : 0xe62114)
    },
  }
}
// Deform only body panels in vehicle coordinates. Recompute from the original
// vertices so repairs are reversible and repeated hits cannot accumulate drift.
function damageBody(car, r) {
  const level = Math.round(r.damage / 4)
  if ((car.userData.dent ?? 0) === level) return
  car.userData.dent = level
  const side = r.dentSide,
    end = r.dentEnd
  const v = new T.Vector3()
  for (const part of car.children) {
    if (!part.isMesh || part.material.transparent) continue
    part.updateMatrix()
    const inverse = part.matrix.clone().invert()
    const pos = part.geometry.attributes.position
    const clean = (part.userData.original ??= pos.array.slice())
    for (let i = 0; i < pos.count; i++) {
      v.fromArray(clean, i * 3).applyMatrix4(part.matrix)
      const crush =
        Math.max(0, v.z * end - 1.24) * level * 0.018 * (1 + side * v.x * 0.36)
      v.z -= end * crush
      v.y += Math.sin(v.x * 8 + v.y * 7) * crush * 0.4
      v.x += crush * 0.13 * Math.sin(v.y * 11)
      v.applyMatrix4(inverse)
      pos.setXYZ(i, v.x, v.y, v.z)
    }
    pos.needsUpdate = true
  }
}
export function motorPool(scene) {
  const cache = new Map([['coupe', sportsCar(scene)]])
  cache.get('coupe').car.traverse((o) => {
    if (o.isMesh && !o.material.transparent) o.castShadow = true
  })
  const headlights = new T.SpotLight(0xe7f4ff, 690, 48, 0.47, 0.73, 1.86)
  scene.add(headlights, headlights.target)
  const person = new T.Group()
  scene.add(person)
  const legs = []
  for (const s of [-1, 1]) {
    const leg = box(
      person,
      flat(0x273953),
      0.188,
      0.86,
      0.22,
      s * 0.116,
      0.46,
      0,
    )
    legs.push(leg)
    box(person, flat(0xce5931), 0.156, 0.68, 0.2, s * 0.32, 1.21, 0)
  }
  box(person, flat(0xc85828), 0.49, 0.74, 0.29, 0, 1.22, 0)
  mesh(person, new T.SphereGeometry(0.193, 14, 10), flat(0xba865d), 0, 1.75, 0)
  mesh(
    person,
    new T.SphereGeometry(0.21, 14, 10, 0, Math.PI * 2, 0, 1.3),
    flat(0x1c242f),
    0,
    1.79,
    0,
  )
  return (r) => {
    if (!cache.has(r.model)) cache.set(r.model, build(scene, fleet[r.model]))
    const current = cache.get(r.model)
    for (const { car } of cache.values()) car.visible = car === current.car
    person.visible = r.walking
    current.update(r, r.brakeForce)
    damageBody(current.car, r)
    headlights.intensity = r.walking || r.model === 'coupe' ? 0 : 690
    headlights.position.set(
      r.x + Math.sin(r.heading) * 2.7,
      height(r.x, r.z) + r.altitude + r.clearance + 1.16,
      r.z - Math.cos(r.heading) * 2.7,
    )
    headlights.target.position.set(
      r.x + Math.sin(r.heading) * 18,
      headlights.position.y - 1,
      r.z - Math.cos(r.heading) * 18,
    )
    if (!r.walking) return current.car
    const p = r.parked
    current.car.position.set(p.x, height(p.x, p.z), p.z)
    current.car.rotation.set(0, -p.heading, 0)
    legs.forEach(
      (leg, i) => (leg.rotation.x = Math.sin(r.s * 2.5 + i * Math.PI) * 0.47),
    )
    return person
  }
}
