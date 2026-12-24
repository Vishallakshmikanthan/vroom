import { road, gates, finish, clamp } from './race.js'
import { driveHUD } from './navigation.js'
const $ = (id) => document.getElementById(id)
const cyan = '#4cf6ff'
const c = $('map').getContext('2d')
function map(s) {
  c.setTransform(2, 0, 0, 2, 0, 0)
  c.clearRect(0, 0, 220, 168)
  const p = road(s)
  const angle = p.heading - 0.13
  function xy(d) {
    const q = road(d)
    return [
      87 +
        ((q.x - p.x) * Math.cos(angle) + (q.z - p.z) * Math.sin(angle)) * 0.33,
      128 +
        ((q.z - p.z) * Math.cos(angle) - (q.x - p.x) * Math.sin(angle)) * 0.33,
    ]
  }
  const gradient = c.createRadialGradient(105, 95, 27, 105, 95, 95)
  gradient.addColorStop(0, '#ffffffde')
  gradient.addColorStop(0.74, '#ffffff92')
  gradient.addColorStop(1, '#ffffff00')
  c.lineCap = 'round'
  c.beginPath()
  for (let d = Math.max(-40, s - 90); d <= Math.min(s + 390, finish); d += 3)
    c.lineTo(...xy(d))
  c.lineWidth = 8
  c.strokeStyle = '#040b1940'
  c.stroke()
  c.lineWidth = 3.8
  c.strokeStyle = gradient
  c.stroke()
  for (const gate of [...gates, finish]) {
    if (gate < s + 50 || gate > s + 370) continue
    const [x, y] = xy(gate)
    c.save()
    c.translate(x, y)
    c.rotate(Math.PI / 4)
    c.fillStyle = cyan
    c.shadowColor = cyan
    c.shadowBlur = 18
    c.fillRect(-5, -5, 10, 10)
    c.fillStyle = '#062b3d'
    c.fillRect(-2.5, -2.5, 5, 5)
    c.restore()
  }
  c.save()
  c.translate(...xy(s))
  c.rotate(0.13)
  c.beginPath()
  c.moveTo(0, -11)
  c.lineTo(8, 9)
  c.lineTo(0, 5)
  c.lineTo(-8, 9)
  c.closePath()
  c.shadowBlur = 14
  c.shadowColor = cyan
  c.lineWidth = 3
  c.strokeStyle = '#051327'
  c.stroke()
  c.fillStyle = cyan
  c.fill()
  c.restore()
}
const dial = $('dial')
const ticks = Array.from({ length: 51 }, (_, i) => {
  const rotation = -125 + 5 * i
  return (
    '<path d="M110 12v' +
    (i % 5 ? 9 : 14) +
    '" transform="rotate(' +
    rotation +
    ' 110 110)" stroke-width="' +
    (i % 5 ? 3 : 4) +
    '"/>'
  )
})
dial.innerHTML =
  '<path d="M24 170 A105 105 0 1 1 196 170" stroke="#bcdfff55" stroke-width="1"/>' +
  ticks.join('')
const marks = [...dial.children].slice(1)
const pad = (n) => String(n).padStart(2, '0')
function clock(t) {
  const cs = Math.ceil(t * 100)
  return [
    pad(Math.floor(cs / 6000)) + ':' + pad(Math.floor(cs / 100) % 60),
    '.' + pad(cs % 100),
  ]
}
function setText(id, value) {
  const label = $(id)
  if (label.textContent !== String(value)) label.textContent = value
}
let lastState,
  lastRevs = -1,
  lastMap = -1
export function renderHUD(r) {
  const key = (r.roam ? 'drive' : 'race') + r.state
  const changed = key !== lastState
  if (!changed && r.state !== 'running') {
    if (r.roam && r.state === 'ready') driveHUD(r, false)
    return
  }
  lastState = key
  const [secs, frac] = clock(r.time ?? 0)
  if (r.roam) driveHUD(r, changed)
  else {
    setText('time', secs)
    setText('ms', frac)
    $('time').classList.toggle('danger', r.time < 10)
    setText('count', r.gate)
    const target = gates[r.gate] ?? finish
    setText('target', target === finish ? 'FINISH' : 'CHECKPOINT')
    setText('distance', Math.ceil(target - r.s) + ' M')
  }
  setText('speed', String(Math.round(Math.abs(r.speed) * 3.6)).padStart(3, '0'))
  setText('gear', r.state === 'ready' ? 'N' : r.gear < 0 ? 'R' : r.gear)
  setText('rpm', Math.round(r.rpm / 10) * 10 + ' RPM')
  const revs = Math.round((r.rpm / 7600) * 50)
  if (revs !== lastRevs)
    for (let i = 0; i < marks.length; i++) {
      marks[i].style.stroke =
        i > 44
          ? i <= revs
            ? '#ff465a'
            : '#ff465a99'
          : i <= revs
            ? cyan
            : '#e1edff88'
    }
  lastRevs = revs
  $('bonus').style.opacity = clamp((r.bonus ?? 0) * 2, 0, 1)
  if (!r.roam && (changed || Math.abs(r.s - lastMap) > 1)) {
    map(r.s)
    lastMap = r.s
  }
  if (!changed) return
  $('prompt').hidden = r.state !== 'ready'
  const paused = r.state === 'paused',
    done = r.state === 'finished'
  $('menu').hidden = ['ready', 'running'].includes(r.state)
  $('hud').inert = !$('menu').hidden
  if (!$('menu').hidden) {
    $('title').textContent = paused ? 'Paused' : done ? 'Finished' : 'Game Over'
    $('help').hidden = $('resume').hidden = !paused
    $('result').textContent = paused
      ? ''
      : done
        ? secs + frac + ' remaining'
        : Math.floor(r.s) + ' m  /  ' + finish + ' m'
  }
}
