const bindings = {
  KeyA: 'left',
  ArrowLeft: 'left',
  KeyD: 'right',
  ArrowRight: 'right',
  KeyW: 'gas',
  ArrowUp: 'gas',
  KeyS: 'brake',
  ArrowDown: 'brake',
  Space: 'handbrake',
  KeyJ: 'fire',
  KeyK: 'pulse',
  KeyB: 'rear',
}
const shortcuts = {
  KeyV: 'fleet',
  KeyF: 'foot',
  KeyM: 'map',
  KeyT: 'tow',
  KeyG: 'cruise',
  Escape: 'pause',
  KeyP: 'pause',
  KeyQ: 'down',
  KeyE: 'up',
  KeyR: 'reset',
  KeyC: 'camera',
}
const padButtons = {
  0: 'handbrake',
  2: 'reset',
  3: 'camera',
  4: 'down',
  5: 'up',
  9: 'pause',
}

export function tiltValue(beta, gamma, angle) {
  const radians = (angle * Math.PI) / 180
  return gamma * Math.cos(radians) + beta * Math.sin(radians)
}

// A tilt session starts only after an explicit request and a valid reading.
// The first orientation sample is the user's neutral pose.
function tiltSteering() {
  const button = document.getElementById('tilt')
  if (
    !window.DeviceOrientationEvent ||
    !isSecureContext ||
    !matchMedia('(pointer:coarse)').matches
  )
    return () => 0
  button.hidden = false
  let center = null,
    angle,
    reading = 0,
    timeout,
    updated = 0
  function disable(message) {
    clearTimeout(timeout)
    removeEventListener('deviceorientation', sample)
    center = null
    reading = 0
    button.textContent = message
    button.disabled = false
  }
  function sample(e) {
    if (!Number.isFinite(e.beta) || !Number.isFinite(e.gamma)) return
    const orientation = screen.orientation?.angle ?? window.orientation ?? 0
    const value = tiltValue(e.beta, e.gamma, orientation)
    if (center === null || orientation !== angle) {
      clearTimeout(timeout)
      center = value
      angle = orientation
      button.disabled = false
      button.textContent = 'Disable tilt'
    }
    const delta = value - center
    reading =
      Math.sign(delta) * Math.min(1, Math.max(0, Math.abs(delta) - 2) / 24)
    updated = performance.now()
  }
  button.onclick = async () => {
    if (center !== null) return disable('Enable tilt')
    button.disabled = true
    button.textContent = 'Hold level…'
    try {
      const request = DeviceOrientationEvent.requestPermission
      if (request && (await request.call(DeviceOrientationEvent)) !== 'granted')
        return disable('Tilt denied · Retry')
      addEventListener('deviceorientation', sample)
      timeout = setTimeout(() => disable('No sensor · Retry'), 3000)
    } catch {
      disable('Tilt denied · Retry')
    }
  }
  return () => (performance.now() - updated < 500 ? reading : 0)
}

export function readPad(pad, previous, action) {
  const state = {}
  if (!pad || pad.mapping !== 'standard') return state
  for (const [button, key] of Object.entries(padButtons)) {
    const pressed = !!pad.buttons[button]?.pressed
    if (pressed && !previous[key] && key !== 'handbrake') action(key)
    state[key] = pressed
  }
  state.fire = !!pad.buttons[1]?.pressed
  state.pulse = !!pad.buttons[12]?.pressed
  state.rear = !!pad.buttons[10]?.pressed
  const steer = pad.axes[0] || 0
  const amount = Math.max(0, (Math.abs(steer) - 0.12) / 0.88)
  state.right = steer > 0 ? amount : 0
  state.left = steer < 0 ? amount : 0
  state.gas = pad.buttons[7]?.value || 0
  state.brake = pad.buttons[6]?.value || 0
  return state
}

export function controls(action, active) {
  // Keys and pointers own separate entries, including simultaneous W and ↑.
  const held = new Map()
  const taps = new Set()
  function hold(id, key) {
    held.set(id, key)
    if (key === 'fire' || key === 'pulse') taps.add(key)
  }
  // Capture only the canvas pointer so steering and the pedals remain independent.
  const canvas = document.getElementById('scene')
  let orbit = 0,
    pointer,
    start
  canvas.onpointerdown = (e) => {
    if (pointer !== undefined || !active() || e.button !== 0) return
    pointer = e.pointerId
    canvas.setPointerCapture(pointer)
    start = e.clientX
  }
  canvas.onpointermove = (e) => {
    if (e.pointerId === pointer)
      orbit = ((start - e.clientX) * 2 * Math.PI) / canvas.clientWidth
  }
  canvas.onlostpointercapture =
    canvas.onpointercancel =
    canvas.onpointerup =
      (e) => {
        if (e.pointerId === pointer) {
          pointer = undefined
          orbit = 0
        }
      }
  const tilt = tiltSteering()
  let padEnabled = !!navigator.getGamepads
  let lastPad = {}
  addEventListener('keydown', (e) => {
    if (e.altKey || e.ctrlKey || e.metaKey) return
    const shortcut = shortcuts[e.code]
    if (shortcut && !e.repeat && (active() || shortcut === 'pause')) {
      e.preventDefault()
      action(shortcut)
      return
    }
    if (!active() || !bindings[e.code]) return
    e.preventDefault()
    if (!e.repeat) hold(e.code, bindings[e.code])
  })
  addEventListener('keyup', (e) => held.delete(e.code))
  for (const b of document.querySelectorAll('[data-key]')) {
    b.onpointerdown = (e) => {
      if (!active()) return
      e.preventDefault()
      b.setPointerCapture(e.pointerId)
      hold(e.pointerId, b.dataset.key)
    }
    b.onlostpointercapture =
      b.onpointercancel =
      b.onpointerup =
        (e) => held.delete(e.pointerId)
    b.oncontextmenu = (e) => e.preventDefault()
  }
  for (const b of document.querySelectorAll('[data-shift]'))
    b.onclick = () => action(b.dataset.shift === '1' ? 'up' : 'down')
  return {
    clear() {
      held.clear()
      taps.clear()
      pointer = undefined
      orbit = 0
    },
    sample(settings) {
      let pad
      if (padEnabled) {
        try {
          pad = Array.from(navigator.getGamepads()).find(
            (p) => p?.connected && p.mapping === 'standard',
          )
        } catch {
          // Embedded browsers can deny Gamepad API access.
          padEnabled = false
        }
      }
      lastPad = readPad(pad, lastPad, action)
      const keys = { ...settings, orbit }
      if (!active()) return keys
      for (const key of [
        'left',
        'right',
        'gas',
        'brake',
        'handbrake',
        'fire',
        'pulse',
        'rear',
      ])
        keys[key] = lastPad[key] || 0
      for (const key of taps) keys[key] = 1
      taps.clear()
      for (const key of held.values()) keys[key] = 1
      if (!keys.left && !keys.right) {
        const axis = tilt()
        keys.right = Math.max(0, axis)
        keys.left = Math.max(0, -axis)
      }
      return keys
    },
  }
}
