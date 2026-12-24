import test from 'node:test'
import assert from 'node:assert/strict'
import { drive, freshDrive, service } from '../src/roam.js'
import { escalate, weapon, sight, weapons } from '../src/combat.js'
import { pursuit, escapeTime } from '../src/pursuit.js'

test('a shot calls a real interceptor, pause freezes the chase and sitting still gets you busted', () => {
  const r = freshDrive()
  drive(r, { fire: true }, 0.08)
  const u = r.combat.units[0],
    initial = u.z
  assert.equal(r.combat.level, 1)
  drive(r, {}, 1)
  assert.ok(u.z > initial)
  r.state = 'paused'
  const frozen = JSON.stringify(r.combat)
  drive(r, { fire: true }, 2)
  assert.equal(JSON.stringify(r.combat), frozen)
  r.state = 'running'
  assert.match(service(r, 'repair'), /police/)
  assert.match(service(r, 'pick/jet'), /police/)
  drive(r, {}, 2)
  assert.ok(r.damage > 0)
  drive(r, {}, 4)
  assert.equal(r.combat.level, 0)
  assert.match(r.result.message, /Busted/)
  assert.equal(r.damage, 0)
  assert.equal(r.state, 'ready')
})
test('sustained fire destroys vehicles and calls bounded air and armored backup', () => {
  const r = freshDrive()
  let heli = false,
    heavy = false
  for (let i = 0; i < 120; i++) {
    drive(r, { fire: true }, 0.1)
    assert.ok(r.combat.units.length <= 5)
    heli ||= r.combat.units.some((u) => u.air)
    heavy ||= r.combat.units.some((u) => u.heavy)
  }
  assert.equal(r.combat.level, 5)
  assert.ok(r.combat.down >= 3 && heli && heavy)
  service(r, 'tow')
  assert.equal(r.combat.level, 0)
  assert.equal(r.combat.units.length, 0)
})
test('EMP stuns nearby pursuers once, breaking contact long enough clears wanted', () => {
  const r = freshDrive()
  drive(r, { fire: true }, 0.1)
  drive(r, {}, 1)
  drive(r, { pulse: true }, 0.1)
  assert.ok(r.combat.units[0].stun > 3)
  drive(r, { pulse: true }, 0.35)
  assert.ok(r.combat.emp < 6.6)
  const t = escapeTime(r.combat)
  r.x += 500
  for (let i = 0; i < t * 120; i++) pursuit(r, 1 / 120)
  assert.equal(r.combat.level, 0)
  assert.match(r.result.message, /Escaped/)
})
test('solid cover interrupts targeting and pedestrians are not targets', () => {
  const r = freshDrive()
  r.query = () => [{ kind: 'house', x: 0, y: 100, z: 0, size: 1, r: 7 }]
  assert.ok(sight(r, { x: 0, z: 10, y: 101 }, { x: 0, z: -10, y: 101 }) < 1)
  r.query = () => []
  r.actors = [{ x: r.x, z: r.z - 5, walk: true }]
  weapons(r, { fire: 1 }, 0.02)
  assert.equal(r.combat.hit, 0)
  assert.equal(r.actors[0].stun, undefined)
})
test('loadouts follow vehicles and air support can pursue on water and in flight', () => {
  for (const id of ['tank', 'jet', 'speedboat', 'coupe']) {
    const r = freshDrive()
    service(r, 'pick/' + id)
    if (id === 'tank') assert.equal(weapon(r).name, 'Cannon')
    if (id === 'coupe') {
      service(r, 'foot')
      assert.equal(weapon(r).name, 'Blaster')
    }
    escalate(r, 1)
    pursuit(r, 0.01)
    assert.equal(r.combat.units[0].air, ['jet', 'speedboat'].includes(id))
  }
})
test('a disabled interceptor still separates, transfers momentum and keeps its EMP timer', () => {
  const r = freshDrive()
  r.heading = 0
  escalate(r, 1)
  pursuit(r, 0.01)
  const u = r.combat.units[0]
  Object.assign(u, { heading: Math.PI, x: r.x, z: r.z - 4, speed: 0, stun: 3 })
  r.speed = 25
  pursuit(r, 1 / 120)
  assert.ok(r.speed < 20 && r.speed > 0)
  assert.ok(u.z < r.z - 4.4 && u.pushZ < 0)
  assert.ok(u.hp < u.max && u.stun > 2.9)
  const damage = r.damage
  pursuit(r, 1 / 120)
  assert.equal(r.damage, damage)
})
