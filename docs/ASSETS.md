# Asset preparation and integration decisions

For the Windows game, see the [Unity art and terrain guide](../VroomUnity/README.md#scene-sources). The notes below cover the browser edition.

The npm lockfile pins the reproducible installation. Run `npm ci` and `npm ls --depth=0` to verify it. The initial runtime uses Three.js 0.188.0 and Fontsource 5.3.1 with Barlow, Barlow Condensed and Orbitron. See [bundled notices](../public/notices/). Tooling uses Vite 8.4.6, Playwright Core 1.66.1 and Prettier 3.10.3.

## Compatibility review

These are upstream references checked during Phase 0. Release tags identify candidates for evaluation. **None of these projects is a shipped dependency in the coastal build.** Review the specific release, transitive dependencies and asset licences before adding a pinned artifact.

| Project and upstream terms | Role | Decision and test |
| --- | --- | --- |
| [Terrain3D](https://github.com/TokisanGames/Terrain3D) v1.1.0-stable, MIT | Offline Godot authoring | Export elevation and material masks. Validate height scale and seams without bundling Godot. |
| [Effekseer](https://github.com/effekseer/Effekseer) 1808 and [EffekseerForWeb](https://github.com/effekseer/EffekseerForWeb), MIT with separate tool and backend notices | Optional runtime | The web repo did not report a matching standalone release. Verify a published compatible web build, shared WebGL state, depth, alpha order, memory after unload and frame costs before adoption. Keep bounded Three.js particles as the fallback. |
| [Wicked Engine](https://github.com/turanszkij/WickedEngine) v0.72.156, MIT | Engineering reference | Compare ocean, atmosphere and light-budget approaches. Keep a single Three.js renderer. |
| [Recast and Detour](https://github.com/recastnavigation/recastnavigation) v1.6.0, Zlib and [recast-navigation-js](https://github.com/isaac-mason/recast-navigation-js) 0.44.0, MIT | Optional worker or offline | Bake walkable tiles for pedestrians and parking. Check WASM size, tile disposal and path continuity. Use lane edges for cars. |
| [Ozz Animation](https://github.com/guillaumeblanc/ozz-animation/blob/master/LICENSE.md) 0.17.0, MIT | Evaluation only | Benchmark AnimationMixer on real skeletons before considering a WASM bridge. Include pose transfer and memory in the comparison. |
| [Meshoptimizer](https://github.com/zeux/meshoptimizer) v1.3, MIT | Planned offline and decoder | Use gltfpack on authored GLBs, verify quantization and LOD tolerances, load with MeshoptDecoder and record attribution. The Sunset kit uses uncompressed glTF with a procedural fallback. |

## Inventory and Phase 2 plan

- The sky and cliff imagery are original ImageGen assets. The Sound engine loop, three WebP and MP3 media files in total, account for 870,062 bytes. The vehicle, windows, trees, signs and route are generated. Keep original sources out of runtime bundles.
- Acquire or create original modular buildings, biome surfaces, terrain masks, vegetation, nine unbranded vehicle classes with interiors, driver and pedestrian rigs, and separate terrain, weather, shift and impact recordings. Record author, licence, source and conversion settings for each. Exclude third-party game assets and unlicensed audio.
- Export tiled, linear, 16-bit height samples with world origin, metres per sample, elevation min/max, orientation and one overlapping edge. Convert to indexed, decimated grids with shared edge vertices, collision samples and bounding volumes. Compare neighbouring borders and known elevation probes.
- Author meshes in metres. Keep wheel, steering and suspension pivots and named attachment points. Export GLB, generate LODs, compare rendered silhouettes and fit against wheel contacts, then compress. Start with one actual vehicle and one cliff tile.
- Use sRGB for base colour and emissive textures. Keep normals, roughness, AO and metalness linear. Generate mipmaps, benchmark KTX2/Basis and retain a WebP fallback until device validation passes.
- Measure compressed transfer, decode time, GPU allocation and frame stalls for cold entry and repeat visits. Stream by section and travel direction with reference-counted shared materials. Ship a decoder only when a loaded asset uses it.

## Simulation additions

The alpine scene adds an original 215,280-byte ImageGen panorama in WebP. The terrain shader, procedural window and facade atlases, conifers, housing, towers and garages are generated in the browser. No new runtime dependency was introduced.

## Open-world fleet update

The optional cloud module adds the Firebase web SDK. See [Google setup](GOOGLE.md) for the required public web config and deployment steps.

REA inventoried the supplied Android package locally. A separate read of its packaged language table identified reference vehicle categories. The inventory did not establish the game's runtime equations, handling values or service behaviour. Vroom uses its own JavaScript simulation, models, procedural surfaces, world and interface. The package, inventory and local development captures are excluded from the build and repository. The repository previews are screenshots of Vroom.

## Sunset Sprint

The [Blender scene](../art/Vroom.blend) was built through Blender MCP in Blender 5.2.3 with the [model generator](../art/motors.py). The supplied trailer guided the vehicle silhouettes, starting grid, camera and lighting. The meshes are original. The game does not load the trailer or Android package.

The single [binary glTF](../public/models/sunset.glb) is 597,620 bytes. Blender exports metres with Y up and the vehicles facing negative Z in Three.js. The game uses these named nodes.

| Nodes | Purpose |
| --- | --- |
| ApexGT, Interceptor | Player and police bodies with separate materials for paint, smoked glass, tail lights and strobes |
| FrontL, FrontR, RearL, RearR | GT wheel pivots, ordered by side for suspension |
| UnitFrontL, UnitFrontR, UnitRearL, UnitRearR | Patrol pivots, positioned relative to Interceptor |
| Spire, Terrace | Tower frames, roof equipment and parapets over the game's window textures |
| Barrier, LampPost, Palm | Street modules batched per terrain tile |

Run the script from the project root in a fresh Blender session with `blender --factory-startup --python art/motors.py`. Regeneration replaces the Blender file and runtime export. Save any hand edits separately. The generator exports the active scene before adding the presentation floor and studio camera. For manual exports select only the 15 model nodes above, preserve names, material slots and wheel transforms, then export the selection as GLB. The runtime loads the result in `src/sunset.js` and falls back to procedural vehicles if the file cannot load.

![Patrol sedan on the Pine City approach](patrol-sedan.jpg)
