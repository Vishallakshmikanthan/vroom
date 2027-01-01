# Chennai driving and street study

The Windows player from this pass is in `VroomUnity/Builds/ChennaiCoast/Chennai.exe`. Keep its data and runtime folders beside it. The local comparison viewer at `.local/coast/index.html` includes 53 pairs and links to the captures and CSVs. The player and study data live in ignored local directories.

| Lighthouse approach before the driving pass | Same camera after the driving pass |
| --- | --- |
| ![Baseline view](driving/before.png) | ![Updated view](driving/after.png) |

## Controls

| Action | Control |
| --- | --- |
| Drive, steer, reverse | WASD, arrow keys or lower side controls |
| Brake | Space or the Brake button |
| Leave a stopped car or enter an owned one | F or the door control |
| Switch to another available sedan | Hold F or the door control beside it for 1.4 seconds |
| Sound the horn | Hold B or the horn control |
| Change headlamps | V or the lamp button. Left Shift + V resumes automatic mode |
| Map, tour, fly, hide HUD | M, T, C, H |
| Weather, daylight preset, clock | J, L, K |
| Recover a flooded car | R |

Walking keeps the existing mouse look and cursor lock. Use F to enter on desktop. The dashboard has touch targets for driving and interacting. The speed-based gear indicator displays neutral, reverse or one of six forward bands. There is no simulated gearbox.

## Scope and implementation

The baseline included the local changes to city tiles, street margins, junctions, storefronts, destinations, weather, reflections, traffic, water, driving and walking. The comparison uses the prior ChennaiCity Windows player for gameplay views and a pre-edit development build for profiles. The Unity scene, compiled map, artwork and earlier player are intact. The six supplied frames informed the treatment. The full requested video was not available for verification. No files were extracted from the reference game or trailer.

- The shared street generators now carry lane paint through bends using the pavement geometry. Shader detail adds aggregate occlusion, worn repairs, plaster relief, varied light behind window frames, and light pools tied to nearby lamp positions. Street furniture, planting and terrace shade structures reuse the streamed tile batches. The placement pass screens the actual road ribbons as well as named streets. Existing shop names, landmark models, drains and crossings remain in place.
- The 320 m heading-up disk uses streamed street and flyover segments. The same right and forward vectors project route coordinates, traffic, landmarks, the parked player car and north. The arrow uses view yaw on foot and body yaw while driving, independent of reverse or camera orbit. The full map keeps its original north-up interaction.
- The original GT, saloon, hatchback, compact, estate, taxi and SUV keep their roles. Trim, projectors, grilles, alloys, mouldings and wipers are applied by vehicle type. The player rigs keep their steerable wheels. Paint and glazing normals blend across gentle curves. Cabin shapes behind tinted glass are a view-dependent shader approximation. The lights use analytic spill, a central obstruction ray and existing reflections. This is not a fully shadowed pair of spotlights.
- The existing kinematic movement and mass-based traffic contacts now use speed-sensitive turn limits, wet slip, damped pitch and roll, and a swept capsule against static objects. Sparks, short impact sounds and up to 12 movable cones give bounded feedback. Damage remains limited to existing gameplay penalties and flooding. No persistent body damage or smoke simulation was added.
- Water uses two moving ripple scales, reflected sky, probe colour, sun glints, near-shore foam and wheel spray. Existing depth, drag, trapped air, sinking and recovery remain in effect. No boat physics or fluid solver was added. The two-tone horn and impact sound are synthesized locally.
- The default tier uses a 256 px time-sliced probe, 120 m facade detail, eight nearby lamp positions and a 144-particle limit. Launch with `-chennaiLite` for a 128 px probe, 78 m facade detail, shorter shadows, four lamps, 48 particles and fewer decorative meshes. The road network and traffic pool stay the same. The radar reuses one RGBA texture and a CPU buffer, about 400 KiB each. There is no new downloaded texture pack.

## Windows measurements

Unity 6000.3.29f1, Direct3D 12, GeForce RTX 5070 Laptop GPU, Core Ultra 7 255HX, 32 GB RAM. The uncapped development player rendered 11 locations in clear weather and rain at 1280 × 720. Each run recorded 1,408 frames after settling. The HUD was hidden. These single runs include variance and should not be converted to interactive FPS.

