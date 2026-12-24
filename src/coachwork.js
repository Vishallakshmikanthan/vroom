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
  mesh(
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
export function coachwork({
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
  traffic = false,
}) {
  const { id } = spec
  const hatch = ['hatch', 'mini', 'rally'].includes(id),
    sport = ['sport', 'racer', 'rocket', 'rc'].includes(id)
  const pickup = ['pickup', 'rcTruck', 'monster', 'mine'].includes(id)
  const van = big && !short
  const bus = id === 'bus',
    classic = id === 'classic'
  const W = width / 2,
    L = length / 2,
    base = radius * 0.68
  const belt = radius * 1.42 + (big ? 0.67 : sport ? 0.33 : 0.475)
  const top =
    belt + (big ? (pickup ? 0.69 : 1.29) : sport ? 0.41 : hatch ? 0.63 : 0.52)
  // Keep the same curved silhouette on AI vehicles and omit hidden bevels
  // on their trim. A single beveled fastener can cost more than a tyre.
  const part = traffic
    ? (m, w, h, d, x, y, z) => mesh(car, new T.BoxGeometry(w, h, d), m, x, y, z)
    : (...args) => rounded(car, ...args)
  const pipe = (...args) => tube(car, ...args)
  const graphite = flat(0x0a1017)
  const warm = flat(0xffc7ac)
  const mirror = (m, x, y, z, w, h, d) => {
    const g = mesh(car, new T.SphereGeometry(1, 16, 9), m, x, y, z)
    g.scale.set(w, h, d)
    return g
  }
  // Taper both ends, pull the sill inward between axles, raise muscular shoulders.
  const body = [
    [-1, 0.76, 0.72],
    [-0.985, 0.88, 0.82],
    [-0.935, 0.974, 0.93],
    [-0.72, 1.02, 0.98],
    [-0.57, 1.005, 0.99],
    [-0.39, 0.972, 0.965],
    [0, 0.956, 0.97],
    [0.39, 0.984, 1],
    [0.62, 1.026, 1.025],
    [0.82, 1.014, 1.01],
    [0.95, 0.99, 1],
    [0.993, 0.917, 0.998],
    [1, 0.79, 0.996],
  ]
  shell(
    car,
    paint,
    body.map(([z, w, h]) => [L * z, W * w, base, belt * h, 0.34]),
  )
  shell(
    car,
    rubber,
    body.map(([z, w]) => [
      L * z,
      W * w * 0.985,
      base - 0.096,
      base + 0.12,
      0.38,
    ]),
  )
  const front = big ? -0.94 * L : -0.638 * L
  const rear = short
    ? -0.024 * L
    : van
      ? 0.978 * L
      : hatch
        ? 0.915 * L
        : sport
          ? 0.77 * L
          : 0.822 * L
  const a = front + (big ? 0.35 : 0.88),
    b = rear - (van ? 0.12 : hatch || short ? 0.33 : 0.88)
  const w = big ? 0.916 : 0.764
  const roofRows = [
    [front, 0.865, belt - 0.04],
    [front + 0.08, 0.885, belt + 0.041],
    [a - 0.12, w + 0.044, top - 0.075],
    [a, w, top - 0.016],
    [a + 0.2, w, top + 0.014],
    [b - 0.21, w + 0.018, top + 0.021],
    [b, w + 0.025, top],
    [b + 0.14, w + 0.051, top - 0.054],
    [rear, 0.888, belt + 0.048],
  ]
  if (van) roofRows.splice(-2, 1)
  shell(
    car,
    glass,
    roofRows.map(([z, v, y]) => [z, W * v, belt - 0.11, y, 0.36]),
  )
  shell(car, paint, [
    [a - 0.053, W * w, top - 0.05, top, 0.38],
    [a + 0.13, W * (w + 0.012), top - 0.018, top + 0.045, 0.42],
    [b - 0.15, W * (w + 0.024), top - 0.015, top + 0.052, 0.42],
    [b + 0.081, W * (w + 0.027), top - 0.053, top + 0.011, 0.38],
  ])
  if (van && !bus) {
    shell(car, paint, [
      [front + 1.41, W * 0.914, belt - 0.06, top],
      [rear - 0.1, W * 0.978, belt - 0.07, top + 0.037],
      [rear, W * 0.913, belt - 0.073, top + 0.002],
    ])
  }
  const backZ = L + 0.035
  for (const s of [-1, 1]) {
    const side = s * W
    pipe(
      paint,
      big ? 0.061 : 0.046,
      roofRows.map(([z, v, y]) => [side * v * 0.965, y - 0.039, z]),
    )
    pipe(trim, 0.013, [
      [side * 0.88, belt + 0.015, front],
      [side * 0.922, belt + 0.011, (front + rear) / 2],
      [side * 0.89, belt + 0.024, rear],
    ])
    const posts = bus ? 8 : id === 'limo' ? 4 : 2
    for (let n = 1; n < posts; n++) {
      const pos = a + ((b - a) * n) / posts
      pipe(rubber, 0.044, [
        [side * 0.923, belt, pos + 0.056],
        [side * (w + 0.015), top - 0.028, pos],
      ])
    }
    if (!traffic) {
      for (const k of [-1, 1]) {
        const axle = length * 0.328 * k
        pipe(
          big ? rubber : paint,
          big ? 0.048 : 0.033,
          Array.from({ length: 17 }, (_, i) => {
            const theta = (i * Math.PI) / 16
            return [
              side * 1.028,
              radius + Math.sin(theta) * (radius + 0.038),
              axle + (radius + 0.05) * Math.cos(theta),
            ]
          }),
        )
      }
      part(trim, 0.048, 0.042, 0.228, side * 0.986, belt - 0.129, -0.04)
      part(rubber, 0.066, 0.066, length * 0.51, side * 0.991, base + 0.04, 0)
      pipe(rubber, 0.034, [
        [side * 0.86, belt + 0.08, a],
        [side * 1.101, belt + 0.14, a - 0.1],
      ])
      mirror(paint, side * 1.13, belt + 0.172, a - 0.119, 0.158, 0.083, 0.129)
      mirror(glass, side * 1.135, belt + 0.171, a - 0.049, 0.129, 0.065, 0.076)
    }
    if (short) {
      part(paint, 0.17, 0.54, 2.32, side * 0.93, belt + 0.21, 1.18)
      part(trim, 0.17, 0.055, 2.31, side * 0.93, belt + 0.491, 1.18)
    }
    // Recessed rear lens with split LED signatures and return segments.
    const z = backZ
    const y = belt - 0.203
    part(graphite, 0.623, 0.229, 0.153, side * 0.645, y, z - 0.093, 0.075)
    for (const j of [-1, 1]) {
      pipe(lamp, 0.024, [
        [side * 0.355, y + j * 0.062, z - 0.002],
        [side * 0.66, y + j * 0.068, z + 0.004],
        [side * 0.89, y + j * 0.05, z - 0.046],
        [side * 0.937, y + j * 0.035, z - 0.11],
      ])
    }
    if (!traffic) {
      pipe(warm, 0.008, [
        [side * 0.406, y + 0.057, z + 0.021],
        [side * 0.65, y + 0.065, z + 0.027],
        [side * 0.858, y + 0.051, z - 0.009],
      ])
      glow(car, side * 0.66, y, z + 0.05, 1.25, 0.43, 0xff0027, 0.84)
      for (let n = 0; n < 3; n++)
        part(
          lamp,
          0.029,
          0.112,
          0.027,
          side * (0.728 + n * 0.056),
          y,
          z - 0.002,
        )
    }
    part(beam, 0.535, 0.111, 0.084, side * 0.641, belt * 0.698, -L + 0.04, 0.04)
    part(
      rubber,
      0.55,
      0.126,
      0.064,
      side * 0.637,
      belt * 0.698,
      -L + 0.067,
      0.04,
    )
    part(lamp, 0.223, 0.03, 0.05, side * 0.8, base + 0.125, L + 0.003)
    if (!traffic) {
      for (const [m, rad, offset] of [
        [trim, 0.082, 0.048],
        [rubber, 0.067, 0.086],
      ])
        mesh(
          car,
          new T.CylinderGeometry(rad, rad, 0.21, 20),
          m,
          side * 0.71,
          base + 0.002,
          L + offset,
        ).rotation.x = Math.PI / 2
    }
  }
  part(rubber, width * 0.94, 0.225, 0.182, 0, base + 0.048, L - 0.047, 0.08)
  part(paint, width * 0.943, 0.201, 0.134, 0, base + 0.201, L - 0.044, 0.07)
  part(trim, width * 0.816, 0.024, 0.038, 0, belt - 0.059, L + 0.009)
  part(graphite, 0.58, 0.195, 0.081, 0, belt - 0.32, L + 0.005, 0.025)
  part(graphite, width * 0.49, 0.246, 0.079, 0, belt * 0.655, -L + 0.013)
  if (traffic) return
  badge(car, 'VROOM', 0, belt - 0.32, L + 0.047, 0.472, 0.137)
  for (let n = -3; n <= 3; n++)
    part(rubber, 0.029, 0.126, 0.296, n * 0.144, base - 0.051, L - 0.022)
  for (let n = 0; n < 5; n++)
    part(trim, 0.76, 0.013, 0.02, 0, belt * 0.55 + n * 0.04, -L - 0.037)
  if (!van && !short) {
    for (let n = 1; n < 8; n++) {
      const t = n / 8
      const y = top - 0.06 - (top - belt - 0.1) * t
      pipe(rubber, 0.004, [
        [-W * 0.65, y, b + 0.072 + (rear - b) * t],
        [0, y + 0.052, b + 0.093 + (rear - b) * t],
        [W * 0.65, y, b + 0.072 + (rear - b) * t],
      ])
    }
    part(lamp, 0.46, 0.033, 0.071, 0, belt + 0.09, rear - 0.048)
  }
  if (id === 'taxi' || id === 'ice') {
    const pos = (a + b) * 0.5
    part(beam, 0.711, 0.216, 0.318, 0, top + 0.147, pos, 0.061)
    badge(
      car,
      id === 'taxi' ? 'TAXI' : 'GELATO',
      0,
      top + 0.146,
      pos + 0.161,
      0.519,
      0.136,
      '#ffe490',
      '#10151c',
    )
    for (const s of [-1, 1])
      for (let n = 0; n < 16; n++)
        part(
          graphite,
          0.021,
          0.083,
          0.117,
          s * W * (0.964 + (0.04 * Math.abs(n - 8)) / 8),
          belt - 0.238 + (n % 2) * 0.078,
          -0.87 + n * 0.114,
        )
  }
  if (id === 'patrol' || id === 'armored')
    for (const s of [-1, 1]) {
      part(
        s === 1 ? lamp : flat(0x287eff),
        0.53,
        0.149,
        0.244,
        s * 0.28,
        top + 0.117,
        -0.006,
      )
      glow(
        car,
        s * 0.28,
        top + 0.22,
        0,
        0.75,
        0.41,
        s === 1 ? 0xff1a36 : 0x087aff,
        0.94,
      )
    }
  if (van || short) {
    const ht = short ? belt + 0.49 : top
    const end = short ? L - 0.109 : rear
    if (short) part(paint, width * 0.91, 0.527, 0.154, 0, belt + 0.219, end)
    if (!short) {
      part(rubber, width * 0.87, 0.78, 0.11, 0, top - 0.547, end + 0.046, 0.049)
      for (const s of [-1, 1]) {
        part(
          glass,
          width * 0.395,
          0.682,
          0.115,
          s * W * 0.421,
          top - 0.547,
          end + 0.051,
          0.064,
        )
        part(lamp, 0.093, 0.589, 0.071, s * W * 0.871, top - 0.621, end + 0.052)
      }
    }
    part(lamp, 0.64, 0.037, 0.1, 0, ht - 0.072, end + 0.07)
    part(trim, 0.31, 0.053, 0.086, 0, belt + 0.222, end + 0.082)
    if (id === 'mine' || id === 'truck' || id === 'fire') {
      const zone = belt + 0.861
      part(
        id === 'truck' ? trim : paint,
        width,
        1.92,
        2.59,
        0,
        zone,
        1.178,
        0.11,
      )
      part(rubber, width * 0.89, 1.69, 0.078, 0, zone, 2.478)
      for (let n = 0; n < 11; n++)
        part(trim, 1.86, 0.131, 0.08, 0, zone - 0.746 + n * 0.148, 2.501)
      if (id === 'fire')
        for (const s of [-1, 1])
          part(trim, 0.069, 0.076, 4.43, s * 0.51, zone + 1.07, 0.09)
    }
  }
  if (sport || hatch || classic) {
    const z = hatch ? b : L - 0.28,
      y = hatch ? top + 0.07 : belt + 0.238
    for (const s of [-1, 1])
      part(rubber, 0.07, 0.232, 0.158, s * 0.609, y - 0.108, z)
    shell(car, classic ? paint : rubber, [
      [z - 0.18, 0.862, y, y + 0.035],
      [z, 0.974, y + 0.021, y + 0.066],
      [z + 0.112, 0.992, y + 0.062, y + 0.081],
    ])
  }
}
