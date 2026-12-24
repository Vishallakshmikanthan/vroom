# Validation and performance

## Phase 0 reference

At aa089a0 all 5 Node tests passed. The production browser test completed six gates with 31.31 s left, timed out on another run, handled touch input, paused and restarted without a browser error. That test uses synthetic time and is separate from the performance run.

Run `npm run benchmark` for a production preview with installed Chrome. Each viewport gets a fresh page at DPR 1, a one-second settling period and six seconds holding W. First draw measures navigation to the first WebGL drawElements submission. The frame interval is the p95 of animation frame timestamps. The heap sample excludes GPU memory. Results vary with load and shader caches.

| Build | Viewport | First draw | FPS | p95 frame | JS heap |
| --- | --- | ---: | ---: | ---: | ---: |
| Baseline | 1280 × 720 | 1410 ms | 144.9 | 12 ms | 34 MiB |
| Baseline | 844 × 390 touch | 986 ms | 164.9 | 6 ms | 38 MiB |

Both tests ran in headless Chrome with ANGLE Direct3D 11 on Intel Graphics in a Core Ultra 7 255HX laptop. The touch viewport simulates input and layout only. Neither row measures mobile silicon or thermal stability.

## Proposed budgets

| Tier | Frame target | p95 budget | Internal pixels | Active geometry | GPU assets |
| --- | ---: | ---: | ---: | ---: | ---: |
| Entry phone | 30 FPS | 33.3 ms | 0.5 MP | 100k triangles | 96 MiB |
| Midrange phone or tablet | 30–60 FPS | 33.3 ms | 1.0 MP | 200k | 160 MiB |
| Desktop high | 60 FPS | 16.7 ms | 2.45 MP | 500k | 384 MiB |
| Ultra | 60+ FPS | 16.7 ms | 4.1 MP | 1M | 768 MiB |

These are acceptance targets. Aim for under 2 s to first draw locally, no section crossing over 50 ms, under 2 MiB compressed initial transfer and no sustained heap growth after warm-up. Render quality should drop only after sustained misses, then recover more slowly. Measure frame distributions and resource counts before certifying a tier.

## Regression strategy

1. Run `npm ci`, `npm test`, `npm run test:browser` and `npm run benchmark`. Test route rules with a deterministic clock. Use real wall time for profiling.
2. On desktop verify physical keyboard and gamepad, focus changes, manual and automatic gears, countdown, rail contact, slow frames, all six gates and both result screens.
3. On Android Chrome, iPhone Safari and a tablet, test cutouts, portrait rotation and returning to landscape, fullscreen denial, multiple simultaneous touches, interrupted pointers, audio unlock and background resume.
4. Compare 30, 60 and 120 Hz input traces, brake distance, controlled slides and reverse. Inspect lamp, gate and rail clearance at maximum steering and check for camera clipping.
5. Profile ten restarts and 20 minutes of driving on actual devices. Capture GPU type, pixel ratio, p95, worst stall, heap, draw counts and heat. Repeat on low battery. Record unsupported features and device-specific limits before release.

## Phase 1 results

16 tests passed. Chrome finished the scripted run with 21.77 s left. The browser checks covered pause, timeout, reverse controls, recovery, both touch orientations, manual shifting, saved options and focus loss. Tilt orientation and permission were simulated. A denied gamepad API still allowed keyboard driving.

| Build | Viewport | First draw | FPS | p95 frame | JS heap |
| --- | --- | ---: | ---: | ---: | ---: |
| Phase 1 | 1280 × 720 | 869 ms | 164.5 | 6 ms | 44 MiB |
| Phase 1 | 844 × 390 touch | 600 ms | 165 | 6 ms | 38 MiB |

The same machine varied from 53.4 to 159.5 FPS at 720p across two preceding runs before the final HUD and overdraw changes. Short samples cannot establish a sustained improvement. The JS bundle is 609.62 kB minified and triggered the Vite size advisory. Android, iOS, physical controller, orientation prompts and long-duration memory testing remain open.

## Simulation extension

The current benchmark follows the first road under cruise control for 15 seconds to include terrain changes. It starts from a fresh save in each viewport. This is a different workload from the six-second coastal benchmark. Both runs covered approximately 300 m.

| Viewport | First draw | FPS | p95 frame | Worst frame | JS heap |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | 500 ms | 164.0 | 6 ms | 24 ms | 26 MiB |
| 844 × 390 touch | 257 ms | 164.8 | 6 ms | 12 ms | 24 MiB |

21 Node tests passed. The Chrome production test verified streaming, cruise cancellation, the roadside actions, fast travel, a reloaded trip, switching modes and the full timed race. The minified JS bundle is 638.41 kB and still triggers the 500 kB size advisory. The next profiling pass should measure long drives, GPU allocations after repeated travel and actual mobile devices.

## Open-world fleet update

`npm test` passes 30 tests. The production Chrome suite selects all 44 vehicles, launches all activities, drives a jump, changes weather and time, enters walking mode, tests services, drives the original race and checks for browser errors. Account revision behaviour is tested against a local test double. A build with example Firebase settings compiles the optional web SDK. Live Google sign-in and deployed Firestore rules still require project setup.

After the vehicle detailing pass, one benchmark dropped to 8 FPS at 720p. A separate stationary profile varied between 93 FPS with traffic and 105 FPS without it. Culling traffic behind the camera and reducing trim vertex counts kept the detailed panel contours. These are the results from a subsequent 15-second production cruise on the laptop's Intel GPU. They describe one run. Thermal behaviour, long sessions, city traffic on low-end GPUs and real phones remain unverified.

| Viewport | First draw | FPS | p95 frame | Worst frame | JS heap |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | 660 ms | 84.1 | 24 ms | 73 ms | 41 MiB |
| 844 × 390 touch emulation | 385 ms | 123.9 | 18 ms | 36 ms | 41 MiB |

The core bundle still exceeds Vite's default 500 kB advisory. The Firebase entry is dynamically imported only when configured.
