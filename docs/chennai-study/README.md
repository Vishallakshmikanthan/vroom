# Chennai · street and landmark study

[Open the interactive comparison](index.html) in a browser from this directory. Pick any of 11 locations, switch between clear and rainy weather and drag across the same camera view. The PNG links show the original player captures.

## What changed, in priority order

1. **Road edges and junctions.** The binary map contains 519,042 road segments. The 5.4 m local-road class alone accounts for 331,330. Most lacked the treatment reserved for wider streets. Gentle bends now share mitres, hard junctions retain the mapped fan, lane marks carry their dash phase across short segments and paint stops at intersections. Crossings, stop lines, parking aprons, narrow shoulders, sloped edges, tiled footways, raised kerbs and drain grates use the existing tile mesh. Mapped carriageways, routing widths and deck heights stay intact. Spare space beside a road is estimated from class and width. These are visual margins, not surveyed kerb locations.
2. **Surface response and weather.** The shared URP shader uses colour-channel material IDs. Chennai asphalt had a nearly uniform wet film and a single repeating texture. It now blends rotated, metre-scaled albedo and tangent-normal samples, with procedural roughness, wheel paths, repaired patches, chipped paint, dust and water pooling towards edges. A GGX direct-light term and the existing time-sliced probe give different responses on concrete, rough asphalt and puddles. Local contacts include parked cars. The same cloud and wetness state affects car paint, leaves, walls, sand, rain haze and reflections. Highlights roll off above a linear threshold. Mipmapped textures, anisotropic filtering, FXAA, cascaded shadows and the existing 128 px reflection probe are retained. Facade edges and fine sand patterns filter with distance. No new post-processing pass.
3. **Street life and landmarks.** The existing satellite footprints, mapped shops, Tamil and English signs, transit and named landmarks are retained. Street-facing galleries and parapets break up straight walls. Paint families vary window proportions, mullions, recesses and weathering. Deterministic roadside sites place trees, lamps, planting and seats, screening nearby walls, signs, roads and water. The five landmark approaches get separate edge treatments. Sand uses a small lookup generated from the coast polyline for wet swash, plus low beach grass at Schmidt. The bundled alternate head, shared outfit variants, varied proportions, path directions and crowd limits reduce repeated pedestrians. Parking remains driveable and now varies by location.
4. **Frame pacing.** The old collision mesh copied every visual vertex. The new one indexes only vertices used by solid triangles and is attached before the visual mesh. Decorative surfaces stay out of physics. Render meshes release their CPU copies. Furniture and galleries share a batch per nearby tile, created at most once per frame within 310 m, hidden beyond 390 m and reused when returning. Travel loads the destination immediately. Continuous movement takes one new tile per frame to limit stalls.

## Matched views

| Location | Before | After |
| --- | --- | --- |
| Pallavaram · clear | ![Original shoulders](before/Pallavaram-clear.png) | ![Parking apron, kerbs and planting](after/Pallavaram-clear.png) |
| Pallavaram · rain | ![Original wet road](before/Pallavaram-rain.png) | ![Puddles and matte shoulders](after/Pallavaram-rain.png) |
| GOCHS Colony · clear | ![Original street](before/GOCHS-clear.png) | ![Shaded walkway](after/GOCHS-clear.png) |
| MGR Chennai Central · rain | ![Original railway station approach](before/Central-rain.png) | ![Revised approach](after/Central-rain.png) |
| Karl Schmidt Memorial · clear | ![Original crowd and sand](before/Schmidt-clear.png) | ![Revised beach and pedestrians](after/Schmidt-clear.png) |

## Measurements

| Fixed cameras | Before | After |
| --- | ---: | ---: |
| Wall median / p95 | 8.91 / 12.00 ms | 9.26 / 13.47 ms |
| Clear median / p95 | 8.84 / 12.55 ms | 9.43 / 13.30 ms |
| Rain median / p95 | 8.99 / 11.73 ms | 9.01 / 13.74 ms |
| Main CPU median | 8.83 ms | 9.20 ms |
| 3D-engine busy time estimate | 1.46 ms | 1.60 ms |
| Draw calls median / p95 | 732 / 1,526 | 750 / 1,549 |
| Triangles median | 3,044,722 | 3,275,666 |
| Peak sampled Unity used memory | 1,848 MiB | 1,815 MiB |

| Moving routes | Before | After |
| --- | ---: | ---: |
| Pallavaram clear median / p95 | 8.55 / 14.00 ms | 8.79 / 14.89 ms |
| Besant Nagar rain median / p95 | 9.11 / 15.83 ms | 9.59 / 16.68 ms |
| Combined median / p95 | 8.95 / 15.50 ms | 9.24 / 15.53 ms |
| Combined p99 / maximum | 16.51 / 105.28 ms | 18.96 / 33.34 ms |
| Longest synchronous Stream call | 88.58 ms | 18.84 ms |
| Frames over 16.67 ms | 20 / 2,400 | 78 / 2,400 |

**Reading the trade-off.** The largest stalls fell substantially, while added geometry and shading increased normal frame cost. The updated run missed the 60 Hz budget on 16 frames in Pallavaram and 62 in Besant Nagar. The biggest remaining targets are dense shopfronts, shadow submissions and synchronous mesh construction. The smaller sampled memory peak is consistent with less collision duplication, though a single run cannot isolate that effect.

