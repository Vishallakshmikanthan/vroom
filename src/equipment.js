import * as T from 'three'
import { mesh, box, flat } from './art.js'
import { tube, badge, rounded, shell } from './panels.js'

// Accessories share the body builder's hardpoints, in unscaled model space.
export function equipment({
  car,
  id,
  paint,
  rubber,
  trim,
  glass,
  lamp,
  beam,
  oval,
  part,
}) {
  const pipe = (m, r, ...points) => tube(car, m, r, points)
  const bar = (...args) => box(car, ...args)
  const ring = (m, x, y, z, r, t) =>
    mesh(car, new T.TorusGeometry(r, t, 8, 28), m, x, y, z)
  const sides = [-1, 1]
  if (id === 'sub') {
    ring(trim, 0, 0.32, 2.99, 0.65, 0.074)
    part(paint, 0.108, 0.84, 0.71, 0, 0.84, 2.22).rotation.x = 0.28
  }
  if (id === 'rescue') {
    part(paint, 2.05, 0.122, 1.26, 0, 1.96, 0.21)
    badge(car, 'MARINE  12', 0, 1.83, 0.846, 1.13, 0.242)
    pipe(trim, 0.023, [0, 2.01, 0.51], [0, 3.05, 0.51])
  }
  for (const s of sides) {
    if (id === 'rescue') {
      pipe(
        trim,
        0.045,
        [s * 0.85, 0.68, -0.68],
        [s * 0.887, 1.93, -0.35],
        [s * 0.887, 1.93, 0.71],
        [s * 0.93, 0.61, 1.14],
      )
      ring(flat(0xff6124), s * 0.794, 1.117, 1.41, 0.262, 0.069)
    }
    if (id === 'speedboat') {
      part(
        paint,
        0.609,
        0.61,
        0.24,
        s * 0.483,
        0.942,
        0.629,
        0.105,
      ).rotation.x = 0.15
      pipe(
        trim,
        0.04,
        [s * 0.952, 0.614, 1.83],
        [s * 0.94, 1.03, 1.98],
        [s * 0.77, 1.083, 2.35],
      )
      part(rubber, 0.54, 0.053, 1.11, s * 0.454, 0.639, 1.73)
    }
    if (id === 'policeHeli') {
      part(beam, 0.51, 0.23, 0.256, s * 0.61, -0.297, -1.88)
      part(trim, 0.37, 0.259, 1.47, s * 1.14, -0.31, 0.22)
      pipe(rubber, 0.032, [s * 0.174, 1.53, 4.51], [s * 0.177, 2.28, 4.93])
    }
    if (id === 'gunship') {
      part(paint, 1.52, 0.124, 0.87, s * 1.548, 0.391, 0.114)
      for (const x of [1.84, 2.12]) {
        pipe(rubber, 0.113, [s * x, 0.21, -1.02], [s * x, 0.21, 1.09])
        ring(trim, s * x, 0.21, 1.08, 0.107, 0.017)
      }
    }
    if (id === 'heli') {
      oval(paint, 1.35 * s, -0.34, 0.25, 0.35, 0.277, 1.51)
      pipe(
        trim,
        0.03,
        [s * 1.2, 0.211, 0],
        [s * 1.34, 0.119, 1.11],
        [s * 1.104, -0.48, 1.19],
      )
    }
    if (id === 'jet') {
      part(paint, 0.122, 1.73, 1.077, s * 0.659, 1.486, 3.169).rotation.set(
        0.44,
        0,
        -0.37 * s,
      )
      ring(flat(0xff933e), s * 0.52, 0.532, 3.017, 0.296, 0.034)
    }
    if (id === 'airliner') {
      part(paint, 0.107, 1.038, 0.574, s * 6.133, 1.078, 1.058).rotation.set(
        0.46,
        0,
        -0.19 * s,
      )
      pipe(
        trim,
        0.055,
        [s * 0.93, 0.35, -1.57],
        [s * 0.9, 0.33, 1.44],
        [s * 0.461, 0.63, 3.71],
      )
    }
    if (id === 'transport') {
      oval(paint, s * 0.923, 0.04, 1.134, 0.312, 0.411, 1.787)
      pipe(trim, 0.043, [s * 0.562, 0.138, 2.66], [s * 0.328, 0.52, 3.55])
    }
    if (id === 'plane') {
      pipe(trim, 0.056, [s * 0.463, 0.041, -1.382], [s * 0.926, -0.613, -1.161])
      oval(rubber, s * 0.93, -0.612, -1.161, 0.108, 0.287, 0.282)
      oval(paint, s * 0.93, -0.482, -1.161, 0.144, 0.161, 0.432)
    }
    if (id === 'floatplane')
      part(rubber, 0.259, 0.448, 0.097, s * 0.919, -0.949, 2.39)
    if (id === 'policeBike') {
      part(paint, 0.268, 0.471, 0.694, s * 0.33, 0.852, 0.78)
      part(trim, 0.289, 0.071, 0.701, s * 0.33, 1.033, 0.783)
      part(lamp, 0.196, 0.042, 0.042, s * 0.33, 0.944, 1.144)
    }
    if (id === 'bike') {
      oval(paint, s * 0.269, 0.712, -0.423, 0.113, 0.347, 0.489)
      pipe(
        trim,
        0.023,
        [s * 0.293, 0.641, -0.311],
        [s * 0.37, 0.82, -0.548],
        [s * 0.267, 1.011, -0.91],
      )
    }
    if (id === 'trail') {
      part(paint, 0.26, 0.131, 0.177, s * 0.339, 1.242, -0.683)
      pipe(trim, 0.035, [s * 0.181, 0.48, 0.725], [s * 0.201, 0.958, 0.323])
    }
  }
  if (id === 'trail')
    part(paint, 0.291, 0.077, 0.98, 0, 0.993, 0.919).rotation.x = -0.149
  if (id === 'policeBike') badge(car, 'POLICE', 0, 1.058, 0.999, 0.387, 0.115)
}
export function bodyKit({
  car,
  id,
  paint,
  rubber,
  glass,
  trim,
  lamp,
  beam,
  top,
  belt,
  L,
  W,
  b,
}) {
  const part = (...args) => rounded(car, ...args)
  const bar = (...args) => box(car, ...args)
  const pipe = (m, r, ...points) => tube(car, m, r, points)
  const white = flat(0xebe9d9)
  const plate = (txt, y, z, w, h) => badge(car, txt, 0, y, z, w, h)
  const sides = [-1, 1]
  const end = L * 0.978 + 0.107
  if (id === 'rc' || id === 'rcTruck') {
    pipe(
      rubber,
      0.018,
      [0.418, top - 0.17, b - 0.12],
      [0.44, top + 1.04, b + 0.22],
    )
    part(beam, 0.045, 0.109, 0.044, 0.44, top + 1.041, b + 0.22)
  }
  if (id === 'rally' || id === 'monster' || id === 'pickup') {
    const y = top + 0.114
    part(rubber, 1.55, 0.116, 0.235, 0, y, -0.231)
    for (let i = -2; i <= 2; i++)
      part(beam, 0.226, 0.135, 0.123, i * 0.286, y + 0.057, -0.316)
  }
  if (id === 'mine') {
    shell(car, paint, [
      [-0.051, 1.08, belt, belt + 1.18, 0.18],
      [0.49, 1.25, belt, belt + 1.35, 0.21],
      [1.98, 1.25, belt, belt + 1.35, 0.19],
      [2.72, 1.22, belt + 0.8, belt + 1.27, 0.18],
    ])
    part(rubber, 2.18, 0.088, 1.71, 0, belt + 1.323, 1.19)
  }
  if (id === 'fire') {
    for (let i = -7; i <= 7; i++)
      bar(trim, 1.041, 0.057, 0.061, 0, belt + 1.929, 0.1 + i * 0.291)
    plate('ENGINE  07', belt + 1.29, L + 0.032, 1, 0.242)
  }
  if (id === 'truck')
    plate('VALLEY   FREIGHT', belt + 1.1, L + 0.03, 1.49, 0.369)
  if (id === 'bus') {
    part(trim, 1.58, 0.232, 2.47, 0, top + 0.151, 1.011, 0.09)
    for (let i = 0; i < 9; i++)
      bar(rubber, 1.11, 0.023, 0.083, 0, top + 0.27, 0.311 + i * 0.181)
    plate('36   DOWNTOWN', top - 0.499, end + 0.021, 1.42, 0.28)
  }
  if (id === 'ice') {
    mesh(
      car,
      new T.ConeGeometry(0.275, 0.699, 18),
      flat(0xfdb15c),
      0,
      top + 0.377,
      1.309,
    ).rotation.z = Math.PI
    mesh(car, new T.SphereGeometry(0.32, 22, 14), white, 0, top + 0.744, 1.309)
    plate('GELATO', top - 0.509, end + 0.021, 1.02, 0.29)
  }
  if (id === 'parcel' || id === 'armored' || id === 'monsterVan') {
    plate(
      { parcel: 'EXPRESS', armored: 'SECURITY', monsterVan: 'TIDAL   4X4' }[id],
      top - 0.554,
      end + 0.031,
      1.14,
      0.26,
    )
  }
  if (id === 'patrol') plate('POLICE', belt - 0.137, L + 0.059, 0.642, 0.156)
  if (id === 'sedan') part(trim, 1.38, 0.044, 0.094, 0, belt + 0.034, L - 0.192)
  if (id === 'mini')
    part(white, 1.421, 0.068, 0.968, 0, top + 0.049, b - 0.471, 0.031)
  if (id === 'rocket') {
    for (const i of [-1, 0, 1]) {
      const x = i * 0.382
      tube(car, trim, 0.185, [
        [x, 0.91, L - 0.69],
        [x, 0.926, L + 0.229],
      ])
      mesh(car, new T.CircleGeometry(0.162, 24), rubber, x, 0.926, L + 0.233)
      mesh(
        car,
        new T.TorusGeometry(0.114, 0.021, 6, 20),
        flat(0xff9c35),
        x,
        0.926,
        L + 0.239,
      )
    }
  }
  for (const s of sides) {
    const x = s * W
    if (id === 'racer' || id === 'rc') {
      part(rubber, 0.082, 0.549, 0.18, s * 0.674, belt + 0.264, L - 0.091)
      part(paint, 0.055, 0.288, 0.613, x, belt + 0.583, L - 0.084)
      if (s === 1)
        part(
          rubber,
          2 * W,
          0.069,
          0.394,
          0,
          belt + 0.582,
          L - 0.084,
        ).rotation.x = -0.179
    }
    if (id === 'classic' || id === 'sport') {
      for (const u of [0.493, 0.783]) {
        mesh(
          car,
          new T.CircleGeometry(0.135, 22),
          rubber,
          x * u,
          belt - 0.211,
          L + 0.074,
        )
        mesh(
          car,
          new T.TorusGeometry(0.092, 0.022, 8, 24),
          lamp,
          x * u,
          belt - 0.211,
          L + 0.08,
        )
      }
      if (id === 'classic')
        bar(
          white,
          0.212,
          0.021,
          1.53,
          s * 0.236,
          belt - 0.009,
          -L + 0.994,
        ).rotation.x = -0.046
      else
        for (let i = 0; i < 3; i++)
          bar(
            glass,
            0.034,
            0.231,
            0.063,
            x * 0.983,
            belt - 0.265,
            0.51 + i * 0.12,
          ).rotation.x = 0.45
    }
    if (id === 'hatch' || id === 'limo')
      pipe(
        trim,
        0.023,
        [x * 0.709, top - 0.019, -0.42],
        [x * 0.728, top + 0.064, 0],
        [x * 0.728, top + 0.066, b - 0.18],
        [x * 0.709, top - 0.01, b],
      )
    if (id === 'van' || id === 'monsterVan' || id === 'armored') {
      pipe(
        trim,
        0.042,
        [x * 0.681, top, -1.63],
        [x * 0.684, top + 0.187, -1.451],
        [x * 0.684, top + 0.187, 1.793],
        [x * 0.681, top, 2],
      )
      for (let i = -2; i <= 2; i++)
        bar(
          rubber,
          0.05,
          0.077,
          1.197,
          x * 0.955,
          top - 0.62 + i * 0.166,
          0.528,
        )
    }
    if (id === 'parcel' || id === 'van' || id === 'armored') {
      bar(trim, 0.035, 1.671, 0.044, s * 0.18, top - 1.041, end + 0.019)
      for (const y of [0.29, 1.19, 1.88])
        bar(rubber, 0.131, 0.084, 0.058, s * 0.18, top - y, end + 0.032)
    }
    if (id === 'pickup' || id === 'monster' || id === 'rcTruck') {
      pipe(
        trim,
        0.063,
        [x * 0.812, belt + 0.327, 1.224],
        [x * 0.822, top + 0.146, 0.192],
        [-x * 0.822, top + 0.146, 0.192],
      )
      if (s === 1)
        for (let i = -4; i <= 4; i++)
          bar(rubber, 0.063, 0.05, 2.04, i * 0.183, belt + 0.036, L * 0.47)
    }
    if (id === 'truck' || id === 'fire' || id === 'mine') {
      pipe(
        trim,
        0.097,
        [x * 0.91, belt, -0.37],
        [x * 0.99, top + 0.29, -0.336],
        [x * 0.99, top + 0.39, -0.153],
      )
      for (let i = 0; i < 5; i++)
        bar(
          trim,
          0.074,
          0.915,
          0.081,
          x * 1.117,
          belt + 0.719,
          0.393 + i * 0.39,
        )
    }
    if (id === 'patrol' || id === 'taxi' || id === 'limo')
      bar(
        id === 'patrol' ? white : trim,
        0.041,
        0.081,
        L * 0.893,
        x * 0.97,
        belt - 0.316,
        0.06,
      )
  }
}
