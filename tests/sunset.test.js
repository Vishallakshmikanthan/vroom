import { test } from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { drive, freshDrive, service, saveDrive, cruise } from '../src/roam.js'
import { place } from '../src/jobs.js'
import { east } from '../src/network.js'

test('Blender export contains both bodies, independent wheel pivots, street and tower modules', () => {
  const bytes = readFileSync(
    new URL('../public/models/sunset.glb', import.meta.url),
  )
  assert.equal(bytes.toString('ascii', 0, 4), 'glTF')
  assert.equal(bytes.readUInt32LE(8), bytes.length)
  const file = JSON.parse(
    bytes.toString('utf8', 20, 20 + bytes.readUInt32LE(12)),
  )
  const nodes = Object.fromEntries(file.nodes.map((n) => [n.name, n]))
  for (const name of [
    'ApexGT',
    'Interceptor',
    'Barrier',
    'LampPost',
    'Spire',
    'Terrace',
    'Palm',
  ]) {
    assert.ok(file.meshes[nodes[name].mesh].primitives.length > 1)
  }
  for (const prefix of ['', 'Unit']) {
    for (const side of ['L', 'R']) {
      assert.ok(nodes[prefix + 'Front' + side].translation[2] < 0)
      assert.ok(nodes[prefix + 'Rear' + side].translation[2] > 0)
    }
  }
})

test('the starting grid waits for movement, survives reload and releases to cruise', () => {
  const r = freshDrive()
  service(r, 'job/sprint')
  assert.equal(place(r), 7)
  const start = r.actors.map((a) => a.x)
  drive(r, {}, 3)
  assert.deepEqual(
    r.actors.map((a) => a.x),
    start,
  )
  const restored = freshDrive(saveDrive(r))
  assert.equal(restored.actors.length, 12)
  cruise(restored)
  drive(restored, {}, 1)
  assert.equal(restored.job, null)
  assert.ok(restored.actors.every((a) => !a.rival))
})

test('Sunset Sprint can be driven through all gates without teleporting', () => {
  const r = freshDrive()
  service(r, 'job/sprint')
  for (let i = 0; i < 35 * 55 && r.job; i++) {
    const x = r.x + Math.max(9, Math.abs(r.speed) * 0.68)
    const desired = Math.atan2(x - r.x, r.z - east(x) + 3.6)
    const turn = Math.max(
      -1,
      Math.min(1, (desired - r.heading) * 0.71 - r.yawRate * 0.067),
    )
    drive(
      r,
      {
        gas: Math.max(0.001, Math.min(1, (26 - r.speed) * 0.45)),
        brake: r.speed > 27 ? 0.12 : 0,
        left: Math.max(-turn, 0),
        right: Math.max(turn, 0),
      },
      1 / 35,
    )
  }
  assert.equal(r.completed, 1)
  assert.ok(r.best.sprint < 55)
  assert.match(r.result.message, /\/13 complete/)
  assert.equal(r.waypoint, null)
})
