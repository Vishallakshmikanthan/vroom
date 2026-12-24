import * as T from 'three'
import { mesh, box, flat, glow } from './art.js'
import { fleet } from './fleet.js'
import { height, depth } from './valley.js'
import { sportsCar } from './car.js'

function build(scene, spec) {
  const { id, kind, color, scale } = spec
  const car = new T.Group()
  scene.add(car)
  const metal = (color, roughness = 0.46) =>
    new T.MeshStandardMaterial({ color, roughness, metalness: 0.23 })
  const paint = metal(color),
    rubber = metal(0x10121a, 0.85),
    glass = metal(0x23364b, 0.18),
    trim = metal(0xb7c2c6),
    stripe = metal(0xf2ede0),
    lamp = flat(0xff3218),
    beam = flat(0xfff1c1)
  const part = (m, ...args) => box(car, m, ...args)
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
  const radius = monster ? 0.68 : big ? 0.445 : 0.365
  const length = id === 'bus' ? 7.3 : id === 'limo' ? 6.3 : big ? 5.05 : 4.34
  const width = big ? 2.24 : 1.89
  const cab = big ? 2.48 : 1.47
  const high = radius * 1.67
  const short = [
    'pickup',
    'monster',
    'mine',
    'rcTruck',
    'tractor',
    'truck',
    'fire',
  ].includes(id)
  if (air || water) {
    const sub = id === 'sub'
    const helicopter = ['heli', 'gunship', 'policeHeli'].includes(id)
    oval(paint, 0, 0.49, 0, 1.18, air ? 1.08 : 0.69, air ? 3.72 : 2.78)
    oval(glass, 0, 1.01, -0.86, 0.96, 0.63, air ? 2.16 : 1.29)
    if (water) {
      if (sub) {
        part(paint, 0.65, 0.84, 0.76, 0, 1.17, 0.43)
        part(trim, 0.1, 0.65, 0.1, 0, 1.78, 0.36)
      } else {
        part(paint, 2.28, 0.32, 3.25, 0, 0.52, 0.56)
        part(stripe, 2.31, 0.12, 3.3, 0, 0.645, 0.55)
        part(rubber, 0.58, 1.12, 0.48, 0, 0.21, 2.42)
        part(trim, 1.9, 0.08, 0.24, 0, 1.46, -0.6)
      }
    } else if (helicopter) {
      part(paint, 0.38, 0.48, 4.01, 0, 1.08, 3.83).rotation.x = -0.18
      part(paint, 0.26, 1.75, 0.86, 0, 1.79, 5.64)
      part(trim, 0.17, 1.25, 0.17, 0, 1.81, 0)
      rotor = new T.Group()
      car.add(rotor)
      rotor.position.y = 2.39
      for (const s of [-1, 1]) {
        box(rotor, rubber, 10.44, 0.075, 0.206, 0, 0, 0).rotation.y = s * 0.785
        part(trim, 0.13, 0.14, 3.97, s * 0.93, -0.59, -0.34)
        part(trim, 0.11, 0.92, 0.11, s * 0.93, -0.12, -0.22)
      }
    } else {
      part(paint, 10, 0.19, 1.82, 0, 0.42, 0.5)
      part(paint, 4.14, 0.16, 0.89, 0, 0.85, 3.4)
      part(paint, 0.19, 1.94, 1.28, 0, 1.49, 3.32).rotation.x = -0.43
      for (const s of [-1, 1]) {
        part(s < 0 ? lamp : beam, 0.12, 0.19, 0.32, 4.98 * s, 0.49, 0.53)
        oval(trim, s * 2.7, 0.1, 0.32, 0.43, 0.44, 1.49)
        if (id === 'floatplane')
          oval(paint, s * 0.93, -0.61, 0, 0.32, 0.27, 2.79)
        if (id === 'airliner' || id === 'transport')
          for (let n = 0; n < 8; n++)
            part(glass, 0.14, 0.25, 0.23, s * 1.13, 0.67, n * 0.34 - 1.2)
      }
    }
  } else {
    const slim = bike ? 0.42 : width
    for (const side of bike ? [0] : [-1, 1]) {
      for (const k of [-1, 1]) {
        const x = side * (slim * 0.5 - 0.043),
          z = k * (bike ? 0.91 : length * 0.328)
        const pivot = new T.Group()
        pivot.position.set(x, radius, z)
        car.add(pivot)
        wheels.push(pivot)
        const wide = bike ? 0.23 : monster ? 0.59 : 0.33
        for (const [rad, w, m] of [
          [radius, wide, rubber],
          [radius * 0.62, wide + 0.024, trim],
          [radius * 0.36, wide + 0.039, glass],
        ]) {
          mesh(pivot, new T.CylinderGeometry(rad, rad, w, 24), m).rotation.z =
            Math.PI / 2
        }
        for (let n = 0; n < 5; n++)
          box(pivot, trim, wide + 0.052, 0.055, radius * 0.91).rotation.x =
            (n * Math.PI) / 5
      }
    }
    if (bike) {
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
    } else {
      part(rubber, width * 0.88, 0.36, length, 0, high - 0.15, 0)
      part(paint, width, 0.6, length, 0, high + 0.26, 0)
      if (id === 'tank') {
        for (const s of [-1, 1])
          part(rubber, 0.56, 0.92, 4.88, 1.06 * s, 0.51, 0)
        part(paint, 2.65, 0.52, 4.8, 0, 1.11, 0)
        oval(paint, 0, 1.52, -0.045, 1.12, 0.63, 1.42)
        part(paint, 0.23, 0.24, 3.4, 0, 1.69, -2.68)
      } else if (['formula', 'buggy', 'hotrod'].includes(id)) {
        oval(glass, 0, high + 0.54, 0, 0.58, 0.42, 1.09)
        part(trim, 1.12, 0.32, 1.01, 0, high + 0.6, -1.21)
        part(paint, 2.24, 0.15, 0.61, 0, high + 0.98, 1.82)
      } else {
        const roof = high + cab - 0.4
        const size = short
          ? 1.96
          : big
            ? length * 0.92
            : ['hatch', 'mini'].includes(id)
              ? length * 0.74
              : length * 0.63
        const z = short ? -1.21 : big ? 0 : 0.17
        part(
          glass,
          width * 0.88,
          roof - high - 0.52,
          size,
          0,
          (roof + high + 0.49) * 0.5,
          z,
        )
        part(paint, width * 0.91, 0.152, size + 0.014, 0, roof, z)
        for (const s of [-1, 1]) {
          const count = id === 'bus' ? 7 : 3
          for (let n = 0; n < count; n++)
            part(
              paint,
              0.122,
              roof - high - 0.45,
              0.111,
              s * width * 0.43,
              (roof + high + 0.49) * 0.5,
              z + size * (n / (count - 1) - 0.5),
            )
          if (short)
            part(paint, 0.17, 0.56, 2.52, s * width * 0.45, high + 0.7, 1.2)
        }
        if (big && !short && id !== 'bus')
          part(
            paint,
            width * 0.91,
            1.61,
            length * 0.62,
            0,
            roof - 0.87,
            length * 0.19,
          )
        if (id === 'truck' || id === 'fire')
          part(
            id === 'fire' ? paint : trim,
            width,
            2.1,
            2.66,
            0,
            high + 1.1,
            1.16,
          )
        if (id === 'fire')
          for (let n = 0; n < 11; n++)
            part(trim, 1.02, 0.12, 0.08, 0, roof + 0.19, n * 0.34 - 1.58)
        if (id === 'taxi' || id === 'ice')
          part(beam, 0.91, 0.36, 0.38, 0, roof + 0.22, z)
        if (id === 'mine')
          part(paint, 2.57, 1.43, 2.83, 0, high + 1.19, 1.09).rotation.x = 0.18
        if (['racer', 'rocket', 'rally', 'sport', 'rc'].includes(id)) {
          part(rubber, 2.04, 0.11, 0.43, 0, high + 1.03, 1.87)
          for (const s of [-1, 1])
            part(rubber, 0.14, 0.53, 0.15, 0.67 * s, high + 0.79, 1.87)
          part(stripe, 0.36, 0.04, size, 0, roof + 0.09, z)
        }
      }
      for (const s of [-1, 1]) {
        part(
          beam,
          0.51,
          0.16,
          0.045,
          s * width * 0.32,
          high + 0.34,
          -length * 0.505,
        )
        part(
          lamp,
          0.58,
          0.17,
          0.061,
          s * width * 0.32,
          high + 0.34,
          length * 0.505,
        )
        part(trim, 0.23, 0.13, 0.21, s * width * 0.53, high + 0.62, -1.16)
        part(trim, 0.041, 0.1, length * 0.89, s * width * 0.504, high + 0.07, 0)
        if (id === 'rocket') oval(beam, 0.51 * s, high, 2.21, 0.21, 0.21, 0.12)
      }
      part(glass, 0.81, 0.26, 0.061, 0, high + 0.22, -length * 0.503)
      part(stripe, 0.46, 0.146, 0.072, 0, high + 0.14, length * 0.505)
    }
  }
  if (
    [
      'patrol',
      'policeHeli',
      'armored',
      'policeBike',
      'fire',
      'rescue',
    ].includes(id)
  ) {
    for (const side of [-1, 1]) {
      const y = air || water ? 1.71 : bike ? 1.05 : high + cab - 0.18
      const tint = side > 0 ? 0x267dff : 0xff2525
      part(flat(tint), 0.41, 0.17, 0.29, side * 0.23, y, -0.17)
      blinks.push(glow(car, side * 0.23, y + 0.13, -0.17, 2, 2, tint))
    }
  }
  car.scale.setScalar(scale)
  car.traverse((o) => {
    if (o.isMesh) o.castShadow = true
  })
  return {
    car,
    update(r) {
      if (rotor) rotor.rotation.y = r.climate.elapsed * 31
      for (const w of wheels)
        w.rotation.set(
          -r.wheelAngle,
          w.position.z < 0 ? -r.steer * 0.38 : 0,
          0,
          'YXZ',
        )
      blinks.forEach(
        (b, i) =>
          (b.material.opacity =
            Math.sin(r.climate.elapsed * 10 + Math.PI * i) > 0 ? 1.54 : 0),
      )
      lamp.color.set(r.brakeForce ? 0xff6444 : 0xe62114)
    },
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
    headlights.intensity = r.walking || r.model === 'coupe' ? 0 : 690
    headlights.position.set(
      r.x + Math.sin(r.heading) * 2.7,
      height(r.x, r.z) + r.altitude + 1.16,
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
