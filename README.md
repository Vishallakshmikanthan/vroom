# Vroom

## Chennai

Explore Chennai from the clock tower at Central to the shore at Besant Nagar. Take the 58-stop landmark tour, drive across Kathipara or pick up a passenger and follow the route through traffic.

[Explore on foot](docs/Chennai-streets.md) at Guindy Metro, Mambalam railway station and Chennai airport. Search the map for a station or terminal and select **Explore inside**.

**[City gallery](docs/Chennai-gallery.md) · [Controls and coverage](docs/Chennai.md) · [Blender scene](art/Chennai.blend) · [City data](VroomUnity/Assets/StreamingAssets/Chennai/)**

The Windows build uses satellite-derived building outlines, heights and tree cover. Compare the [neighbourhood views](docs/Chennai-gallery.md#above-the-neighbourhoods) with the [satellite reference map](docs/chennai-satellite.png). The [map credits](VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt) list data sources and licences.

![Chennai Central in the Windows player](docs/chennai-central.png)

| Kathipara Interchange | Route 29C in Otteri |
| --- | --- |
| ![Elevated ramps and surface roads at Kathipara](docs/chennai-bridge.png) | ![MTC bus displaying Besant Nagar and Otteri](docs/chennai-bus.png) |
| **Kapaleeshwarar Temple** | **Chennai Metro** |
| ![The temple gateway in Mylapore](docs/chennai-temple.png) | ![A blue and white train on elevated tracks](docs/chennai-metro.png) |

### Play Chennai from source

1. Open [VroomUnity](VroomUnity/) in **Unity 6000.3.29f1**, load `Assets/Scenes/Chennai.unity` and press **Play**. The compiled city data and models are included.
2. Press **M** to choose a landmark, search for an area or drop a pin. Select **Drive there** for directions or **Spawn there** to jump to a nearby road.
3. Press **T** to toggle the tour and **←** or **→** to change stops. You can also select **View landmark** on a modelled destination. Press **F** to leave a stopped car. Stop near a passenger and press **G** to start a fare.

For a Windows build, choose **Vroom → Build Chennai for Windows** and run `VroomUnity/Builds/ChennaiMetro/Chennai.exe`. The older v0.1.0 downloads below contain Port Meridian only.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The [geography notes](docs/Chennai.md#geography-and-architecture-references) cover licensing and sources. Transit runs in simulation time. Building facades and elevations are approximate.

## Port Meridian

The [free-roam build and controls](VroomUnity/README.md) include enterable buildings, car theft, police searches, jobs, garages, apartments and separate City Life and Sandbox saves. Build from the Unity project or open VroomUnity/Builds/Windows/Vroom.exe after a local build. Press **M** for the directory and **F** to get out at Sunpier.

![The waterfront in City Life](docs/city-life.png)

| On foot at Sunpier | Inside the corner shop |
| --- | --- |
| ![A pedestrian near the taxi and market stalls](docs/city-walk.png) | ![Shelves, checkout and rear exit](docs/city-shop.png) |

These 1600 × 900 captures come from the local Windows player. The [design plan](docs/REPLAYABILITY.md) describes the current playable systems and remaining work.

## Earlier Windows download · v0.1.0

**[Download Vroom.exe](https://github.com/Vishallakshmikanthan/vroom/releases/download/v0.1.0/Vroom.exe)** · [Portable ZIP](https://github.com/Vishallakshmikanthan/vroom/releases/download/v0.1.0/Vroom-Windows.zip) · [Release notes and checksums](https://github.com/Vishallakshmikanthan/vroom/releases/tag/v0.1.0)

The download links above and the following screenshots and controls describe the earlier public release.

Start in free roam beside Sunpier Market. Park the coupe, walk the waterfront, or leave the road and head into the hills. The Meridian Sprint starts only when you press **Enter** while driving.

![Gold coupe driving through downtown Port Meridian](docs/meridian-downtown.png)

## Play on Windows

Open **Vroom.exe** to unpack and launch the game. The first launch stores a copy in `%LOCALAPPDATA%\Vroom\Players`. The launcher is unsigned, so Windows may show an unknown publisher warning.

For the portable version, extract the entire ZIP and run **Vroom\Vroom.exe**. Keep the data folder and DLLs beside it. Both downloads include the same game. You can play without Unity or Blender.

## Explore Port Meridian

Stop and press **F** to get out. Walk up to a parked car or wait beside the road for a driver to slow down. When the prompt appears, press **F** to take the wheel. Your old car stays where you left it until the session ends.

Follow the blue marker and press **E** to ride the observation wheel. Switch to evening with **L** for a view of the skyline. Collect all six gold records to turn your current car gold.

| Sunpier Market on foot | Taking a driver's seat |
| --- | --- |
| ![Running past the market stalls](docs/sunpier-player.png) | ![Standing beside a sedan with the take-seat prompt](docs/sunpier-traffic.png) |
| **Sierra Pass** | **Observation wheel at night** |
| ![Red coupe on the highway through the highlands](docs/meridian-highlands.png) | ![City lights from a cabin above the waterfront](docs/sunpier-ride.png) |

*All five screenshots above were captured in the Windows v0.1.0 player at 1280 × 720.* [More screenshots](VroomUnity/README.md#windows-gameplay-captures)

### Quick controls

| Keys | Action |
| --- | --- |
| **W A S D** | Drive or walk |
| **Mouse** | Look around on foot, or hold the right button to orbit the car |
| **F** | Leave a stopped vehicle or take a nearby car |
| **Shift** / **Space** | Run / jump on foot. Space applies the handbrake while driving |
| **E** / **G** | Board or leave the wheel / toggle the record guide |
| **H** / **L** | Travel to Sierra Pass / change the lighting |
| **Enter** / **Tab** | Start or leave the sprint. Tab in free roam returns to Sunpier |
| **Esc** | Pause and view controls |

Progress and vehicles reset when you close the game.

### Build from source

Open [VroomUnity](VroomUnity/) in **Unity 6000.3.29f1**, load `Assets/Scenes/PortMeridian.unity` and press Play. The [project guide](VroomUnity/README.md) covers the [editable Blender city](art/PortMeridian.blend), Terrain3D height data, the Windows build and gameplay checks.

## Browser edition

The separate Three.js version has its own modes and controls.

**Sunset Sprint** opens on the Pine City approach for new players. Start seventh in a field of 13. Follow the green arrows through eight yellow gates in 55 seconds. The timer starts when you move. Use **W** to accelerate and **A / D** to steer. Press **V** and pick **Sunset Sprint** to race again. **G** leaves the sprint and engages cruise control.

![Sunset Sprint on the Pine City approach](docs/sunset-sprint.jpg)

**Simulation** also offers untimed driving through rolling hills, forests, villages and city districts. Follow the winding roads, turn at intersections or leave the pavement and choose your own path. More terrain appears as you travel in any direction. A WebGL 2 browser is required. The game runs locally with no backend.

![Free driving in the valley](docs/cedar-vale.jpg)

### Explore

- **V · Garage** opens 44 selectable vehicles across Street, Utility, Bikes, Water and Air. Choose a category and model, then press Drive, Launch or Fly. Switching gives you a fresh vehicle.
- Pick **Sunset Sprint**, **Downtown**, **Stunt park**, **Downtown taxi**, **Express delivery**, **Valley air rally** or **Cedar slalom** above the garage tabs, then press Start. Timed jobs start when you move. Stop in each taxi or courier marker. Pass through the markers in air and water events. Changing vehicle or travelling elsewhere ends the job.
- **F** exits a stopped land vehicle. Use the driving controls to walk and turn. Return beside the vehicle and press F again to get in. Garage also has a touch button for this.
- In aircraft, accelerate to move and climb, brake to descend and use the handbrake to hover. Aircraft have arcade altitude assistance. Boats launch at a nearby lake. Hold the handbrake in the mini submarine to submerge.
- **G · Cruise** follows the current main road through intersections and adapts to traffic. Steer or brake to take over. Dirt trails and local streets use manual steering.
- **M · Services** opens the map, roadside assistance, weather and time controls. Map widths range from 840 m to 7.2 km. Tap to set a waypoint or fast travel to pavement. Tap your position to clear it. A full day takes 12 minutes at Normal speed.
- **T / R** dispatches a flatbed. Watch the recovery or press again to skip. Services offers garage transport, mobile repairs and fuel delivery. Stop within 28 metres of a Fuel + Fix station for automatic service.
- Collisions can dent body panels and disable the engine. Try the ramps in Stunt park to set a jump record. Use handbrake turns to slide on wet roads.

![Downtown taxi job](docs/downtown.jpg)

Position, vehicle, fuel, damage, clock, job records and longest jump save in the browser. Returning players begin at rest. Reloading on the starting grid keeps the race ready. Reloading during a race returns to free driving at the saved position. Google login and cross-device saves are opt-in and need [Firebase setup](docs/GOOGLE.md). **New drive** clears the current drive and its records.

### Combat and pursuits

In Simulation, tap **J** to start a pursuit. Hold to keep firing. Auto-aim prioritises visible police units in range, including those behind you. A shot at traffic can briefly stop a car. Pedestrians are never targets. Switch to a tank or Rocket sprint for the cannon, a fighter or gunship for rotary fire, or go on foot for the blaster.

- **K** sends out an EMP. It stuns police within 38 metres for 3.8 seconds and recharges in seven seconds. Stunned vehicles still have mass.
- **B** looks behind you. Drag across the scene to inspect the vehicle from any angle, then release to recenter.
- Firing, using the EMP and hard collisions with traffic raise your wanted level. Watch for up to five stars, armored vans and police helicopters. Helicopters can also respond on lakes and in flight.
- To escape, stop firing and break sight lines or outrun the police until the escape countdown ends. Keep moving when surrounded. Four seconds pinned or disabled gets you busted.
- During a pursuit, **T / R** or **Tow** surrenders and returns you to Cedar Vale. Service, garage swaps and cruise resume after the pursuit. Live pursuits end on reload.

![A patrol car approaching in Cedar Vale](docs/pursuit.jpg)

### Checkpoint Rush

Switch at the starting view or from Pause to race the 3.92 km Midnight Coast course. Your Simulation trip is saved separately.

![Vroom's chase camera overlooking the bay](docs/midnight-coast.jpg)

Hold the accelerator to start the 45-second countdown. Each of the six cyan gates adds 10 seconds. Reach the gold finish gate before time runs out. The finish screen shows your remaining time.

### Controls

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

### Run locally

Use Node.js 22.12+ or 24 and npm.

```sh
npm ci
npm run dev
```

Open the URL printed by Vite. To play on a phone on the same trusted network, use `npm run dev -- --host` and open the network URL on the phone.

### Test and build

- `npm test` runs the deterministic handling, checkpoint and finish-line tests.
- `npm run test:browser` builds and runs a scripted race in headless Chrome, including touch, pause and restart checks. Install Google Chrome locally or set `BROWSER=msedge` to use installed Edge.
- `npm run build` writes the static site to `dist/`. Serve the directory over HTTP. Relative asset URLs support hosting under a subpath.
- `npm run preview` serves the production build locally.
- `npm run benchmark` samples 15 seconds of cruising for desktop and touch viewports on the host GPU.

### Implementation

The [Blender source](art/Vroom.blend) includes the Apex GT, patrol sedan and streetscape modules. See [asset notes](docs/ASSETS.md) for mesh names and export instructions.

Three.js renders a custom coupe, a sectioned road mesh, moving lights and a shader-based coastal panorama. The city windows and trees are drawn procedurally. The sky and slate textures were generated with ImageGen and the engine loop with Sound. Fonts are bundled locally through Fontsource.

The simulation in `src/race.js` runs at 120 Hz and interpolates between poses. The force model in `src/vehicle.js` drives steering, engine RPM, gear changes, wheel load, body roll and collision feedback. Gate and finish times are resolved within each tick.

See [free driving and world streaming](docs/SIMULATION.md), the [architecture and roadmap](docs/ARCHITECTURE.md), [coastal driving model](docs/DRIVING.md), [asset and dependency review](docs/ASSETS.md), [rendering coverage](docs/RENDERING.md) and [benchmarks](docs/VALIDATION.md).
