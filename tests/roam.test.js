import assert from 'node:assert/strict'
import test from 'node:test'
import {
  roads,
  features,
  station,
  height,
  onRoad,
  east,
  nearestStation,
} from '../src/valley.js'
import { freshDrive, drive, service, saveDrive, cruise } from '../src/roam.js'

test('terrain, towns and roads reproduce at remote positions in every quadrant', () => {
  for (const [i, j] of [
    [0, 0],
    [-900, -45],
    [790, 2680],
    [-17, 48],
  ]) {
    const x = i * 512,
      z = j * 512
    assert.deepEqual(features(i, j), features(i, j))
    const p = onRoad(x, z)
    assert.ok(roads(p.x, p.z).d < 1e-6)
    assert.ok(Number.isFinite(height(x, z)))
    const depot = station(i, j)
    assert.ok(
      features(Math.floor(depot.x / 128), Math.floor(depot.z / 128)).some(
        (o) => o.kind === 'station',
      ),
    )
  }
})
test('free steering leaves the road and drive time has no limit', () => {
  const r = freshDrive()
  drive(r, { gas: true, right: true }, 2.6)
  assert.ok(Math.abs(r.heading) > 0.6)
  assert.ok(roads(r.x, r.z).d > 6)
  for (let i = 0; i < 100; i++) drive(r, { handbrake: true }, 1)
  assert.equal(r.state, 'running')
  assert.equal(r.time, undefined)
})
test('steering assistance can drive ten kilometres across tiles, villages and junctions in four directions', () => {
  for (const [x, z, heading] of [
    [2.35, 0, 0.153],
    [0, 0, 3.26],
    [5, east(5), 2.1],
    [0, east(0), -1],
  ]) {
    const r = Object.assign(freshDrive(), { x, z, heading })
    cruise(r)
    for (let i = 0; i < 500; i++) {
      drive(r, {}, 1)
      assert.ok(roads(r.x, r.z).d < 5.5)
    }
    assert.ok(r.s > 10000)
    assert.equal(r.damage, 0)
    assert.ok(r.fuel < 100)
    drive(r, { brake: true }, 0.05)
    assert.equal(r.cruise, null)
  }
})
test('a blocked car takes damage and can recover, refuel, find a garage and resume after reloading', () => {
  const r = freshDrive()
  Object.assign(r, { x: 12, z: 0, speed: 30, heading: 0 })
  r.query = (i, j) =>
    i === 0 && j === -1 ? [{ kind: 'house', size: 1, x: 12, z: -14 }] : []
  drive(r, { gas: true }, 0.5)
  assert.ok(r.z > -9 && r.damage > 0)
  const total = r.s
  service(r, 'tow')
  assert.ok(r.tow)
  drive(r, {}, 4)
  assert.ok(r.tow.lift > 0)
  drive(r, {}, 3)
  assert.equal(r.tow.lift, 0.98)
  for (let n = 0; n < 15 && r.tow; n++) drive(r, {}, 4)
  assert.equal(r.tow, null)
  assert.ok(roads(r.x, r.z).d < 0.01)
  assert.equal(r.s, total)
  service(r, 'repair')
  assert.equal(r.damage, 0)
  service(r, 'fuel')
  assert.equal(r.fuel, 100)
  service(r, 'route')
  assert.ok(r.waypoint)
  service(r, 'garage')
  assert.ok(r.tow.garage)
  service(r, 'tow')
  assert.equal(r.waypoint, null)
  assert.ok(nearestStation(r.x, r.z).distance < 24)
  const saved = saveDrive(r)
  assert.deepEqual(saveDrive(freshDrive(saved)), saved)
})
test('fast travel projects a pin to pavement and stopping by a garage provides service', () => {
  const r = freshDrive()
  r.waypoint = { x: 531, z: -73 }
  service(r, 'travel')
  assert.ok(r.x > 450)
  assert.ok(roads(r.x, r.z).d < 0.001)
  assert.equal(r.waypoint, null)
  service(r, 'garage')
  assert.ok(r.tow.garage)
  service(r, 'tow')
  Object.assign(r, { fuel: 2, damage: 60, state: 'running' })
  drive(r, { handbrake: true }, 4)
  assert.equal(r.fuel, 100)
  assert.equal(r.damage, 0)
})
