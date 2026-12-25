import { clamp, damp, vehicle } from './vehicle.js'
import { onRoad, regionsNear } from './network.js'
import { height, depth, nearby } from './valley.js'
import { trafficState } from './traffic.js'

// Mass in kg, speed in m/s. Scale is visual, steering is relative to the coupe.
export const fleet = {}
// Model dimensions feed rendering, chassis probes and the collision capsule.
// Front bias is a share of engine force, not the weight distribution.
function chassis(id, kind, scale) {
  const big = kind === 'truck',
    bike = kind === 'bike',
    monster = id.startsWith('monster') || id === 'mine'
  const radius = monster ? 0.68 : id === 'tractor' ? 0.71 : big ? 0.445 : 0.365
  const length =
    {
      bus: 7.3,
      limo: 6.3,
      mini: 3.74,
      hatch: 4.04,
      classic: 4.93,
      rally: 4.17,
      sedan: 4.66,
      patrol: 4.79,
      taxi: 4.6,
      formula: 4.79,
      buggy: 4.16,
      tractor: 3.78,
      rocket: 4.88,
      hotrod: 4.2,
      van: 4.8,
      parcel: 5.42,
      rcTruck: 4.54,
    }[id] ?? (big ? 5.05 : 4.34)
  const width = big
    ? 2.24
    : ['sport', 'racer', 'formula', 'rocket'].includes(id)
      ? 2.08
      : 1.89

  const race = ['formula', 'sport', 'racer', 'rocket'].includes(id)
  const dirt =
    ['rally', 'buggy', 'trail', 'pickup', 'rcTruck'].includes(id) || monster
  const front = [
    'hatch',
    'mini',
    'sedan',
    'taxi',
    'parcel',
    'van',
    'ice',
  ].includes(id)
  const rear =
    ['classic', 'hotrod', 'rocket', 'formula', 'racer'].includes(id) || bike
  return {
    length,
    width,
    radius,
    wheelbase: id === 'coupe' ? 2.89 : (bike ? 1.82 : length * 0.656) * scale,
    track: id === 'coupe' ? 1.872 : bike ? 0.57 : (width - 0.086) * scale,
    tyre: id === 'coupe' ? 0.354 : radius * scale,
    spring: race ? 1.54 : dirt ? 0.77 : big ? 0.91 : 1,
    cg:
      (race ? 0.319 : monster ? 1.07 : big ? 0.81 : bike ? 0.61 : 0.48) * scale,
    travel: (dirt ? 0.177 : big ? 0.111 : race ? 0.051 : 0.082) * scale,
    aero: id === 'formula' ? 3.7 : race ? 1.94 : big ? 0.16 : 1.05,
    front: front ? 0.8 : rear ? 0.08 : dirt ? 0.49 : 0.43,
    grip: race ? 1.08 : big && !dirt ? 0.89 : rear && !bike ? 0.95 : 1,
    pivot: id === 'tank',
    bike,
  }
}

