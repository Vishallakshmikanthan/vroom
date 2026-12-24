# Vroom

**Simulation** opens in Cedar Vale. Take an untimed drive through rolling hills, forests, villages and city districts. Follow the winding roads, turn at intersections or leave the pavement and choose your own path. More terrain appears as you travel in any direction. A WebGL 2 browser is required. The game runs locally with no backend.

![Free driving in the valley](docs/cedar-vale.jpg)

## Explore

- Press **G** or tap **Cruise** on pavement to follow the current road through intersections. Steer, brake or pull the handbrake to take over. Cruise manages speed and gear shifts. It follows the road ahead independently of map pins.
- Press **M**, click the minimap or tap **Services** to open the local map. Tap a point for a directional waypoint, then drive there or fast travel to a nearby road. Tap the player arrow to clear the pin.
- Press **T** or **R** to recover on a nearby road. Services also offers mobile repairs, fuel delivery, a fuel stop locator, garage recovery with a full service and a return to the starting point. Recovery is instant. There is no fee or waiting for a tow truck.
- Watch fuel and damage. Off-road driving uses more fuel and has less grip. Impacts can disable the engine. Stop within 28 metres of a **Fuel + Fix** garage for automatic refuelling and repair.
- The browser saves your position, heading, odometer, fuel and damage every five seconds while driving and when leaving. A returning driver starts stationary. **New drive** starts fresh. The last selected mode is remembered.

## Checkpoint Rush

Switch at the starting view or from Pause to race the 3.92 km Midnight Coast course. Your Simulation trip is saved separately.

![Vroom's chase camera overlooking the bay](docs/midnight-coast.jpg)

Hold the accelerator to start the 45-second countdown. Each of the six cyan gates adds 10 seconds. Reach the gold finish gate before time runs out. The finish screen shows your remaining time.

## Controls

| Action | Keyboard | Touch | Standard gamepad |
| --- | --- | --- | --- |
| Accelerate | W or ↑ | Up pedal | Right trigger |
| Brake, then hold for reverse | S or ↓ | Down pedal | Left trigger |
| Steer | A / D or ← / → | Arrows or optional tilt | Left stick |
| Handbrake | Space | Amber circle | Bottom face button |
| Shift down / up in manual | Q / E | − / + | Left / right bumper |
| Change chase view | C | Camera button | Top face button |
| Recover | R | Services in Simulation | Left face button |
| Pause or resume | Esc or P | Pause or Resume | Start |

Follow the chevrons and ease off the accelerator before a hairpin. Scraping the guardrail costs speed. In reverse, press the accelerator to brake and return to forward drive. Backtracking never awards a second checkpoint bonus.

Pause to switch between Arcade, Simcade and Simulation, pick a transmission and chase distance, adjust steering sensitivity, reduce camera motion or mute the engine. These preferences persist on this browser when storage is available. Arcade is the most forgiving. All three use the same road-relative vehicle model.

On touchscreens, rotate to landscape for simultaneous steering and pedal control or choose to continue in portrait. Left-handed mode swaps steering and pedals. On a compatible secure origin, hold the device in your neutral driving position and enable tilt from pause. Disable and re-enable to recalibrate. Buttons remain available. Fullscreen and orientation locking depend on browser support.

## Run locally

Use Node.js 22.12+ or 24 and npm.

```sh
npm ci
npm run dev
```

Open the URL printed by Vite. To play on a phone on the same trusted network, use `npm run dev -- --host` and open the network URL on the phone.

## Test and build

- `npm test` runs the deterministic handling, checkpoint and finish-line tests.
- `npm run test:browser` builds and runs a scripted race in headless Chrome, including touch, pause and restart checks. Install Google Chrome locally or set `BROWSER=msedge` to use installed Edge.
- `npm run build` writes the static site to `dist/`. Serve the directory over HTTP. Relative asset URLs support hosting under a subpath.
- `npm run preview` serves the production build locally.
- `npm run benchmark` samples 15 seconds of cruising for desktop and touch viewports on the host GPU.

## Implementation

Three.js renders a custom coupe, a sectioned road mesh, moving lights and a shader-based coastal panorama. The city windows and trees are drawn procedurally. The sky and slate textures were generated with ImageGen and the engine loop with Sound. Fonts are bundled locally through Fontsource.

The simulation in `src/race.js` runs at 120 Hz and interpolates between poses. The force model in `src/vehicle.js` drives steering, engine RPM, gear changes, wheel load, body roll and collision feedback. Gate and finish times are resolved within each tick.

See [free driving and world streaming](docs/SIMULATION.md), the [architecture and roadmap](docs/ARCHITECTURE.md), [coastal driving model](docs/DRIVING.md), [asset and dependency review](docs/ASSETS.md), [rendering coverage](docs/RENDERING.md) and [benchmarks](docs/VALIDATION.md). AI traffic, additional climates and offline installation remain future milestones.
