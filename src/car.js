import { shell, rounded } from './panels.js'
import * as T from 'three'
import { flat, lit, mesh, strip, box, paint, glow } from './art.js'

function finishPaint(glass = false) {
  // A gloss coat reflecting a strip of sky, the horizon and passing lamps.
  return new T.ShaderMaterial({
    uniforms: {
      brightness: { value: 1 },
      glass: { value: glass },
      s: { value: 0 },
    },
    vertexShader: `
 varying vec3 n,v;
 void main(){
 n=normalMatrix*normal;
 vec4 at=modelViewMatrix*vec4(position,1.);
 v=-at.xyz;
 gl_Position=projectionMatrix*at;
 }`,
    fragmentShader: `
 varying vec3 n,v;
 uniform bool glass;
 uniform float s,brightness;
 void main(){
 vec3 N=normalize(n),V=normalize(v);
 N=faceforward(N,-V,N);
 vec3 R=reflect(-V,N);
 float rim=pow(1.-abs(dot(N,V)),3.);
 float sky=smoothstep(-.08,.83,R.y);
 float band=exp(-abs(R.y-.1-.08*sin(R.x*8.))*18.);
 float side=exp(-abs(R.x+.68)*8.);
 vec3 coat=mix(vec3(.034,.075,.16),vec3(.17,.38,.67),smoothstep(-.4,.8,N.y+N.x*(-.46)));
 vec3 col=coat*(.56+.46*sky)+sky*vec3( .1,.17,.24)+side*vec3(.14,.17,.21);
 if(glass)col=vec3(.015,.028,.061)+sky*vec3(.04,.092,.155);
 col+=(glass?.14:.53)*vec3(.8,.91,1.)*(band+rim);
 float lamp=mod(s+11.,42.)-21.;
 vec3 direction=normalize(vec3(3.5,6.,lamp));
 col+=vec3(1.,.83,.58)*pow(max(0.,dot(R,direction)),80.);
 col+=vec3(.76,.85,1.)*pow(max(0.,dot(R,normalize(vec3(-5.,6.,-3.)))),42.);
 gl_FragColor=vec4(pow(max(col,vec3(0.)),vec3(brightness<1.?1.6:1.))*brightness,1.);
 }`,
  })
}

