# Simulation and roadside services

The open-world extension keeps the tested coast as a separate mode. Both modes share one renderer, a 120 Hz simulation clock, input, a vehicle drivetrain, wheel-load model, camera options and dashboard. The selected scene is built on first use. Switching back reuses its resources.

## Place and motion

- `valley.js` defines the road coordinates, terrain height and seeded building, forest, boulder and garage locations. Two families of curving roads intersect at roughly half-kilometre intervals. District names and settlement types repeat. A driver can move freely in world X/Z space, including across the terrain between roads. There is no authored edge or finish line. At extremely large distances floating-point precision will eventually degrade.
- `roam.js` integrates velocity and yaw, samples terrain under each wheel and resolves static collisions against footprints. At the speed limit travel per tick is less than half a metre. The tyre friction budget and rolling losses change off-road. The handbrake allows rear slip. Cruise computes a point ahead on the current road, then supplies steering and pedals to the same solver. A selected map destination gives a straight-line bearing, without turn-by-turn pathfinding.
- `landscape.js` owns a 7 × 7 neighbourhood of 128 m tiles. Every tile uses the same surface shader and a grid of terrain samples. The renderer groups props by geometry and material using GPU instancing. Moving to another tile removes old groups and releases their instance buffers and ground geometries. Shared geometry and materials stay resident. The feature-query cache holds at most 144 entries. Tile construction currently runs on the main thread.
- The valley uses a generated alpine panorama, directional shadows, road markings in terrain coordinates and a short-range chase-camera obstruction test. The mountain skyline is scenery. The foreground hills, fields and settlements are physical. The environment repeats variations on one region. Buildings have exterior collision only. There is no on-foot mode or moving civilian traffic.

## Recovery and continuity

The map covers 1.75 km square around the current vehicle. A pin enables travel to a nearby road. Towing projects the current position onto one of the two nearby road centrelines. Neither option adds distance to the odometer. The closest garage can be marked or used for a combined tow and service. Repair and fuel delivery also work on location. Services resolve immediately without an animated dispatch or currency system.

Position, heading, total distance, fuel and damage use a versioned local save under `vroom.valley`. Input, velocity, cruise and live map guidance are transient. Reloading begins at rest. Restricted storage falls back to session-only play.

## Validation

Automated coverage includes off-road steering, 10 km assisted drives in four directions, reproducible terrain, collisions, garage and roadside recovery, travel to a pin, persistence and switching to a full timed race. On hardware, check reversing out of narrow gaps, camera clearance near tree crowns, recovery with empty fuel and service access while holding a phone sideways. Compare frame intervals when crossing tiles and when entering a city.
