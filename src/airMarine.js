import * as T from 'three'
import { mesh, glow, strip } from './art.js'
import { tube, badge, shell } from './coachwork.js'

export function airMarine({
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
}) {
  const red = lamp,
    green = new T.MeshBasicMaterial({ color: 0x1cff88 })
  const rotors = []
  function propeller(x, y, z, r, axis, num) {
    const hub = new T.Group()
    hub.position.set(x, y, z)
    car.add(hub)
    const bearing = new T.Group()
    hub.add(bearing)
    if (axis === 'y') hub.rotation.x = -Math.PI / 2
    if (axis === 'x') hub.rotation.y = Math.PI / 2
    for (let n = 0; n < num; n++) {
      const blade = new T.Group()
      blade.rotation.z = (n * 2 * Math.PI) / num
      bearing.add(blade)
      shell(blade, rubber, [
        [-0.042, r * 0.034, 0, r, 0.48],
        [-0.012, r * 0.032, 0, r, 0.44],
        [0.031, r * 0.027, 0, r, 0.5],
      ])
      mesh(
        blade,
        new T.BoxGeometry(r * 0.05, r * 0.048, 0.065),
        stripe,
        0,
        r * 0.959,
        0,
      )
    }
    mesh(
      bearing,
      new T.CylinderGeometry(r * 0.067, r * 0.056, 0.22, 18).rotateX(
        Math.PI / 2,
      ),
      trim,
    )
    rotors.push(bearing)
  }
  const pipe = (...args) => tube(car, ...args)
  function engine(x, y, z, r) {
    const g = new T.Group()
    g.position.set(x, y, z)
    g.scale.setScalar(r)
    car.add(g)
    shell(g, trim, [
      [-1.8, 0.72, -0.73, 0.73, 1],
      [-1.71, 0.83, -0.83, 0.83, 1],
      [0.8, 0.84, -0.84, 0.84, 1],
      [1.53, 0.66, -0.66, 0.66, 1],
    ])
    mesh(g, new T.TorusGeometry(0.64, 0.075, 9, 28), trim, 0, 0, 1.54)
    mesh(g, new T.CircleGeometry(0.609, 28), rubber, 0, 0, 1.551)
    mesh(
      g,
      new T.ConeGeometry(0.276, 0.64, 16).rotateX(Math.PI * 0.5),
      glass,
      0,
      0,
      1.79,
    )
  }
  if (water) {
    if (id === 'sub') {
      shell(car, paint, [
        [-2.8, 0.16, 0.19, 0.42, 1],
        [-2.24, 0.85, -0.54, 1.17, 1],
        [-1.34, 1.07, -0.72, 1.42, 1],
        [0.98, 1.1, -0.76, 1.42, 1],
        [2.55, 0.47, -0.16, 0.74, 1],
        [2.87, 0.29, 0.02, 0.51, 1],
      ])
      oval(glass, 0, 0.69, -1.52, 0.98, 0.855, 1.17)
      part(paint, 0.54, 0.81, 0.84, 0, 1.58, 0.12)
      pipe(trim, 0.058, [
        [0, 1.93, 0.13],
        [0, 2.34, 0.13],
        [0, 2.39, -0.19],
      ])
      part(paint, 3.12, 0.11, 0.61, 0, 0.31, 1.93)
      propeller(0, 0.32, 2.98, 0.57, 'z', 5)
    } else {
      const slices = [
        [-3.26, 0.034, 0.68],
        [-2.59, 0.57, 0.49],
        [-1.72, 0.986, 0.33],
        [-0.39, 1.16, 0.24],
        [1.47, 1.19, 0.17],
        [2.63, 1.031, 0.08],
      ]
      for (const s of [-1, 1]) {
        strip(
          car,
          paint,
          slices.map(([z, w, h]) => [
            [0, -0.54 + h, z],
            [s * w * 0.79, h - 0.37, z],
            [s * w, h + 0.4, z],
            [s * w * 0.96, h + 0.55, z],
            [0, h + 0.43, z],
          ]),
        )
        pipe(
          stripe,
          0.061,
          slices.map(([z, w, h]) => [s * w * 0.98, h + 0.466, z]),
        )
        pipe(
          trim,
          0.027,
          slices.map(([z, w, h]) => [s * w * 0.91, h + 0.84, z]),
        )
        for (const [z, w, h] of slices.slice(1))
          pipe(trim, 0.021, [
            [s * w * 0.94, h + 0.52, z],
            [s * w * 0.91, h + 0.84, z],
          ])
        part(rubber, 0.48, 0.88, 0.513, s * 0.524, 0.25, 2.67)
        part(paint, 0.525, 0.413, 0.534, s * 0.524, 0.53, 2.699)
        badge(car, 'V8', s * 0.524, 0.538, 2.977, 0.29, 0.105)
        part(s < 0 ? red : green, 0.121, 0.063, 0.284, s * 1.135, 0.81, -0.46)
        oval(stripe, s * 0.48, 0.852, 0.524, 0.34, 0.41, 0.242)
      }
      shell(car, glass, [
        [-1.56, 0.784, 0.721, 0.854],
        [-0.99, 0.93, 0.715, 1.405],
        [-0.49, 0.981, 0.72, 1.394],
      ])
      pipe(trim, 0.034, [
        [-0.979, 0.673, 0.063],
        [-0.951, 1.379, -0.432],
        [0, 1.46, -0.974],
        [0.951, 1.379, -0.432],
        [0.979, 0.673, 0.063],
      ])
      part(stripe, 2.13, 0.34, 0.196, 0, 0.43, 2.46)
      badge(
        car,
        id === 'rescue' ? 'COAST PATROL' : 'VROOM',
        0,
        0.506,
        2.565,
        0.53,
        0.143,
      )
    }
  } else if (['heli', 'gunship', 'policeHeli'].includes(id)) {
    shell(car, paint, [
      [-2.83, 0.29, 0.21, 0.64, 1],
      [-2.15, 1.025, -0.32, 1.44, 0.91],
      [-1.14, 1.236, -0.53, 1.76, 0.81],
      [0.722, 1.193, -0.49, 1.75, 0.76],
      [1.78, 0.841, -0.172, 1.43, 1],
      [2.83, 0.38, 0.539, 1.32, 1],
      [5.78, 0.104, 1.23, 1.61, 0.92],
    ])
    oval(glass, 0, 0.976, -1.91, 1.125, 0.798, 1.021)
    pipe(trim, 0.09, [
      [0, 1.75, 0],
      [0, 2.33, 0],
    ])
    propeller(0, 2.327, 0, 5.06, 'y', 4)
    propeller(0.241, 1.69, 5.48, 0.84, 'x', 5)
    part(paint, 0.156, 1.91, 0.738, 0, 1.83, 5.504).rotation.x = 0.365
    part(lamp, 0.136, 0.135, 0.165, 0, 2.731, 5.772)
    glow(car, 0, 2.763, 5.812, 0.768, 0.728, 0xff1818, 0.97)
    for (const s of [-1, 1]) {
      oval(glass, 1.08 * s, 0.939, -0.384, 0.189, 0.561, 1.055)
      engine(0.572 * s, 1.51, 0.85, 0.49)
      pipe(trim, 0.057, [
        [0.82 * s, 0.14, -1],
        [1.09 * s, -0.85, -1],
        [1.09 * s, -0.85, 1.03],
        [0.82 * s, 0.13, 1.03],
      ])
      pipe(rubber, 0.087, [
        [1.09 * s, -0.664, -2.22],
        [1.09 * s, -0.85, -1.7],
        [1.09 * s, -0.85, 1.76],
      ])
      pipe(stripe, 0.037, [
        [1.197 * s, 0.329, -1],
        [1.177 * s, 0.388, 0.77],
        [0.809 * s, 0.616, 1.83],
        [0.276 * s, 1.002, 3.855],
      ])
      if (id === 'gunship') engine(s * 1.53, 0.115, 0.51, 0.32)
    }
    part(paint, 2.21, 0.096, 0.47, 0, 1.11, 4.647)
  } else {
    const jet = id === 'jet',
      large = id === 'airliner' || id === 'transport',
      span = jet ? 3.39 : large ? 6.12 : 4.32
    const w = large ? 0.91 : jet ? 0.61 : 0.676
    shell(car, paint, [
      [-4.96, 0.041, 0.404, 0.498, 1],
      [-4.211, w * 0.59, 0.014, 0.855, 1],
      [-3.373, w * 0.926, -0.219, 1.216, 1],
      [-1.896, w, -0.421, 1.423, 1],
      [1.521, w, -0.402, 1.409, 1],
      [3.293, w * 0.625, 0.193, 1.314, 1],
      [4.861, 0.136, 0.682, 1.09, 1],
    ])
    oval(glass, 0, 1.058, -2.31, w * 0.862, 0.563, 1.26)
    const wing = (s, y, z, width, chord, sweep) => {
      const rows = [0, 0.13, 0.63, 0.925, 0.982, 1].map((t) => {
        const x = s * width * t,
          mid = y + 0.36 * t * t,
          p = z + sweep * t,
          c = chord * (1 - t * 0.72)
        return [
          [x, mid, p - c],
          [x, mid + 0.113, p - 0.52 * c],
          [x, mid + 0.087, p + 0.12 * c],
          [x, mid, p + c * 0.71],
          [x, mid - 0.084, p - 0.084 * c],
          [x, mid, p - c],
        ]
      })
      strip(car, paint, rows)
      pipe(
        trim,
        0.018,
        rows.map((k) => k[0]),
      )
      pipe(
        rubber,
        0.011,
        rows.map((k) => k[2]),
      )
    }
    for (const s of [-1, 1]) {
      wing(s, 0.32, -0.217, span, jet ? 2.17 : 1.38, jet ? 2.17 : 1.122)
      wing(s, 0.854, 3.577, span * 0.413, 0.743, 0.658)
      part(
        s === 1 ? green : red,
        0.076,
        0.086,
        0.181,
        span * s,
        0.672,
        jet ? 1.99 : 0.952,
      )
      if (id === 'airliner')
        for (let n = 0; n < 12; n++)
          oval(
            glass,
            s * w * 0.996,
            0.71,
            n * 0.343 - 2.14,
            0.098,
            0.142,
            0.111,
          )
      if (id === 'transport') {
        engine(s * 4.19, 0.128, 0.218, 0.46)
        propeller(s * 4.19, 0.128, -0.632, 1.163, 'z', 4)
      }
      if (large) engine(s * 2.58, -0.095, 0.048, 0.613)
      if (jet) engine(s * 0.52, 0.532, 2.063, 0.601)
      if (id === 'floatplane') {
        oval(paint, s * 0.92, -0.74, 0, 0.29, 0.33, 2.85)
        pipe(trim, 0.057, [
          [0.38 * s, 0.045, -1.45],
          [0.92 * s, -0.72, -1.45],
          [0.92 * s, -0.72, 1.53],
          [0.38 * s, 0.045, 1.53],
        ])
      }
      if (id === 'plane')
        pipe(trim, 0.04, [
          [0.55 * s, 0.14, 0.294],
          [2.37 * s, 0.45, 0.479],
        ])
    }
    if (!large && !jet) propeller(0, 0.435, -4.64, 1.34, 'z', 3)
    if (!jet) part(paint, 0.157, 2.09, 1.048, 0, 1.839, 3.992).rotation.x = 0.45
    if (!jet) part(lamp, 0.127, 0.112, 0.208, 0, 2.776, 4.438)
    if (!jet) glow(car, 0, 2.81, 4.46, 0.78, 0.78, 0xff1a17)
  }
  return (t) => rotors.forEach((o, i) => (o.rotation.z = t * (i ? 38 : 21)))
}