export function sportsCar(scene) {
  const car = new T.Group()
  scene.add(car)
  const body = finishPaint(),
    glass = finishPaint(true)
  const black = flat(0x060911),
    trim = lit(0x1d2630),
    rubber = flat(0x080910)
  const chrome = lit(0x697788),
    lamp = flat(0xff092b),
    hot = flat(0xffd0ce),
    lens = flat(0x800018)
  const wheels = [],
    flares = [],
    trails = []
  function pipe(points, r, mat) {
    const path = new T.CatmullRomCurve3(points.map((p) => new T.Vector3(...p)))
    return mesh(
      car,
      new T.TubeGeometry(path, Math.max(10, points.length * 4), r, 6),
      mat,
    )
  }
  // Wrap the nose between the front arches, with recessed intakes,
  // a two-stage splitter and twin swept light guides.
  shell(car, body, [
    [-2.339, 0.662, 0.194, 0.415, 0.38],
    [-2.29, 0.82, 0.166, 0.434, 0.39],
    [-2.178, 0.934, 0.169, 0.523, 0.36],
    [-1.88, 0.981, 0.181, 0.558, 0.39],
  ])
  shell(car, trim, [
    [-2.386, 0.672, 0.114, 0.166],
    [-2.331, 0.869, 0.103, 0.161],
    [-2.041, 0.997, 0.108, 0.185],
  ])
  shell(car, black, [
    [-2.351, 0.413, 0.182, 0.357, 0.32],
    [-2.293, 0.576, 0.157, 0.394, 0.31],
    [-2.21, 0.623, 0.172, 0.364],
  ])
  for (let i = -5; i <= 5; i++)
    box(car, trim, 0.013, 0.149, 0.042, 0.077 * i, 0.264, -2.346)
  const daylight = flat(0xdaf6ff)
  for (const s of [-1, 1]) {
    const intake = rounded(
      car,
      black,
      0.298,
      0.166,
      0.112,
      s * 0.708,
      0.292,
      -2.298,
      0.042,
    )
    intake.rotation.y = -s * 0.41
    for (const y of [0.255, 0.311])
      box(car, trim, 0.232, 0.019, 0.041, s * 0.712, y, -2.35).rotation.y =
        -s * 0.41
    const guide = [
      [s * 0.493, 0.499, -2.288],
      [s * 0.681, 0.55, -2.226],
      [s * 0.871, 0.601, -2.13],
      [s * 0.958, 0.692, -1.924],
    ]
    pipe(guide, 0.066, black)
    for (const h of [-0.021, 0.024])
      pipe(
        guide.map(([x, y, z]) => [x, y + 0.042 + h, z - 0.048 + h * 0.72]),
        0.012,
        daylight,
      )
    glow(car, s * 0.779, 0.61, -2.24, 1.02, 0.548, 0x8fcfff, 0.79)
    pipe(
      [
        [s * 0.31, 0.492, -2.226],
        [s * 0.432, 0.641, -1.869],
        [s * 0.516, 0.736, -1.251],
      ],
      0.008,
      trim,
    )
    for (let i = 0; i < 3; i++)
      rounded(
        car,
        black,
        0.209,
        0.022,
        0.047,
        s * 0.681,
        0.721 + i * 0.008,
        -1.51 + i * 0.083,
      ).rotation.z = s * 0.121
  }
  // Width, shoulder height and centre-deck height at each body station.
  const stations = [
    [-2.29, 0.72, 0.42, 0.43],
    [-2.18, 0.94, 0.55, 0.54],
    [-1.92, 1.02, 0.69, 0.61],
    [-1.5, 1.055, 0.81, 0.69],
    [-1.12, 1.04, 0.85, 0.72],
    [-0.58, 0.99, 0.79, 0.75],
    [0.25, 1, 0.79, 0.76],
    [0.89, 1.064, 0.9, 0.79],
    [1.42, 1.1, 0.94, 0.83],
    [1.91, 1.075, 0.89, 0.84],
    [2.12, 1.01, 0.85, 0.855],
    [2.19, 0.87, 0.84, 0.845],
  ]
  for (const side of [-1, 1]) {
    strip(
      car,
      body,
      stations.map(([z, w, h, c]) => [
        [0, c, z],
        [side * w * 0.63, c + 0.015, z],
        [side * w * 0.84, h + 0.01, z],
        [side * w * 0.94, h, z],
        [side * w, h - 0.07, z],
        [side * w * 1.008, h - 0.16, z],
        [side * w * 0.97, 0.34, z],
        [side * w * 0.914, 0.18, z],
      ]),
    )
    pipe(
      stations.map(([z, w, h]) => [side * w * 0.94, h + 0.004, z]),
      0.009,
      body,
    )
    box(car, trim, 0.15, 0.105, 3.74, side * 0.94, 0.177, 0)
    for (const z of [-1.46, 1.43]) {
      const wheel = new T.Group()
      car.add(wheel)
      wheel.position.set(side * 0.936, 0.354, z)
      mesh(
        wheel,
        new T.CylinderGeometry(0.354, 0.354, 0.32, 40),
        rubber,
      ).rotation.z = Math.PI / 2
      mesh(
        wheel,
        new T.CylinderGeometry(0.257, 0.257, 0.334, 36),
        trim,
      ).rotation.z = Math.PI / 2
      for (let j = 0; j < 6; j++)
        box(wheel, chrome, 0.012, 0.036, 0.48, 0.17 * side, 0, 0).rotation.x =
          (j * Math.PI) / 6
      wheels.push(wheel)
    }
    // Side glass and pillars
    strip(
      car,
      glass,
      [
        [-1.25, 0.74, 0.75],
        [-0.5, 0.63, 1.214],
        [-0.28, 0.64, 1.276],
        [0.41, 0.63, 1.275],
        [0.64, 0.64, 1.224],
        [1.47, 0.76, 0.857],
      ].map(([z, w, h]) => [
        [side * w, h, z],
        [side * 0.897, 0.765, z],
      ]),
    )
    pipe(
      [
        [side * 0.78, 0.75, -1.28],
        [side * 0.65, 1.232, -0.5],
        [side * 0.661, 1.28, -0.25],
        [side * 0.652, 1.28, 0.41],
        [side * 0.675, 1.23, 0.64],
        [side * 0.78, 0.859, 1.54],
      ],
      0.044,
      body,
    )
    pipe(
      [
        [side * 0.89, 0.83, -0.67],
        [side * 1.09, 0.96, -0.72],
      ],
      0.033,
      trim,
    )
    const mirror = mesh(
      car,
      new T.SphereGeometry(1, 24, 12),
      body,
      side * 1.142,
      0.991,
      -0.73,
    )
    mirror.scale.set(0.176, 0.072, 0.111)
    const inset = mesh(
      car,
      new T.SphereGeometry(1, 20, 10),
      glass,
      side * 1.145,
      0.99,
      -0.674,
    )
    inset.scale.set(0.15, 0.056, 0.067)
  }
  const canopy = (mat, stations) =>
    strip(
      car,
      mat,
      stations.map(([z, h, w]) =>
        Array.from({ length: 17 }, (_, i) => {
          const u = i / 8 - 1
          return [u * w, h - 0.056 * u * u, z - 0.036 * u * u]
        }),
      ),
    )
  canopy(glass, [
    [-1.33, 0.74, 0.82],
    [-0.86, 1.085, 0.73],
    [-0.48, 1.29, 0.65],
  ])
  canopy(body, [
    [-0.51, 1.28, 0.67],
    [-0.37, 1.325, 0.68],
    [-0.13, 1.353, 0.686],
    [0.38, 1.34, 0.678],
    [0.56, 1.309, 0.67],
  ])
  canopy(glass, [
    [0.54, 1.31, 0.659],
    [0.7, 1.27, 0.66],
    [1.33, 0.976, 0.762],
    [1.65, 0.868, 0.79],
  ])
  for (let i = 0; i < 8; i++) {
    const z = 0.84 + i * 0.09
    pipe(
      [
        [-0.57, 1.233 - (z - 0.8) * 0.449 - 0.036, z],
        [0, 1.236 - (z - 0.8) * 0.449, z],
        [0.57, 1.233 - (z - 0.8) * 0.449 - 0.036, z],
      ],
      0.003,
      trim,
    )
  }
  // Recessed full-width tail panel, lower bumper and rear diffuser.
  const face = (mat, rows) =>
    strip(
      car,
      mat,
      rows.map(([h, w, z]) =>
        [-1, -0.94, -0.74, -0.4, 0, 0.4, 0.74, 0.94, 1].map((u) => [
          u * w,
          h + 0.025 * u * u,
          z - 0.117 * u ** 4,
        ]),
      ),
    )
  face(black, [
    [0.135, 0.91, 2.11],
    [0.29, 1.019, 2.17],
    [0.54, 1.045, 2.2],
    [0.79, 1.051, 2.21],
    [0.84, 0.995, 2.19],
  ])
  face(body, [
    [0.756, 1.04, 2.216],
    [0.812, 1.045, 2.22],
    [0.86, 0.997, 2.214],
    [0.875, 0.97, 2.15],
    [0.854, 0.97, 2.08],
  ])
  face(body, [
    [0.265, 0.965, 2.21],
    [0.364, 1.031, 2.244],
    [0.496, 1.056, 2.24],
    [0.546, 1.04, 2.221],
  ])
  face(trim, [
    [0.112, 0.941, 2.221],
    [0.16, 0.984, 2.28],
    [0.275, 0.988, 2.224],
    [0.334, 0.823, 2.25],
  ])
  for (let i = -3; i <= 3; i++)
    box(car, trim, 0.026, 0.166, 0.215, i * 0.151, 0.188, 2.225).rotation.x =
      -0.22
  for (let i = 0; i < 4; i++)
    box(car, trim, 1.68, 0.009, 0.012, 0, 0.566 + i * 0.036, 2.211)
  for (const side of [-1, 1]) {
    const beam = new T.SpotLight(0xcdeaff, 360, 47, 0.405, 0.71, 1.86)
    beam.position.set(side * 0.81, 0.64, -2.24)
    beam.target.position.set(side * 1.6, -0.33, -21)
    car.add(beam, beam.target)
    const curve = (pts) => pts.map(([x, y, z]) => [side * x, y, z])
    const blade = curve([
      [0.135, 0.704, 2.228],
      [0.45, 0.712, 2.224],
      [0.836, 0.726, 2.19],
      [0.969, 0.724, 2.149],
      [0.893, 0.627, 2.181],
      [0.644, 0.618, 2.22],
      [0.482, 0.622, 2.225],
    ])
    pipe(blade, 0.041, lens)
    pipe(
      blade.map(([x, y, z]) => [x, y, z + 0.022]),
      0.028,
      lamp,
    )
    pipe(
      blade.map(([x, y, z]) => [x, y + 0.004, z + 0.043]),
      0.009,
      hot,
    )
    const flare = glow(
      car,
      0.69 * side,
      0.69,
      2.278,
      1.75,
      0.41,
      0xff0018,
      1.25,
    )
    flares.push(flare)
    glow(car, 0.73 * side, 0.692, 2.28, 1.75, 0.094, 0xff0018, 1.4)
    glow(car, 0.81 * side, 0.598, 2.295, 0.85, 0.69, 0xff0011, 0.41)
    pipe(
      curve([
        [0.24, 0.507, 2.259],
        [0.74, 0.49, 2.239],
        [0.977, 0.528, 2.168],
        [1.044, 0.632, 2.093],
        [1.04, 0.788, 2.08],
      ]),
      0.035,
      body,
    )
    pipe(
      curve([
        [0.682, 0.391, 2.25],
        [0.92, 0.419, 2.2],
      ]),
      0.019,
      lens,
    )
    for (const x of [0.657, 0.857]) {
      mesh(
        car,
        new T.CylinderGeometry(0.082, 0.082, 0.086, 32),
        chrome,
        side * x,
        0.262,
        2.253,
      ).rotation.x = Math.PI / 2
      mesh(car, new T.CircleGeometry(0.068, 32), black, side * x, 0.262, 2.297)
    }
    for (const [w, a] of [
      [0.028, 0.65],
      [0.127, 0.28],
    ]) {
      const mat = flat(0xff0b24, {
        side: T.DoubleSide,
        transparent: true,
        opacity: a,
        depthWrite: false,
        blending: T.AdditiveBlending,
        map: paint(4, 128, (c) => {
          const g = c.createLinearGradient(0, 0, 0, 128)
          g.addColorStop(0, '#ffffff00')
          g.addColorStop(1, 'white')
          c.fillStyle = g
          c.fillRect(0, 0, 4, 128)
        }),
      })
      const trail = mesh(
        car,
        new T.PlaneGeometry(w, 1).translate(0, 0.5, 0),
        mat,
        0.847 * side,
        0.706,
        2.28,
      )
      trail.rotation.x = Math.PI / 2
      trails.push(trail)
    }
  }
  box(car, black, 0.514, 0.168, 0.046, 0, 0.445, 2.25)
  const plate = paint(256, 72, (c) => {
    c.fillStyle = '#121629'
    c.fillRect(0, 0, 256, 72)
    c.strokeStyle = '#9caed7'
    c.lineWidth = 4
    c.strokeRect(2, 2, 252, 68)
    c.fillStyle = 'white'
    c.font = 'italic 900 51px Arial'
    c.textAlign = 'center'
    c.fillText('VROOM', 128, 55)
  })
  mesh(
    car,
    new T.PlaneGeometry(0.443, 0.129),
    flat(0xffffff, { map: plate }),
    0,
    0.446,
    2.275,
  )
  box(car, lamp, 0.43, 0.018, 0.022, 0, 0.906, 1.62)
  return {
    car,
    update(r, braking) {
      body.uniforms.brightness.value = glass.uniforms.brightness.value =
        r.climate?.hour !== undefined
          ? 0.4 +
            0.58 *
              T.MathUtils.smoothstep(
                Math.sin(((r.climate.hour - 6) * Math.PI) / 12),
                -0.16,
                0.16,
              )
          : 1
      body.uniforms.s.value = glass.uniforms.s.value = r.s
      wheels.forEach((wheel, i) => {
        const w = r.suspension[i]
        wheel.position.y = 0.354 + w.travel
        wheel.rotation.set(
          -r.wheelAngle,
          w.axle > 0
            ? -r.steer * Math.min(0.55, 11 / (Math.abs(r.speed) + 4))
            : 0,
          -r.roll,
          'YZX',
        )
      })
      for (const flare of flares) flare.material.opacity = braking ? 2 : 1.14
      for (const trail of trails) {
        trail.scale.y = Math.max(0.001, (r.speed - 12) * 0.047)
        trail.visible = r.speed > 12
      }
    },
  }
}
