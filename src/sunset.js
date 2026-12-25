import * as T from 'three'
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'
import { enamel, badge } from './panels.js'
import { glow } from './art.js'
import { height } from './valley.js'

// Loading precedes terrain streaming so every tile can share these prototypes.
let kit
export async function loadSunset() {
  try {
    const gltf = await new GLTFLoader().loadAsync(
      import.meta.env.BASE_URL + 'models/sunset.glb',
    )
    kit = Object.fromEntries(gltf.scene.children.map((o) => [o.name, o]))
  } catch (error) {
    console.warn('Using the procedural fleet and streets', error)
  }
}

// Bake each multi-material prop into one vertex-coloured batch per tile.
function bake(source, select = () => true) {
  const pieces = []
  source.traverse((o) => {
    if (!o.isMesh || !select(o.material.name)) return
    const g = o.geometry.clone()
    const colors = new Float32Array(g.attributes.position.count * 3)
    const tint = o.material.color.clone().add(o.material.emissive)
    for (let i = 0; i < colors.length; i += 3) tint.toArray(colors, i)
    g.setAttribute('color', new T.BufferAttribute(colors, 3))
    pieces.push(g)
  })
  return mergeGeometries(pieces)
}
export function streetscape() {
  if (!kit) return {}
  const result = {}
  for (const n of ['Palm', 'LampPost', 'Barrier', 'Spire', 'Terrace']) {
    result[n] = [
      bake(kit[n]),
      new T.MeshLambertMaterial({
        vertexColors: true,
        side: n === 'Palm' ? T.DoubleSide : T.FrontSide,
      }),
    ]
  }
  return result
}

const pivots = ['FrontL', 'RearL', 'FrontR', 'RearR']
export function blenderCar(scene, police = false) {
  if (!kit) return
  const car = new T.Group()
  scene.add(car)
  let tail
  const beacons = []
  const body = police ? kit.Interceptor : kit.ApexGT
  body.traverse((o) => {
    if (!o.isMesh) return
    const name = o.material.name
    let material = o.material
    if (name === 'Carmine') material = enamel(0xa60820)
    if (name === 'Smoke') material = enamel(0x101824, true)
    if (name === 'Obsidian') material = enamel(0x111922)
    if (name === 'Tail') tail = material = material.clone()
    if (name.startsWith('Beacon')) {
      material = material.clone()
      const side = name === 'BeaconRed' ? -1 : 1
      beacons.push({
        material,
        side,
        sprite: glow(
          car,
          side * 0.36,
          1.69,
          0.027,
          3.5,
          2.15,
          side < 0 ? 0xff1822 : 0x1066ff,
        ),
      })
    }
    // Damage is applied in body space. Never deform the shared prototype.
    const panel = new T.Mesh(o.geometry.clone(), material)
    panel.receiveShadow = true
    car.add(panel)
  })
  if (police) {
    badge(car, 'POLICE', 0, 0.49, 2.435, 1.36, 0.248, '#121820', '#fefbf0')
    badge(car, 'V • 021', 0, 0.812, 2.418, 0.48, 0.133)
    for (const s of [-1, 1]) {
      const door = badge(
        car,
        'POLICE',
        s * 0.99,
        0.598,
        -0.254,
        1.04,
        0.26,
        '#e9e9e7',
        '#11192a',
      )
      door.rotation.y = (s * Math.PI) / 2
    }
  } else badge(car, 'VROOM', 0, 0.524, 2.209, 0.48, 0.126)
  const wheels = pivots.map((name) => {
    const w = kit[police ? 'Unit' + name : name].clone()
    w.position.sub(body.position)
    car.add(w)
    return w
  })
  const lights = [-1, 1].map((s) =>
    glow(
      car,
      s * 0.665,
      police ? 0.801 : 0.745,
      police ? 2.46 : 2.23,
      1.24,
      0.47,
      0xff1b09,
    ),
  )
  car.traverse((o) => {
    if (o.isMesh) o.castShadow = true
  })
  return {
    car,
    update(r) {
      for (const b of beacons) {
        const active = r.reduced
          ? 0.63
          : Math.sin(r.climate.elapsed * 13) * b.side > 0
            ? 1
            : 0.075
        b.sprite.material.opacity = active * 1.45
        b.material.emissiveIntensity = active * 4
      }
      wheels.forEach((w, i) => {
        w.position.y = (police ? 0.365 : 0.354) + r.suspension[i].travel
        w.rotation.set(
          -r.wheelAngle,
          w.position.z < 0 ? -r.steer * 0.4 : 0,
          0,
          'YXZ',
        )
      })
      tail.emissiveIntensity = r.brakeForce ? 5 : 0.62
      for (const light of lights)
        light.material.opacity = r.brakeForce ? 0.92 : 0.26
    },
  }
}

export function pack(scene) {
  if (!kit) return () => {}
  const frame = new T.Object3D(),
    wheel = new T.Object3D(),
    matrix = new T.Matrix4()
  function batch(geo, mat, count = 12) {
    const m = new T.InstancedMesh(geo, mat, count)
    m.castShadow = m.receiveShadow = true
    m.frustumCulled = false
    scene.add(m)
    return m
  }
  const solid = new T.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.39,
  })
  const body = batch(
    bake(kit.ApexGT, (n) => n === 'Carmine'),
    enamel(0xffffff),
  )
  const trim = batch(
    bake(kit.ApexGT, (n) => n !== 'Carmine'),
    solid,
  )
  const wheels = ['FrontL', 'FrontR'].map((n) => batch(bake(kit[n]), solid, 24))
  const tints = [
    0xef580b, 0x1188dd, 0xeeb930, 0xefece0, 0x31ba72, 0x9941cd, 0x6d88a9,
    0xcedb31, 0xe8b890, 0x133774, 0x390b42, 0xdb3533,
  ].map((c) => new T.Color(c))
  body.setColorAt(0, tints[0])
  return (r) => {
    let count = 0
    for (const a of r.actors) {
      if (!a.rival || Math.abs(a.x - r.x) > 265) continue
      const { x, z, heading } = a
      const dx = Math.sin(heading),
        dz = -Math.cos(heading)
      frame.position.set(x, height(x, z) + 0.028, z)
      frame.rotation.set(
        Math.atan((height(x + dx, z + dz) - height(x - dx, z - dz)) / 2),
        -heading,
        Math.atan((height(x - dz, z + dx) - height(x + dz, z - dx)) / 2),
        'YXZ',
      )
      frame.updateMatrix()
      body.setColorAt(count, tints[a.id - 1])
      body.setMatrixAt(count, frame.matrix)
      trim.setMatrixAt(count, frame.matrix)
      pivots.forEach((name, i) => {
        wheel.position.copy(kit[name].position)
        wheel.rotation.x = -x / 0.354
        wheel.updateMatrix()
        wheels[i >> 1].setMatrixAt(
          2 * count + (i % 2),
          matrix.multiplyMatrices(frame.matrix, wheel.matrix),
        )
      })
      count++
    }
    for (const m of [body, trim, ...wheels]) {
      m.count = m === body || m === trim ? count : count * 2
      if (count) m.instanceMatrix.needsUpdate = true
    }
    if (count) body.instanceColor.needsUpdate = true
  }
}
export const hasKit = () => !!kit
