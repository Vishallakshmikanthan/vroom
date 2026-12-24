import './style.css'
import { createWorld } from './world.js'
import { freshRace, advance, samplePose, resetVehicle } from './race.js'
import { shift } from './vehicle.js'
import { renderHUD } from './hud.js'
import { controls } from './input.js'
import { setup } from './setup.js'

const $ = (id) => document.getElementById(id)
const settings = setup(),
  pose = {}
const engine = new Audio(import.meta.env.BASE_URL + 'motor.mp3')
engine.loop = true
engine.preservesPitch = false
let r = freshRace(),
  before
const rotating = matchMedia('(orientation: portrait) and (pointer: coarse)')
const active = () =>
  $('rotate').hidden && (r.state === 'running' || r.state === 'ready')
const input = controls(action, active)

function ignition() {
  if (!settings.muted) engine.play().catch(() => {})
}
function pause() {
  if (!$('rotate').hidden) return
  if (r.state === 'paused') {
    r.state = before
    if (before === 'running') ignition()
  } else if (active()) {
    before = r.state
    r.state = 'paused'
    input.clear()
    engine.pause()
  }
}
function interrupt() {
  input.clear()
  if (r.state === 'running') pause()
}
function action(key) {
  if (key === 'pause') return pause()
  if (!active()) return
  if (key === 'camera') $('camera').click()
  if (key === 'reset') resetVehicle(r)
  if (settings.manual && (key === 'down' || key === 'up'))
    shift(r, key === 'up' ? 1 : -1)
}
$('restart').onclick = () => {
  engine.pause()
  engine.currentTime = 0
  r = freshRace()
  input.clear()
}
$('pause').onclick = $('resume').onclick = pause
function orient() {
  if (rotating.matches) interrupt()
  $('rotate').hidden = !rotating.matches
  $('menu').inert = rotating.matches
}
$('portrait').onclick = () => {
  $('rotate').hidden = true
  $('menu').inert = false
}
rotating.addEventListener('change', orient)
orient()
addEventListener('blur', interrupt)
document.addEventListener('visibilitychange', () => {
  if (document.hidden) interrupt()
})
$('scene').addEventListener('webglcontextlost', interrupt)

// Unlock the existing recording in the initiating user gesture.
for (const event of ['pointerdown', 'keydown'])
  addEventListener(event, (e) => {
    if (
      active() &&
      r.state === 'ready' &&
      (e.target.dataset?.key === 'gas' || ['KeyW', 'ArrowUp'].includes(e.code))
    )
      ignition()
  })
const draw = createWorld($('scene'))
let prior = performance.now()
function frame(now) {
  const dt = Math.max(0, (now - prior) / 1000)
  prior = now
  const keys = input.sample(settings)
  if (r.state === 'ready' && keys.gas && engine.paused) ignition()
  advance(r, keys, dt)
  if (r.state === 'running') {
    engine.volume = (r.gear < 0 ? keys.brake : keys.gas) ? 0.53 : 0.27
    engine.playbackRate = 0.52 + r.rpm / 5900
  } else engine.pause()
  renderHUD(r)
  draw(samplePose(r, pose), keys, now / 1000, Math.min(0.12, dt))
  requestAnimationFrame(frame)
}
requestAnimationFrame(frame)
