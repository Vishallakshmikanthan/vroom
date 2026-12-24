import * as T from 'three'
import { box, mesh, flat, glow, paint } from './art.js'
import { height } from './valley.js'
export function flatbed(scene) {
  const truck = new T.Group()
  scene.add(truck)
  const metal = (color) =>
    new T.MeshStandardMaterial({ color, roughness: 0.48, metalness: 0.25 })
  const orange = metal(0xff8d13),
    dark = metal(0x212a35),
    steel = metal(0x8797a4),
    glass = metal(0x203346),
    white = flat(0xf5f6ed),
    red = flat(0xff2d22)
  const beacons = []
  box(truck, dark, 2.17, 0.48, 7.81, 0, 0.58, -1.28)
  box(truck, steel, 2.51, 0.14, 5.54, 0, 0.91, 0)
  box(truck, orange, 2.44, 1.18, 2.34, 0, 1.18, -4.03)
  box(truck, glass, 2.33, 0.91, 2.13, 0, 2.21, -4.03)
  box(truck, orange, 2.51, 0.16, 2.34, 0, 2.73, -4.03)
  box(truck, dark, 2.48, 0.38, 0.26, 0, 0.6, -5.22)
  box(truck, dark, 1.22, 0.65, 0.06, 0, 1.28, -5.23)
  box(truck, dark, 2.11, 0.12, 0.41, 0, 2.87, -4)
  const sign = paint(512, 128, (c) => {
    c.fillStyle = '#172131'
    c.fillRect(0, 0, 512, 128)
    c.fillStyle = '#ffe48c'
    c.font = 'italic 900 86px Arial'
    c.fillText('RECOVERY', 12, 98)
  })
  box(truck, dark, 2.46, 0.61, 0.13, 0, 2.28, -2.87)
  mesh(
    truck,
    new T.PlaneGeometry(2.4, 0.59),
    flat(0xffffff, { map: sign }),
    0,
    2.28,
    -2.79,
  )
  for (const s of [-1, 1]) {
    box(truck, orange, 0.1, 0.19, 5.58, 1.22 * s, 0.966, 0)
    box(truck, dark, 0.15, 1.5, 0.15, 1.113 * s, 1.66, -2.88)
    box(truck, orange, 0.11, 1.21, 0.14, s * 1.135, 2.18, -4.97)
    box(truck, dark, 0.28, 0.44, 0.2, 1.39 * s, 2.07, -4.69)
    box(truck, white, 0.48, 0.27, 0.08, 0.93 * s, 1.23, -5.22)
    box(truck, red, 0.46, 0.18, 0.1, 0.93 * s, 0.75, 2.676)
    const lamp = flat(0xff9d09)
    box(truck, lamp, 0.68, 0.24, 0.42, 0.68 * s, 3.04, -4)
    beacons.push(glow(truck, 0.68 * s, 3.19, -4, 3.3, 3.3, 0xff9d12))
    for (let k = 0; k < 8; k++)
      box(truck, white, 0.04, 0.095, 0.25, 1.28 * s, 0.96, k * 0.68 - 2.39)
    for (const z of [-4, 1.62, 0.48]) {
      mesh(
        truck,
        new T.CylinderGeometry(0.495, 0.495, 0.39, 20),
        dark,
        s * 1.06,
        0.5,
        z,
      ).rotation.z = Math.PI / 2
      mesh(
        truck,
        new T.CylinderGeometry(0.298, 0.298, 0.07, 14),
        steel,
        s * 1.264,
        0.5,
        z,
      ).rotation.z = Math.PI / 2
    }
  }
  const ramp = box(truck, steel, 2.42, 0.12, 2.84, 0, 0.5, 4.02)
  ramp.rotation.x = 0.323
  truck.traverse((o) => {
    if (o.isMesh) o.castShadow = true
  })
  return (job, camera) => {
    truck.visible = !!job
    if (!job) return
    const { x, z, heading, grade } = job.truck
    const y = height(x, z)
    truck.position.set(x, y, z)
    truck.rotation.set(grade, -heading, 0, 'YXZ')
    beacons.forEach(
      (b, i) =>
        (b.material.opacity =
          Math.sin(job.age * 13 + i * Math.PI) > 0 ? 2.1 : 0.13),
    )
    ramp.visible = job.age >= 3 && job.lift < 0.97
    const range = 10 + Math.max(0, 1.35 - camera.aspect) * 6
    const a = heading + 1.16
    const centerX = x + 1.4 * Math.sin(heading),
      centerZ = z - 1.4 * Math.cos(heading)
    camera.position.set(
      centerX - range * Math.sin(a),
      y + 4.55,
      centerZ + range * Math.cos(a),
    )
    camera.lookAt(centerX, y + 1.37, centerZ)
  }
}
