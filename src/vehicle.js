// SI units. The solver uses a moving frame along the coastal road.
// Positive longitudinal velocity goes towards the finish, positive slip to the right.
export const clamp = (n, min, max) => Math.max(min, Math.min(max, n))
export const damp = (from, to, rate, dt) =>
  from + (to - from) * (1 - Math.exp(-rate * dt))
const mass = 1440,
  gravity = 9.81,
  radius = 0.354,
  finalDrive = 3.73
const ratios = [3.18, 2.2, 1.66, 1.34, 1.11, 0.92]
const redline = 7600
const torqueCurve = [
  [900, 360],
  [2400, 500],
  [4200, 558],
  [5600, 531],
  [6800, 475],
  [7600, 396],
]
export function torque(rpm) {
  for (let i = 1; i < torqueCurve.length; i++) {
    const [start, low] = torqueCurve[i - 1],
      [end, high] = torqueCurve[i]
    if (rpm <= end)
      return low + (high - low) * clamp((rpm - start) / (end - start), 0, 1)
  }
  return 0
}

export const handling = {
  arcade: { assist: 0.7, grip: 1.42, steering: 1.05, stability: 0.7 },
  simcade: { assist: 0.675, grip: 1.27, steering: 1, stability: 0.69 },
  simulation: { assist: 0.657, grip: 1.12, steering: 0.94, stability: 0.6 },
}

export function vehicle() {
  return {
    clearance: 0,
    liftSpeed: 0,
    flight: 0,
    jumpMeters: 0,
    flightAngle: 0,
    compression: 0,
    springSpeed: 0,
    speed: 0,
    slip: 0,
    steer: 0,
    offset: 0,
    impact: 0,
    dentEnd: -1,
    dentSide: 0,
    gear: 1,
    rpm: 900,
    shiftTime: 0,
    reverseHold: 0,
    brakeForce: 0,
    accel: 0,
    lateral: 0,
    headingError: 0,
    wheelAngle: 0,
    roll: 0,
    pitch: 0,
    suspension: [-1, 1].flatMap((side) =>
      [1.46, -1.43].map((axle) => ({
        side,
        axle,
        travel: 0,
        velocity: 0,
        load: (mass * gravity) / 4,
      })),
    ),
  }
}
const shaftRPM = (speed, gear) =>
  (Math.abs(speed) * (gear === -1 ? 3.1 : ratios[gear - 1]) * finalDrive * 30) /
  (Math.PI * radius)
