import test from 'node:test'
import assert from 'node:assert/strict'
import {
  freshRace,
  advance,
  step,
  samplePose,
  resetVehicle,
  road,
} from '../src/race.js'
import { shift, torque, handling } from '../src/vehicle.js'
const gas = { gas: true }
test('identical controls at different render rates give identical fixed-step states', () => {
  const runs = [30, 60, 90, 120, 144].map((fps) => {
    const r = freshRace()
    for (const input of [
      gas,
      gas,
      { ...gas, right: true },
      gas,
      { brake: true },
    ]) {
      for (let i = 0; i < fps; i++) advance(r, input, 1 / fps)
    }
    const { accumulator, ...result } = r
    assert.ok(accumulator < 1e-10)
    return result
  })
  for (const run of runs) assert.deepEqual(run, runs[0])
})
test('sampling interpolates without advancing the physics clock', () => {
  const r = freshRace()
  advance(r, gas, step * 1.5)
  const pose = samplePose(r)
  assert.ok(Math.abs(pose.s - r.s * 0.5) < 1e-10)
  assert.equal(r.time, 45 - step)
})
test('reverse and re-crossing cannot farm time or back out of the level', () => {
  const r = freshRace()
  advance(r, gas, 3)
  advance(r, { brake: true }, 12)
  assert.equal(r.gear, -1)
  assert.equal(r.s, 0)
  advance(r, gas, 3)
  assert.ok(r.s > 36)
  assert.equal(r.gate, 1)
  assert.ok(Math.abs(r.time - 37) < 1e-6)
})
test('recovery restores a straight car without changing race progress', () => {
  const r = freshRace()
  advance(r, { ...gas, right: true }, 4)
  const { time, gate, s } = r
  resetVehicle(r)
  assert.deepEqual([r.time, r.gate, r.s], [time, gate, s])
  assert.deepEqual(
    [r.speed, r.offset, r.slip, samplePose(r).offset],
    [0, 0, 0, 0],
  )
})
test('manual gearbox limits engine speed, cuts torque on shifts and rejects unsafe downshifts', () => {
  const r = freshRace(),
    input = { ...gas, manual: true }
  advance(r, input, 4)
  assert.equal(r.gear, 1)
  assert.ok(r.rpm > 7000)
  shift(r, 1)
  assert.equal(r.gear, 2)
  assert.ok(r.shiftTime > 0)
  advance(r, input, 1)
  shift(r, -1)
  assert.equal(r.gear, 2)
  assert.ok(torque(4200) > torque(6800))
})
test('load transfers and rear grip changes under handbrake', () => {
  const a = freshRace(),
    b = freshRace()
  for (const r of [a, b]) advance(r, gas, 3)
  assert.ok(a.suspension[1].load > a.suspension[0].load)
  advance(a, { right: true, handbrake: true }, 0.4)
  advance(b, { right: true }, 0.4)
  assert.ok(a.speed < b.speed)
  assert.ok(Math.abs(a.headingError) > Math.abs(b.headingError))
  assert.ok(Math.abs(a.roll) > 0.001)
})
test('lower traction increases braking distance', () => {
  function distance(grip) {
    const r = { ...freshRace(), s: 100, speed: 22, state: 'running' }
    advance(r, { brake: true, grip }, 2)
    return r.s
  }
  assert.ok(distance(0.45) > distance(1) + 8)
})
test('rail contact keeps the rotated body inside the checkpoint aperture', () => {
  for (const side of ['left', 'right']) {
    const r = freshRace()
    for (let i = 0; i < 900; i++) {
      advance(r, { ...gas, [side]: true }, step)
      assert.ok(
        Math.abs(r.offset) + 2.28 * Math.abs(Math.sin(r.headingError)) <= 3.681,
      )
    }
  }
})
test('throttle alone times out but each handling preset can finish', () => {
  const idle = freshRace()
  advance(idle, gas, 106)
  assert.equal(idle.state, 'over')
  for (const preset of Object.keys(handling)) {
    const r = freshRace()
    for (let i = 0; i < 6301 && r.s < 3920; i++) {
      const demand =
        road(r.s + 7).curve * r.speed ** 2 * 0.135 -
        r.offset * 2 -
        r.slip * 0.25
      advance(
        r,
        { ...gas, handling: preset, left: demand < -0.6, right: demand > 0.6 },
        1 / 60,
      )
    }
    assert.equal(r.state, 'finished', preset)
  }
})
