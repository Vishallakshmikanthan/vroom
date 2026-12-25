import { boulevard } from './network.js'
import { pursuit, endChase } from './pursuit.js'
import { combatState, weapons, escalate } from './combat.js'
import { vehicle, integrate } from './vehicle.js'
import {
  roads,
  height,
  depth,
  nearby,
  featureCache,
  onRoad,
  nearestStation,
  north,
  east,
} from './valley.js'
import { traffic, trafficState, trafficContact } from './traffic.js'
import { dispatch, moveTow } from './recovery.js'
import { climate, forecast } from './climate.js'
import { fleet, choose, offroad, onFoot, specialMotion } from './fleet.js'
import { impact } from './impact.js'
import { jobs, updateJob, downtown, startJob } from './jobs.js'
import { verticalStep, fly } from './stunts.js'
import { step } from './race.js'
const samples = [
  'x',
  'z',
  'heading',
  'pitch',
  'roll',
  'steer',
  'speed',
  'wheelAngle',
]
function snapshot(r) {
  for (const key of samples) r.previous[key] = r[key]
}
export function sampleDrive(r, out) {
  Object.assign(out, r)
  if (r.state === 'running')
    for (const key of samples)
      out[key] =
        r.previous[key] + (r[key] - r.previous[key]) * (r.accumulator / step)
  return out
}
export function freshDrive(saved) {
  const r = {
    ...vehicle(),
    combat: combatState(),
    ...trafficState(),
    climate: climate(saved),
    model: 'coupe',
    altitude: 0,
    vertical: 0,
    walking: false,
    parked: null,
    job: null,
    completed: 0,
    longest: Number.isFinite(saved?.longest) ? saved.longest : 0,
    best: {},
    result: null,
    impactFx: null,
    roam: true,
    x: 2.35,
    z: 0,
    heading: 0.153,
    yawRate: 0,
    fuel: 100,
    damage: 0,
    state: 'ready',
    previous: {},
    accumulator: 0,
    s: 0,
    query: featureCache(),
    waypoint: null,
  }
  if (
    saved?.version === 1 &&
    ['x', 'z', 'heading', 's', 'fuel', 'damage'].every((k) =>
      Number.isFinite(saved[k]),
    ) &&
    saved.damage >= 0 &&
    saved.damage <= 100 &&
    saved.fuel >= 0 &&
    saved.fuel <= 100
  ) {
    for (const k of ['x', 'z', 'heading', 's', 'fuel', 'damage'])
      r[k] = saved[k]
    if (Number.isSafeInteger(saved.completed) && saved.completed >= 0)
      r.completed = saved.completed
    for (const id of Object.keys(jobs))
      if (Number.isFinite(saved.best?.[id]) && saved.best[id] > 0)
        r.best[id] = saved.best[id]
    if (Object.hasOwn(fleet, saved.model)) r.model = saved.model
    if (fleet[r.model].kind === 'air')
      r.altitude = Math.max(12, Math.min(110, Number(saved.altitude) || 56))
    if (fleet[r.model].kind === 'boat' && depth(r.x, r.z) < 0.7)
      r.model = 'coupe'
  }
  if (saved?.atGrid === true) startJob(r, 'sprint')
  snapshot(r)
  return r
}
export function saveDrive(r) {
  const { x, z, heading } = r.parked ?? r
  const { s, fuel, damage, model, altitude } = r
  const { elapsed, hour, preset, rate } = r.climate
  return {
    version: 1,
    atGrid: r.job?.id === 'sprint' && !r.job.started,
    completed: r.completed,
    longest: r.longest,
    best: { ...r.best },
    model,
    altitude,
    x,
    z,
    heading,
    s,
    fuel,
    damage,
    climate: { elapsed, hour, preset, rate },
  }
}
export function service(r, action) {
  r.cruise = null
  if (r.combat.level && action !== 'route' && action !== 'foot') {
    if (action !== 'tow') return 'Lose the police first · Tow to surrender'
    endChase(r, true)
    release(r)
    return 'Busted · Released at Cedar Vale'
  }
  if (!['repair', 'fuel'].includes(action)) {
    if (r.job) r.waypoint = null
    r.job = r.result = null
  }
  if (action === 'stunts' && !r.tow) {
    choose(r, 'buggy')
    Object.assign(r, { x: 432, z: 339, heading: 0, waypoint: null })
    snapshot(r)
    return 'Stunt park · Accelerate toward the ramp'
  }
  if (action === 'city' || action.startsWith('job/')) {
    if (r.tow) return 'Recovery in progress'
    const result =
      action === 'city' ? downtown(r) : startJob(r, action.slice(4))
    snapshot(r)
    return result
  }
  if (action === 'foot' && r.clearance > 0.08) return 'Wait until you land'
  if (action === 'foot' || action.startsWith('pick/')) {
    const result = action === 'foot' ? onFoot(r) : choose(r, action.slice(5))
    snapshot(r)
    return result
  }
  if (
    ['tow', 'garage', 'home', 'travel'].includes(action) &&
    (r.walking || ['air', 'boat'].includes(fleet[r.model].kind))
  ) {
    choose(r, 'coupe')
    snapshot(r)
  }
  if (action === 'tow' || action === 'garage') {
    if (r.tow) return completeTow(r)
    dispatch(r, action === 'garage')
    snapshot(r)
    return 'Recovery dispatched'
  }
  if (r.tow) return 'Recovery in progress'
  if (action === 'repair') {
    r.damage = 0
    r.impactFx = null
    return 'Repairs complete'
  }
  if (action === 'fuel') {
    r.fuel = 100
    return 'Fuel tank filled'
  }
  const depot = nearestStation(r.x, r.z)
  if (action === 'route') {
    r.waypoint = { x: depot.x - 21, z: depot.z }
    return 'Fuel stop marked'
  }
  let target = onRoad(r.x, r.z)
  if (action === 'travel' && r.waypoint) {
    target = onRoad(r.waypoint.x, r.waypoint.z)
    r.waypoint = null
  }
  if (action === 'delivered') {
    target = onRoad(depot.x - 21, depot.z)
    r.fuel = 100
    r.damage = 0
    r.waypoint = null
  }
  if (action === 'home') target = { x: 2.35, z: 0, heading: 0.153 }
  Object.assign(r, vehicle(), trafficState(), target, {
    yawRate: 0,
    accumulator: 0,
  })
  snapshot(r)
  if (action === 'travel') return 'Arrived near waypoint'
  return action === 'delivered'
    ? 'Serviced at the garage'
    : action === 'home'
      ? 'Back at Cedar Vale'
      : 'Towed to the road'
}
function release(r) {
  const outcome = r.result
  service(r, 'home')
  r.result = outcome
  r.damage = 0
  r.fuel = 100
  r.impactFx = null
  r.state = 'ready'
}
function completeTow(r) {
  const { garage, goal } = r.tow
  r.tow = null
  Object.assign(r, goal)
  return service(r, garage ? 'delivered' : 'road')
}
export function cruise(r) {
  if (r.combat.level) return 'Cruise unavailable during pursuit'
  if (r.tow) return completeTow(r)
  if (r.walking || ['air', 'boat'].includes(fleet[r.model].kind))
    return 'Cruise needs a road vehicle'
  if (r.cruise) {
    r.cruise = null
    return 'Cruise off'
  }
  const { u, v, primary: d, col, row } = roads(r.x, r.z)
  if (d > 5.5 + 3.25 * boulevard(r.x, r.z))
    return 'Cruise follows the main roads'
  if (!r.fuel || r.damage >= 100) return 'Open services to get moving'
  if (r.job?.id === 'sprint') {
    r.job = r.waypoint = null
    r.actors = []
  }
  const vertical = Math.abs(u) < Math.abs(v)

  const direction = vertical ? -Math.cos(r.heading) : Math.sin(r.heading)
  r.cruise = {
    vertical,
    base: vertical ? col : row,
    sign: direction >= 0 ? 1 : -1,
  }
  return 'Cruise on · Steer or brake to cancel'
}
function pilot(r, keys) {
  if (!r.cruise) return keys
  if (
    keys.left ||
    keys.right ||
    keys.brake ||
    keys.handbrake ||
    r.impact ||
    r.fuel <= 0 ||
    r.damage >= 100
  ) {
    r.cruise = null
    return keys
  }
  const { vertical, base, sign } = r.cruise
  const look = Math.max(8, Math.abs(r.speed) * 0.78)
  const x = vertical
    ? north(r.z + look * sign, base) - sign * 1.45
    : r.x + look * sign
  const z = vertical ? r.z + look * sign : east(x, base) + sign * 1.45
  const error = Math.atan2(x - r.x, r.z - z) - r.heading
  const steer = Math.max(
    -1,
    Math.min(
      1,
      Math.atan2(Math.sin(error), Math.cos(error)) * 0.64 - r.yawRate * 0.075,
    ),
  )
  const target = Math.min(21, Math.max(0, (r.lead - 7) * 0.86))
  return {
    ...keys,
    manual: false,
    sensitivity: 1,
    gas: Math.max(0.001, Math.min(1, (target - r.speed) * 0.3)),
    brake: r.speed > target + 1 ? Math.min(0.85, (r.speed - target) * 0.1) : 0,
    left: Math.max(-steer, 0),
    right: Math.max(steer, 0),
  }
}
// Contacts use a capsule along the wheelbase. The returned normal points out
// of the obstacle and lets a glancing blow retain tangential speed.
function collision(r) {
  const spec = fleet[r.model]
  const { length, width, bike } = spec.chassis
  const radius = r.walking
    ? 0.36
    : bike
      ? 0.48
      : (spec.id === 'tank' ? 1.44 : width / 2) * spec.scale
  const half = r.walking ? 0 : bike ? 0.73 : (length * spec.scale) / 2 - radius
  const dx = Math.sin(r.heading),
    dz = -Math.cos(r.heading)
  let contact
  // Match the two concrete lines along the raised causeway.
  if (r.x > 660 && r.x < 808 && r.clearance < 0.9) {
    for (const k of [-1, 0, 1]) {
      const x = r.x + dx * k * half,
        z = r.z + dz * k * half
      if (x < 664 || x > 804) continue
      const lane = z - east(x)
      const slope = east(x + 0.5) - east(x - 0.5)
      const distance = Math.abs(lane) - 9
      const nz =
        ((Math.sign(distance) || -1) * Math.sign(lane)) / Math.hypot(1, slope)
      const nx = -slope * nz
      if (
        Math.abs(distance) > (radius + 0.24) * Math.hypot(1, slope) ||
        nx * (r.x - r.previous.x) + nz * (r.z - r.previous.z) >= 0
      )
        continue
      return {
        forward: dx * nx + dz * nz,
        right: dx * nz - dz * nx,
        arm: k * half,
      }
    }
  }
  nearby(r.x, r.z, r.query, 15, (item) => {
    if (contact) return
    if (item.kind === 'stone' && r.clearance > item.size * 0.68) return
    const square = ['house', 'station', 'tower'].includes(item.kind)
    const w = item.kind === 'house' ? 4.9 * item.size : 6.8
    const d = item.kind === 'house' ? 4.2 * item.size : 5.8
    const rad = square ? radius : radius + item.r
    for (let k = -2; k <= 2; k++) {
      const x = r.x - item.x + (dx * k * half) / 2,
        z = r.z - item.z + (dz * k * half) / 2
      const nx = square ? x - Math.max(-w, Math.min(w, x)) : x,
        nz = square ? z - Math.max(-d, Math.min(d, z)) : z
      if (nx * nx + nz * nz >= rad * rad) continue
      const len = Math.hypot(nx, nz) || 1
      // Drivers must be able to reverse out after a hit, even on a slope.
      if (nx * (r.x - r.previous.x) + nz * (r.z - r.previous.z) > 0) continue
      contact = {
        forward: (dx * nx + dz * nz) / len,
        right: (dx * nz - dz * nx) / len,
        arm: (k * half) / 2,
      }
      break
    }
  })
  return contact
}
function tick(r, keys) {
  keys = pilot(r, keys)
  snapshot(r)
  const spec = fleet[r.model]
  if (r.walking || ['air', 'boat'].includes(spec.kind)) {
    specialMotion(r, keys, spec, step, collision)
    if (
      !r.job &&
      r.waypoint &&
      Math.hypot(r.x - r.waypoint.x, r.z - r.waypoint.z) < 10
    )
      r.waypoint = null
    return
  }
  const surface = roads(r.x, r.z)
  const rough =
    surface.d > 5.6 + 3.25 * boulevard(r.x, r.z) &&
    !(Math.abs(r.x - 432) < 31 && Math.abs(r.z - 247) < 106)
  const dir = Math.sin(r.heading),
    forward = Math.cos(r.heading)
  const probe = (s, side) => ({
    y: height(
      r.x + dir * (s - r.s) + forward * side,
      r.z - forward * (s - r.s) + dir * side,
    ),
    curve: 0,
  })
  const power = r.fuel <= 0 || r.damage >= 100 ? 0 : 1 - r.damage * 0.006
  const travel =
    r.clearance > 0
      ? fly(r, keys, step)
      : integrate(
          r,
          {
            ...keys,
            grip:
              (rough
                ? offroad.has(r.model)
                  ? 0.91
                  : 0.62
                : surface.dirt && surface.primary > 5.6
                  ? 0.79
                  : 1) *
              (1 - r.climate.wet * 0.17),
            resistance: rough ? (offroad.has(r.model) ? 5 : 19) : 0,
            power: power * spec.power,
            mass: spec.mass,
            limit: spec.limit,
            turn: spec.turn,
            chassis: spec.chassis,
          },
          probe,
          step,
        )
  const side = r.slip * step
  r.x += dir * travel + forward * side
  r.z += -forward * travel + dir * side
  const actor = r.clearance < 1.7 && trafficContact(r)
  const flooded = r.clearance < 0.35 && depth(r.x, r.z) > 0.46
  const contact = collision(r)
  if (flooded || actor || contact) {
    r.x = r.previous.x
    r.z = r.previous.z
    if (
      actor &&
      !actor.rival &&
      !actor.walk &&
      r.speed > 17 &&
      !r.cruise &&
      r.impact <= 0 &&
      Math.abs(r.speed - actor.speed * Math.cos(actor.heading - r.heading)) > 16
    )
      escalate(r, 8)
    if (!flooded && !actor?.walk) impact(r, actor, actor ? null : contact)
    else {
      r.speed = 0
      r.slip = 0
      r.yawRate = 0
    }
  } else {
    r.s += Math.abs(travel)
    r.fuel = Math.max(0, r.fuel - Math.abs(travel) * (rough ? 0.007 : 0.0038))
  }
  verticalStep(r, step)
  // Pull up beside a depot at walking pace for a complimentary pit stop.
  if (
    !r.combat.level &&
    Math.abs(r.speed) < 1.1 &&
    nearestStation(r.x, r.z).distance < 28
  ) {
    r.fuel = Math.min(100, r.fuel + step * 30)
    r.damage = Math.max(0, r.damage - step * 25)
  }
  if (
    !r.job &&
    r.waypoint &&
    Math.hypot(r.x - r.waypoint.x, r.z - r.waypoint.z) < 12
  )
    r.waypoint = null
}
export function drive(r, keys, dt) {
  if (
    r.state === 'ready' &&
    (keys.fire ||
      keys.pulse ||
      keys.gas ||
      keys.brake ||
      (r.model === 'tank' && (keys.left || keys.right)) ||
      r.cruise ||
      (r.walking && (keys.left || keys.right)))
  )
    r.state = 'running'
  if (r.state === 'paused' || dt <= 0 || !Number.isFinite(dt)) return
  r.accumulator += Math.min(dt, 4)
  while (r.accumulator + 1e-12 >= step) {
    r.accumulator = Math.max(0, r.accumulator - step)
    if (r.impactFx && (r.impactFx.age += step) > 4.3) r.impactFx = null
    if (r.result && (r.result.seconds -= step) <= 0) r.result = null
    r.combat.disabled = Math.max(0, r.combat.disabled - step)
    if (r.job?.id !== 'sprint' || r.job.started) forecast(r.climate, step)
    else if (r.climate.preset !== 'Dynamic') {
      const hour = r.climate.hour
      forecast(r.climate, step)
      r.climate.hour = hour
    }
    traffic(r, step)
    if (r.tow) {
      snapshot(r)
      if (moveTow(r, step)) completeTow(r)
    } else if (r.state === 'running') {
      tick(r, keys)
      weapons(r, keys, step)
      if (pursuit(r, step)) release(r)
      updateJob(r, step)
    }
  }
}
