import test from 'node:test'
import assert from 'node:assert/strict'
import { readPad, tiltValue } from '../src/input.js'

test('controller preserves analog pedals, dead zone and edge-triggered shifts', () => {
  const pressed = []
  const pad = {
    mapping: 'standard',
    axes: [-0.56],
    buttons: {
      0: { pressed: true },
      5: { pressed: true },
      7: { value: 0.62 },
      6: { value: 0.11 },
    },
  }
  const first = readPad(pad, {}, (key) => pressed.push(key))
  assert.ok(Math.abs(first.left - 0.5) < 1e-10)
  assert.equal(first.gas, 0.62)
  assert.equal(first.brake, 0.11)
  assert.equal(first.handbrake, true)
  pad.axes[0] = 0.08
  const second = readPad(pad, first, (key) => pressed.push(key))
  assert.deepEqual(pressed, ['up'])
  assert.equal(second.right, 0)
  assert.deepEqual(
    readPad(null, second, () => {}),
    {},
  )
})
test('tilt selects the correct axis on both landscape rotations', () => {
  assert.equal(tiltValue(18, 9, 0), 9)
  assert.ok(Math.abs(tiltValue(18, 9, 90) - 18) < 1e-8)
  assert.ok(Math.abs(tiltValue(18, 9, 270) + 18) < 1e-8)
})
