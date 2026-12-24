import { fleet } from './fleet.js'
import { depth, height, nearby } from './valley.js'
import { clamp } from './vehicle.js'

export function combatState() {
  return {
    heat: 0,
    level: 0,
    units: [],
    cooldown: 0,
    emp: 0,
    traces: [],
    pulse: null,
    hit: 0,
    arrest: 0,
    unseen: 0,
    backup: 0,
    serial: 0,
    aim: null,
    down: 0,
    disabled: 0,
  }
}
const repeater = { name: 'Repeater', delay: 0.184, damage: 14, range: 79 }
const cannon = { name: 'Cannon', delay: 0.96, damage: 91, range: 119 }
const blaster = { name: 'Blaster', delay: 0.32, damage: 18, range: 54 }
const rotary = { name: 'Rotary', delay: 0.106, damage: 11, range: 110 }
export function weapon(r) {
  if (r.walking) return blaster
  if (['tank', 'rocket'].includes(r.model)) return cannon
  if (['jet', 'gunship'].includes(r.model)) return rotary
  return repeater
}
export function escalate(r, amount) {
  const c = r.combat
  c.heat = Math.min(100, c.heat + amount)
  c.level = Math.ceil(c.heat / 20)
  c.unseen = 0
  r.cruise = null
}
export function mount(r) {
  const { x, z } = r
  const spec = fleet[r.model]
  const lift = r.walking
    ? 1.26
    : spec.kind === 'boat'
      ? depth(x, z) + 0.91
      : spec.kind === 'air'
        ? 0.59
        : r.model === 'tank'
          ? 2.08
          : spec.kind === 'truck'
            ? 1.41
            : 1.06
  return { x, z, y: height(x, z) + lift + r.altitude + r.clearance }
}
// Check the whole sight line before locking, including terrain ridges.
// Return the first obstruction fraction so even misses stop at cover.
export function sight(r, a, b) {
  const dx = b.x - a.x,
    dz = b.z - a.z,
    dy = b.y - a.y
  const d2 = dx * dx + dz * dz
  const n = Math.ceil(Math.sqrt(d2) / 4)
  let limit = 1
  for (let i = 1; i < n; i++) {
    const t = i / n
    if (height(a.x + dx * t, a.z + dz * t) > a.y + t * dy) {
      limit = t
      break
    }
  }
  nearby(
    (a.x + b.x) / 2,
    (a.z + b.z) / 2,
    r.query,
    Math.sqrt(d2) / 2 + 9,
    (o) => {
      const x = o.x - a.x,
        z = o.z - a.z
      const t = clamp((x * dx + z * dz) / (d2 || 1), 0, 1)
      const h =
        o.kind === 'tower'
          ? o.size + 4
          : o.kind === 'house' || o.kind === 'station'
            ? 8
            : o.size
      const miss = (x - t * dx) ** 2 + (z - t * dz) ** 2
      if (miss < o.r ** 2 && a.y + t * dy <= o.y + h)
        limit = Math.min(
          limit,
          Math.max(0, t - Math.sqrt((o.r ** 2 - miss) / (d2 || 1))),
        )
    },
  )
  return limit
}
export function trace(c, from, to, enemy = false, heavy = false) {
  c.traces.push({
    from,
    to: { x: to.x, y: to.y, z: to.z },
    enemy,
    heavy,
    life: 0.14,
  })
}
export function strike(r, u, amount) {
  u.hp -= amount
  if (u.hp > 0) return
  const c = r.combat
  c.down++
  escalate(r, 7)
  r.impactFx = {
    x: u.x,
    z: u.z,
    y: u.y - 0.67,
    age: 0,
    blast: true,
    strength: 0.85,
  }
}
function shoot(r) {
  const c = r.combat,
    w = weapon(r),
    from = mount(r)
  const dx = Math.sin(r.heading),
    dz = -Math.cos(r.heading)
  let target = null,
    best = Infinity
  for (const u of [...c.units, ...r.actors]) {
    if (u.walk || u.hp <= 0) continue
    const x = u.x - r.x,
      z = u.z - r.z
    const cop = u.hp !== undefined
    const d = Math.hypot(x, z)
    if (d > w.range || (!cop && x * dx + z * dz < d * 0.96)) continue
    const score = d - (x * dx + z * dz) * 0.23 + (cop ? 0 : 150)
    if (score >= best) continue
    const point = cop ? u : { x: u.x, y: height(u.x, u.z) + 0.84, z: u.z }
    if (Math.hypot(d, point.y - from.y) > w.range || sight(r, from, point) < 1)
      continue
    best = score
    target = { u, point, cop }
  }
  const heavy = w === cannon
  if (r.model === 'tank' && !r.walking) {
    const point = target?.point
    c.aim = point
      ? {
          heading: Math.atan2(point.x - from.x, from.z - point.z),
          pitch: Math.atan2(
            point.y - from.y,
            Math.hypot(point.x - from.x, point.z - from.z),
          ),
        }
      : null
  }
  if (target) {
    const { point, u, cop } = target
    trace(c, from, point, false, heavy)
    c.hit = 0.16
    if (cop) strike(r, u, w.damage)
    else {
      u.stun = heavy ? 4 : 1.4
      u.braking = true
    }
  } else {
    const to = { x: r.x + dx * w.range, z: r.z + dz * w.range, y: from.y }
    const fraction = sight(r, from, to)
    trace(
      c,
      from,
      {
        x: r.x + dx * w.range * fraction,
        z: r.z + dz * w.range * fraction,
        y: from.y,
      },
      false,
      heavy,
    )
  }
  c.cooldown = w.delay
  escalate(r, w.delay * 4.8)
}
export function weapons(r, keys, dt) {
  const c = r.combat
  c.cooldown = Math.max(0, c.cooldown - dt)
  c.emp = Math.max(0, c.emp - dt)
  c.hit = Math.max(0, c.hit - dt)
  if (c.traces.length) c.traces = c.traces.filter((t) => (t.life -= dt) > 0)
  if (c.pulse && (c.pulse.age += dt) > 0.61) c.pulse = null
  if (c.disabled > 0) return
  if (!r.walking && r.damage >= 100) return
  if (keys.fire && !c.cooldown) shoot(r)
  if (keys.pulse && !c.emp) {
    c.emp = 7
    const p = mount(r)
    c.pulse = { ...p, age: 0 }
    for (const u of c.units)
      if (Math.hypot(p.x - u.x, p.z - u.z, p.y - u.y) < 38) u.stun = 3.8
    escalate(r, 5)
  }
}
