import test from 'node:test'
import assert from 'node:assert/strict'
import { fleet } from '../src/fleet.js'
import { climate, forecast } from '../src/climate.js'
import { freshDrive, drive, saveDrive, service } from '../src/roam.js'
import { highway, regionsNear, roads } from '../src/network.js'
import { depth, station } from '../src/valley.js'
import { impact } from '../src/impact.js'
import { jobs, updateJob } from '../src/jobs.js'
import { saveManager } from '../src/saves.js'

test('all garage vehicles respond to throttle, stay finite and persist', () => {
  assert.equal(Object.keys(fleet).length, 44)
  for (const spec of Object.values(fleet)) {
    const r = freshDrive()
    service(r, 'pick/' + spec.id)
    assert.equal(r.model, spec.id)
    if (spec.kind === 'boat') assert.ok(depth(r.x, r.z) > 0.76)
    drive(r, { gas: 1, right: 0.04 }, 0.87)
    assert.ok(r.speed > 0 && r.speed <= spec.limit, spec.id)
    assert.ok(
      Number.isFinite(r.x + r.z + r.speed + r.heading + r.roll + r.altitude),
      spec.id,
    )
    assert.equal(freshDrive(saveDrive(r)).model, spec.id)
  }
})
test('walking leaves the car parked, checks proximity and can resume driving', () => {
  const r = freshDrive()
  const x = r.x
  service(r, 'foot')
  assert.equal(r.walking, true)
  drive(r, { gas: 1 }, 2)
  assert.equal(saveDrive(r).x, x)
  service(r, 'foot')
  assert.ok(r.walking && r.waypoint)
  Object.assign(r, r.parked)
  service(r, 'foot')
  assert.equal(r.walking, false)
  assert.equal(r.speed, 0)
})
test('civilians move with the player parked, stay in their lanes, and freeze on pause', () => {
  const r = freshDrive()
  drive(r, {}, 0.2)
  const car = r.actors.find((a) => !a.walk),
    walker = r.actors.find((a) => a.walk)
  const p = car.p,
    q = walker.p
  drive(r, {}, 0.5)
  assert.notEqual(car.p, p)
  assert.notEqual(walker.p, q)
  const h = highway(car.x, car.z)
  assert.ok(Math.abs(Math.abs(car.vertical ? h.u : h.v) - 2.45) < 0.001)
  r.state = 'paused'
  const snapshot = JSON.stringify([car, walker, r.climate])
  drive(r, {}, 1)
  assert.equal(JSON.stringify([car, walker, r.climate]), snapshot)
})
test('weather fronts change, roads dry out and clock hold is independent', () => {
  const c = climate()
  const names = new Set()
  for (let i = 0; i < 720; i++) {
    forecast(c, 1)
    names.add(c.name)
  }
  assert.ok(names.size >= 4)
  assert.ok(Math.abs(c.hour - 6.72) < 0.0001)
  c.rate = 0
  c.preset = 'Storm'
  const hour = c.hour
  forecast(c, 12)
  assert.ok(c.wet > 0.9)
  assert.equal(c.hour, hour)
  c.preset = 'Clear'
  forecast(c, 200)
  assert.ok(c.wet < 0.01)
})
test('secondary networks match surface queries and remote stations stay out of traffic', () => {
  let paved = 0,
    dirt = 0
  regionsNear(0, 0, 1700, ({ paths }) => {
    for (const path of paths) {
      const [x, z] = path.points[1]
      assert.ok(roads(x, z).side < 0.001)
      if (path.dirt) dirt++
      else paved++
    }
  })
  assert.ok(dirt > 4 && paved > 8)
  for (let i = -18; i < 18; i++)
    for (let j = -10; j < 10; j++) {
      const p = station(i, j)
      assert.ok(p && roads(p.x, p.z).d >= 15 && depth(p.x, p.z) === 0)
    }
})
test('hard impacts destroy a light car, matching speeds do not, and repairs restore power', () => {
  const r = Object.assign(freshDrive(), { speed: 48 })
  impact(r, { heading: r.heading, speed: 48 })
  assert.equal(r.damage, 0)
  r.speed = 48
  impact(r)
  assert.equal(r.damage, 100)
  assert.equal(r.impactFx.blast, true)
  service(r, 'repair')
  assert.equal(r.damage, 0)
  assert.equal(r.impactFx, null)
})
test('all activities start on traversable ground, enforce stops, record finishes and expire', () => {
  for (const [id, j] of Object.entries(jobs)) {
    const r = freshDrive()
    service(r, 'job/' + id)
    assert.equal(r.model, j.model)
    updateJob(r, 8)
    assert.equal(r.job.time, j.seconds)
    for (const p of j.stops.slice(1)) {
      Object.assign(r, p, { speed: 6 })
      if (j.water) assert.ok(depth(r.x, r.z) > 0.8)
      updateJob(r, 0.5)
      if (j.stop) {
        assert.ok(r.job.near)
        r.speed = 0
        updateJob(r, 0.5)
      }
    }
    assert.equal(r.completed, 1)
    assert.ok(freshDrive(saveDrive(r)).best[id] > 0)
    service(r, 'job/' + id)
    r.speed = 1
    updateJob(r, 200)
    assert.equal(r.job, null)
    assert.match(r.result.message, /failed/)
  }
})
test('account writes preserve the guest, reject stale revisions and ignore stale account reads', async () => {
  const data = new Map(),
    reports = []
  const manager = saveManager({
    store: { getItem: (k) => data.get(k), setItem: (k, v) => data.set(k, v) },
    restore: () => {},
    report: (m) => reports.push(m),
  })
  manager.write({ s: 9 })
  let release
  const loading = manager.connect(
    { uid: 'a' },
    { read: () => new Promise((resolve) => (release = resolve)) },
  )
  const commits = []
  await manager.connect(
    { uid: 'b' },
    {
      read: async () => ({ drive: { s: 47 }, revision: 2 }),
      commit: async (d, v) => {
        commits.push([d.s, v])
        throw new Error('conflict')
      },
    },
  )
  release({ drive: { s: 17 }, revision: 5 })
  await loading
  assert.equal(manager.read().s, 47)
  manager.write({ s: 48 })
  await Promise.resolve()
  manager.write({ s: 49 })
  assert.deepEqual(commits, [[48, 2]])
  assert.match(reports.at(-1), /Newer/)
  await manager.connect(null)
  assert.equal(manager.read().s, 9)
})

test('airborne vehicles carry momentum, land and retain the distance record', () => {
  const r = freshDrive()
  service(r, 'stunts')
  drive(r, { gas: 1 }, 4)
  drive(r, { gas: 1 }, 1)
  assert.ok(r.clearance > 4)
  const speed = r.speed
  drive(r, { brake: 1 }, 0.15)
  assert.ok(Math.abs(r.speed - speed) < 0.01)
  drive(r, { gas: 1 }, 1.8)
  assert.equal(r.clearance, 0)
  assert.ok(r.longest > 55)
  assert.equal(freshDrive(saveDrive(r)).longest, r.longest)
})
