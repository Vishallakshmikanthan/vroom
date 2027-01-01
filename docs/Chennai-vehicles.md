# Chennai vehicle design

## Get behind the wheel

At any of the [47 dealers](Chennai-showrooms.md), walk up to the centre doors and press **E**, or use **M** and choose **Explore inside**. Walk up to a model and press **F**. To see every vehicle, press **E** inside, then **Tab** for **Full collection**. Type a name, browse with **↑** and **↓**, drag to rotate, then press **Enter**. You start on the street by the branch. **F** lets you step out and get back in. You can have one showroom loan at a time.

The 236 choices include 15 original models and 221 imported variants. Some depict different versions of the same car. All six bikes and scooters have a rider who leans into turns. The 24 main showroom models have individual driving profiles. The other imports use estimates based on category and dimensions. The game blends [recorded engine loops](../VroomUnity/Assets/StreamingAssets/EngineCredits.txt) according to speed, throttle, gear and RPM. Acceleration, steering, braking, grip and suspension are tuned for free roaming.

| On the showroom floor | On a rainy street |
| --- | --- |
| ![Tata Nexon in the showroom](streets/Exhibit.png) | ![Nexon in rainy traffic](streets/Rain.png) |

## Cars in traffic and showrooms

Search **M4 Competition**, **Audi Q3**, **Nexon**, **Veloster**, **AMG GT3**, **Alto** or **R34** on the map. These cars share the street with the M8 Competition, Audi e-tron GT quattro and the existing Chennai fleet. All nine have matching indoor and street-facing exhibits. The Poly Haven covered car appears in the upstairs delivery area at car dealers and in street parking when a third space is clear.

