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
}
const shortcuts = {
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

export function readPad(pad, previous, action) {
  const state = {}
  if (!pad || pad.mapping !== 'standard') return state
  for (const [button, key] of Object.entries(padButtons)) {
    const pressed = !!pad.buttons[button]?.pressed
    if (pressed && !previous[key] && key !== 'handbrake') action(key)
    state[key] = pressed
  }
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
    if (!e.repeat) held.set(e.code, bindings[e.code])
  })
  addEventListener('keyup', (e) => held.delete(e.code))
  for (const b of document.querySelectorAll('[data-key]')) {
    b.onpointerdown = (e) => {
      if (!active()) return
      e.preventDefault()
      b.setPointerCapture(e.pointerId)
      held.set(e.pointerId, b.dataset.key)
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
    },
    sample(settings) {
      const pad = navigator
        .getGamepads?.()
        ?.find((p) => p?.connected && p.mapping === 'standard')
      lastPad = readPad(pad, lastPad, action)
      const keys = { ...settings }
      if (!active()) return keys
      for (const key of ['left', 'right', 'gas', 'brake', 'handbrake'])
        keys[key] = lastPad[key] || 0
      for (const key of held.values()) keys[key] = 1
      return keys
    },
  }
}
