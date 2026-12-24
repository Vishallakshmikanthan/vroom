# Vroom

**Simulation** opens in Cedar Vale. Take an untimed drive through rolling hills, forests, villages and city districts. Follow the winding roads, turn at intersections or leave the pavement and choose your own path. More terrain appears as you travel in any direction. A WebGL 2 browser is required. The game runs locally with no backend.

![Free driving in the valley](docs/cedar-vale.jpg)

## Explore

- **V · Garage** opens 44 selectable vehicles across Street, Utility, Bikes, Water and Air. Choose a category and model, then press Drive, Launch or Fly. Switching gives you a fresh vehicle.
- Pick **Downtown**, **Stunt park**, **Downtown taxi**, **Express delivery**, **Valley air rally** or **Cedar slalom** above the garage tabs, then press Start. Timed jobs start when you move. Stop in each taxi or courier marker. Pass through the markers in air and water events. Changing vehicle or travelling elsewhere ends the job.
- **F** exits a stopped land vehicle. Use the driving controls to walk and turn. Return beside the vehicle and press F again to get in. Garage also has a touch button for this.
- In aircraft, accelerate to move and climb, brake to descend and use the handbrake to hover. Aircraft have arcade altitude assistance. Boats launch at a nearby lake. Hold the handbrake in the mini submarine to submerge.
- **G · Cruise** follows the current main road through intersections and adapts to traffic. Steer or brake to take over. Dirt trails and local streets use manual steering.
- **M · Services** opens the map, roadside assistance, weather and time controls. Map widths range from 840 m to 7.2 km. Tap to set a waypoint or fast travel to pavement. Tap your position to clear it. A full day takes 12 minutes at Normal speed.
- **T / R** dispatches a flatbed. Watch the recovery or press again to skip. Services offers garage transport, mobile repairs and fuel delivery. Stop within 28 metres of a Fuel + Fix station for automatic service.
- Collisions can dent body panels and disable the engine. Try the ramps in Stunt park to set a jump record. Use handbrake turns to slide on wet roads.

![Downtown taxi job](docs/downtown.jpg)

Position, vehicle, fuel, damage, clock, job records and longest jump save in the browser. Returning players begin at rest. Google login and cross-device saves are opt-in and need [Firebase setup](docs/GOOGLE.md). **New drive** clears the current drive and its records.

## Combat and pursuits

In Simulation, tap **J** to start a pursuit. Hold to keep firing. Auto-aim prioritises visible police units in range, including those behind you. A shot at traffic can briefly stop a car. Pedestrians are never targets. Switch to a tank or Rocket sprint for the cannon, a fighter or gunship for rotary fire, or go on foot for the blaster.

- **K** sends out an EMP. It stuns police within 38 metres for 3.8 seconds and recharges in seven seconds. Stunned vehicles still have mass.
- **B** looks behind you. Drag across the scene to inspect the vehicle from any angle, then release to recenter.
- Firing, using the EMP and hard collisions with traffic raise your wanted level. Watch for up to five stars, armored vans and police helicopters. Helicopters can also respond on lakes and in flight.
- To escape, stop firing and break sight lines or outrun the police until the escape countdown ends. Keep moving when surrounded. Four seconds pinned or disabled gets you busted.
- During a pursuit, **T / R** or **Tow** surrenders and returns you to Cedar Vale. Service, garage swaps and cruise resume after the pursuit. Live pursuits end on reload.

![A patrol car approaching in Cedar Vale](docs/pursuit.jpg)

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
| Fire in Simulation | J | Crosshair | Right face button |
| EMP | K | Lightning bolt | D-pad up |
| Look behind | B | Mirror | Left stick click |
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

See [free driving and world streaming](docs/SIMULATION.md), the [architecture and roadmap](docs/ARCHITECTURE.md), [coastal driving model](docs/DRIVING.md), [asset and dependency review](docs/ASSETS.md), [rendering coverage](docs/RENDERING.md) and [benchmarks](docs/VALIDATION.md).