export function shift(r, delta) {
  if (r.gear < 1 || r.shiftTime > 0) return
  const next = clamp(r.gear + delta, 1, ratios.length)
  if (next === r.gear || shaftRPM(r.speed, next) > redline) return
  r.gear = next
  r.shiftTime = 0.145
}
function suspension(r, road, dt, mass, chassis) {
  const {
    wheelbase = 2.89,
    track = 1.872,
    cg = 0.48,
    travel = 0.082,
    spring = 1,
    aero = 1.05,
    bike = false,
  } = chassis ?? {}
  const halfTrack = track * 0.5
  // Sample the pavement below each wheel, subtract the tangent plane,
  // then react to local road displacement and load transfer with damped springs.
  const center = road(r.s, r.offset).y
  const grade = (road(r.s + 1, r.offset).y - road(r.s - 1, r.offset).y) * 0.5
  const bank = r.roam ? (road(r.s, 1).y - road(r.s, -1).y) * 0.5 : 0
  const weight = mass * gravity + aero * r.speed * r.speed
  let pitch = 0,
    roll = 0
  for (const w of r.suspension) {
    if (chassis) w.axle = Math.sign(w.axle) * wheelbase * 0.5
    const longitudinal =
      (-Math.sign(w.axle) * mass * r.accel * cg) / (2 * wheelbase)
    const transverse = bike
      ? 0
      : (-w.side * mass * r.lateral * cg) / (2 * track)
    const height =
      road(r.s + w.axle, r.offset + w.side * halfTrack).y -
      center -
      w.axle * grade -
      bank * w.side * halfTrack
    const stiffness = 37500 * spring * (mass / 1440) ** 0.78,
      damping = 3700 * Math.sqrt(spring) * (mass / 1440) ** 0.9
    const force =
      longitudinal +
      transverse +
      stiffness * (height - w.travel) -
      damping * w.velocity
    w.velocity += (force * dt) / (mass / 4)
    w.travel = clamp(w.travel + w.velocity * dt, -travel, travel)
    w.load = Math.max(
      0,
      weight / 4 + stiffness * (w.travel - height) + damping * w.velocity,
    )
    pitch -= (Math.sign(w.axle) * w.travel) / (2 * wheelbase)
    roll -= (w.side * w.travel) / (2 * track)
  }
  r.roll = roll
  r.pitch = pitch
  return grade
}
export function integrate(r, keys, road, dt) {
  const mass = keys.mass ?? 1440
  const style = handling[keys.handling] ?? handling.arcade
  const gas = clamp(Number(keys.gas || 0), 0, 1),
    brake = clamp(Number(keys.brake || 0), 0, 1)
  const hand = Number(!!keys.handbrake)
  const speed = Math.abs(r.speed)
  const turn = clamp(
    (Number(keys.right || 0) - Number(keys.left || 0)) *
      (keys.sensitivity ?? 1),
    -1,
    1,
  )
  r.steer = damp(r.steer, turn, 11, dt)
  r.impact = Math.max(0, r.impact - dt)
  r.shiftTime = Math.max(0, r.shiftTime - dt)
  if (r.gear > 0) {
    r.reverseHold =
      brake > 0.2 && speed < 0.06 && !gas && !hand ? r.reverseHold + dt : 0
    if (r.reverseHold > 0.52) {
      r.gear = -1
      r.shiftTime = 0
    }
  } else if (gas && speed < 0.06) {
    r.gear = 1
    r.reverseHold = 0
  }
  const reverse = r.gear < 0
  const throttle = reverse ? brake : gas
  const pedal = reverse ? gas : brake
  r.brakeForce = Math.max(pedal, hand)
  if (!keys.manual && !reverse) {
    const rpm = shaftRPM(speed, r.gear)
    if (rpm > (r.gear === 5 ? 6180 : 6900)) shift(r, 1)
    else if (rpm < 3300) shift(r, -1)
  }
  const coupled = shaftRPM(speed, r.gear)
  const clutch = r.shiftTime > 0 ? 0.24 : 1
  r.rpm = damp(
    r.rpm,
    Math.min(redline, Math.max(900 + throttle * 2200, coupled)),
    17,
    dt,
  )
  const ratio = (reverse ? 3.1 : ratios[r.gear - 1]) * finalDrive
  const power =
    ((torque(r.rpm) * ratio * 0.94 * throttle * clutch) / radius) *
    (keys.power ?? 1)
  const drive = (reverse ? -1 : 1) * (coupled > redline || pedal ? 0 : power)
  const chassis = keys.chassis
  const grade = suspension(r, road, dt, mass, chassis)
  const grip =
    style.grip * (chassis?.grip ?? 1) * clamp(keys.grip ?? 1, 0.15, 1)
  const curve = road(r.s).curve
  const steeringAngle =
    r.steer *
    Math.min(0.59, 11 / (speed + 4)) *
    style.steering *
    (keys.turn ?? 1)
  const slipAngle = Math.atan2(r.slip, speed + 3)
  let longitudinal = 0,
    lateral = 0
  for (const w of r.suspension) {
    const front = w.axle > 0
    const limit = w.load * grip
    const braking =
      pedal * (front ? 0.3 : 0.2) * mass * 15 + (!front ? hand * mass * 5 : 0)
    const bias = chassis?.front ?? 0.43
    const requested =
      drive * (front ? bias / 2 : (1 - bias) / 2) - Math.sign(r.speed) * braking
    // Bound longitudinal demand first, then spend remaining tyre grip on steering.
    // The front tyres keep an allowance for steering under hard braking.
    const fx = clamp(requested, -limit * 0.966, limit * 0.966)
    const available = Math.sqrt(Math.max(0, limit * limit - fx * fx))
    const angle =
      (front ? steeringAngle : r.headingError * 0.5) * Math.sign(r.speed) -
      slipAngle
    const fy = available * Math.tanh(6.7 * angle) * (!front && hand ? 0.16 : 1)
    longitudinal += fx
    lateral += fy
  }
  const drag = (0.45 + (keys.resistance ?? 0)) * r.speed * speed
  const rolling = 190 + (throttle ? 0 : 920 + Math.min(speed, 24) * 62)

  let next = r.speed + dt * ((longitudinal - drag) / mass - grade * gravity)
  if ((pedal || hand) && next * r.speed <= 0) next = 0
  if (chassis && !throttle && speed < 0.06 && Math.abs(grade) < 0.26) next = 0
  const resistance = (rolling / mass + hand * 2.4) * dt
  next = Math.sign(next) * Math.max(0, Math.abs(next) - resistance)
  next = clamp(next, -10, keys.limit ?? 56)
  r.accel = (next - r.speed) / dt
  r.speed = next
  if (r.roam) {
    // Bicycle steering in world space, bounded by available lateral grip.
    const wheelbase = chassis?.wheelbase ?? keys.wheelbase ?? 2.89
    const turnRate = (Math.tan(steeringAngle) * next) / wheelbase
    // More rear torque loosens the tail under power. Forward bias pushes
    // the nose wide. Countersteering recovers grip without snapping upright.
    const bias = chassis?.front ?? 0.43
    const balance = (0.43 - bias) * throttle * Math.min(speed / 13, 1)
    const downforce =
      ((chassis?.aero ?? 1.05) * speed * speed) / (mass * gravity)
    const maxRate = Math.min(
      1.65,
      (grip * gravity * 1.55 * (1 + downforce)) / Math.max(5, Math.abs(next)),
    )
    const target = chassis?.pivot
      ? r.steer * (1.21 - speed * 0.018)
      : clamp(turnRate, -maxRate, maxRate) * (1 + hand * 0.46 + balance * 0.39)
    r.yawRate = damp(
      r.yawRate,
      target,
      (hand ? 3.4 : 8.5) * clamp(Math.sqrt(1440 / mass), 0.58, 1.25),
      dt,
    )
    r.heading += r.yawRate * dt
    r.lateral = r.yawRate * next
    r.slip +=
      dt *
      (lateral / mass - r.lateral - r.slip * (hand ? 0.65 : 3.5 - balance * 3))
    r.slip = clamp(r.slip, -Math.abs(next) * 0.48, Math.abs(next) * 0.48)
    r.wheelAngle += (next * dt) / (chassis?.tyre ?? radius)
    return next * dt
  }
  // Steering assist supplies part of the road-following acceleration. Drivers
  // must still counter the outward component, particularly on hairpins.
  const outward = curve * speed * speed * (1 - style.assist)
  r.lateral =
    lateral / mass - outward - r.slip * style.stability * (hand ? 0.25 : 1)
  r.slip += r.lateral * dt
  r.slip = clamp(r.slip, -Math.abs(next) * 0.64, Math.abs(next) * 0.64)
  r.offset += r.slip * dt
  const yaw = clamp(
    steeringAngle * 0.47 + slipAngle * 0.34 + r.steer * hand * 0.24,
    -0.48,
    0.48,
  )
  r.headingError = damp(r.headingError, yaw * Math.min(1, speed / 6), 8, dt)
  // Support of the rotated body against a rail or checkpoint post.
  const bound = 3.68 - 2.28 * Math.abs(Math.sin(r.headingError))
  if (Math.abs(r.offset) > bound) {
    const side = Math.sign(r.offset)
    r.offset = side * bound
    if (r.impact === 0) {
      r.speed *= 0.71
      r.impact = 0.45
    }
    r.slip = -side * Math.abs(r.slip) * 0.29
  }
  r.wheelAngle += (r.speed * dt) / radius
  return r.speed * dt
}
