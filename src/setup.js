import { handling } from './vehicle.js'
const $ = (id) => document.getElementById(id)
const storage = 'vroom.drive.v1'
export function setup() {
  const s = {
    handling: 'arcade',
    manual: false,
    camera: 0,
    sensitivity: 1,
    muted: false,
    reduced: matchMedia('(prefers-reduced-motion: reduce)').matches,
    southpaw: false,
  }
  try {
    const saved = JSON.parse(localStorage.getItem(storage))
    if (saved && saved.version === 1) {
      for (const k of ['muted', 'reduced', 'southpaw', 'manual'])
        if (typeof saved[k] === 'boolean') s[k] = saved[k]
      if (Object.hasOwn(handling, saved.handling)) s.handling = saved.handling
      if ([0, 1, 2].includes(saved.camera)) s.camera = saved.camera
      if (
        Number.isFinite(saved.sensitivity) &&
        saved.sensitivity >= 0.55 &&
        saved.sensitivity <= 1.45
      )
        s.sensitivity = saved.sensitivity
    }
  } catch {
    /* Preferences are optional when browser storage is restricted. */
  }
  function sync() {
    $('handling').value = s.handling
    $('transmission').value = s.manual ? 'manual' : 'auto'
    $('view').selectedIndex = s.camera
    $('sensitivity').value = s.sensitivity
    $('audio').textContent = s.muted ? 'Sound off' : 'Sound on'
    for (const k of ['reduced', 'southpaw']) $(k).checked = s[k]
    $('mode').textContent = s.handling + '  /  ' + (s.manual ? 'MT' : 'AT')
    document.body.classList.toggle('manual', s.manual)
    document.body.classList.toggle('southpaw', s.southpaw)
  }
  function save() {
    sync()
    try {
      localStorage.setItem(storage, JSON.stringify({ ...s, version: 1 }))
    } catch {
      /* Keep changes for this session. */
    }
  }
  $('help').onchange = () => {
    s.handling = $('handling').value
    s.manual = $('transmission').value === 'manual'
    s.camera = $('view').selectedIndex
    s.sensitivity = Number($('sensitivity').value)
    s.reduced = $('reduced').checked
    s.southpaw = $('southpaw').checked
    save()
  }
  $('audio').onclick = () => {
    s.muted = !s.muted
    save()
  }
  $('camera').onclick = () => {
    s.camera = (s.camera + 1) % 3
    save()
  }
  const full = $('fullscreen')
  if (document.fullscreenEnabled) {
    full.hidden = false
    document.addEventListener(
      'fullscreenchange',
      () =>
        (full.textContent = document.fullscreenElement
          ? 'Exit full screen'
          : 'Full screen'),
    )
    full.onclick = async () => {
      try {
        if (document.fullscreenElement) await document.exitFullscreen()
        else {
          await document.documentElement.requestFullscreen()
          if (matchMedia('(pointer:coarse)').matches)
            await screen.orientation?.lock?.('landscape')
        }
      } catch {
        /* Safari and embedded browsers may require manual rotation. */
      }
    }
  }
  sync()
  return s
}
