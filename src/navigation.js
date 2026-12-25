import {
  north,
  east,
  station,
  spacing,
  roads,
  district,
  nearby,
  nearestStation,
} from './valley.js'
import { jobs, place } from './jobs.js'
import { fleet } from './fleet.js'
import { regionsNear, boulevard } from './network.js'
import { arrestTime, escapeTime } from './pursuit.js'
import { weapon } from './combat.js'
const $ = (id) => document.getElementById(id)
const tint = '#63fbff'
function point(c, x, z, r, color) {
  c.fillStyle = color
  c.beginPath()
  c.arc(x, z, r, 0, Math.PI * 2)
  c.fill()
}
let extent = 875
function drawMap(r, large) {
  const canvas = $(large ? 'atlas' : 'map')
  const c = canvas.getContext('2d')
  const w = canvas.width,
    h = canvas.height,
    range = large ? extent : r.job?.id === 'sprint' ? 116 : 207,
    scale = w / (2 * range)
  c.setTransform(1, 0, 0, 1, 0, 0)
  c.clearRect(0, 0, w, h)
  c.save()
  c.translate(w / 2, h / 2)
  if (!large) {
    c.beginPath()
    c.arc(0, 0, h * 0.46, 0, Math.PI * 2)
    c.clip()
  }
  c.fillStyle = large ? '#102431' : '#1d202be0'
  c.fillRect(-w / 2, -h / 2, w, h)
  c.scale(scale, scale)
  if (!large) c.rotate(-r.heading)
  c.translate(-r.x, -r.z)
  regionsNear(r.x, r.z, range, ({ lake }) => {
    if (!lake) return
    c.beginPath()
    c.ellipse(lake.x, lake.z, lake.rx, lake.rz, 0, 0, Math.PI * 2)
    c.fillStyle = '#216289'
    c.fill()
    c.strokeStyle = '#38869b'
    c.lineWidth = 3
    c.stroke()
  })
  if (range <= 900)
    nearby(r.x, r.z, r.query, range, (item) => {
      if (item.kind === 'pine')
        point(c, item.x, item.z, large ? 6 : 4, '#4caa873e')
      if (item.kind === 'house' || item.kind === 'tower') {
        c.fillStyle = large ? '#dcbf8d9e' : '#63616d85'
        c.fillRect(item.x - 6, item.z - 5, 12, 10)
      }
    })
  regionsNear(r.x, r.z, range, ({ paths }) => {
    for (const { points, dirt } of paths) {
      c.beginPath()
      points.forEach(([x, z], k) => c[k ? 'lineTo' : 'moveTo'](x, z))
      c.strokeStyle = dirt ? '#cb955c' : '#8daab9'
      c.lineWidth = (dirt ? 4 : 6) * Math.max(1, range / 1000)
      c.setLineDash(dirt ? [9, 6] : [])
      c.stroke()
    }
  })
  c.setLineDash([])
  c.beginPath()
  for (const vertical of [true, false]) {
    const center = vertical ? r.x : r.z,
      axis = vertical ? r.z : r.x
    const from = Math.floor((center - range - 230) / spacing),
      to = Math.ceil((center + range + 230) / spacing)
    for (let i = from; i <= to; i++) {
      for (let k = -range - 10; k <= range + 10; k += 8) {
        const a = k + axis,
          b = vertical ? north(a, i) : east(a, i)
        c[k === -range - 10 ? 'moveTo' : 'lineTo'](
          vertical ? b : a,
          vertical ? a : b,
        )
      }
    }
  }
  c.strokeStyle = '#03121f'
  c.lineWidth = large ? 15 : 11
  c.stroke()
  c.strokeStyle = large ? '#b5cadd' : '#93949b'
  c.lineWidth = large ? 8 * Math.max(1, range / 1250) : 6
  c.stroke()
  for (
    let i = Math.round(r.x / spacing) - Math.ceil(range / spacing) - 1;
    i <= Math.round(r.x / spacing) + Math.ceil(range / spacing) + 1;
    i++
  ) {
    for (
      let j = Math.round(r.z / spacing) - Math.ceil(range / spacing) - 1;
      j <= Math.round(r.z / spacing) + Math.ceil(range / spacing) + 1;
      j++
    ) {
      const p = station(i, j)
      point(c, p.x, p.z, large ? 26 : 12, '#0eaab8')
      point(c, p.x, p.z, large ? 14 : 6, '#d2ffff')
      if (large && range < 2000) {
        c.fillStyle = 'white'
        c.font = '700 ' + Math.max(26, range * 0.032) + 'px Barlow'
        c.fillText(district(p.x, p.z), p.x + 34, p.z + 8)
      }
    }
  }
  if (range < 900)
    for (const a of r.actors)
      if (!a.walk)
        point(
          c,
          a.x,
          a.z,
          large ? 6 : a.rival ? 6 : 3.2,
          a.rival ? '#ff3930' : '#ffc077',
        )
  for (const u of r.combat.units) {
    const size = (large ? 15 : 6) / Math.min(scale, 1)
    point(c, u.x, u.z, size, '#fff')
    point(
      c,
      u.x,
      u.z,
      size * 0.75,
      u.stun ? '#11abbe' : u.air ? '#3074ff' : '#fe3554',
    )
  }
  if (r.waypoint) {
    const { x, z } = r.waypoint
    c.strokeStyle = '#ffc16b'
    c.lineWidth = 4
    c.beginPath()
    if (r.job?.id === 'sprint') {
      c.strokeStyle = '#ffce49'
      c.lineWidth = large ? 5 : 3.5
      for (
        let m = jobs.sprint.stops[0].x;
        m <= jobs.sprint.stops.at(-1).x;
        m += 5
      )
        c.lineTo(m, east(m))
    } else {
      c.setLineDash([10, 7])
      c.moveTo(r.x, r.z)
      c.lineTo(x, z)
    }
    c.stroke()
    point(c, x, z, large ? 20 : 10, '#ffb549')
  }
  c.translate(r.x, r.z)
  c.rotate(r.heading)
  c.scale(1 / scale, 1 / scale)
  c.fillStyle = large ? tint : '#fff'
  c.shadowBlur = 8
  c.shadowColor = 'black'
  c.beginPath()
  c.moveTo(0, -21)
  c.lineTo(15, 18)
  c.lineTo(0, 11)
  c.lineTo(-15, 18)
  c.fill()
  c.restore()
  if (!large) {
    c.lineWidth = 4
    c.strokeStyle = r.combat.level ? '#ff5249' : '#e8e2d2c9'
    c.beginPath()
    c.arc(w / 2, h / 2, h * 0.46, 0, Math.PI * 2)
    c.stroke()
    const dx = w / 2 - Math.sin(r.heading) * h * 0.46,
      dy = h / 2 - Math.cos(r.heading) * h * 0.46
    point(c, dx, dy, 19, '#14161b')
    c.font = 'bold 24px Barlow'
    c.fillStyle = '#fff'
    c.textAlign = 'center'
    c.fillText('N', dx, dy + 8)
  }
  if (large) {
    c.fillStyle = 'white'
    c.font = 'bold 24px Barlow'
    c.fillText('N ↑', 18, 34)
  }
}
export function showMap(r) {
  const c = r.climate
  $('weather').value = c.preset
  $('weather').onchange = (e) => (c.preset = e.target.value)
  $('hour').value = ''
  $('hour').onchange = (e) => {
    if (e.target.value) c.hour = +e.target.value
  }
  $('clockRate').value = c.rate
  $('clockRate').onchange = (e) => (c.rate = +e.target.value)
  $('mapScale').onchange = () => {
    extent = Number($('mapScale').value)
    draw()
  }
  $('mapName').textContent = district(r.x, r.z)
  $('report').textContent =
    Math.ceil(r.fuel) + '% fuel · ' + Math.floor(r.damage) + '% damage'
  const canvas = $('atlas')
  const draw = () => {
    drawMap(r, true)
    $('fastTravel').hidden = !r.waypoint || !!r.job
    $('mapTip').textContent = r.job
      ? 'Job active · Visit the marked stops'
      : r.waypoint
        ? 'Tap your marker to clear the waypoint'
        : 'Tap the map to set a waypoint'
  }
  canvas.onclick = (e) => {
    if (r.job) return
    const rect = canvas.getBoundingClientRect()
    const dx = ((e.clientX - rect.left) / rect.width - 0.5) * 2 * extent
    const dz = ((e.clientY - rect.top) / rect.height - 0.5) * 2 * extent
    r.waypoint = Math.hypot(dx, dz) < 48 ? null : { x: r.x + dx, z: r.z + dz }
    draw()
  }
  draw()
  if (!$('dispatch').open) $('dispatch').showModal()
}
let last = -1,
  lastX = 0,
  lastZ = 0
