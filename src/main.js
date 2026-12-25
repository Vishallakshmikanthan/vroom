import './style.css'
import { loadSunset } from './sunset.js'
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
import { saveManager } from './saves.js'
import { jobs } from './jobs.js'
import { fleet } from './fleet.js'
import { showMap, driveHUD } from './navigation.js'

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
const report = (message) => ($('syncStatus').textContent = message)
const saves = saveManager({
  store: {
    getItem: (key) => localStorage.getItem(key),
    setItem: (key, value) => localStorage.setItem(key, value),
  },
  report,
  restore: (data) => {
    if (!r?.roam) return
    r = freshDrive(data)
    engine.pause()
    $('notice').hidden = true
    if ($('dispatch').open) showMap(r)
  },
})
function save() {
  if (!r?.roam || r.tow) return
  try {
    saves.write(saveDrive(r))
  } catch {}
}
function selectMode(sim, restart = false) {
  save()
  let saved
  try {
    if (!restart) saved = saves.read()
    localStorage.setItem('vroom.mode', sim ? 'drive' : 'rush')
  } catch {}
  r = sim ? freshDrive(saved) : freshRace()
  if (sim && !saved) service(r, 'job/sprint')
  document.body.classList.remove('sprint')
  $('standing').hidden = true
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
if (import.meta.env.VITE_FIREBASE_CONFIG) {
  try {
    const config = JSON.parse(import.meta.env.VITE_FIREBASE_CONFIG)
    if (
      config.apiKey &&
      config.projectId &&
      config.authDomain &&
      config.appId
    ) {
      $('google').hidden = false
      import('./google.js')
        .then(({ google }) => google(config, saves, $('google'), report))
        .catch(() => report('Google unavailable · Local saves only'))
    }
  } catch {
    report('Invalid Firebase configuration · Local saves only')
  }
}
addEventListener('pagehide', save)
const rotating = matchMedia('(orientation: portrait) and (pointer: coarse)')
const active = () =>
  !$('dispatch').open &&
  !$('garage').open &&
  $('rotate').hidden &&
  (r.state === 'running' || r.state === 'ready')
const input = controls(action, active)
function assist(key) {
  if (!r.roam) return
  const message = key === 'cruise' ? cruise(r) : service(r, key)
  if (key === 'cruise' && r.cruise) ignition()
  driveHUD(r, true)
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
$('fleet').onclick = () => {
  if (!active() || !r.roam || r.tow) return
  input.clear()
  engine.pause()
  const job = $('job')
  job.replaceChildren(
    new Option('Sunset Sprint · Race', 'sprint'),
    new Option('Downtown · Free drive', 'city'),
    new Option('Stunt park · Jumps', 'stunts'),
    ...Object.entries(jobs)
      .filter(([key]) => key !== 'sprint')
      .map(([key, value]) => new Option(value.name, key)),
  )
  job.onchange = () =>
    ($('record').textContent =
      r.completed +
      ' jobs completed' +
      (job.value === 'stunts'
        ? ' · Best ' + Math.round(r.longest) + ' m'
        : r.best[job.value]
          ? ' · Best ' + r.best[job.value] + ' s'
          : ''))
  job.onchange()
  $('startJob').onclick = () => {
    assist(
      ['city', 'stunts'].includes(job.value) ? job.value : 'job/' + job.value,
    )
    $('garage').close()
  }
  let selected = r.model
  const render = () => {
    const spec = fleet[selected]
    const categories = [...new Set(Object.values(fleet).map((s) => s.category))]
    $('categories').replaceChildren(
      ...categories.map((name) => {
        const b = document.createElement('button')
        b.textContent = name
        b.setAttribute('aria-pressed', spec.category === name)
        b.onclick = () => {
          selected = Object.values(fleet).find((s) => s.category === name).id
          render()
        }
        return b
      }),
    )
    $('roster').replaceChildren(
      ...Object.values(fleet)
        .filter((s) => s.category === spec.category)
        .map((s) => {
          const b = document.createElement('button')
          b.dataset.id = s.id
          b.setAttribute('aria-pressed', s.id === selected)
          b.style.setProperty(
            '--paint',
            '#' + s.color.toString(16).padStart(6, '0'),
          )
          b.innerHTML =
            '<b>' +
            s.name +
            '</b><small>' +
            Math.round(s.limit * 3.6) +
            ' KM/H &nbsp; · &nbsp; ' +
            s.mass +
            ' KG</small>'
          b.onclick = () => {
            selected = s.id
            render()
          }
          return b
        }),
    )
    $('tips').textContent =
      spec.kind === 'air'
        ? 'Accelerate to climb · Brake to descend · Handbrake to hover'
        : spec.kind === 'boat'
          ? 'Launch on a nearby lake · Steer and accelerate' +
            (spec.id === 'sub' ? ' · Handbrake to dive' : '')
          : 'Stop and press F to walk · Return beside your vehicle to get in'
    $('take').textContent =
      (spec.kind === 'air'
        ? 'Fly '
        : spec.kind === 'boat'
          ? 'Launch '
          : 'Drive ') + spec.name
    $('foot').textContent = r.walking ? 'Get in · F' : 'Get out · F'
    $('foot').hidden = ['air', 'boat'].includes(fleet[r.model].kind)
  }
  render()
  $('take').onclick = () => {
    assist('pick/' + selected)
    $('garage').close()
  }
  $('garage').showModal()
}
$('foot').onclick = () => {
  assist('foot')
  $('garage').close()
}
$('closeFleet').onclick = () => $('garage').close()
$('garage').onclose = () => {
  if (r.state === 'running' && !r.walking) ignition()
}
$('services').onclick = () => {
  if (!active() || !r.roam) return
  if (r.tow) return assist('tow')
  input.clear()
  engine.pause()
  save()
  showMap(r)
}
$('cruise').onclick = () => assist('cruise')
$('map').onclick = () => $('services').click()
$('closeMap').onclick = () => $('dispatch').close()
$('dispatch').onclose = () => {
  save()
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
  if ($('garage').open) return $('garage').close()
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
  if ($('dispatch').open) return
  input.clear()
  save()
  if ($('dispatch').open) $('dispatch').close()
  if (r.state === 'running') pause()
}
function action(key) {
  if (key === 'pause') return pause()
  if (!active()) return
  if (key === 'fleet') return $('fleet').click()
  if (key === 'foot' && r.roam) return assist('foot')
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
await loadSunset()
const draw = createWorld($('scene'))
let prior = performance.now()
function frame(now) {
  const dt = Math.max(0, (now - prior) / 1000)
  prior = now
  if ($('dispatch').open || $('garage').open) {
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
    if (now - saveTime > 5000 && r.state === 'running' && !r.tow) {
      save()
      saveTime = now
    }
  } else advance(r, keys, dt)
  if (r.state === 'running' && !r.tow && !r.walking) {
    if (engine.paused && !settings.muted && (keys.gas || keys.brake)) ignition()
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
