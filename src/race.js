export const gates = [36, 700, 1350, 1970, 2620, 3280]
export const finish = 3920
export const clamp = (n, min, max) => Math.max(min, Math.min(max, n))
export const damp = (from, to, rate, dt) =>
  from + (to - from) * (1 - Math.exp(-rate * dt))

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
export function freshRace() {
  return {
    state: 'ready',
    time: 45,
    s: 0,
    offset: 0,
    speed: 0,
    steer: 0,
    slip: 0,
    gate: 0,
    bonus: 0,
    impact: 0,
  }
}
export function advance(r, keys, elapsed) {
  if (r.state === 'ready' && keys.gas) r.state = 'running'
  while (elapsed > 0 && r.state === 'running') {
    const dt = Math.min(elapsed, 1 / 120)
    elapsed -= dt
    const turn = Number(!!keys.right) - Number(!!keys.left)
    const curve = road(r.s).curve
    r.steer = damp(r.steer, turn, 10, dt)
    const throttle = keys.gas ? 12 - 0.155 * r.speed : -3.6
    const acceleration = keys.brake ? -24 : throttle
    r.speed = clamp(r.speed + acceleration * dt, 0, 56)
    const grip = keys.brake ? 4 : 6.4
    const target =
      r.steer * Math.min(10, r.speed * 0.49) - curve * r.speed * r.speed * 0.135
    r.slip = damp(r.slip, target, grip, dt)
    r.offset += r.slip * dt
    r.impact = Math.max(0, r.impact - dt)
    if (Math.abs(r.offset) > 3.96) {
      const side = Math.sign(r.offset)
      r.offset = side * 3.96
      if (r.impact === 0) {
        r.speed *= 0.73
        r.impact = 0.45
      }
      r.slip = -side * Math.abs(r.slip) * 0.32
    }
    r.bonus = Math.max(0, r.bonus - dt)
    // Resolve the exact time of a crossing, even on a slow frame.
    const next = gates[r.gate] ?? finish
    const crossing = r.speed > 0 ? (next - r.s) / r.speed : Infinity
    if (r.time <= Math.min(crossing, dt)) {
      r.s += r.speed * r.time
      r.time = 0
      r.state = 'over'
    } else if (crossing <= dt && next === finish) {
      r.s = finish
      r.time -= crossing
      r.state = 'finished'
    } else {
      if (crossing <= dt) {
        r.gate++
        r.time += 10
        r.bonus = 1.45
      }
      r.s += r.speed * dt
      r.time -= dt
    }
  }
}