export function driveHUD(r, force) {
  if (
    !force &&
    performance.now() - last < 90 &&
    Math.hypot(r.x - lastX, r.z - lastZ) < 3
  )
    return
  last = performance.now()
  lastX = r.x
  lastZ = r.z
  drawMap(r, false)
  const pursuit = r.combat
  $('wanted').hidden = !pursuit.level
  if (pursuit.level) {
    const stopped = pursuit.arrest > 0
    const losing = pursuit.unseen > 0.5
    const total = stopped ? arrestTime : escapeTime(pursuit)
    const left = total - (stopped ? pursuit.arrest : pursuit.unseen)
    $('stars').textContent =
      '★'.repeat(pursuit.level) + '☆'.repeat(5 - pursuit.level)
    $('stars').setAttribute(
      'aria-label',
      'Wanted level ' + pursuit.level + ' of 5',
    )
    $('chase').textContent = stopped
      ? 'Busted in ' + left.toFixed(1) + 's'
      : losing
        ? 'Escape in ' + Math.ceil(left) + 's'
        : 'Wanted · ' + pursuit.units.length + ' in pursuit'
    $('wanted').dataset.state = stopped
      ? 'arrest'
      : losing
        ? 'escape'
        : 'active'
    $('chaseProgress').style.transform =
      'scaleX(' +
      (stopped
        ? 1 - left / total
        : losing
          ? left / total
          : pursuit.heat / 100) +
      ')'
  }
  $('weapon').textContent = weapon(r).name
  $('emp').textContent =
    r.combat.emp > 0 ? Math.ceil(r.combat.emp) + 's' : 'EMP'
  $('combat').classList.toggle('hit', r.combat.hit > 0)
  $('cruise').setAttribute('aria-pressed', String(!!r.cruise))
  $('cruiseLabel').textContent = r.tow
    ? 'Skip tow'
    : r.cruise
      ? 'Cruising'
      : 'Cruise'
  $('district').textContent = district(r.x, r.z)
  const pad = (n) => String(Math.floor(n)).padStart(2, '0')
  const c = r.climate
  $('conditions').textContent =
    pad(c.hour) + ':' + pad((c.hour * 60) % 60) + '  ·  ' + (c.name ?? 'Clear')
  $('journey').textContent = (r.s / 1000).toFixed(1) + ' KM'
  $('tank').textContent = 'Fuel ' + Math.ceil(r.fuel) + '%'
  $('health').textContent = 'Damage ' + Math.floor(r.damage) + '%'
  $('tank').classList.toggle('danger', r.fuel < 15)
  $('health').classList.toggle('danger', r.damage > 70)
  const service = nearestStation(r.x, r.z)
  $('distance').textContent = r.walking
    ? 'ON FOOT'
    : fleet[r.model].kind === 'air'
      ? Math.round(r.altitude) + ' M AGL'
      : fleet[r.model].kind === 'boat'
        ? 'LAKE'
        : r.waypoint
          ? Math.round(Math.hypot(r.x - r.waypoint.x, r.z - r.waypoint.z)) +
            ' M'
          : roads(r.x, r.z).dirt &&
              roads(r.x, r.z).d <= 5.6 &&
              roads(r.x, r.z).primary > 5.6
            ? 'TRAIL'
            : roads(r.x, r.z).d > 5.6 + 3.25 * boulevard(r.x, r.z)
              ? 'OFF ROAD'
              : 'ASPHALT'
  $('target').textContent = r.waypoint
    ? 'WAYPOINT'
    : service.distance < 28
      ? Math.abs(r.speed) < 1.1
        ? 'PIT STOP'
        : 'STOP FOR SERVICE'
      : fleet[r.model].name
  const sprint = r.job?.id === 'sprint'
  document.body.classList.toggle('sprint', sprint)
  $('standing').hidden = !sprint
  if (sprint) {
    const n = place(r)
    $('place').textContent = n + (['', 'ST', 'ND', 'RD'][n] || 'TH')
  }
  const warning = $('notice')
  if (r.result || r.job) {
    const job = r.job,
      j = jobs[job?.id]
    warning.textContent =
      r.result?.message ??
      (job.near && j.stop ? 'Stop here' : j.name) +
        ' · ' +
        job.index +
        '/' +
        (j.stops.length - 1) +
        ' · ' +
        Math.ceil(job.time) +
        's'
    warning.hidden = false
    warning.dataset.warning = 'true'
  } else if (r.tow) {
    warning.textContent = r.tow.phase
    warning.hidden = false
    warning.dataset.warning = 'true'
  } else if (r.combat.level && (r.damage >= 100 || r.fuel === 0)) {
    warning.textContent = 'Tow to surrender'
    warning.hidden = false
    warning.dataset.warning = 'true'
  } else if (r.damage >= 100 || r.fuel === 0) {
    warning.textContent =
      (r.fuel === 0 ? 'Out of fuel' : 'Engine disabled') + ' · Open services'
    warning.hidden = false
    warning.dataset.warning = 'true'
  } else if (warning.dataset.warning) {
    warning.hidden = true
    delete warning.dataset.warning
  }
}
