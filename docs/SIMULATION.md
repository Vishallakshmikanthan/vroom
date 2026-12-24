# Open world

Simulation and Checkpoint Rush share the WebGL renderer, input and 120 Hz driving solver. Their scenes are created on demand. Checkpoint Rush keeps the original car, coastal night setting and countdown.

## World

The main roads have individual bends and nominal 896 m spacing. Seeded districts add cross-city blocks, ring roads, cut-throughs, dirt routes, mountain lookouts and lakes. The atlas, ground shader, vehicle and recovery use the same spatial queries. The 7 × 7 active neighbourhood consists of 128 m tiles. Far tiles are built incrementally and instance buffers are released as they leave the neighbourhood. The alpine skyline is a panorama. Hills, roads and towns are physical. Districts, names and building parts recur. Coordinates have practical floating-point limits even though there is no authored world edge.

Traffic uses a local 30 Hz simulation with car following, opposing lanes and intersection yielding on the main roads. People walk on roadside paths near settlements. They turn away from the player. A parked car remains in place when its driver gets out. Walking uses steering and forward/backward movement. Buildings have exterior collisions only. The population is regenerated locally as you travel.

## Driving

The garage has 15 street vehicles, 15 utility vehicles, 3 motorcycles, 3 watercraft and 8 aircraft. Variants share chassis, materials and parts. Body sections, wheels, cockpit glass, light clusters, propulsion details and accessories are built in Three.js. Traffic draws batches of the same panel designs. Aircraft and watercraft use assisted controls. Watercraft stay on the lake they launch into. The open-wheel racer, buggy, hot rod, tractor and tank have dedicated chassis. The tank can pivot in place and its turret follows the last cannon shot during recoil.

On land, the renderer and handling model share wheelbase and wheel size data. Mass, front torque bias, suspension travel, centre of gravity, aerodynamic load, surface and wetness affect handling. A crest can lift the chassis off the ground. Gravity and carried momentum determine the landing, followed by damped compression. Contact uses a capsule sampled along the wheelbase. Glancing impacts preserve tangential velocity, and vehicle impacts transfer momentum. Severe impacts deform panels and can cause a one-shot blast. These are arcade approximations. The game does not simulate individual structural joints, internal engine components or a complete soft body.

## Police response

Pursuits run at the same fixed timestep as driving. Units periodically check the sight line against terrain and nearby features. They steer toward a predicted intercept or their last sighting, testing alternate approaches around obstacles. Local steering can leave a patrol stuck behind buildings. Police use oriented footprints and exchange momentum with the player. Ordinary traffic continues to follow its lanes independently.

The five wanted levels control the unit cap, reinforcement delay, search duration and pursuit speed. Armored units can respond from level three. Air support joins from level four or immediately for aircraft and watercraft. Pursuits and cooldowns are session state. A bust ends the current job, repairs and refuels the vehicle and moves the player back to Cedar Vale. Watercraft, aircraft and players on foot return in the coupe.

Weapons resolve hits immediately and show brief tracers. The targeting model considers cover, range and direction, prioritising police over traffic. It excludes pedestrians. The EMP disables steering, detection and weapons temporarily. Checkpoint Rush has no pursuit system.

## Activities and recovery

Open Garage for downtown, the stunt park, two delivery jobs, an air rally and a slalom. Saved records include completed jobs, best times and longest jump. Active events and cruise state are transient. Opening Services pauses play. Its map scales from 840 m to 7.2 km. A pin shows a direct bearing. Cruise follows the main road and does not navigate to a pin.

A flatbed reverses toward the car, winches it onto the bed, drives to the road or garage and unloads. A bounded route search prefers clear ground. If it cannot route through dense obstacles, the animation uses a direct path and can clip through scenery. The load is attached for the cinematic. Oversized vehicles can overhang the bed. Recovery from air, water or walking returns the driver to a coupe. A second tow request skips the animation. Fuel delivery and repairs remain instant.

## Saves

Guest drives save locally. Google account support is optional and requires [project configuration](GOOGLE.md). Position, heading, selected model, clock, weather preference, fuel, damage, distance and records are saved. Reloading starts at rest. A walk saves the parked car. Recovery never adds mileage. Storage restrictions can limit saving to the current session.
