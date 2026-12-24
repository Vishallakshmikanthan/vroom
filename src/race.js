import { clamp, vehicle, integrate } from './vehicle.js'
export { clamp, damp } from './vehicle.js'
export const gates = [36, 700, 1350, 1970, 2620, 3280]
export const finish = 3920
export const step = 1 / 120

// Heading in radians along the centre line. Ease into each bend to keep
// curvature continuous at the entrance and exit, including the hairpins.
const turns = [
  [-40, 0],
  [6, 0],
  [106, 0.72],
  [290, -0.93],
  [470, 0.48],
  [625, -0.58],
  [735, 0.04],
  [850, 1.37],
  [998, -1.36],
  [1160, 0.25],
  [1360, -0.58],
  [1560, 1.08],
  [1725, -0.96],
  [1850, 0.67],
  [2020, -0.38],
  [2190, -1.49],
  [2340, 1.33],
  [2550, -0.26],
  [2790, 0.47],
  [2920, -0.88],
  [3070, 0.95],
  [3210, -1.36],
  [3360, 1.38],
  [3570, -0.96],
  [3780, 0.84],
  [3950, -0.2],
  [4300, -0.2],
]
const samples = []
let x = 0,
  z = 40,
  i = 1
for (let s = -40; s <= 4300; s++) {
  if (s > turns[i][0]) i++
  const [a, h] = turns[i - 1],
    [b, k] = turns[i]
  const u = (s - a) / (b - a),
    heading = h + (k - h) * (0.5 - 0.5 * Math.cos(u * Math.PI))
  const y = 2.8 * Math.cos(s / 85) + 1.4 * Math.cos(s / 47)
  samples.push({ x, y, z, heading })
  x += Math.sin(heading)
  z -= Math.cos(heading)
}
export function road(s, offset = 0) {
  const n = clamp(s + 40, 0, samples.length - 2),
    j = Math.floor(n),
    f = n - j
  const a = samples[j],
    b = samples[j + 1],
    heading = a.heading + f * (b.heading - a.heading)
  return {
    x: a.x + f * (b.x - a.x) + offset * Math.cos(heading),
    y: a.y + f * (b.y - a.y),
    z: a.z + f * (b.z - a.z) + offset * Math.sin(heading),
    heading,
    curve: b.heading - a.heading,
  }
}

const continuous = [
  's',
  'offset',
  'speed',
  'steer',
  'slip',
  'rpm',
  'headingError',
  'pitch',
  'roll',
  'wheelAngle',
]
function capture(r) {
  for (const field of continuous) r.previous[field] = r[field]
}
export function freshRace() {
  const race = {
    ...vehicle(),
    state: 'ready',
    roam: false,
    time: 45,
    s: 0,
    gate: 0,
    bonus: 0,
    accumulator: 0,
    previous: {},
  }
  capture(race)
  return race
}
export function samplePose(r, out = {}) {
  Object.assign(out, r)
  if (r.state === 'running') {
    const alpha = r.accumulator / step
    for (const field of continuous)
      out[field] = r.previous[field] + alpha * (r[field] - r.previous[field])
  }
  return out
}
export function resetVehicle(r) {
  // Recovery cannot advance the route, refill the clock or award a second bonus.
  if (r.state !== 'running') return
  Object.assign(r, vehicle())
  capture(r)
}
function tick(r, keys) {
  capture(r)
  const travel = integrate(r, keys, road, step)
  const next = gates[r.gate] ?? finish
  const crossing =
    travel > 0 && r.s <= next ? ((next - r.s) * step) / travel : Infinity
  r.bonus = Math.max(0, r.bonus - step)
  // The timer wins exact ties. Crossing time is resolved inside the physics tick.
  if (r.time <= Math.min(crossing, step) + 1e-10) {
    r.s = Math.max(0, r.s + (travel * r.time) / step)
    r.time = 0
    r.state = 'over'
  } else if (crossing <= step && next === finish) {
    r.s = finish
    r.time -= crossing
    r.state = 'finished'
  } else {
    if (crossing <= step) {
      r.gate++
      r.time += 10
      r.bonus = 1.45
    }
    r.s += travel
    if (r.s <= 0 && travel < 0) {
      r.s = 0
      r.speed = 0
      r.slip = 0
    }
    r.time -= step
  }
}
export function advance(r, keys, elapsed) {
  if (r.state === 'ready' && keys.gas) r.state = 'running'
  if (r.state !== 'running' || !Number.isFinite(elapsed) || elapsed <= 0) return
  r.accumulator += elapsed
  while (r.accumulator + 1e-12 >= step && r.state === 'running') {
    r.accumulator = Math.max(0, r.accumulator - step)
    tick(r, keys)
  }
  if (r.state !== 'running') r.accumulator = 0
}
