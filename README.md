# Vroom

A 3D arcade time trial on **Midnight Coast**, a 3.92 km two-lane cliff road. A WebGL 2 browser is required. The game runs locally with no backend.

![Vroom's chase camera overlooking the bay](docs/midnight-coast.jpg)

## Play

Hold the accelerator to start the 45-second countdown. Each of the six cyan gates adds 10 seconds. Reach the gold finish gate before time runs out. The finish screen shows your remaining time.

| Action | Keyboard | Touch |
| --- | --- | --- |
| Accelerate | W or ↑ | Up pedal |
| Brake | S or ↓ | Down pedal |
| Steer | A / D or ← / → | Left and right buttons |
| Pause or resume | Esc or P | Pause button or Resume |

Follow the chevrons and watch the route preview before tight bends. Ease off the accelerator before a hairpin and steer into the turn. Scraping the guardrail costs speed. The pause menu includes sound and restart controls.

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

## Implementation

Three.js renders a custom coupe, a sectioned road mesh, moving lights and a shader-based coastal panorama. The city windows and trees are drawn procedurally. The sky and slate textures were generated with ImageGen and the engine loop with Sound. Fonts are bundled locally through Fontsource.

The simulation in `src/race.js` uses distance along the road and lateral offset, with steering inertia, curve-dependent slip and guardrail impacts. It resolves gate and finish times within physics steps independently of the rendering frame rate.