function group(category, kind, rows) {
  for (const [id, name, color, mass, limit, power, turn, scale = 1] of rows)
    fleet[id] = {
      id,
      name,
      color,
      mass,
      limit,
      power,
      turn,
      scale,
      chassis: chassis(id, kind, scale),
      category,
      kind,
    }
}
group('Street', 'car', [
  ['coupe', 'Apex GT', 0xc91022, 1440, 56, 1, 1],
  ['sedan', 'Civic sedan', 0x547773, 1570, 46, 0.74, 0.97],
  ['mini', 'City compact', 0xd4b83c, 960, 40, 0.59, 1.22, 0.86],
  ['sport', 'Veloce RS', 0xee5533, 1300, 56, 1.17, 1.06],
  ['hatch', 'Hot hatch', 0x94b529, 1210, 48, 0.82, 1.14, 0.93],
  ['classic', 'Classic V8', 0x7e2647, 1810, 45, 1.02, 0.88, 1.04],
  ['limo', 'Stretch limo', 0x141722, 2650, 39, 0.86, 0.65, 1.16],
  ['taxi', 'City taxi', 0xffbe1e, 1620, 45, 0.79, 0.97],
  ['patrol', 'Patrol car', 0x203557, 1770, 53, 1.21, 0.97],
  ['hotrod', 'Hot rod', 0xcc2912, 1340, 51, 1.15, 0.86],
  ['rally', 'Gravel rally', 0x266aa8, 1320, 53, 1.02, 1.11],
  ['racer', 'Cup racer', 0x39b6ae, 1160, 56, 1.24, 1.15],
  ['formula', 'Open wheel', 0xd62838, 845, 56, 1.04, 1.19],
  ['rocket', 'Rocket sprint', 0xea7332, 1580, 56, 1.58, 0.89],
  ['rc', 'RC racer', 0xfaa607, 420, 24, 0.25, 1.48, 0.54],
])
group('Utility', 'truck', [
  ['pickup', 'Trail pickup', 0x447768, 2130, 43, 1.17, 0.88, 1.06],
  ['van', 'Cargo van', 0xf6f1df, 2280, 38, 0.86, 0.82],
  ['parcel', 'Parcel van', 0x996342, 2360, 36, 0.88, 0.83],
  ['ice', 'Ice cream van', 0xf688a0, 2370, 32, 0.78, 0.8],
  ['armored', 'Armored van', 0x3b4350, 3980, 37, 1.41, 0.7, 1.1],
  ['bus', 'City bus', 0xd99b25, 7300, 31, 1.95, 0.55, 1.17],
  ['truck', 'Freight truck', 0xbf332b, 5480, 38, 1.87, 0.66, 1.15],
  ['fire', 'Fire engine', 0xda2727, 6190, 36, 2.09, 0.65, 1.18],
  ['tractor', 'Farm tractor', 0x48703d, 3140, 21, 1.09, 0.99],
  ['mine', 'Mining truck', 0xe3a732, 7400, 28, 2.39, 0.5, 1.34],
  ['monster', 'Monster truck', 0x972997, 3430, 41, 1.68, 0.75, 1.2],
  ['monsterVan', 'Monster van', 0x2774a0, 3760, 37, 1.57, 0.77, 1.16],
  ['buggy', 'Dune buggy', 0xff8031, 910, 43, 0.73, 1.23, 0.92],
  ['rcTruck', 'RC truck', 0x8650ce, 480, 25, 0.33, 1.46, 0.57],
  ['tank', 'Tracked tank', 0x536340, 9900, 24, 3.1, 0.84, 1.13],
])
group('Bikes', 'bike', [
  ['bike', 'Superbike', 0xf73724, 420, 56, 0.49, 1.29],
  ['policeBike', 'Patrol bike', 0x224398, 492, 52, 0.47, 1.21],
  ['trail', 'Trail bike', 0xe7a237, 370, 41, 0.38, 1.4],
])
group('Water', 'boat', [
  ['speedboat', 'Powerboat', 0xfbeccf, 1630, 27, 1, 1],
  ['rescue', 'Patrol boat', 0x216fc1, 1860, 22, 0.86, 1.17],
  ['sub', 'Mini submarine', 0xf7c545, 2460, 12, 0.68, 1.5],
])
group('Air', 'air', [
  ['heli', 'Helicopter', 0xfc7c26, 2400, 41, 0.91, 1.12],
  ['policeHeli', 'Police helicopter', 0x355595, 2590, 43, 0.99, 1.11],
  ['gunship', 'Gunship', 0x556348, 3910, 47, 1.02, 1],
  ['jet', 'Fighter jet', 0x778ca4, 8100, 91, 1.74, 0.76],
  ['airliner', 'Airliner', 0xeeeeed, 14300, 72, 0.89, 0.48, 1.57],
  ['floatplane', 'Seaplane', 0xeca72e, 1530, 48, 0.88, 0.96],
  ['plane', 'Light plane', 0xe2593b, 1150, 54, 1.1, 1],
  ['transport', 'Transport plane', 0x696b52, 10800, 65, 0.92, 0.62, 1.33],
])
export const offroad = new Set([
  'pickup',
  'buggy',
  'rally',
  'tank',
  'tractor',
  'monster',
  'monsterVan',
  'trail',
  'mine',
  'rcTruck',
])
export function launch(x, z) {
  let best,
    dist = Infinity
  regionsNear(x, z, 2500, ({ lake: l }) => {
    if (!l) return
    for (const k of [0, 0.32, -0.32]) {
      const px = l.x + k * l.rx,
        d = Math.hypot(px - x, l.z - z)
      if (d < dist && depth(px, l.z) > 2.4) {
        best = { x: px, z: l.z, heading: k > 0 ? -1.57 : 1.57 }
        dist = d
      }
    }
  })
  return best
}
export function choose(r, id) {
  if (!Object.hasOwn(fleet, id) || r.tow) return
  const next = fleet[id]
  let spawn
  if (next.kind === 'boat') {
    spawn = launch(r.x, r.z)
    if (!spawn) return 'No suitable water nearby'
  } else if (
    depth(r.x, r.z) > 0.4 ||
    fleet[r.model]?.kind === 'air' ||
    r.walking
  ) {
    spawn = onRoad(r.x, r.z)
  }
  Object.assign(r, vehicle(), trafficState(), spawn, {
    model: id,
    altitude: next.kind === 'air' ? 56 : 0,
    vertical: 0,
    walking: false,
    parked: null,
    cruise: null,
    damage: 0,
    fuel: 100,
    yawRate: 0,
    impactFx: null,
  })
  return next.name + ' ready'
}
export function onFoot(r) {
  if (r.tow || ['air', 'boat'].includes(fleet[r.model].kind))
    return 'Choose a land vehicle first'
  if (r.walking) {
    const p = r.parked
    if (Math.hypot(p.x - r.x, p.z - r.z) > 6) {
      r.waypoint = { x: p.x, z: p.z }
      return 'Parked vehicle marked on map'
    }
    Object.assign(r, p, {
      parked: null,
      walking: false,
      waypoint: null,
      speed: 0,
    })
    return fleet[r.model].name
  }
  if (Math.abs(r.speed) > 1) return 'Stop before getting out'
  const { x, z, heading } = r
  r.parked = { x, z, heading }
  r.walking = true
  r.cruise = null
  r.speed = 0
  r.yawRate = 0
  r.x -= Math.cos(heading) * 2.2
  r.z -= Math.sin(heading) * 2.2
  return 'On foot · Return to your vehicle to drive'
}
export function specialMotion(r, keys, spec, dt, collision) {
  const air = spec.kind === 'air',
    walk = r.walking
  const steer = Number(keys.right || 0) - Number(keys.left || 0)
  const throttle = Number(keys.gas || 0) - Number(keys.brake || 0)
  const enabled = walk || (r.damage < 100 && r.fuel > 0)
  const speed = walk ? 5.4 : spec.limit
  const target =
    keys.handbrake || !enabled
      ? 0
      : throttle * speed * (throttle < 0 ? (air ? 0 : 0.54) : 1)
  r.speed = damp(
    r.speed,
    target,
    walk ? 8 : keys.handbrake ? 3.2 : air ? 0.43 * spec.power : 1.05,
    dt,
  )
  r.steer = damp(r.steer, steer, 7, dt)
  const rotor = ['heli', 'policeHeli', 'gunship'].includes(spec.id)
  const authority = walk
    ? 2.6
    : air
      ? rotor
        ? 1.24
        : 0.22 + Math.min(0.77, Math.abs(r.speed) * 0.027)
      : (r.speed < 0 ? -1 : 1) *
        (0.32 + Math.min(1.29, Math.abs(r.speed) * 0.24))
  r.yawRate = damp(
    r.yawRate,
    r.steer * authority * (walk ? 1 : spec.turn),
    walk ? 16 : rotor ? 6 : 3.8,
    dt,
  )
  r.heading += r.yawRate * dt
  r.roll = damp(r.roll, walk ? 0 : -r.steer * (air ? 0.43 : 0.11), 4, dt)
  const dx = Math.sin(r.heading),
    dz = -Math.cos(r.heading)
  r.x += r.speed * dt * dx
  r.z += r.speed * dt * dz
  const wet = depth(r.x, r.z)
  if (walk ? collision(r) || wet > 0.36 : !air && wet < 0.76) {
    r.x = r.previous.x
    r.z = r.previous.z
    r.speed = 0
  }
  if (air) {
    const lift = enabled ? (keys.handbrake ? 0 : throttle * 12) : -10
    r.vertical = damp(r.vertical, lift, 2.1, dt)
    r.altitude = clamp(r.altitude + r.vertical * dt, 3, 110)
    let floor = 3
    nearby(r.x, r.z, r.query, 14, (item) => {
      if (Math.hypot(item.x - r.x, item.z - r.z) > item.r + 4) return
      floor = Math.max(
        floor,
        (item.kind === 'tower'
          ? item.size + 9
          : item.kind === 'pine'
            ? item.size
            : 11) + 3,
      )
    })
    r.altitude = Math.max(r.altitude, floor)
    r.pitch = damp(r.pitch, r.vertical * 0.012, 3, dt)
  } else if (spec.id === 'sub')
    r.altitude = damp(
      r.altitude,
      keys.handbrake ? -Math.min(2, wet - 0.5) : 0,
      2,
      dt,
    )
  r.rpm = walk ? 0 : 900 + (5500 * Math.abs(r.speed)) / speed
  r.gear = r.speed < 0 ? -1 : 1
  r.s += Math.abs(r.speed) * dt
  if (!walk) r.fuel = Math.max(0, r.fuel - Math.abs(r.speed) * dt * 0.0038)
}
