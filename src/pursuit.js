import { combatState, mount, sight, strike, trace } from './combat.js'
import { fleet } from './fleet.js'
import { depth, height, nearby } from './valley.js'
import { clamp, damp } from './vehicle.js'

const distance = (a, b) => Math.hypot(a.x - b.x, a.z - b.z)
const wrap = (a) => Math.atan2(Math.sin(a), Math.cos(a))
export const escapeTime = (c) => 6 + c.level * 1.4
export const arrestTime = 4
function blocked(r, x, z) {
  if (depth(x, z) > 0.37) return true
  let hit = false
  nearby(x, z, r.query, 11, (o) => {
    if (Math.hypot(x - o.x, z - o.z) < o.r + 1.37) hit = true
  })
  return hit
}
function ceiling(r, x, z) {
  let floor = height(x, z) + 17
  nearby(x, z, r.query, 19, (o) => {
    floor = Math.max(floor, o.y + o.size + 10)
  })
  return floor
}
function dispatch(r, p) {
  const c = r.combat,
    id = c.serial++
  const flying = ['air', 'boat'].includes(fleet[r.model].kind)
  let air = flying || (c.level >= 4 && !c.units.some((u) => u.air))
  let x, z
  for (let k = 0; k < 12; k++) {
    const angle = r.heading + (id % 3 === 1 ? Math.PI : 0.054) + k * 0.59
    const radius = id ? 54 + (id % 3) * 12 : 43
    x = r.x + Math.sin(angle) * radius
    z = r.z - Math.cos(angle) * radius
    if (c.units.some((u) => Math.hypot(x - u.x, z - u.z) < 10)) continue
    if (air || !blocked(r, x, z)) break
    if (k === 11) air = true
  }
  const heavy = !air && c.level >= 3 && id % 2 === 0
  const hp = air ? 124 : heavy ? 142 : 74
  const y = air ? Math.max(p.y + 14, ceiling(r, x, z)) : height(x, z) + 0.91
  const heading = Math.atan2(p.x - x, z - p.z)
  c.units.push({
    id,
    x,
    z,
    y,
    air,
    heavy,
    hp,
    max: hp,
    heading,
    goal: heading,
    speed: air ? 23 : 15,
    stun: 0,
    scan: 0,
    visible: false,
    reload: 2.35,
    ram: 0,
    pushX: 0,
    pushZ: 0,
    lastX: p.x,
    lastZ: p.z,
  })
  c.backup = [0, 3.1, 2.24, 1.52, 1.16, 0.91][c.level]
}
// Try increasingly wide detours around a blocked approach. Keep the same
// preference per unit so the steering doesn't oscillate at a tree or wall.
function approach(r, u, goal) {
  if (u.air) return goal
  const look = 4 + u.speed * 0.51
  const side = u.id % 2 ? 1 : -1
  for (const turn of [0, 0.58, -0.58, 1.17, -1.17, 1.74, -1.74, 2.42, -2.42]) {
    const a = goal + turn * side,
      dx = Math.sin(a),
      dz = -Math.cos(a)
    if (
      !blocked(r, u.x + dx * look, u.z + dz * look) &&
      !blocked(r, u.x + dx * look * 0.45, u.z + dz * look * 0.45)
    )
      return a
  }
  return goal + Math.PI
}
function scan(r, u, p, d) {
  const c = r.combat
  u.visible = d < (u.air ? 139 : 95 + c.level * 6) && sight(r, u, p) === 1
  if (u.visible) {
    const lead = clamp((d - 7) * 0.018, 0, 0.81) * r.speed
    u.lastX = p.x + lead * Math.sin(r.heading)
    u.lastZ = p.z - lead * Math.cos(r.heading)
  }
  let x = u.lastX - u.x,
    z = u.lastZ - u.z
  for (const v of c.units) {
    if (u === v || u.air !== v.air) continue
    const gap = distance(u, v)
    if (gap < 7) {
      const weight = ((7 - gap) * Math.max(1, d / 10)) / (gap || 1)
      x += (u.x - v.x) * weight
      z += (u.z - v.z) * weight
    }
  }
  u.goal = approach(r, u, Math.atan2(x, -z))
  u.scan = 0.11
}
function damage(r, p, n) {
  const armor = r.walking
    ? 1.1
    : clamp((1440 / fleet[r.model].mass) ** 0.48, 0.34, 1.14)
  const total = Math.min(100, r.damage + n * armor)
  if (r.damage < 100 && total === 100)
    r.impactFx = { ...p, age: 0, blast: true, strength: 1 }
  r.damage = total
}
// Test both oriented footprints. Resolve penetration even while the AI
// is offline or damage is cooling down. Only closing motion transfers energy.
function contact(r, u, p) {
  if (u.air || r.walking || Math.abs(p.y - u.y) > 2.5 || distance(r, u) > 9)
    return
  const spec = fleet[r.model],
    other = fleet[u.heavy ? 'armored' : 'patrol']
  const dx = Math.sin(r.heading),
    dz = -Math.cos(r.heading)
  const ux = Math.sin(u.heading),
    uz = -Math.cos(u.heading)
  const rx = u.x - r.x,
    rz = u.z - r.z
  const span = (v, forward, side) =>
    v.scale *
    ((v.kind === 'bike' ? 2.41 : v.chassis.length) * Math.abs(forward) +
      (v.kind === 'bike' ? 0.74 : v.chassis.width) * Math.abs(side)) *
    0.5
  let overlap = Infinity,
    nx = 0,
    nz = 0
  for (const [x, z] of [
    [dx, dz],
    [-dz, dx],
    [ux, uz],
    [-uz, ux],
  ]) {
    const separation = x * rx + z * rz
    const penetration =
      span(spec, x * dx + z * dz, z * dx - x * dz) +
      span(other, x * ux + z * uz, z * ux - x * uz) -
      Math.abs(separation)
    if (penetration <= 0) return
    if (penetration < overlap) {
      overlap = penetration
      nx = x * (Math.sign(separation) || 1)
      nz = z * (Math.sign(separation) || 1)
    }
  }
  const longitudinal = rx * dx + rz * dz
  const width = rx * dz - rz * dx
  const forward = nx * dx + nz * dz,
    side = nz * dx - nx * dz
  const closing =
    r.speed * forward +
    r.slip * side -
    u.speed * (nx * ux + nz * uz) -
    u.pushX * nx -
    u.pushZ * nz
  const x = u.x + nx * overlap,
    z = u.z + nz * overlap
  if (!blocked(r, x, z)) {
    u.x = x
    u.z = z
  } else {
    r.x = r.previous.x
    r.z = r.previous.z
    u.speed = 0
  }
  if (closing <= 0) return
  const transfer = other.mass / (other.mass + spec.mass)
  const impulse = closing * 1.17
  r.speed = clamp(r.speed - forward * impulse * transfer, -10, spec.limit)
  r.slip = clamp(r.slip - side * impulse * transfer, -12, 12)
  u.pushX += nx * impulse * (1 - transfer)
  u.pushZ += nz * impulse * (1 - transfer)
  if (closing < 3 || u.ram > 0) return
  r.yawRate += clamp(
    (width * forward + longitudinal * side) * closing * 0.028,
    -1.7,
    1.7,
  )
  r.dentEnd = longitudinal > 0 ? -1 : 1
  r.dentSide = Math.sign(width)
  r.impact = 0.29
  u.pushX += ux * u.speed
  u.pushZ += uz * u.speed
  u.speed = 0
  u.ram = 1.3
  u.stun = Math.max(u.stun, 0.71)
  r.impactFx = {
    ...p,
    age: 0,
    blast: false,
    strength: Math.min(1, closing / 23),
  }
  strike(r, u, closing * (1 - transfer) * 3.1)
  damage(r, p, closing * transfer * 1.1)
}
function pursue(r, u, p, dt) {
  const c = r.combat,
    d = distance(u, p)
  u.ram -= dt
  u.stun = Math.max(0, u.stun - dt)
  if (!u.stun && (u.scan -= dt) <= 0) scan(r, u, p, d)
  const error = wrap(u.goal - u.heading)
  const turn = dt * (u.air ? 2 : Math.max(1.19, 3.35 - u.speed * 0.058))
  if (!u.stun) u.heading += clamp(error, -turn, turn)
  const top = u.air ? 47 + c.level * 4 : 27 + c.level * 4
  const brake = u.air ? 17 : r.walking ? 2.3 : 3.5
  const target = u.stun
    ? 0
    : Math.min(top, Math.max(0, (d - brake) * 1.29)) *
      clamp(Math.cos(error), 0.14, 1)
  u.speed += clamp(target - u.speed, -dt * 32, dt * 13)
  u.pushX = damp(u.pushX, 0, 3.6, dt)
  u.pushZ = damp(u.pushZ, 0, 3.6, dt)
  const x = u.x + (Math.sin(u.heading) * u.speed + u.pushX) * dt,
    z = u.z + (-Math.cos(u.heading) * u.speed + u.pushZ) * dt
  if (u.air || !blocked(r, x, z)) {
    u.x = x
    u.z = z
  } else u.speed = 0
  u.y = u.air
    ? Math.max(ceiling(r, u.x, u.z), damp(u.y, p.y + 15, 1.9, dt))
    : height(u.x, u.z) + 0.91
  contact(r, u, p)
  if (u.stun) return
  if (u.hp <= 0 || !u.visible) return
  if ((u.reload -= dt) <= 0 && d < 56 && sight(r, u, p) === 1) {
    trace(c, { x: u.x, z: u.z, y: u.y }, p, true)
    damage(r, p, 3 + c.level * 0.93)
    u.reload = 2.72 - c.level * 0.225
  }
}
export function endChase(r, busted) {
  const down = r.combat.down
  r.combat = combatState()
  r.combat.disabled = 1.6
  if (busted) {
    r.job = null
    r.waypoint = null
  }
  r.result = {
    message: busted
      ? 'Busted · Released at Cedar Vale'
      : 'Escaped' + (down ? ' · ' + down + ' units disabled' : ''),
    seconds: 3.8,
  }
}
export function pursuit(r, dt) {
  const c = r.combat
  if (!c.level) return false
  const p = mount(r)
  c.backup -= dt

  c.units = c.units.filter((u) => u.hp > 0 && distance(u, p) < 245)
  if (c.units.length < c.level && c.backup <= 0 && c.unseen < 1.4) {
    dispatch(r, p)
    if (c.level >= 4 && c.units.length < c.level) dispatch(r, p)
  }
  let seen = false,
    pinned = false
  for (const u of c.units) {
    pursue(r, u, p, dt)
    if (!u.stun && u.visible && u.hp > 0) {
      seen = true
      if (distance(u, p) < (u.air ? 25 : 8)) pinned = true
    }
  }
  // A new offence resets the search clock even when the last unit is down.
  c.unseen = seen ? 0 : c.unseen + dt
  if (c.unseen >= escapeTime(c)) {
    endChase(r, false)
    return false
  }
  const trapped = pinned && Math.abs(r.speed) < (r.walking ? 0.65 : 1.8)
  c.arrest =
    trapped || r.damage >= 100 ? c.arrest + dt : Math.max(0, c.arrest - 2 * dt)
  if (c.arrest >= arrestTime) {
    endChase(r, true)
    return true
  }
  return false
}
