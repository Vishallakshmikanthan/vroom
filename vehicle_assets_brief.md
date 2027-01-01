# Vehicle assets: brief for the coding agent

## Goal
Add a wide range of vehicles to a Chennai-set game, reusing existing asset packs.

## Asset packs
The user downloads (and buys, where needed) the packs into `assets/vehicles/<pack_name>/`. Do not assume a file exists until you have checked.

| Pack | Contents | Licence / cost | Link |
|---|---|---|---|
| Low Poly Indian Vehicle Pack (Akverse) | Buses, trucks, tempo, vans, jeep, taxi, cars, scooter, locomotive; one GLB, metric, Y-up | Check licence and download option | https://sketchfab.com/3d-models/low-poly-indian-vehicle-pack-30b9e6e5488340d8af7248f7561c813c |
| Low Poly City Vehicles (Sabbir Hussain) | 44 models and props: autorickshaw, e-rickshaw, truck, motorcycle, scooter, bicycle, bus, ambulance, fire truck and more; FBX/GLB/OBJ; static, no rig | Paid, from $1.99; read its terms | https://munna93s.itch.io/low-poly-city-vehicles |
| Low-poly auto rickshaw (bhagathartworks) | One auto, 8.1k triangles | CC Attribution (credit the author) | https://sketchfab.com/3d-models/autorikshaw-indian-tuk-tuk-5775d012693741008acff9dad410e92d |
| Kenney Car Kit | Cars, trucks, vans | CC0 | https://www.kenney.nl/assets/car-kit |
| Kenney Train Kit | 45+ train models | CC0 | https://www.blendernation.com/2024/08/21/free-download-train-kit/ |
| PolyOne Road Transport | 22 road vehicles | Check licence and price | https://sketchfab.com/3d-models/vehicle-pack-road-transport-9d91c6bd7fa94667946d2fa5e214fc8b |

No ready MTC bus or Chennai metro train was found. Use a generic bus and train with custom liveries.

## Reference sizes (metres, length x width x height)
| Vehicle | Size | Note |
|---|---|---|
| Bajaj RE auto | 2.635 x 1.300 x 1.700 | |
| Toyota Innova Crysta | 4.735 x 1.830 x 1.795 | |
| Hyundai Creta | 4.330 x 1.790 x 1.635 | |
| Maruti Swift Dzire (2015-17) | 3.995 x 1.695 x 1.555 | |
| Bajaj CT100 motorcycle | 1.965 x 0.770 x 1.072 | |
| Bajaj Chetak (classic) | 1.770 x 0.670 x 1.080 | |
| Metro Phase 2 car | 22.6 long, 2.9 wide | 3 cars per train; height not verified |
| Suburban EMU coach | 20.726 x 3.658 x 3.810 | Indian Railways training note; 9 or 12 cars |

The ordinary MTC bus size is not verified. Keep it configurable.

## Tasks
1. Inspect the project and report the engine and language before changing code. If unclear, ask.
2. Inventory the downloaded files and list which vehicle types are covered and missing.
3. Normalise every model: 1 unit = 1 m, pivot at bottom centre, one consistent forward axis. Split packed scenes into one asset per vehicle.
4. Create a data file (for example `vehicles.json`) with id, type, model path, size, top speed, seats, spawn weight, licence and author. Label gameplay values such as speed as tunable estimates.
5. Build one vehicle spawner driven by that file, with object pooling and lane following.
6. Separate wheels for animation where the mesh allows.
7. Add LODs, instancing and simple box colliders.
8. Keep `CREDITS.md` with the author, link and licence of each asset used.

## Rules
- Do not use an asset whose licence is unknown.
- Use placeholders for missing models and list them.
- Test with a small number of vehicles first, then raise traffic density and measure frame rate.
