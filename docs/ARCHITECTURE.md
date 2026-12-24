# From Midnight Coast to a driving simulator

## Phase 0 audit

The reference build is [aa089a0](https://github.com/Vishallakshmikanthan/vroom/tree/aa089a0). It runs Vite, plain browser modules, Three.js WebGL 2 with custom GLSL, a DOM and canvas HUD, HTML audio, Node tests and Playwright. The 3.92 km route has elevation, guardrails, bends, six timed gates and a finish. The player has one procedural car and one chase view. Keyboard, pointer capture, focus pause, timeout and restart already work. There is no general road graph, free exploration, world collision mesh, climate, traffic, garage, save database or installable app.

| Area | Observed limit | Decision |
| --- | --- | --- |
| Simulation | The starting implementation partitions each frame into steps of at most 1/120 s, including a variable last step. Acceleration is linear, gear and revs come from speed and lateral velocity follows a target. | Give the vehicle a fixed clock, integrate forces and use the actual transmission for the instruments and sound. Keep event timing separate. |
| Geometry | All 50 sections of 84 m are built synchronously, then visibility toggles. Merging saves submissions but does not recover construction time or heap. | Keep the bounded coastal route for the first driving milestone. Make section output deterministic by seed before streaming. Preload beyond braking distance and dispose evicted buffers. |
| GPU | The 8192 × 768 city alone occupies 24 MiB as RGBA8 before mipmaps. The sky is a panorama with shader water. Sprites, custom shaders and point lights add fill cost. | Retain dynamic resolution with hysteresis. Budget separate mobile panoramas and count lit pixels and draws before adding full-screen passes. |
| UI | Inputs share booleans, so releasing one device can cancel another. The HUD recomputes the dial each frame. The browser test asserts a specific finish second. | Sample devices into one input snapshot. Bind HUD, chase and audio to telemetry. Assert rule invariants and compare the browser with simulation time. |
| Delivery | Initial JS is 600,816 bytes minified. Assets are local and Vite uses relative URLs. The first bundle contains the entire renderer. | Keep the static site and current modules. Lazy-load future modes, tools and optional WASM. Continue serving the coastal game during migrations. |

## Architecture decisions

1. Keep JavaScript, Vite, Three.js and the flat source tree. The current renderer and art rely on GLSL, so changing renderer or adding a UI framework would add work without advancing the first drive. A future WebGPU path must pass the same visual tests as WebGL 2.
2. Keep the simulation independent of the DOM, Three.js and wall-clock APIs. The route provides distance, heading, curvature, grade and lateral displacement. A vehicle consumes steering and pedals, returns signed travel and keeps wheel and body telemetry. Race rules own gates and the clock. The renderer samples previous and current poses without changing physics.
3. Use a road-relative model for the constrained coast. A separate road graph, contact queries and a world-space chassis will be needed at junctions and off-road. Evaluate Rapier at that boundary. Do not add rigid bodies to every roadside visual.
4. Keep time-critical game state in memory. Store small control preferences locally behind validation. Later versioned IndexedDB stores will hold telemetry, saves and ghost tracks. No server is needed for local driving.
5. Use one render loop. Camera, sound, control feedback and HUD consume simulation state. Input loss clears held actions and suspends the race. Controls may expose only working functions.

## Delivery order and evidence required

| Phase | Playable change | Exit check |
| --- | --- | --- |
| 0 | Audit, baseline, asset and rendering decisions | Reproduce production tests and record reference performance |
| 1 | Fixed-step coastal driving, traction, gears, rail response, suspension, chase, desktop and landscape touch | Complete the race, reverse over a gate, verify frame independence, pause, restart, measure again |
| 2 | Terrain conversion, compressed meshes and textures, streaming | Round-trip a real asset. Compare bytes, decode cost, section seams and peak memory |
| 3 | Tiered materials, water, light and post effects | Validate each row of the [graphics matrix](RENDERING.md) in motion and at fallback quality |
| 4 | Time, weather, accumulation and grip | Compare braking on dry, wet and icy surfaces, including drying |
| 5 | Connected coastal junctions, then Sakura Valley, Neon City, Alpine Summit, Desert Horizon, Emerald Countryside and Apex Circuit | Drive routes both ways without teleporting. Test deterministic unloading and re-entry |
| 6 | Vehicle, vegetation, driver and particle animation | Compare effects under load, verify depth and release resources |
| 7 | Lane graph, signals, nearby traffic and pedestrians | Exercise following, emergency braking, crossings and spatial queries |
| 8 | Free roam, timed, drift, traffic, school, ghost, endurance, cinematic and custom modes, vehicle families, garage, cockpit and audio | Each mode has a start, rules and a usable exit. Test save migration, tuning and playback |
| 9 | Responsive menus, replay, photo, accessible controls and settings | Verify every visible action on touch, keyboard and controller |
| 10 | Offline PWA, compatibility and static release | Install, reload offline, recover graphics context, profile thermal and memory behaviour on hardware |

Run the automated suite, update limitations and record the same benchmark before advancing. See [validation](VALIDATION.md) and [assets and dependencies](ASSETS.md).

## Open-world extension

The [Simulation mode](SIMULATION.md) adds world-space driving, free exploration, streaming, a local map and roadside assistance in response to the expanded gameplay request. It runs alongside the road-relative Checkpoint Rush implementation. This advances selected gameplay and streaming work from the roadmap while asset conversion, weather, NPCs and release testing remain separate milestones.
