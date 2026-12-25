import * as T from 'three'
import { east } from './network.js'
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
  const shape = new T.BufferGeometry()
  shape.setAttribute(
    'position',
    new T.Float32BufferAttribute(
      [0, 0, -2, -0.59, 0, 1, 0, 0, 0.64, 0.59, 0, 1],
      3,
    ),
  )
  shape.setIndex([0, 1, 2, 0, 2, 3])
  const ribbon = new T.InstancedMesh(
    shape,
    flat(0x62ff46, {
      side: T.DoubleSide,
      transparent: true,
      opacity: 0.75,
      depthWrite: false,
    }),
    20,
  )
  ribbon.frustumCulled = false
  scene.add(ribbon)
  const guide = new T.Object3D()
  return (r) => {
    const racing = r.job?.id === 'sprint'
    ribbon.visible = racing
    if (racing) {
      ribbon.count = 0
      for (
        let x = Math.ceil((r.x + 3) / 5) * 5;
        x < Math.min(r.x + 100, jobs.sprint.stops.at(-1).x);
        x += 5
      ) {
        const z = east(x) + 1.95
        const slope = east(x + 0.5) - east(x - 0.5)
        const grade =
          (height(x + 1, east(x + 1) + 1.95) -
            height(x - 1, east(x - 1) + 1.95)) /
          (2 * Math.hypot(1, slope))
        guide.position.set(x, height(x, z) + 0.091, z)
        guide.rotation.set(
          Math.atan(grade),
          -Math.PI / 2 - Math.atan(slope),
          0,
          'YXZ',
        )
        guide.updateMatrix()
        ribbon.setMatrixAt(ribbon.count++, guide.matrix)
      }
      ribbon.instanceMatrix.needsUpdate = true
    }
    light.color.set(racing ? 0xffdf40 : 0x48faff).multiplyScalar(2.1)
    beam.material.color.set(racing ? 0xffcb30 : 0x28f6ff)
    beam.material.opacity = racing ? 0.22 : 0.135
    const p = r.waypoint
    group.visible = !!p && Math.hypot(p.x - r.x, p.z - r.z) < 320
    if (!group.visible) return
    const j = jobs[r.job?.id]
    const radius = j?.air ? 29 : j?.water ? 6 : racing ? 10 : 5,
      h = j?.air ? 130 : racing ? 2.5 : 8
    const y = height(p.x, p.z) + depth(p.x, p.z)
    group.position.set(p.x, y + 0.12, p.z)
    ring.scale.setScalar(radius)
    beam.scale.set(radius, h, radius)
    beam.position.y = h / 2
    arrow.position.y = 5 + Math.sin(r.climate.elapsed * 3) * 0.42
    arrow.rotation.y = r.climate.elapsed
  }
}