The comparable runs used a Unity 6000.3.29f1 development player with D3D12 on the same Core Ultra 7 255HX, GeForce RTX 5070 Laptop GPU and 32,189 MiB of system memory. The baseline includes the local street-directory work. An initial baseline with another game session active gave 10.60 ms median and 14.34 ms p95. The tables use a repeat of that baseline binary and the final version with the other session absent. Thermal and background conditions can vary.

Each of 22 fixed views uses a 1280 × 720 offscreen render target, 28 warm-up frames, one PNG readback, 12 settling frames and 64 uncapped samples with transit updates. This gives 1,408 measured frames per build. Wall time includes the Unity player loop and waiting. Main-thread timing comes from FrameTimingManager. Counters cover the frame, including additional passes. Memory is peak Unity used memory within sampling windows, excluding startup and travel peaks. Unity returned zeros for GPU, render thread and process working set in this mode. Those columns are unavailable. The GPU estimate is Windows PDH 3D-engine running time for the player PID between the screenshot marker and CSV flush, divided by 76 renders, then median across views. Polling and queued work introduce error. It measures engine busy time, not end-to-end GPU frame latency or VRAM.

The movement test follows the first 480 m of two routes towards Central, from Pallavaram in clear weather and Besant Nagar in rain. Each route samples 1,200 frames at 0.4 m intervals, advancing traffic by 20 ms per step. It exercises streaming, camera, traffic and rendering with a scripted car position. Driving physics and collisions are checked separately. Percentiles use the sorted sample at zero-based index floor(N × percentile). Results describe this machine and workload. They do not guarantee a particular display frame rate.

[Baseline frames](before/frames.csv) · [Updated frames](after/frames.csv) · [Baseline GPU](before/gpu.csv) · [Updated GPU](after/gpu.csv) · [Baseline routes](before/trace.csv) · [Updated routes](after/trace.csv)

## Reproduce

Use **Vroom → Build Chennai profiling player** from the Unity project. Run from the repository root in PowerShell, choosing fresh output folders. The Python helper uses only the Windows performance counters and standard library. For screenshots and Unity counters alone, run the player with `-chennaiStudy` instead of the Python helper.

```powershell
$exe = (Resolve-Path VroomUnity/Builds/Study/Chennai.exe).Path
python tools/chennai/profile_city.py $exe .local/city-study
& $exe -batchmode -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -chennaiTrace "$PWD/.local/city-route" -logFile "$PWD/.local/city-route.log"
python tools/chennai/check_streets.py
python tools/chennai/check_destinations.py
```

[Study cameras and route sampling](../../VroomUnity/Assets/Chennai/ChennaiStudy.cs) · [Windows GPU sampling](../../tools/chennai/profile_city.py)

## Verification and limits

The Windows release built successfully and all five automated runs exited with code 0 and completed without a failed assertion or logged exception. Re-run each with `-batchmode -screen-width 1280 -screen-height 720 -screen-fullscreen 0`, the flag below and a separate output folder. The tour used D3D11. The other runs used D3D12.

| Run | Verified |
| --- | --- |
| `-chennaiTest` | 11 tour stops, 104 active traffic vehicles, 7.50 m drive, walk and re-entry, another parked vehicle, passenger fare, traffic and pedestrian impacts, grade separation, 7.28 m on Kathipara deck, map clicks, routing and recalculation, rail movement, a bus and direction signs |
| `-chennaiWeather` | Dry startup, automatic onset, clearing and drying, manual override, pauses, rain field and wetness persistence. The capped release sampled 11.11 ms median in both dry and rainy Tambaram over 90 frames each |
| `-chennaiLighting` | Manual evening, continuous cycle, midnight, map and room pause, dawn and reset. Captured four times at each of five stops |
| `-chennaiPlaces` | Matched all 20 expected venue capture IDs, routes, street views, dining, cinema and arcade interiors and map selection |
| `-chennaiStreets` | Station stops and departures, interiors and stairs, ground and bridge water samples, sinking and recovery, signs and street views |

The development study also drove 3 m in Pallavaram, exited, walked, flew, returned to the car and registered seven static wall ray hits. The offline street and destination validators passed for 187,574 joins, 30,833 water blocks, 13,842 connected pins, 8,152 assigned walls and 156 atlas rectangles. This checks connectivity, not exact doorstep accuracy. The existing destination data still has a maximum pin-to-road gap of about 1.09 km.

The tour's headless screen-buffer screenshots were black. Its assertions exercised map logic, but HUD appearance and physical keyboard input were not visually verified. The comparison uses explicit camera renders, which were checked separately. There was no long-duration soak, full-map collision sweep or low-spec hardware test.

| Central at sunset | Rain at night in Pondy Bazaar |
| --- | --- |
| ![Central in late sunlight](after/Central-sunset.png) | ![Wet street and headlight reflections](after/Bazaar-night-rain.png) |

The surrounding scenery is procedural. Shop identities and entrance data come from the existing project. Dense neighbourhoods can still show repeated modules, closely spaced props or truncated pavements near short junctions. The additional kerbs, planters, lamps and seats are visual only. Pedestrians share a rig. Lighting still uses a single local probe, approximated contact shading and the existing sky. Thin reflections can lag a changing view. Shore wetness uses an east-facing coastal profile and can simplify inlets. No external assets or dependencies were added.
