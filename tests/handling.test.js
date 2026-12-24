import test from 'node:test'
import assert from 'node:assert/strict'
import { drive, freshDrive, service } from '../src/roam.js'
import { integrate } from '../src/vehicle.js'
import { fleet } from '../src/fleet.js'

test('tracked steering pivots from rest without translating', () => {
  const r = freshDrive()
  service(r, 'pick/tank')
  drive(r, { right: 1 }, 1)
  assert.ok(r.heading > 0.86)
  assert.equal(r.s, 0)
})
test('axle probes and wheel rotation match the selected chassis', () => {
  for (const spec of Object.values(fleet)) {
    if (!['bike', 'car', 'truck'].includes(spec.kind)) continue
    const r = freshDrive()
    r.speed = 12
    const travel = integrate(r, spec, () => ({ y: 0, curve: 0 }), 1 / 120)
    assert.ok(
      Math.abs(r.wheelAngle * spec.chassis.tyre - travel) < 1e-9,
      spec.id,
    )
    assert.equal(
      r.suspension[0].axle - r.suspension[1].axle,
      spec.chassis.wheelbase,
    )
  }
})
test('the handbrake rotates the tail, then grip recovers', () => {
  const turn = (handbrake) => {
    const r = freshDrive(),
      flat = () => ({ y: 0, curve: 0 })
    r.speed = 24
    for (let i = 0; i < 60; i++)
      integrate(r, { right: 1, handbrake }, flat, 1 / 120)
    const slide = Math.abs(r.slip)
    for (let i = 0; i < 180; i++) integrate(r, {}, flat, 1 / 120)
    assert.ok(Math.abs(r.slip) < 0.1)
    return slide
  }
  assert.ok(turn(true) > turn(false))
})