| Measure | Before | Standard | Lite |
| --- | ---: | ---: | ---: |
| Median frame, ms | 4.96 | 4.72 | 4.75 |
| 95th percentile frame, ms | 6.92 | 7.48 | 6.49 |
| Median main CPU thread, ms | 4.90 | 4.68 | 4.64 |
| Mean GPU 3D engine busy time, ms per frame | 1.39 | 1.44 | 1.26 |
| Peak sampled Unity memory, MiB | 1,829 | 1,907 | 1,821 |
| Median draw calls | 750 | 758 | 535 |
| Median triangles, millions | 3.28 | 3.76 | 2.97 |

Unity's GPU timing and process working-set fields returned zero. The GPU estimate uses per-process Windows 3D engine counters over 12 settle frames and 64 samples per view. The memory figures cover Unity allocations. VRAM usage and whole-process peak memory were not measured. Standard costs about 78 MiB more and adds 14.7% to the median triangle count. Lite had the lowest GPU time and 95th percentile in this run.

The separate before at `.local/coast/reference/trace.csv` and after at `.local/coast/verified/trace.csv` streaming runs followed two scripted 480 m traces from Pallavaram and Besant Nagar, 2,400 frames per build. Median wall time went from 4.37 to 4.46 ms, p95 stayed at 7.55 ms and maximum wall time went from 16.49 to 16.13 ms. The largest measured Stream call rose from 8.42 to 8.50 ms. The radar alone averaged 0.47 ms per paint over 90 rotating passes on a long route in the release player.

## Road geometry

The current player adds 32 cm on either side of drivable roads and flyovers. The fixed arch feet on Napier Bridge retain their original clearance. Paths and tracks keep their mapped widths. Roads use the adjoining map tiles to fit tangent arcs, continue paint around corners and drop kerbs across intersecting streets. Where a bend is too tight for an arc, a round asphalt fan joins the two approaches. The navigation graph still uses the mapped intersections.

Run the Windows player with `-chennaiRoadMesh` alone to rebuild the road geometry one tile at a time and check triangle winding and shared smooth joins. The log ends with `ROAD MESH COMPLETE` and counts for both checks. A mismatch over 7 mm or a reversed asphalt face causes a nonzero exit code. This check does not test individual building projections or every vehicle path.

## Validation

Run the Windows player with one of the following switches followed by a fresh absolute output directory. Use a 1280 × 720 window and keep the player focused for HUD and input tests. The existing checks log failures, so inspect the log as well as the process exit code.

| Switch | Coverage |
| --- | --- |
| `-chennaiTest` | Tour, walking, entry, sedan swap, routing, recalculation, map pin, spawn, traffic, grade separation, rail, buses, signs and fares |
| `-chennaiRoadTest` | Heading wrap, walking, reverse, spawn, rerouting, virtual touch, horn PCM and playback state, headlight switches, traffic, barrier, cone, spray |
| `-chennaiStreets` | Stations, interiors, depth, drag, sinking, recovery, road signs and fleet views |
| `-chennaiLighting`, `-chennaiWeather`, `-chennaiPlaces` | Clock and presets, automatic rain and drying, search, venue routing and visits |
| `-chennaiTrace` | Scripted streaming frame times |

All six release suites completed without check failures in the selected runs. One concurrent background run missed the virtual two-finger input. Focused standalone runs passed on both tiers. Real touch hardware, mobile builds, subjective horn loudness, and exhaustive road-by-road clearance remain unverified. A few views still have sparse or repetitive buildings and vegetation. Cosmetic tiles fade or switch detail by distance. The shader approximates local contact and reflections without ray tracing.

The focused road log at `.local/coast/soloRoadTest/game.log` records 1.5, 15 and 39 m/s approaches to a stationary traffic vehicle. The fastest impact left the player at 18.06 m/s, the traffic vehicle at 23 m/s and its initial yaw rate at 57.31 degrees per second. A 46 m/s approach to a 10 cm test barrier stopped forward travel after 1.68 m and produced a 6.05 m/s rebound and 46 sparks. These are controlled cases. High-speed oblique contacts, rotating while already touching a wall and dense multi-car pileups still warrant playtesting.

To collect the fixed views, build **Vroom → Build Chennai profiling player** and run `python tools/chennai/profile_city.py VroomUnity/Builds/Study/Chennai.exe output-folder`. Append `--lite` to test the lower tier. The local comparison can be regenerated with `python tools/chennai/compare_drive.py .local/coast` while the paired captures are present.

## Chennai Airport

The departure road follows the mapped deck. The terminal footprints now end at the front walls, with the projecting canopy modelled separately. Run `python tools/chennai/terminal_clearance.py` to check the packaged outlines and bridge margins at T1, T2 and T4. The [showroom review](Chennai-showrooms.md) also drives across the T2 approaches and tests the centre and both edges of nearby elevated spans against the airport colliders.
