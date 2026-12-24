import test from 'node:test'
import assert from 'node:assert/strict'
import { freshRace, advance, finish, gates, road } from '../src/race.js'
const gas = { gas: true }
test('clock holds until throttle, then runs even while stopped', () => {
  const r = freshRace()
  advance(r, {}, 60)
  assert.equal(r.time, 45)
  advance(r, gas, 1)
  advance(r, { brake: true }, 45)
  assert.equal(r.state, 'over')
  assert.equal(r.time, 0)
})
test('gate counts once, including a last instant crossing', () => {
  const r = { ...freshRace(), speed: 35, s: gates[0] - 0.05, time: 0.002 }
  advance(r, gas, 1)
  assert.equal(r.gate, 1)
  assert.ok(Math.abs(r.time - 9.002) < 1e-6)
})
test('finish freezes remaining time and timeout wins if earlier', () => {
  for (const time of [0.001, 1]) {
    const r = {
      ...freshRace(),
      s: finish - 0.2,
      speed: 50,
      gate: gates.length,
      time,
    }
    advance(r, gas, 2)
    assert.equal(r.state, time === 1 ? 'finished' : 'over')
    if (time === 1) assert.ok(Math.abs(r.time - 0.996) < 0.0001)
  }
})
test('a driver steering against the bends can finish', () => {
  const r = freshRace()
  for (let i = 0; i < 6600; i++) {
    const demand =
      road(r.s + 7).curve * r.speed * r.speed * 0.135 -
      r.offset * 2 -
      r.slip * 0.25
    advance(r, { ...gas, left: demand < -0.6, right: demand > 0.6 }, 1 / 60)
  }
  assert.equal(r.state, 'finished')
  assert.equal(r.gate, gates.length)
})
test('riding a guardrail costs speed and keeps the car on the road', () => {
  const r = freshRace()
  advance(r, { ...gas, right: true }, 10)
  assert.ok(r.offset <= 3.96)
  assert.ok(r.speed < 34)
})
