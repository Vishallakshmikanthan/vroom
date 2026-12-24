import * as T from 'three'
import { mesh, flat, glow } from './art.js'

export function tracers(scene) {
  const group = new T.Group()
  scene.add(group)
  const pulse = mesh(
    group,
    new T.RingGeometry(0.978, 1, 88),
    flat(0x71faff, {
      transparent: true,
      side: T.DoubleSide,
      depthWrite: false,
    }),
  )
  pulse.rotation.x = -Math.PI / 2
  const lines = []
  const end = new T.Vector3()
  return ({ combat: c }, reduced) => {
    group.visible = !!(c.traces.length || c.pulse)
    if (!group.visible) return
    pulse.visible = !!c.pulse
    if (c.pulse) {
      const { x, y, z, age } = c.pulse
      pulse.position.set(x, y, z)
      pulse.scale.setScalar(38 * Math.sqrt(age / 0.61))
      pulse.material.opacity = 0.84 * (1 - age / 0.61)
    }
    while (lines.length < c.traces.length) {
      const m = flat(0xffcd68, { transparent: true, depthWrite: false })
      const line = mesh(group, new T.BoxGeometry(1, 1, 1), m)
      const flare = glow(group, 0, 0, 0, 2.5, 2.5, 0xffcd68)
      lines.push({ line, flare })
    }
    lines.forEach(({ line, flare }, i) => {
      const shot = c.traces[i]
      line.visible = !!shot
      flare.visible = !!shot && !reduced
      if (!shot) return
      const { from, to, life, enemy, heavy } = shot
      const color = enemy ? 0xff3659 : heavy ? 0xff9f33 : 0xffe295
      line.material.color.set(color)
      line.material.opacity = life / 0.14
      flare.material.color.set(color)
      flare.material.opacity = life * 9
      flare.position.copy(to)
      const size = heavy ? 0.127 : 0.046
      end.copy(to)
      line.position.copy(from)
      line.scale.set(size, size, line.position.distanceTo(end))
      line.position.lerp(end, 0.5)
      line.lookAt(end)
    })
  }
}