The [free car catalogue](https://www.blendkit.com/?query=category_subtree%3Acar+is_free%3Atrue) snapshot had 251 entries. The selection excludes 28 accessories, props and unpowered entries plus two game-specific vehicles. All 221 have dedicated traffic meshes. Nine also appear on brand-specific showroom stands. The full collection loads any car on demand. The game adapts materials, textures, geometry, scale and wheel pivots for real-time rendering. The Nexon uses the native material assignments to separate windows, paint and trim. The player rigs for the DMC Sci-Fi Hover Car, retro-futuristic Mercedes-Benz 540 K and VW Beetle wreck have no independent wheel animation.

[Vehicle credits and source links](../VroomUnity/Assets/StreamingAssets/Chennai/VehicleCredits.txt) accompany the game. The imports use [CC0 or the marketplace royalty-free licence](https://www.blendkit.com/docs/licenses/). [Covered Car](https://polyhaven.com/a/covered_car) is CC0. Keep royalty-free assets embedded in the game. Raw files and caches stay under `.local`. Brand names and trademarks belong to their owners.

## Street traffic

A shuffle draws from all 221 imported variants for 48 of the 104 local traffic slots. The other slots keep autos, taxis, scooters, sedans and smaller city cars on the road. Buses follow their own routes. Each imported car stays with its driver until that trip ends. No two active drivers receive the same catalogue entry. Some entries depict the same production car, and the collection includes unusual vehicles such as toy cars and concepts.

The traffic file includes compact geometry, per-vertex wheel pivots and 512-pixel texture atlases. The game uploads the active models and prepares up to twelve replacements, independently of the showroom cache. It recycles the mesh and texture when a driver changes vehicle. Only intact wheel parts identified by the traffic baker rotate. The player uses the higher-detail showroom mesh and a separate wheel rig.

![Orange Revuelto in traffic during a Tambaram test drive](streets/TrafficRevuelto.png)

The vehicle baker preserves seams and blends broad-panel normals to reduce dents from simplification. For cars with empty or very dark baked textures, the native materials supply paint, glass, rubber and chrome. Some colours are artist-selected approximations. The builder excludes render-hidden reference shells on the pickup and related models.

See [traffic lights, crossings and horn behaviour](Chennai-signals.md). Run the Windows player with `-chennaiRoaming <absolute-output-folder>` to exercise catalogue turnover, check driver uniqueness, measure simulation times and capture selected cars in the street lighting.

## Rebuild the collection

Run from the repository root with Python 3.11 or later, Node.js, Blender and a Python virtual environment. The optional download step needs provider access and checks source hashes in [the manifest](../tools/chennai/import_sources.json). If you already have the raw sources, omit `--download`. To force a fresh bake after changing geometry or material rules, move the corresponding cached files out of `.local/drive`.

```powershell
python -m pip install numpy scipy Pillow requests trimesh==5.2.6 DracoPy fast-simplification opencv-python
npm install --prefix .local meshoptimizer@1.3.0
python tools/chennai/catalogue_cars.py --download
$vehicles = Get-Content -Raw -LiteralPath tools/chennai/import_sources.json | ConvertFrom-Json
foreach ($row in $vehicles) {
    if ($row.format -ne 'blend') { continue }
    $id = if ($row.cache) { $row.cache } elseif ($row.index -eq 179) { 'NexonSmall' } else { $row.index }
    blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python tools/chennai/extra_blend.py -- ".local/imports/$id.blend"
}
python tools/chennai/import_vehicles.py
python tools/chennai/pack_imports.py
python tools/chennai/traffic_models.py
python tools/chennai/check_traffic.py
python tools/chennai/check_shopfronts.py
```

For an in-game review, launch the Windows build with `-chennaiCheckout <absolute-output-folder>`. The review visits each branch, exercises driving and re-entry on the main variants, then checks imported previews, rigs and audio buffers. The separate `-chennaiShowrooms` review checks street displays and traffic.

## Original showroom collection

Look through a dealer window or enter the showroom to inspect the exhibits. The **15 display models** each represent one vehicle from the corresponding brand, with three paint options. These are playable exterior studies. The displayed trims, colours and stock are illustrative. These 15 models use original mesh geometry throughout, including the grille openings, light signatures, trim and simplified emblems. The Blender previews below use studio lighting. The game's lighting and reflections vary with the weather and time of day.

![Nine car exhibits seen from the front in Blender](fleet/cars.png)

[See the same nine cars from the rear](fleet/rear.png). The table follows the image from left to right, row by row.

| Design reference | Details to look for |
| --- | --- |
| [BMW 3 Series Long Wheelbase](https://www.bmw.in/content/bmw/marketIN/bmw_in/en/all-models/3-series/bmw-3-series-long-wheelbase.html) | Long bonnet, twin kidney grilles with upright fins, paired running lights, folded rear window edge. |
| [Audi A4](https://www.audi.in/en/models/a4/a4-sedan/) | Lower roof, long rear screen, bright window trim, four rings on a wide Singleframe grille. |
| [MINI Cooper S three-door](https://www.mini.in/content/dam/MINI/marketIN/mini_in/LCI/Specification-lci-explore/PR90519_INR-CWW-MINI_NSC_Model-range-specification-sheets-Update_Feb24_Cooper-S18.pdf.asset.1707398554157.pdf) | Cream roof, round lamp surrounds, compact overhangs and centre exhausts. |
| [Škoda Slavia](https://www.skoda-auto.co.in/news/news-detail/the-new-skoda-slavia-says-it-all-with-confidence) | Tall cabin, faceted lamp housings, paired vertical grille fins and rising door crease. |
| [Maruti Suzuki Swift](https://www.marutisuzuki.com/arena/swift) | Black pillars, curved grille surround, swept daytime lamps and C-shaped rear lamps. |
| [Hyundai i20](https://www.hyundai.com/in/en/find-a-car/i20/highlights) | Sloping two-tone roof, chevron grille and angular tail light bar. |
| [Mercedes-Benz C-Class](https://www.tandtmotors.mercedes-benz.co.in/passengercars/news/models/saloon-w206.html) | Arched glasshouse, star in the grille, tapered rear lights and rectangular outlets. |
| [Tata Nexon](https://cars.tatamotors.com/content/dam/tml/pv/news/tata-motors-launches-new-nexon/press-14sep23-1.pdf) | High waist, black roof, split headlamps and linked rear lights. |
| [Nissan Magnite](https://www.nissan.in/content/dam/Nissan/in/brochures/Nissan_Magnite_Mobile_Brochure-v1.pdf) | Roof rails, broad chrome surround, paired projectors and L-shaped running lights. |

![Six two-wheelers seen from the right in Blender](fleet/bikes.png)

| Design reference | Details to look for |
| --- | --- |
| [Royal Enfield Classic 350](https://www.royalenfield.com/content/dam/open-pdf/royal-enfield-classic-350-technical-specifications_english.pdf) | Rounded tank, wire spokes, split saddle, chromed headlamp rim, exposed springs and long silencer. |
| [Honda Activa 110](https://www.honda2wheelersindia.com/scooter/activa110) | Step-through body, handlebar lamp, curved knee shield and silver grab rail. |
| [TVS Jupiter](https://www.tvsmotor.com/media/blog/a-closer-look-at-new-tvs-jupiter-2025) | Faceted apron, continuous running light, black upper cowl and side trim. |
| [Yamaha MT-15](https://www.yamaha-motor-india.com/theme/v3/pdfs/brochure/mt15v2.pdf) | Ribbed intakes, central projector, raised tail and blue wheels. |
| [KTM 390 Duke](https://www.ktmindia.com/-/media/images/ktm/ktm-big-bikes/brochures/new_ktm_duke_brochure.pdf) | Orange trellis frame and wheels, projecting tank covers and split lamp outline. |
| [BMW Motorrad G 310 R](https://www.bmw-motorrad.in/content/dam/bmwmotorradnsc/marketIN/bmw-motorrad_in/documents/BMW-Spec-Sheet-G-310-R.pdf.asset.1698657699288.pdf) | Red frame and wheels, silver side shields, gold forks and stepped saddle. |

## Autos and buses

| Auto with driver | Bus body |
| --- | --- |
| ![Auto in the player](streets/Auto.png) | ![Bus in the player before the route boards are attached](streets/Bus.png) |

![Three-wheel auto and MTC bus shown at different scales in Blender](fleet/transit.png)

The yellow auto takes its proportions from the [Bajaj RE](https://www.bajajauto.com/en-bd/-/media/globalbajajauto/common-media/brochure/3wheelers/bajaj-re-4s-lpg-without-door-brochure.pdf). It has a single front wheel, a curved windscreen, an open passenger step, a bench and a fabric canopy. The [red MTC fleet](https://timesofindia.indiatimes.com/city/chennai/name-is-red-new-fleet-of-mtc-buses-may-hit-roads-by-pongal/articleshow/67248777.cms) informed the bus colours. Rolled corners connect the sides to a raked split windscreen. The two doors face the left kerb. Route numbers and destinations fill the black display panels in the player. Both models retain the existing traffic collision bounds, which exclude mirrors and small trim.

To update these 17 models in the checked-in Unity mesh archive, run `blender --background --factory-startup --python-exit-code 1 --python art/fleet.py` from the repository root. The [fleet generator](../art/fleet.py) preserves all other records. Use `python tools/chennai/check_shopfronts.py` to verify display clearance against the compiled meshes. The Blender previews and `Models.gz` reflect this bake. The pre-existing `Chennai.blend` snapshot requires the full regeneration below to include the collection.

## Driveable and traffic cars

The player GT, driveable saloon and five traffic cars use new bodies from [coachwork.py](../art/coachwork.py). The measurements in the second column are design targets in metres, ordered by **length × width × roof height**. They exclude mirrors, plates, roof rails and the taxi board. The proportions account for Chennai's existing parking space, collision bounds and steerable wheel rigs. These are original designs with approximate real-world proportions.

| In-game model | Body target | Reference and details studied |
| --- | --- | --- |
| Apex GT | 4.68 × 1.98 × 1.295 | [Aston Martin DB12](https://www.astonmartin.com/en/models/db12) and [exterior views](https://www.caricos.com/cars/a/aston_martin/2024_aston_martin_db12/). Long bonnet, rear-set cabin, prominent rear quarters, arched side glass and low grille. |
| Saloon | 4.58 × 1.83 × 1.441 | [BMW 3 Series Gran Limousine dimension drawings, page 18](https://www.bmw.in/content/dam/bmw/marketIN/bmw_in/brochure%20download/brochureupload/2021/PR69496_INR-CWW-BMW_NSC_3GLBrochure_Edits_Sept21.pdf.asset.1633065418730.pdf#page=18). Track width, roof crown, separate boot, long passenger compartment and short front overhang. The game keeps its shorter 2.86 m wheelbase. |
| Hatch | 3.86 × 1.735 × 1.52 | [Maruti Suzuki Swift](https://www.marutisuzuki.com/arena/swift). Short wheelbase, sloping front glass, high cabin and steep tailgate. |
| Taxi | 3.995 × 1.735 × 1.525 | [Maruti Suzuki Dzire](https://www.marutisuzuki.com/arena/dzire). Compact three-box profile with a short boot and rear-quarter glass. A yellow board, stripe and commercial plates identify the cab. |
| SUV | 4.33 × 1.79 × 1.62 | [Hyundai Creta owner’s manual, section 2](https://org3.hyundai.com/content/dam/hyundai/in/en/data/connect-to-service/owners-manual/2026/creta-cretanline-jan-2024-to-present.pdf#page=34). Ride height, wheelbase and roof dimensions. Higher shoulder, split lighting, wheel arch trim and roof rails. |
| Estate | 4.52 × 1.83 × 1.468 | [Škoda Octavia Combi dimension drawings, page 12](https://cdn.skoda-storyboard.com/2024/05/Octavia_technical_data_EN_842ba18d.pdf#page=12). Long rear roof, additional quarter window and roof spoiler. Rear overhang shortened for the game. |
| Compact | 3.53 × 1.49 × 1.52 | [Maruti Suzuki Alto K10 brochure, page 5](https://www.marutisuzuki.com/content/dam/msil/arena/in/en/assets/cars/alto-k10/documents/882024_Alto_Brochure_6_Page_A4_Opt_02_Final.pdf#page=5). Narrow track, small wheels, rounded nose and tall cabin. |

## Game integration

The same longitudinal profiles drive the arch openings, wing shapes, door seams, cabin glass and grille. Projectors and brake light strips retain the light controls. The player cars use separate left and right wheel meshes for the existing steering, suspension and rolling animation. Traffic bodies share their baked geometry. The static plates and details are illustrative. The existing glass shader still simulates the cabin.

The game reads the checked-in [Models.gz](../VroomUnity/Assets/StreamingAssets/Chennai/Models.gz) offline. To regenerate, run Blender 5.2 from the repository root with `blender --background --factory-startup --python-exit-code 1 --python art/chennai.py`. This also rebuilds the landmark meshes, the Blender scene and the map icons. [ChennaiCoachwork.cs](../VroomUnity/Assets/Chennai/ChennaiCoachwork.cs) assigns the bodies and positions the wheels before creating parked vehicles and traffic. Keep the tyre radii consistent with the suspension heights in [Chennai.cs](../VroomUnity/Assets/Chennai/Chennai.cs).
