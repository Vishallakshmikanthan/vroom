import { clamp, damp } from './vehicle.js'
import { height } from './valley.js'
import { fleet } from './fleet.js'

// Integrate ballistic motion in world space. Keep a vertical velocity while
// grounded so a crest can release the chassis with the momentum it arrived with.
export function verticalStep(r, dt) {
  const from = height(r.previous.x, r.previous.z),
    to = height(r.x, r.z)
  const rise = to - from
  const vy = rise / dt
  const last = r.clearance
  const gap = last + r.liftSpeed * dt - 4.905 * dt * dt - rise
  const launch =
    Math.abs(r.speed) > 7 &&
    r.liftSpeed - vy > 9.81 * dt + 0.006 &&
    r.liftSpeed > 0.75
  if ((last > 0 || launch) && gap > 0) {
    r.clearance = gap
    r.liftSpeed -= 9.81 * dt
    r.flight += dt
    r.jumpMeters += Math.hypot(r.x - r.previous.x, r.z - r.previous.z)
    const attack = Math.atan2(r.liftSpeed, Math.max(4, Math.abs(r.speed)))
    r.flightAngle = damp(r.flightAngle, attack * Math.sign(r.speed), 6, dt)
    for (const wheel of r.suspension)
      wheel.travel = damp(wheel.travel, -0.067, 8, dt)
  } else {
    const landing = vy - r.liftSpeed
    if (last > 0 && r.flight > 0.12) {
      const mass = fleet[r.model].mass
      const load = Math.min(1, landing / 14)
      r.compression = -0.103 * load
      r.springSpeed = 0
      r.speed *= 1 - 0.028 * load
      if (r.jumpMeters > 5) {
        r.result = {
          message:
            Math.round(r.jumpMeters) +
            ' m jump � ' +
            r.flight.toFixed(2) +
            ' s airborne',
          seconds: 2.65,
        }
        r.longest = Math.max(r.longest, r.jumpMeters)
      }
      if (landing > 13) {
        r.damage = Math.min(
          100,
          r.damage + (landing - 13) ** 1.45 * Math.sqrt(mass / 1440),
        )
      }
    }
    r.flightAngle =
      Math.atan(vy / Math.max(4, Math.abs(r.speed))) * Math.sign(r.speed)
    r.clearance = r.flight = r.jumpMeters = 0
    r.liftSpeed = clamp(vy, -25, 21)
  }
  r.springSpeed += (-170 * r.compression - 10 * r.springSpeed) * dt
  r.compression += r.springSpeed * dt
}
export function fly(r, keys, dt) {
  // No tyre force or braking in midair. Rotate body relative to the velocity.
  const spin = (Number(keys.right || 0) - Number(keys.left || 0)) * 0.55
  const angle = r.yawRate * dt
  r.yawRate = damp(r.yawRate, spin, 1.6, dt)
  r.heading += angle
  const v = r.speed
  r.speed = v * Math.cos(angle) + r.slip * Math.sin(angle)
  r.slip = r.slip * Math.cos(angle) - v * Math.sin(angle)
  r.wheelAngle += (v * dt) / 0.354
  r.pitch = damp(r.pitch, 0, 3, dt)
  r.roll = damp(r.roll, -spin * 0.29, 3, dt)
  return v * dt
}
