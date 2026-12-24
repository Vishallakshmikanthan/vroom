import './style.css'
import { createWorld } from './world.js'
import { freshRace, advance } from './race.js'
import { renderHUD } from './hud.js'
const $ = (id) => document.getElementById(id)
const draw = createWorld($('scene'))
let r = freshRace(),
  keys = {},
  prior = performance.now(),
  muted = false
const engine = new Audio(import.meta.env.BASE_URL + 'motor.mp3')
engine.loop = true
engine.preservesPitch = false
function ignition() {
  if (!muted) engine.play().catch(() => {})
}
function press(key) {
  if (r.state === 'ready' && key === 'gas') ignition()
  if (r.state === 'running' || r.state === 'ready') keys[key] = true
}
let before
function pause() {
  if (r.state === 'paused') {
    r.state = before
    if (before === 'running') ignition()
  } else if (['running', 'ready'].includes(r.state)) {
    before = r.state
    r.state = 'paused'
    keys = {}
    engine.pause()
  }
}
function restart() {
  engine.pause()
  r = freshRace()
  keys = {}
}
$('restart').onclick = restart
$('pause').onclick = $('resume').onclick = pause
$('audio').onclick = () => {
  muted = !muted
  $('audio').textContent = muted ? 'Sound off' : 'Sound on'
}
const bindings = {
  KeyA: 'left',
  ArrowLeft: 'left',
  KeyD: 'right',
  ArrowRight: 'right',
  KeyW: 'gas',
  ArrowUp: 'gas',
  KeyS: 'brake',
  ArrowDown: 'brake',
}
addEventListener('keydown', (e) => {
  if (e.code in bindings) {
    e.preventDefault()
    press(bindings[e.code])
  }
  if (!e.repeat && ['Escape', 'KeyP'].includes(e.code)) pause()
})
addEventListener('keyup', (e) => {
  if (bindings[e.code]) keys[bindings[e.code]] = false
})
for (const b of document.querySelectorAll('[data-key]')) {
  b.onpointerdown = (e) => {
    e.preventDefault()
    b.setPointerCapture(e.pointerId)
    press(b.dataset.key)
  }
  b.onlostpointercapture =
    b.onpointercancel =
    b.onpointerup =
      () => (keys[b.dataset.key] = false)
  b.oncontextmenu = (e) => e.preventDefault()
}
addEventListener('blur', () => {
  keys = {}
  if (r.state === 'running') pause()
})
document.addEventListener('visibilitychange', () => {
  if (document.hidden && r.state === 'running') pause()
})
function frame(now) {
  const dt = Math.max(0, (now - prior) / 1000)
  prior = now
  advance(r, keys, dt)
  if (r.state === 'running') {
    engine.volume = keys.gas ? 0.53 : 0.27
    engine.playbackRate =
      0.62 +
      Math.min(1, r.speed / 14) * 0.52 +
      (r.speed - Math.min(5, Math.floor(r.speed / 11)) * 11) * 0.038
  } else engine.pause()
  renderHUD(r)
  draw(r, keys, now / 1000, Math.min(0.12, dt))
  requestAnimationFrame(frame)
}
requestAnimationFrame(frame)
