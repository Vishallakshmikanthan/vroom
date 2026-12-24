import {
  depth,
  height,
  nearby,
  nearestStation,
  onRoad,
  roads,
} from './valley.js'
const { sin, cos, atan2, hypot, min, max } = Math
const distance = (a, b) => hypot(a.x - b.x, a.z - b.z)
function clear(r, x, z) {
  if (depth(x, z) > 0.38) return false
  let free = true
  nearby(x, z, r.query, 12, (item) => {
    const w = item.kind === 'house' ? 5 * item.size : item.r
    if (Math.hypot(x - item.x, z - item.z) < w + 2.8) free = false
  })
  return free
}
// Search a 4 m lattice only on dispatch. Prefer roads and allow the winch
// to reach a car that is too tightly boxed in to drive the truck alongside.
function route(r, goal) {
  const open = [],
    costs = new Map()
  function offer(i, j, parent, cost) {
    const key = i * 10000 + j
    if ((costs.get(key) ?? Infinity) <= cost) return
    const x = r.x + 4 * i,
      z = r.z + 4 * j,
      d = hypot(x - goal.x, z - goal.z)
    if (parent && d > 4 && !clear(r, x, z)) return
    const p = { x, z, i, j, parent, cost, score: cost + 1.32 * d, d }
    costs.set(key, cost)
    let a = 0,
      b = open.length
    while (a < b) {
      const n = (a + b) >> 1
      if (open[n].score > p.score) a = n + 1
      else b = n
    }
    open.splice(a, 0, p)
  }
  offer(0, 0, null, 0)
  for (let n = 0; open.length && n < 6000; n++) {
    const p = open.pop()
    if (p.d <= 5) {
      const points = [{ ...goal }]
      for (let q = p; q; q = q.parent)
        if (distance(q, points.at(-1)) > 0.3) points.push(q)
      return points.reverse()
    }
    const rough = roads(p.x, p.z).d > 5.6
    for (let a = -1; a < 2; a++)
      for (let b = -1; b < 2; b++) {
        if (!a && !b) continue
        const turn =
          p.parent && (p.i - p.parent.i !== a || p.j - p.parent.j !== b)
        offer(
          p.i + a,
          p.j + b,
          p,
          p.cost + hypot(a, b) * (rough ? 5.3 : 4) + (turn ? 3 : 0),
        )
      }
  }
  return [{ x: r.x, z: r.z }, { ...goal }]
}
export function dispatch(r, garage) {
  const depot = nearestStation(r.x, r.z)
  let goal = garage ? onRoad(depot.x - 21, depot.z) : onRoad(r.x, r.z)
  if (!garage && distance(r, goal) < 18) {
    const k = cos(goal.heading - r.heading) > 0 ? 1 : -1
    goal = onRoad(
      goal.x + sin(goal.heading) * 36 * k,
      goal.z - cos(goal.heading) * 36 * k,
    )
  }
  const points = route(r, goal)
  let length = 0
  points[0].s = 0
  for (let i = 1; i < points.length; i++)
    points[i].s = length += distance(points[i], points[i - 1])
  const heading =
    length > 1 ? atan2(points[1].x - r.x, r.z - points[1].z) : goal.heading
  r.tow = {
    points,
    garage,
    goal,
    length,
    age: 0,
    original: r.heading,
    heading,
    phase: 'Flatbed approaching',
    duration: max(3, min(40, length / 12)),
    truck: {},
    lift: 0,
  }
  r.clearance = r.flight = r.liftSpeed = r.compression = r.springSpeed = 0
  r.state = 'running'
  r.speed = r.yawRate = r.slip = 0
  moveTow(r, 0)
}
const ease = (t) => t * t * (3 - 2 * t)
function sample(job, s) {
  const pts = job.points
  if (s > job.length || pts.length === 1) {
    const h =
      job.length > 1
        ? atan2(job.goal.x - pts.at(-2).x, pts.at(-2).z - job.goal.z)
        : job.heading
    return {
      x: job.goal.x + sin(h) * (s - job.length),
      z: job.goal.z - cos(h) * (s - job.length),
    }
  }
  const index = pts.findIndex((q) => q.s >= s)
  const a = pts[max(0, index - 1)],
    b = pts[max(1, index)]
  const f = (s - a.s) / (b.s - a.s || 1)
  return { x: a.x + (b.x - a.x) * f, z: a.z + (b.z - a.z) * f }
}
export function moveTow(r, dt) {
  const j = r.tow,
    t = (j.age += dt)
  const loading = t < 6,
    unloading = t >= 6 + j.duration
  const f = loading
    ? ease(min(1, max(0, (t - 3) / 3)))
    : unloading
      ? 1 - ease(min(1, (t - 6 - j.duration) / 2.5))
      : 1
  const station = loading
    ? min(j.length, 5.8) * f
    : min(5.8, j.length) +
      (j.length - min(j.length, 5.8)) * min(1, (t - 6) / j.duration)
  const offset =
    t < 3
      ? 5.8 + min(34, max(14, j.length - 6)) * (1 - t / 3) ** 2
      : loading
        ? min(j.length, 5.8) * (1 - f)
        : 5.8 * (1 - f)
  const pos = sample(j, station),
    truck = sample(j, station + offset)
  const before = sample(j, max(0, station + offset - 3)),
    after = sample(j, station + offset + 3)
  const heading = atan2(after.x - before.x, before.z - after.z)
  j.truck = {
    ...truck,
    heading,
    grade: Math.atan2(
      height(after.x, after.z) - height(before.x, before.z),
      distance(after, before),
    ),
  }
  j.lift = f * 0.98
  j.phase =
    t < 3
      ? 'Flatbed approaching'
      : loading
        ? 'Winching aboard'
        : unloading
          ? 'Unloading'
          : j.garage
            ? 'To the garage'
            : 'Recovering to road'
  const target = loading ? j.original : unloading ? j.goal.heading : heading
  const diff = target - heading
  r.heading = heading + atan2(sin(diff), cos(diff)) * (1 - f)
  r.x = pos.x
  r.z = pos.z
  return t >= 8.5 + j.duration
}
