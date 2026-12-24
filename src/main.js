import './style.css'
import { createWorld } from './world.js'
import { freshRace, advance, samplePose, resetVehicle } from './race.js'
import { shift } from './vehicle.js'
import { renderHUD } from './hud.js'
import { controls } from './input.js'
import { setup } from './setup.js'
import {
  freshDrive,
  drive,
  sampleDrive,
  saveDrive,
  service,
  cruise,
} from './roam.js'
import { showMap } from './navigation.js'

const $ = (id) => document.getElementById(id)
const settings = setup(),
  pose = {}
const engine = new Audio(import.meta.env.BASE_URL + 'motor.mp3')
engine.loop = true
engine.preservesPitch = false
let r,
  before,
  noticeTimer,
  saveTime = 0
function save() {
  if (!r?.roam || r.tow) return
  try {
    localStorage.setItem('vroom.valley', JSON.stringify(saveDrive(r)))
  } catch {}
}
function selectMode(sim, restart = false) {
  save()
  let saved
  try {
    if (!restart) saved = JSON.parse(localStorage.getItem('vroom.valley'))
    localStorage.setItem('vroom.mode', sim ? 'drive' : 'rush')
  } catch {}
  r = sim ? freshDrive(saved) : freshRace()
  engine.pause()
  engine.currentTime = 0
  document.body.classList.toggle('roaming', sim)
  $('eventName').textContent = sim
    ? 'Simulation · Free drive'
    : 'Midnight Coast'
  $('switchMode').textContent = sim ? 'Checkpoint Rush' : 'Simulation'
  $('event').textContent = sim ? 'Checkpoint Rush  →' : 'Switch to Simulation'
  $('restart').textContent = sim ? 'New drive' : 'Restart'
  $('district').textContent = sim ? 'Cedar Vale' : 'Midnight Coast'
  $('notice').hidden = true
  document.title = sim ? 'Vroom | Simulation' : 'Vroom | Checkpoint Rush'
  if (restart) save()
}
let sim = true
try {
  sim = localStorage.getItem('vroom.mode') !== 'rush'
} catch {}
selectMode(sim)
addEventListener('pagehide', save)
const rotating = matchMedia('(orientation: portrait) and (pointer: coarse)')
const active = () =>
  !$('dispatch').open &&
  $('rotate').hidden &&
  (r.state === 'running' || r.state === 'ready')
const input = controls(action, active)
function assist(key) {
  if (!r.roam) return
  const message = key === 'cruise' ? cruise(r) : service(r, key)
  if (key === 'cruise' && r.cruise) ignition()
  const label = $('notice')
  delete label.dataset.warning
  label.textContent = message
  label.hidden = false
  clearTimeout(noticeTimer)
  noticeTimer = setTimeout(() => {
    if (!label.dataset.warning) label.hidden = true
  }, 3000)
  save()
}
$('services').onclick = () => {
  if (!active() || !r.roam) return
  if (r.tow) return assist('tow')
  input.clear()
  engine.pause()
  showMap(r)
}
$('cruise').onclick = () => assist('cruise')
$('map').onclick = () => $('services').click()
$('closeMap').onclick = () => $('dispatch').close()
$('dispatch').onclose = () => {
  if (r.state === 'running') ignition()
}
for (const b of document.querySelectorAll('[data-service]'))
  b.onclick = () => {
    assist(b.dataset.service)
    $('dispatch').close()
  }
$('event').onclick = $('switchMode').onclick = () => {
  input.clear()
  selectMode(!r.roam)
}

function ignition() {
  if (!settings.muted) engine.play().catch(() => {})
}
function pause() {
  if ($('dispatch').open) {
    $('dispatch').close()
    return
  }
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
  save()
  if ($('dispatch').open) $('dispatch').close()
  if (r.state === 'running') pause()
}
function action(key) {
  if (key === 'pause') return pause()
  if (!active()) return
  if (key === 'camera') $('camera').click()
  if (key === 'map' && r.roam) $('services').click()
  if (key === 'tow' && r.roam) assist('tow')
  if (key === 'cruise' && r.roam) assist('cruise')
  if (key === 'reset') r.roam ? assist('tow') : resetVehicle(r)
  if (settings.manual && (key === 'down' || key === 'up'))
    shift(r, key === 'up' ? 1 : -1)
}
$('restart').onclick = () => {
  engine.pause()
  engine.currentTime = 0
  selectMode(!!r.roam, true)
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
  if ($('dispatch').open) {
    requestAnimationFrame(frame)
    return
  }
  const keys = input.sample(settings)
  if (
    r.state === 'ready' &&
    (keys.gas || (r.roam && keys.brake)) &&
    engine.paused
  )
    ignition()
  if (r.roam) {
    drive(r, keys, dt)
    if (now - saveTime > 5000 && r.state === 'running') {
      save()
      saveTime = now
    }
  } else advance(r, keys, dt)
  if (r.state === 'running' && !r.tow) {
    engine.volume = (r.gear < 0 ? keys.brake : keys.gas) ? 0.53 : 0.27
    engine.playbackRate = 0.52 + r.rpm / 5900
  } else engine.pause()
  renderHUD(r)
  if ($('event').hidden !== (r.state !== 'ready'))
    $('event').hidden = r.state !== 'ready'
  draw(
    r.roam ? sampleDrive(r, pose) : samplePose(r, pose),
    keys,
    now / 1000,
    Math.min(0.12, dt),
  )
  requestAnimationFrame(frame)
}
requestAnimationFrame(frame)
