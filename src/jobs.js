import { hub, east, north, onRoad } from './network.js'
import { grid } from './traffic.js'
import { choose } from './fleet.js'
const city = hub(1, 0)
const eastEnd = (n) => ({ x: city.x + n, z: east(city.x + n) })
const northEnd = (n) => ({ x: north(city.z + n, 1), z: city.z + n })
const lake = (x, z) => ({ x, z })
export const jobs = {
  sprint: {
    name: 'Sunset Sprint',
    model: 'coupe',
    seconds: 55,
    stops: [-260, -160, -60, 40, 140, 240, 340, 440, 540].map(eastEnd),
  },
  taxi: {
    name: 'Downtown taxi',
    model: 'taxi',
    seconds: 85,
    stops: [eastEnd(-204), eastEnd(-92), city, northEnd(116), northEnd(248)],
    stop: true,
  },
  courier: {
    name: 'Express delivery',
    model: 'parcel',
    seconds: 112,
    stops: [
      eastEnd(-151),
      eastEnd(-335),
      eastEnd(-676),
      hub(0, 0),
      { x: north(0), z: 0 },
    ],
    stop: true,
  },
  air: {
    name: 'Valley air rally',
    model: 'plane',
    seconds: 70,
    stops: [
      eastEnd(-400),
      eastEnd(-81),
      { x: 1190, z: -237 },
      { x: 1624, z: -326 },
      { x: 2060, z: -141 },
    ],
    air: true,
  },
  lake: {
    name: 'Cedar slalom',
    model: 'speedboat',
    seconds: 55,
    stops: [
      lake(-196, -56),
      lake(-157, -66),
      lake(-120, -47),
      lake(-84, -62),
      lake(-119, -79),
      lake(-172, -56),
    ],
    water: true,
  },
}
export function startJob(r, id) {
  const j = jobs[id]
  if (!j || r.tow) return
  choose(r, j.model)
  const [a, b] = j.stops
  Object.assign(r, a, {
    heading: Math.atan2(b.x - a.x, a.z - b.z),
    waypoint: { ...b },
    job: { id, index: 1, time: j.seconds, started: false },
    result: null,
  })
  if (id === 'sprint') {
    r.z += 1.95
    r.heading = onRoad(a.x, a.z).heading
    r.climate.hour = 16.72
    r.climate.elapsed = 0
    r.climate.name = r.climate.preset === 'Dynamic' ? 'Clear' : r.climate.preset
    grid(r)
  }
  return j.name + ' · ' + (j.stop ? 'Stop at the markers' : 'Pass each marker')
}
export function downtown(r) {
  choose(r, 'coupe')
  const p = eastEnd(-167)
  Object.assign(r, onRoad(p.x, p.z), { waypoint: null })
  return 'Downtown · Free drive'
}
export function updateJob(r, dt) {
  const job = r.job
  if (!job) return
  if (!job.started && Math.abs(r.speed) < 0.35) return
  job.started = true
  const j = jobs[job.id],
    p = j.stops[job.index]
  job.time -= dt
  const d = Math.hypot(p.x - r.x, p.z - r.z)
  job.near = d < (j.air ? 40 : j.water ? 9 : 13)
  if (job.time <= 0 || r.damage >= 100) {
    r.result = { message: 'Job failed · Try again in Garage', seconds: 4 }
  } else if (job.near && (!j.stop || Math.abs(r.speed) < 1)) {
    job.index++
    if (job.index < j.stops.length) {
      r.waypoint = { ...j.stops[job.index] }
      return
    }
    r.completed++
    const seconds = +(j.seconds - job.time).toFixed(2)
    r.best[job.id] = Math.min(seconds, r.best[job.id] ?? Infinity)
    const name =
      job.id === 'sprint' ? j.name + ' · ' + place(r) + '/13' : j.name
    r.result = { message: name + ' complete · ' + seconds + ' s', seconds: 5 }
  } else return
  if (job.id === 'sprint') r.actors = []
  r.job = r.waypoint = null
}
export function place(r) {
  return 1 + r.actors.filter((a) => a.rival && a.x > r.x).length
}
