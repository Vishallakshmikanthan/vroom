import { highway, north, east, hash, hub, cityAt } from './network.js'
const { abs, hypot, min, max } = Math
function position(a) {
  const { vertical, sign, base, p } = a
  const road = vertical ? north : east
  const offset = a.rival
    ? a.lane
    : a.walk
      ? a.side * 7.4
      : (vertical ? -1 : 1) * sign * 2.45
  const b = road(p, base) + offset
  const slope = road(p + 0.5, base) - road(p - 0.5, base)
  a.x = vertical ? b : p
  a.z = vertical ? p : b
  a.heading = Math.atan2(
    sign * (vertical ? slope : 1),
    -sign * (vertical ? 1 : slope),
  )
}
function populate(r) {
  const { col, row, u, v } = highway(r.x, r.z)
  const { x, z } = hub(col, row)
  const initial = !r.actors.length
  for (const vertical of [true, false]) {
    const base = vertical ? col : row,
      axis = vertical ? r.z : r.x
    if (abs(vertical ? u : v) > 365) continue
    for (const sign of [-1, 1]) {
      const lane = r.actors.filter(
        (a) =>
          !a.walk &&
          a.vertical === vertical &&
          a.base === base &&
          a.sign === sign,
      )
      for (const gap of initial ? [-36, 88, 202, 311] : [295]) {
        if (lane.length >= 5) break
        const p = axis - sign * gap
        if (lane.some((a) => abs(a.p - p) < 91)) continue
        const id = ++r.sequence
        const a = {
          p,
          base,
          vertical,
          sign,
          id,
          speed: 21,
          limit: 21.8 + hash(id, base) * 4,
          walk: false,
        }
        position(a)
        if (hypot(a.x - r.x, a.z - r.z) > 370) continue
        r.actors.push(a)
        lane.push(a)
      }
    }
    // Walk back and forth on both verges, leaving the crossing clear.
    const origin = vertical ? z : x
    if (abs(axis - origin) > 320) continue
    for (const side of [-1, 1])
      for (const end of [-1, 1]) {
        const count = cityAt(col, row) ? 6 : 3
        for (let n = 0; n < count; n++) {
          const key = [vertical, col, row, side, end, n].join('/')
          if (r.actors.some((a) => a.key === key)) continue
          const id = ++r.sequence
          const center = origin + end * (37 + n * 29)
          const a = {
            key,
            vertical,
            base,
            sign: id % 2 ? 1 : -1,
            id,
            walk: true,
            p: center + hash(id, 23) * 18 - 9,
            center,
            side,
            speed: 1.1 + hash(id, 38) * 0.65,
          }
          position(a)
          if (hypot(a.x - r.x, a.z - r.z) < 232) r.actors.push(a)
        }
      }
  }
}
export function trafficState() {
  return {
    actors: [],
    sequence: 0,
    populateIn: 0,
    trafficTime: 0,
    lead: Infinity,
  }
}
export function grid(r) {
  // Six ahead and six behind. Faster entrants lead each lane.
  const offsets = [11, 13, 22, 29, 36, 46, -11, -13, -22, -29, -36, -43]
  r.actors = [
    -0.95, 5.65, 1.95, -5.65, -1.95, 5.65, -1.95, 5.65, 1.95, -5.65, -1.95,
    5.65,
  ].map((lane, i) => {
    const a = {
      id: i + 1,
      rival: true,
      vertical: false,
      base: 0,
      sign: 1,
      speed: 0,
      lane,
      limit: i < 6 ? 23 + i * 1.85 : 22 - (i - 6) * 0.7,
      p: r.x + offsets[i],
    }
    position(a)
    return a
  })
}
export function traffic(r, dt) {
  if (r.job?.id === 'sprint') {
    if (!r.job.started) return
    for (const a of r.actors) {
      a.stun = Math.max(0, (a.stun || 0) - dt)
      a.speed = a.stun
        ? a.speed * (1 - 1.6 * dt)
        : Math.min(
            a.limit,
            a.speed + dt * (a.id <= 6 ? 5.2 + a.id * 0.34 : 5.1),
          )
      const slope = east(a.p + 0.5) - east(a.p - 0.5)
      const motion = (dt * a.speed) / Math.hypot(1, slope)
      const gap = r.x - a.x
      const yielding = gap > 0 && gap < 6 + motion && Math.abs(a.z - r.z) < 2.15
      const blocked =
        yielding ||
        r.actors.some(
          (b) =>
            b !== a &&
            Math.abs(b.lane - a.lane) < 2 &&
            b.p > a.p &&
            b.p - a.p < 5 + motion,
        )
      if (!blocked) a.p += motion
      else a.speed = Math.max(0, a.speed - 14 * dt)
      position(a)
    }
    return
  }
  if (r.actors[0]?.rival) r.actors = []
  r.trafficTime += dt
  if (r.trafficTime < 1 / 30) return
  dt = r.trafficTime
  r.trafficTime = 0
  r.populateIn -= dt
  if (r.populateIn <= 0) {
    r.populateIn = 0.47
    r.actors = r.actors.filter(
      (a) => hypot(a.x - r.x, a.z - r.z) < (a.walk ? 254 : 390),
    )
    populate(r)
  }
  r.lead = Infinity
  const here = highway(r.x, r.z)
  const cars = r.actors.filter((a) => !a.walk)
  for (const a of r.actors) {
    const dist = (a.x - r.x) ** 2 + (a.z - r.z) ** 2
    if (a.walk) {
      if (abs(a.p - a.center) > 12) a.sign = -Math.sign(a.p - a.center)
      if (dist < 12) a.sign = Math.sign(a.p - (a.vertical ? r.z : r.x)) || 1
      a.p += a.speed * a.sign * dt
      position(a)
      continue
    }
    if (a.stun > 0) {
      a.stun -= dt
      a.speed *= Math.exp(-dt * 4)
      a.p += a.speed * a.sign * dt
      position(a)
      continue
    }
    const delta = (a.p - (a.vertical ? r.z : r.x)) * a.sign
    const side = abs(
      a.vertical ? here.u + a.sign * 2.45 : here.v - a.sign * 2.45,
    )
    let gap = side < 2.2 && delta < 0 ? -delta : Infinity
    if (
      r.cruise &&
      r.cruise.vertical === a.vertical &&
      r.cruise.sign === a.sign &&
      delta > 0
    )
      r.lead = min(r.lead, delta)
    const road = highway(a.x, a.z)
    const junction = -(a.vertical ? road.v : road.u) * a.sign
    const conflict = r.cruise && r.cruise.vertical !== a.vertical
    const myJunction = conflict
      ? -(a.vertical ? here.u : here.v) * r.cruise.sign
      : Infinity
    if (
      conflict &&
      a.speed > 3 &&
      junction < 10 &&
      junction > -10 &&
      myJunction > 0 &&
      myJunction < 45
    )
      r.lead = min(r.lead, myJunction)
    for (const b of cars) {
      if (b.vertical === a.vertical) {
        const ahead = (b.p - a.p) * a.sign
        if (b.sign === a.sign && ahead > 0) gap = min(gap, ahead)
      } else if (
        !a.vertical &&
        junction < 63 &&
        junction > 9 &&
        b.speed > 2 &&
        abs(b.p - a.z) < 42
      ) {
        gap = min(gap, junction - 8)
      }
    }
    // Brake before the stop line. Once committed, clear the intersection.
    if (
      junction > 9 &&
      junction < 75 &&
      dist < 9500 &&
      abs(a.vertical ? here.v : here.u) < 5.6 &&
      (!conflict || myJunction > -9)
    )
      gap = min(gap, junction - 8)
    const target = min(a.limit, max(0, (gap - 7) * 0.91))
    a.braking = target < a.speed - 1
    a.speed += max(-dt * 13, min(dt * 4, target - a.speed))
    a.p += a.speed * a.sign * dt
    position(a)
  }
}
export function trafficContact(r) {
  for (const a of r.actors) {
    const dx = r.x - a.x,
      dz = r.z - a.z
    if (dx * dx + dz * dz > 22) continue
    const forward = dx * Math.sin(a.heading) - dz * Math.cos(a.heading)
    const lateral = dx * Math.cos(a.heading) + dz * Math.sin(a.heading)
    if (
      abs(forward) < (a.walk ? 2.25 : 4.1) &&
      abs(lateral) < (a.walk ? 1.25 : 1.92)
    )
      return a
  }
}
