# Phase 1 driving model

## Simulation boundary

The coastal road is a sampled centreline with a signed lateral coordinate. The fixed-step integrator advances longitudinal velocity from force and computes tyre slip in that road-relative frame. The chassis follows the heading of the underlying road with a damped heading error. This gives keyboard players assistance through hairpins while keeping the player responsible for steering away from the outside rail.

`advance(race, inputs, seconds)` accumulates wall time and processes complete 1/120 s ticks. Only the first throttle input starts the clock. A fraction of a tick stays in the accumulator. `samplePose` reads the two latest physics poses for drawing and leaves the authoritative simulation untouched. The stopwatch, gear changes, checkpoint sequence and terminal state use simulation time.

## Vehicle

- A 1,440 kg all-wheel-drive coupe uses a six-speed gearbox, 3.73 final drive and 0.354 m wheel radius. A piecewise-linear engine curve peaks at 558 N·m. The clutch reduces transmitted torque for 145 ms during a shift. Automatic mode uses separate upshift and downshift thresholds. Manual mode rejects a shift that would exceed the rev limit.
- Wheel loads combine static weight, speed-dependent downforce, longitudinal and lateral transfer. Each wheel samples the road height relative to the local tangent plane and has a damped spring with bounded travel. Body pitch, roll and rendered wheel travel follow these responses.
- Brake bias favours the front axle. Per-wheel longitudinal demand consumes available friction before lateral response is evaluated from slip angle. The handbrake biases braking rearward and reduces rear lateral grip and stability assistance. Drag, rolling resistance, engine braking and grade affect coasting. Grip is an input to the solver with a regression test for reduced braking performance. Weather is still fixed.
- Arcade, Simcade and Simulation adjust assist, grip, steering and lateral damping. All three retain course guidance. Speed is capped at 56 m/s forward and 10 m/s in reverse. A half-second brake hold at rest engages reverse. The route origin stops backward travel.
- The collision envelope contracts available lane space with yaw. Rail impacts redirect lateral speed and reduce forward speed with a cooldown. Recovery zeros vehicle motion at the same route distance. Backtracking cannot change the next eligible gate. The timer wins an exact tie.
- Standard gamepad triggers, keyboard keys and captured pointers feed the same input snapshot. Tilt is opt-in, calibrated per orientation, and yields to buttons. Browser storage holds versioned setup values. Sensor permissions and calibration are session-specific.

## Boundaries and next work

The road-relative model cannot leave the corridor, turn around into an opposing street or resolve arbitrary obstacle meshes. Longitudinal force is grip-limited without independent wheel rotational inertia, clutch pedal, full ABS, tyre wear, damage or fuel. The springs sample the analytic road surface. They do not raycast a general terrain mesh. The next asset milestone should retain this race as a regression case while introducing collision samples and loading budgets for future road junctions.
