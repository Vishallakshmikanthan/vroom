import * as T from 'three'
import { height, depth } from './valley.js'
import { jobs } from './jobs.js'
import { flat, mesh } from './art.js'
export function marker(scene) {
  const group = new T.Group()
  scene.add(group)
  const light = flat(0x48faff)
  light.color.multiplyScalar(2.1)
  const ring = mesh(group, new T.TorusGeometry(1, 0.026, 6, 48), light)
  ring.rotation.x = Math.PI / 2
  const beam = mesh(
    group,
    new T.CylinderGeometry(1, 1, 1, 32, 1, true),
    flat(0x28f6ff, {
      side: T.DoubleSide,
      transparent: true,
      opacity: 0.135,
      depthWrite: false,
    }),
  )
  const arrow = mesh(group, new T.ConeGeometry(1.22, 1.8, 4), light)
  arrow.rotation.x = Math.PI
  return (r) => {
    const p = r.waypoint
    group.visible = !!p && Math.hypot(p.x - r.x, p.z - r.z) < 320
    if (!group.visible) return
    const j = jobs[r.job?.id]
    const radius = j?.air ? 29 : j?.water ? 6 : 5,
      h = j?.air ? 130 : 8
    const y = height(p.x, p.z) + depth(p.x, p.z)
    group.position.set(p.x, y + 0.12, p.z)
    ring.scale.setScalar(radius)
    beam.scale.set(radius, h, radius)
    beam.position.y = h / 2
    arrow.position.y = 5 + Math.sin(r.climate.elapsed * 3) * 0.42
    arrow.rotation.y = r.climate.elapsed
  }
}
