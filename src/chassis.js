import * as T from 'three'
import { mesh, box, glow } from './art.js'
import { shell, tube, badge } from './coachwork.js'

export const bespoke = new Set([
  'formula',
  'tank',
  'tractor',
  'hotrod',
  'buggy',
])

// These machines have exposed running gear or tracks, so construct the
// chassis from the axle line out instead of reusing a passenger cabin.
export function chassis({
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
}) {
  const pipe = (m, r, ...points) => tube(car, m, r, points)
  const skin = (m, ...rows) => shell(car, m, rows)
  const bar = (m, ...args) => box(car, m, ...args)
  const sides = [-1, 1]
  const drum = (m, x, y, z, r, d) =>
    mesh(
      car,
      new T.CylinderGeometry(r, r, d, 24).rotateZ(Math.PI / 2),
      m,
      x,
      y,
      z,
    )
  if (id === 'tank') {
    const tracks = []
    const turret = new T.Group()
    car.add(turret)

    for (const s of sides) {
      part(rubber, 0.6, 0.97, 4.97, s * 1.11, 0.516, 0, 0.315)
      for (let n = -3; n <= 3; n++) {
        const y = Math.abs(n) === 3 ? 0.595 : 0.44
        drum(paint, s * 1.382, y, n * 0.652, 0.312, 0.15)
        drum(rubber, s * 1.452, y, n * 0.652, 0.23, 0.046)
        drum(trim, s * 1.479, y, n * 0.652, 0.097, 0.027)
        const spoke = bar(paint, 0.019, 0.066, 0.427, s * 1.482, y, n * 0.652)
        tracks.push({ spoke, s })
      }
      for (let n = -10; n <= 10; n++)
        bar(
          rubber,
          0.637,
          0.09,
          0.146,
          s * 1.11,
          0.068 + 0.243 * Math.max(0, Math.abs(n) - 9),
          n * 0.229,
        )
      for (let j = -1; j <= 1; j++)
        part(paint, 0.78, 0.38, 1.48, s * 1.112, 1.1, j * 1.54).rotation.z =
          s * 0.13
      part(lamp, 0.24, 0.116, 0.06, s * 1.18, 1.14, 2.31)
      part(beam, 0.285, 0.13, 0.078, s * 1.16, 1.13, -2.31)
      tube(turret, trim, 0.017, [
        [s * 0.69, 1.95, 0.98],
        [s * 0.76, 3.3, 1.26],
      ])
    }
    skin(
      paint,
      [-2.53, 0.78, 0.79, 0.92],
      [-1.36, 1.18, 0.5, 1.49, 0.26],
      [1.9, 1.16, 0.48, 1.43, 0.26],
      [2.44, 0.9, 0.81, 1.3],
    )
    shell(turret, paint, [
      [-1.59, 0.44, 1.48, 1.78],
      [-0.71, 1.07, 1.39, 2.24, 0.32],
      [0.97, 1.03, 1.4, 2.23, 0.28],
      [1.4, 0.86, 1.56, 2.12, 0.29],
    ])
    const barrel = new T.Group()
    turret.add(barrel)
    barrel.position.y = 1.86
    tube(barrel, paint, 0.132, [
      [0, 0, -0.87],
      [0, 0, -4.23],
    ])
    tube(barrel, rubber, 0.167, [
      [0, 0, -3.84],
      [0, 0, -4.32],
    ])
    const flash = glow(barrel, 0, 0, -4.38, 2.95, 2.95, 0xff9828, 0)
    mesh(
      turret,
      new T.CylinderGeometry(0.44, 0.47, 0.14, 24),
      paint,
      -0.29,
      2.28,
      0.23,
    )
    box(turret, glass, 0.37, 0.165, 0.21, 0.43, 2.285, -0.31)
    for (let i = 0; i < 7; i++)
      bar(rubber, 1.31, 0.05, 0.042, 0, 1.446, 1.45 + i * 0.074)
    badge(turret, 'A  04', 0, 1.83, 1.41, 0.53, 0.17)
    return (r) => {
      const { aim, cooldown } = r.combat
      const recoil = r.walking ? 0 : Math.max(0, (cooldown - 0.77) / 0.19)
      turret.rotation.y = aim && cooldown > 0 ? r.heading - aim.heading : 0
      barrel.rotation.x =
        aim && cooldown > 0 ? Math.min(1.12, Math.max(-0.17, aim.pitch)) : 0.072
      barrel.position.z = recoil * 0.31
      flash.material.opacity = 2.9 * recoil ** 3
      for (const { spoke, s } of tracks)
        spoke.rotation.x =
          (-r.wheelAngle * 0.445 + s * 1.11 * r.heading) / 0.312
    }
  }
  const tractor = id === 'tractor',
    bug = id === 'buggy',
    formula = id === 'formula'
  const axle = length * 0.328
  for (const s of sides) {
    for (const k of sides) {
      for (const y of [0.29, 0.56])
        pipe(
          trim,
          0.034,
          [0, y, k * axle - 0.25],
          [s * 0.91, 0.37, k * axle],
          [0, y, k * axle + 0.25],
        )
    }
  }
  if (tractor) {
    part(rubber, 1.36, 0.46, 3.41, 0, 0.64, 0)
    skin(
      paint,
      [-1.99, 0.44, 0.72, 1.17],
      [-1.81, 0.55, 0.64, 1.39],
      [-0.09, 0.58, 0.69, 1.44],
    )
    part(glass, 1.49, 1.44, 1.42, 0, 1.77, 0.57, 0.18)
    part(paint, 1.69, 0.137, 1.63, 0, 2.49, 0.57)
    for (const s of sides) {
      for (const z of [-0.095, 1.24])
        pipe(paint, 0.056, [s * 0.71, 1.04, z], [s * 0.71, 2.48, z])
      part(paint, 0.62, 0.121, 1.43, s * 0.96, 1.53, 1.17)
      part(lamp, 0.239, 0.09, 0.055, s * 1.01, 1.53, 1.89)
      part(beam, 0.26, 0.115, 0.09, s * 0.59, 2.49, -0.247)
      for (let i = 0; i < 3; i++)
        bar(trim, 0.344, 0.033, 0.52, s * 0.802, 0.42 + i * 0.204, -0.177)
    }
    pipe(
      rubber,
      0.066,
      [0.48, 1.17, -0.55],
      [0.48, 2.41, -0.55],
      [0.48, 2.53, -0.71],
    )
    pipe(trim, 0.08, [0, 0.68, 1.39], [0, 0.48, 2.06])
    badge(car, 'FIELD  61', 0, 1.43, 1.31, 0.64, 0.175)
    return
  }
  if (formula) {
    skin(
      rubber,
      [-2, 0.3, 0.082, 0.145],
      [-1, 0.89, 0.079, 0.16],
      [1.31, 0.86, 0.08, 0.161],
      [2, 0.52, 0.082, 0.319],
    )
    skin(
      paint,
      [-2.37, 0.123, 0.202, 0.302],
      [-1.76, 0.156, 0.207, 0.446],
      [-0.45, 0.367, 0.113, 0.794],
      [0.63, 0.429, 0.125, 0.817],
      [1.83, 0.201, 0.19, 0.579],
    )
    skin(
      paint,
      [0.34, 0.27, 0.51, 1.06],
      [0.68, 0.25, 0.55, 1.18],
      [1.78, 0.082, 0.36, 0.71],
    )
    oval(rubber, 0, 0.762, -0.031, 0.32, 0.124, 0.535)
    oval(stripe, 0, 0.91, -0.049, 0.217, 0.234, 0.227)
    oval(glass, 0, 0.931, -0.147, 0.224, 0.12, 0.185)
    pipe(
      rubber,
      0.026,
      [-0.268, 0.89, 0.34],
      [-0.34, 0.952, -0.19],
      [0, 0.951, -0.517],
      [0.34, 0.952, -0.19],
      [0.268, 0.89, 0.34],
    )
    for (const s of sides) {
      skin(
        paint,
        [-0.58, 0.136, 0.16, 0.46, 0.35, s * 0.563],
        [-0.379, 0.321, 0.141, 0.63, 0.41, s * 0.558],
        [0.46, 0.27, 0.14, 0.531, 0.59, s * 0.535],
        [1.21, 0.158, 0.16, 0.274, 0.6, s * 0.422],
      )
      part(rubber, 0.086, 0.74, 0.24, 0.189 * s, 0.697, 1.806)
      part(paint, 0.062, 0.384, 0.627, 0.911 * s, 1.053, 1.875)
      part(paint, 0.057, 0.227, 0.443, 1.05 * s, 0.211, -2.138)
      pipe(trim, 0.021, [0.27 * s, 0.69, -0.4], [0.57 * s, 0.791, -0.373])
      oval(glass, 0.578 * s, 0.8, -0.373, 0.11, 0.046, 0.064)
    }
    for (const i of [0, 1]) {
      part(
        i ? stripe : rubber,
        2.09,
        0.047,
        0.298,
        0,
        0.153 + i * 0.098,
        -2.229 + i * 0.16,
      ).rotation.x = -0.16
      part(
        i ? paint : rubber,
        1.85,
        0.073,
        0.31,
        0,
        1.014 + i * 0.132,
        1.793 + i * 0.179,
      ).rotation.x = -0.19
    }
    badge(car, 'V R O O M', 0, 1.091, 2.15, 1.48, 0.218)
    part(lamp, 0.118, 0.163, 0.057, 0, 0.362, 1.983)
    return
  }
  if (bug) {
    skin(
      paint,
      [-1.95, 0.443, 0.447, 0.62],
      [-0.98, 0.761, 0.258, 0.842],
      [0.77, 0.792, 0.274, 0.895],
      [1.75, 0.589, 0.482, 0.756],
    )
    for (const s of sides) {
      pipe(
        rubber,
        0.057,
        [s * 0.693, 0.53, -1.51],
        [s * 0.72, 0.84, -0.928],
        [s * 0.611, 1.565, -0.29],
        [s * 0.62, 1.61, 0.45],
        [s * 0.717, 0.809, 1.571],
      )
      pipe(
        trim,
        0.042,
        [s * 0.69, 0.501, -1],
        [s * 0.813, 0.887, 0.09],
        [s * 0.64, 1.596, 0.51],
      )
      pipe(trim, 0.043, [s * 0.641, 1.58, 0.48], [-s * 0.727, 0.82, 1.26])
      part(rubber, 0.464, 0.726, 0.191, s * 0.335, 1.034, 0.34).rotation.x =
        0.19
      part(lamp, 0.29, 0.116, 0.063, s * 0.561, 0.665, 1.772)
      for (const x of [0.207, 0.532])
        oval(beam, x * s, 1.75, -0.291, 0.131, 0.134, 0.11)
    }
    part(paint, 1.37, 0.078, 0.9, 0, 1.616, 0.073)
    mesh(
      car,
      new T.TorusGeometry(0.31, 0.122, 10, 28),
      rubber,
      0,
      0.982,
      1.516,
    ).rotation.x = -0.73
    pipe(
      rubber,
      0.059,
      [-0.68, 0.7, 1.59],
      [-0.68, 0.44, 1.945],
      [0.68, 0.44, 1.945],
      [0.68, 0.7, 1.59],
    )
  } else {
    skin(
      paint,
      [-0.45, 0.541, 0.271, 0.89],
      [0.34, 0.718, 0.201, 1.035],
      [1.558, 0.76, 0.25, 0.907],
      [1.903, 0.619, 0.382, 0.849],
    )
    part(glass, 1.268, 0.621, 1.18, 0, 1.094, 0.31, 0.178)
    part(paint, 1.362, 0.104, 1.247, 0, 1.369, 0.344, 0.051)
    part(trim, 0.824, 0.744, 1.313, 0, 0.698, -1.176)
    part(rubber, 0.739, 0.639, 0.055, 0, 0.693, -1.848)
    for (let i = -5; i <= 5; i++)
      bar(trim, 0.024, 0.58, 0.039, i * 0.063, 0.688, -1.886)
    oval(trim, 0, 1.153, -1.196, 0.306, 0.121, 0.47)
    for (const s of sides) {
      for (const z of [-0.198, 0.835])
        pipe(paint, 0.054, [s * 0.621, 0.861, z], [s * 0.612, 1.34, z])
      oval(beam, s * 0.591, 0.788, -1.748, 0.141, 0.141, 0.166)
      for (let n = 0; n < 4; n++)
        pipe(
          trim,
          0.056,
          [s * 0.348, 0.87, -1.55 + 0.23 * n],
          [s * 0.568, 0.741, -1.54 + 0.23 * n],
          [s * 0.713, 0.311, -1.19 + 0.23 * n],
          [s * 0.752, 0.331, 0.849],
        )
      oval(lamp, s * 0.529, 0.705, 1.896, 0.089, 0.089, 0.043)
    }
    badge(car, 'V8  32', 0, 0.581, 1.92, 0.435, 0.142)
  }
}
