# Free-drive rendering

Simulation uses instanced scenery, painted and glazed vehicle shaders, per-pixel roughness and normal variation over terrain, headlamps, PCF directional shadows and a moving sky. A space-colonisation algorithm grows branches toward seeded crown points. Petals use a backlight approximation for translucency. Buildings use rules for floors, roof styles, facades, awnings and trim.

A screen-space composite reads scene colour and depth. It integrates low mist and headlamp scattering along six points on a view ray, estimates ambient occlusion and bloom from neighbouring pixels and applies ACES filmic tone mapping. It uses a floating-point colour buffer where available. The lake shader intersects a planar water level, offsets screen samples with a refracted ray and combines them with Fresnel sky reflection and procedural caustics. The lake bed, shoreline and collision depth are generated from the same basin data. Screen-edge distortion and missing offscreen reflections are limitations. Scattering, caustics and bloom are approximations.

## Original Midnight Coast audit and proposed techniques

The original racing build uses one WebGL 2 renderer and custom GLSL. Entries below separate visible approximations from the target techniques. The mobile column describes the intended low-cost path. It is not a claim of device validation.

| Requirement | Current coast | High-quality work to validate | Mobile path |
| --- | --- | --- | --- |
| 1. Space Colonization + Blossoms | Seeded pine cutouts | Grow attractor-based branches in workers, instance crowns, animate petals and wind | Impostors with capped nearby petals |
| 2. Shape Grammar | Procedural window panorama | Seeded lot, facade and roof rules for driveable districts | Bake distant blocks into atlases |
| 3. Instancing + PBR Textures | Merged section meshes and custom paint | Instance repeated props and use calibrated metal, roughness and emissive channels | Fewer material variants and merged distant sections |
| 4. Translucency + Lantern Light | Additive lamp halos | Two-sided lantern transmission and bounded local lighting | Emissive cards and baked light pools |
| 5. Soft Shadows + AO | Analytical car contact darkening | Contact decals under assets and filtered shadow maps | Baked contact decals |
| 6. Refractive Water | Animated shader bay | Depth-aware transmission, absorption and distorted shore geometry | Tint with normal-driven panorama distortion |
| 7. Caustics | No caustic pass | Animate projected light patterns on submerged surfaces | Scrolling masked texture |
| 8. Volumetric Light | Headlight cones on asphalt, spotlights and glow sprites | Integrate scattering along the view ray with occlusion | Short beam meshes or halos |
| 9. Procedural Noise | Animated value noise in ripples, mist and moon detail | Multi-octave terrain, wind and cloud fields | Fewer octaves and baked noise |
| 10. Normal Mapping | Geometric normals and colour grain | Tangent-space asphalt, stone, rubber and cockpit detail | Near surfaces only |
| 11. Roughness Map | Spatial road grain modulates reflected light | Linear roughness modulated by surface wetness | Packed material mask |
| 12. Ambient Occlusion | Road contact approximation only | Baked AO plus optional screen-space pass | Vertex or texture AO |
| 13. Soft Directional Shadows | Unshadowed moon light | Camera-local filtered directional shadow map | Baked shade for static geometry |
| 14. Subsurface Scattering | Absent | Wrapped diffuse and thickness-driven backlight for foliage and snow | Simple two-sided wrapped lighting |
| 15. Planar Reflection | City panorama sampled below shoreline | Clipped mirrored camera with a pooled, rate-limited target | Existing reflected panorama |
| 16. Water Caustics | Reflected ripples only | Depth-faded moving caustics on shallow seabed and river rocks | Shared low-cost pattern from row 7 |
| 17. Fresnel Rim Light | View-dependent rim on paint and glass | Calibrate clear coat and water Fresnel | Existing rim approximation |
| 18. Volumetric Fog | Exponential scene fog and drifting bay mist | Height-dependent scattering at reduced resolution | Analytical height and distance fog |
| 19. Emissive Bloom | Local additive glows and canvas light blur | Selective emissive buffer with downsampled bloom | Existing sprites and baked halos |
| 20. ACES Filmic Tone Mapping | Mixed custom shader output and Three.js colour conversion | Unify linear scene output before ACES, test highlight retention | Single output transform with fixed exposure |

Compare identical camera paths through the first gate, a hairpin and the finish. Confirm the clock, headlights, line contrast, water and reflections stay legible. Verify resource disposal, frame time and alpha depth order before promoting any effect.

## Simulation additions

The separate alpine scene adds GPU-instanced vegetation and buildings, generated facade textures, local directional shadows with PCF filtering and streamed terrain using the same height function as the vehicle. The sky is a golden-hour panorama with a shader sun. These additions address portions of rows 2, 3, 5 and 13. The full high-quality targets above remain open.
