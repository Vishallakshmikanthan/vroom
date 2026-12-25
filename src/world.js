import * as T from 'three'
import { track } from './track.js'
import { coast } from './coast.js'
import { sportsCar } from './car.js'
import { road, damp } from './race.js'
import { landscape } from './landscape.js'

// Closed-form critically damped spring. Stable across frame rates and hitches.
function spring(frequency) {
  let position = 0,
    velocity = 0
  return (target, dt, snap = false) => {
    if (snap) {
      position = target
      velocity = 0
    }
    const d = position - target,
      slope = velocity + frequency * d
    const decay = Math.exp(-frequency * dt)
    position = target + (d + dt * slope) * decay
    velocity = (velocity - frequency * dt * slope) * decay
    return position
  }
}
export function createWorld(canvas) {
  const renderer = new T.WebGLRenderer({
    canvas,
    antialias: true,
    powerPreference: 'high-performance',
  })
  const scene = new T.Scene()
  const camera = new T.PerspectiveCamera(55, 1, 0.06, 950)
  camera.rotation.order = 'YXZ'
  scene.fog = new T.FogExp2(0x203669, 0.0066)
  const moon = new T.DirectionalLight(0xbad5ff, 1.43)
  moon.position.set(-7, 7, -5)
  scene.add(moon, new T.HemisphereLight(0xaacaff, 0x524361, 1.04))
  let panorama, course, car, update, valley
  renderer.shadowMap.type = T.PCFShadowMap
  const followSpring = spring(14),
    rollSpring = spring(10)
  let yaw = 0,
    zoom = 0
  let quality = 1,
    elapsed = 0,
    frames = 0
  function resize() {
    const w = innerWidth,
      h = innerHeight
    renderer.setPixelRatio(
      Math.min(devicePixelRatio, 1.6, Math.sqrt(2450000 / (w * h))) * quality,
    )
    renderer.setSize(w, h, false)
    camera.aspect = w / h
    camera.updateProjectionMatrix()
  }
  resize()
  window.addEventListener('resize', resize)
  return (r, keys, t, dt) => {
    // React to sustained GPU load instead of changing resolution on a single hitch.
    if (r.state === 'running') {
      elapsed += dt
      frames++
      if (elapsed >= 2) {
        const fps = frames / elapsed
        const next =
          fps < 36
            ? Math.max(0.65, quality - 0.125)
            : fps > 56
              ? Math.min(1, quality + 0.0625)
              : quality
        if (next !== quality) {
          quality = next
          resize()
        }
        frames = 0
        elapsed = 0
      }
    }
    renderer.toneMapping = r.roam ? T.ACESFilmicToneMapping : T.NoToneMapping
    renderer.shadowMap.enabled = !!r.roam
    camera.near = r.roam ? 0.21 : 0.06
    if (r.roam) {
      valley ??= landscape(renderer)
      return valley(r, keys, t, dt, camera)
    }
    if (!course) {
      panorama = coast(scene)
      course = track(scene)
      ;({ car, update } = sportsCar(scene))
    }
    const p = road(r.s, r.offset)
    const grade = (road(r.s + 2).y - road(r.s - 2).y) / 4
    const pace = Math.abs(r.speed) / 56
    const drift = r.headingError
    car.position.set(p.x, p.y + 0.003, p.z)
    car.rotation.set(grade + r.pitch, -p.heading - drift, r.roll, 'YXZ')
    if (r.state === 'ready') yaw = p.heading
    const bend = road(r.s + 6).heading - p.heading
    const follow = followSpring(
      r.offset,
      dt,
      r.state === 'ready' || keys.reduced,
    )
    const lean = rollSpring(
      keys.reduced ? 0 : (bend * 0.31 + r.steer * 0.032) * pace,
      dt,
      r.state === 'ready',
    )
    yaw = damp(yaw, p.heading + bend * 0.39 + drift * 0.24, 14, dt)
    yaw = T.MathUtils.clamp(yaw, p.heading - 0.13, p.heading + 0.13)
    zoom = damp(zoom, [0, -0.92, 2.25][keys.camera ?? 0], 6, dt)
    const distance =
      6.75 + zoom + pace * 0.49 + Math.max(0, 1.2 - camera.aspect) * 3.3
    const behind = road(r.s - distance, follow)
    camera.position.set(
      behind.x,
      behind.y + 2.49 + zoom * 0.4 + pace * 0.18,
      behind.z,
    )
    const portrait = T.MathUtils.clamp(1.35 - camera.aspect, 0, 1)
    const aim = Math.atan2(p.x - behind.x, behind.z - p.z)
    camera.rotation.set(
      -0.147 + grade + (keys.reduced ? 0 : r.pitch * 0.15),
      -T.MathUtils.lerp(yaw, aim, 0.25 + portrait * 0.59),
      lean,
      'YXZ',
    )
    if (!keys.reduced)
      camera.position.y += 0.051 * (r.impact / 0.45) ** 2 * Math.sin(t * 92)
    camera.fov =
      55 + (keys.reduced ? 0 : pace * 5) + Math.max(0, 1 - camera.aspect) * 22
    camera.updateProjectionMatrix()
    update(r, r.brakeForce)
    panorama(camera, t)
    course(r, car, r.brakeForce)
    renderer.render(scene, camera)
  }
}
