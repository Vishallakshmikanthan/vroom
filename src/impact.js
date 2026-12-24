import { fleet } from './fleet.js'
import { height } from './valley.js'
import { clamp } from './vehicle.js'

// Resolve closing speed in the car frame. A moving target takes momentum,
// whereas a rock behaves as an effectively infinite mass.
export function impact(r, actor) {
  const spec = fleet[r.model]
  const angle = actor ? actor.heading - r.heading : 0
  const relative = r.speed - (actor ? actor.speed * Math.cos(angle) : 0)
  const severity = Math.hypot(
    relative,
    r.slip,
    actor ? actor.speed * Math.sin(angle) : 0,
  )
  const transfer = actor ? 1550 / (spec.mass + 1550) : 1
  if (r.impact > 0 || severity < 1.5) {
    r.speed = 0
    r.slip = 0
    return
  }
  const damage =
    0.048 *
    severity ** 2 *
    (actor ? Math.max(0.3, transfer) : 1) *
    clamp((1440 / spec.mass) ** 0.36, 0.55, 1.23)
  const fatal = r.damage < 100 && r.damage + damage >= 100
  r.damage = clamp(r.damage + damage, 0, 100)
  const kick = actor ? Math.sin(angle) : r.steer || 0.21
  const impulse = relative * transfer * 1.21
  if (actor) {
    actor.speed = clamp(
      actor.speed + ((impulse * spec.mass) / 1550) * Math.cos(angle),
      0,
      35,
    )
    actor.braking = true
    actor.stun = 0.6
  }
  r.speed = clamp(r.speed - impulse, -10, 21)
  r.slip = clamp(-kick * severity * 0.22, -6, 6)
  r.yawRate = clamp(-kick * severity * 0.11, -2, 2)
  r.impact = 0.45
  r.cruise = null
  r.impactFx = {
    x: r.x,
    z: r.z,
    y: height(r.x, r.z),
    age: 0,
    blast: fatal,
    strength: Math.min(1, severity / 31),
  }
}
