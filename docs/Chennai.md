# Vroom · Chennai

Start with the [Rounds 4–7 player guide](Chennai-phase-2.md) for spoken scenes, contacts, radio, police, home upgrades and Malar’s Mylapore job. The [audio manifest](Chennai-audio.md) covers the cast and station.

The [Round 1 guide](Chennai-round-1.md) covers Arjun's opening call, free travel home, jobs, camera controls and checkpoints. The [Round 2 guide](Chennai-round-2.md) covers Chapter 1 (`M01`–`M05`), skippable scenes, mission states, practice replay, Chapter 1 activities and the morning-after payoff. The [Round 3 guide](Chennai-round-3.md) covers neighbours, conversation controls, daily routines and saved memories. The Living City Windows player is **VroomUnity/Builds/ChennaiLiving/Chennai.exe**. Keep its companion folders alongside it.

[Explore the street and interior guide](Chennai-streets.md) for the new station, airport, shop and water views.

[Browse the city gallery](Chennai-gallery.md) · [Open the Blender scene](../art/Chennai.blend) · [Explore the city assets](../VroomUnity/Assets/StreamingAssets/Chennai/)

Launch the latest Windows build with its companion folders intact. The default build path is **VroomUnity/Builds/ChennaiMetro/Chennai.exe**. The [Marina walk](Chennai-Marina.md) review build uses **VroomUnity/Builds/ChennaiMarina/Chennai.exe**. The executable opens as Vroom. In Unity 6000.3.29f1, open **Assets/Scenes/Chennai.unity** and press Play. Terrain, roads and most visible objects load at runtime. The Port Meridian scene and its saves remain separate.

| Control | Action |
| --- | --- |
| T | Start or stop the 62-stop camera tour |
| ← / → | Previous or next stop during the tour |
| M or Esc | Open the map. Select a result, landmark miniature or point on land. Choose **Drive there**, **Spawn there** or **View landmark** where available. Drag to pan and scroll to zoom. Esc backs out. |
| Enter | Select the top search result, then confirm Drive there. |
| G | Pick up a nearby passenger while stopped. Follow the route and stop within 26 m of road access to complete the fare. |
| F | Return to the car from a landmark or step out of a stopped car into third-person view. Stand at the door and tap F to get back in. |
| Hold F | Stand at another available sedan’s door for 1.4 seconds to take it. Witnesses can call the police. Stop and press B to surrender. |
| X | Cancel the route and any active fare |
| WASD | Drive, walk or fly |
| Q on foot | Talk to the nearest named resident or resume a paused conversation. Use 1 to chat, 2 for an offer, Enter to say goodbye or Esc to pause. |
| E on foot | Enter at a doorway prompt. Use E or Esc to return outside. Supported map destinations also offer **Explore inside**. |
| Space | Brake in the car |
| Mouse | Look around on foot or in flight. Hold the right button to orbit while driving. |
| C | Toggle fly mode and driving |
| Q / E and left Shift | Descend, climb and fly faster. Shift also lets you run on foot. |
| H | Hide or restore the HUD |
| J | Cycle through Auto weather, Rain and Clear |
| K | Start, pause or resume the day–night cycle |
| L | Stop the cycle and switch between fixed morning and evening light |
| R | Recover the vehicle in water. On land, recalculate the active route or return to the selected destination when guidance is off. |

## Day and night

The city opens at 08:00 with time stopped. Press **K** outdoors or during the tour to start the clock. One game hour takes 30 seconds, so a full day lasts 12 minutes. The clock pauses inside buildings and while the map is open. Vehicle physics, fares and transit keep their usual timing.

For a quick evening drive, press **L** at startup to jump to 19:00, then **K** to watch the sky darken. Press **K** again to hold the light for a photo. **H** hides the HUD. The times are artistic lighting presets for gameplay.

## Rain and wet roads

**Auto weather** starts with clear skies. After 45 seconds outdoors, clouds build and a shower starts. Showers vary in strength and last about 35–75 seconds, with 80–150 seconds of clearing weather between them. The forecast runs while the daylight clock is stopped and pauses on the map and indoors.

Press **J** once from Auto to keep it raining, again for clear skies and once more to restart Auto. Give the rain about five seconds to build. Water collects in low patches on the asphalt, softening reflections as drops hit. When the rain stops, a fully wet road takes about a minute to dry. Rain changes visibility and road appearance. Steering, braking and the depth of mapped waterways stay the same.

## Street navigation

The [street directory and gallery](Chennai-places.md) covers 13,753 additional destinations and updates 89 original entries. Use **M** to search by name, category, area or mapped street. **View street** starts in flight facing the selected frontage or stop. **F** returns you to the car.

While driving or walking, **Now in** announces each new neighbourhood for four seconds. The area stays visible with a compass heading and the nearest named street where available. During guidance, look above the minimap for your location. Area names follow the closest directory centre with a 36 m margin to prevent flicker at boundaries. They approximate neighbourhoods.

Green signs above major roads give directions and kilometres to local centres even without an active trip. Arrows refer to the approach immediately ahead. The distances follow the shortest directed roads to the destination's access point, so **Fastest** guidance can differ. These are generated game signs. The sign compiler uses the packaged road widths, graph and directory. Run it again if those change.

**Drive there** returns you to your car and highlights a route on the map and minimap. **Spawn there** moves the car and player to the road near the selected pin, with a clearance check and a short search for nearby space. The guided tour still uses aerial views. Starting another trip or jumping to another location cancels an existing fare. Amber chevrons point along it. Turn instructions and remaining distance appear at the top left. Choose **Fastest** for estimated driving time or **Shortest** for distance before selecting a destination. Estimates use road type, tagged speed limits and a penalty for starting backwards. The route ends at a nearby road. The route recalculates when you leave it.

The road database contains 902,098 connected vertices and 1,777,821 directed edges. The compiler uses shared OSM node IDs, explicit one-way tags, default roundabout directions and motor access tags. It adds intermediate points along longer segments for snapping. A spatial grid handles nearest-node queries. Fastest mode uses directed A* lower bounds from eight precomputed anchors. Offline estimates omit turn restrictions, live traffic and closures. Walking uses the motor network. Use these routes only in the game.

For the original 1,266 directory entries, the [destination access report](Chennai-access.csv) gives the distance between each route endpoint and the pin. The median gap is 24 m. For 90% of entries the gap is within 76 m, while Thamaraipakkam has a gap of about 1.7 km. These are straight-line distances. A lake centre, for example, cannot be reached by road.

## Coverage

The [satellite reference map](chennai-satellite.png) shows the height and land-cover inputs. The neighbourhood layer adds 246,567 roof outlines, replaces fallback heights on 309,320 existing building parts and suppresses 56,602 speculative frontages. The overlay also samples 672,661 possible tree locations from tree-covered terrain. Each tile loads on approach. The base map counts below precede these changes. An outline can cover more than one address, and one building can have several outlines.

The area is a geographic crop from 80.029 to 80.35 degrees east and 12.855 to 13.231 degrees north, about 35 by 42 km. This excludes some outer suburbs. The local projection uses 108,484 metres per longitude degree and 110,631 per latitude degree at Chennai. North is positive Z. The mapped centre of Tambaram is around 15.4 km inland. The suburb marker for Besant Nagar is around 530 m inland. Search for Karl Schmidt Memorial to visit the sand at Elliot’s Beach.

- The 22,484 streamed world tiles include 376,435 mapped building polygons plus 65,804 generated frontage buildings tagged as type 4. Mapped shapes do not establish facade accuracy. Heights and road widths fall back to estimates where necessary. Shops, tree placement, vehicle movement and pedestrians are illustrative. The base terrain is flat. Junctions, bridge levels, water boundaries, kerbs and traffic collisions are simplified. Cars and pedestrians can overlap. Some blocks are sparse.
- The 58 camera stops include different parts of the same site. At Mylapore you can visit the eastern gateway, the inner court and the pavilion in the tank. At Fort St. George you can see the museum, church and Secretariat. Some models show only a front elevation, gateway or wing. Dimensions, nearby buildings and decorative details are approximate. Supported destinations load separate, interpreted interiors.
- The original [structure report](Chennai-structures.csv) tracks all 712 reference rows before the station and airport additions. 51 have a custom exterior and one more has a model at an estimated temple site. 51 use shared campus facades, 270 have a base map feature or pin only, and 238 remain unresolved. The remaining rows describe 83 routes and 18 waterways. Some places appear more than once. The [original atlas](Chennai-coverage.csv) predates the two additional site identifications at Kilambakkam and George Town. Name-only matches still need review.
- The grounds layer styles 821 building parts inside mapped campuses and places 1,953 shelter bays on mapped platforms. It adds 2,001 planting positions in selected grounds. These details are procedural. Their exact appearance and locations have not been surveyed.
- [Bus data](Chennai-buses.csv) identifies continuous mapped sections of MTC relations. The player simulates movement along those sections and along elevated metro alignments. Service dates, frequency, operating status and timetables are not simulated. The MTC boards update in simulation time using 27 route numbers on 265 connected sections. Destinations come from relation tags. Nearby areas use the closest mapped locality. Stops are inferred from bus stops along each line and may include stops for other routes. Sections restart at their beginning. The [official MTC live service](https://mtcbus.tn.gov.in/) is separate. There is no live GPS connection or bus boarding.

## Flyovers and rail

Search for a flyover by name, for example Kathipara Interchange Flyover or Anna Flyover. The guide includes 55 additional flyover and ramp names. The [bridge table](Chennai-bridges.csv) records the imported OSM ways. Road widths, ramps and vertical profiles use estimates. Supports avoid nearby mapped surface road and rail centrelines with width buffers. Ground road textures can remain under decks. Some merges and layered crossings still differ from reality. Train consists shuttle on continuous track sections. Metro cars use the mapped elevated alignments. Six-car suburban trains use a subset of through tracks at ground level. Some track sections may be used by other services in real life.

## Passenger trips and collisions

A stopped driver within 13 m of an available pedestrian can accept a local fare with **G**. The fare is in-game currency for this session. Incidents can deduct Rs 20. **X** cancels it. Collision handling uses short movement increments, oriented body bounds, vertical separation, mass-weighted impulses, braking, rotation and pedestrian reactions. NPCs can hesitate, avoid a moving car, crouch after contact and recover. Lane following and recovery are approximations and cars may clip or temporarily queue at tight junctions.

## Geometry checks

The compiler trims footprints around the corridors occupied by roads and railway tracks, reserves space for projecting facades and tests tree and lamp sites across tile borders. The audit reconstructs courtyards from roof triangles. The current binary passed checks on 442,239 building footprints, 544,756 road and rail segments and 578,653 planting and lamp sites. The check covers prepared footprints and bases. It excludes the separate Blender landmarks, moving objects, foliage, overhead structures and decorative projections. Some elevated metro columns are omitted where there is insufficient space. The clip and setback pass changes mapped shapes and can split a building into several pieces.

[Photographic references and Blender models](Chennai-art.md) document the art pass. The compiler collects 1,627 named shop points. The renderer looks for nearby eligible storefronts within 13 m and estimates their orientation and trade. This does not verify current storefront occupancy. Nearby shops and upper floors use 24 shared 3D modules. Distant buildings simplify to their base geometry and shader windows. The six landmark miniatures are orthographic renders from the same Blender meshes. The map links each miniature to its geographic position.

Up to 104 local vehicles follow directed roads. They slow behind nearby vehicles. Despawning, intersections and lane changes are simplified. The sedan is the driveable traffic model. The compact, estate, taxi, SUV, hatchback, scooter and auto-rickshaw are ambient traffic.

## Geography and architecture references

[Google Open Buildings v3](https://sites.research.google/gr/open-buildings/) supplies satellite-derived footprint candidates under the ODbL option. The compiler clips the download to Chennai and requires a footprint confidence of at least 0.8 and area of at least 30 m². It checks for a second detection in the 2023 height grid, rejects overlaps and leaves room for roads, railways, plants, landmarks and nearby buildings. Narrow outlines can shrink or disappear. The models use procedural windows, doors and parapets. Imagery dates differ between sources, and very recent construction can be missing.

Ground materials use modified [ESA WorldCover 2021 v200](https://doi.org/10.5281/zenodo.7254221) data © ESA WorldCover project 2021, produced by the ESA WorldCover consortium under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The game averages 10 m land classes into a 20 m texture that controls paving, grass and ground colour beneath mapped features.

The 2023 [Google Open Buildings 2.5D Temporal dataset](https://sites.research.google/gr/open-buildings/temporal/) supplies estimated heights from Sentinel-2. The game uses the ODbL option. For each eligible mapped part, the compiler takes the strongest interior presence sample on the 4 m grid from up to nine points. It requires at least 60 percent presence and 3 m height. It preserves explicitly tagged buildings and the separate landmark meshes. A strong detection can still have an inaccurate height, especially along shared roofs.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), available under the [Open Database License](https://opendatacommons.org/licenses/odbl/1-0/). The derived spatial database in Assets/StreamingAssets/Chennai is distributed under ODbL. [OpenStreetMap India](https://github.com/osm-in/osm-in.github.io) describes the underlying data source. The city was extracted from the [OSM France Tamil Nadu extract](https://download.openstreetmap.fr/extracts/asia/india/). No Mapbox credentials or online tile requests are needed for gameplay.

Source identifiers starting with n, w and r refer to OSM nodes, ways and relations. Q identifiers refer to [Wikidata](https://www.wikidata.org/) items. Identifiers prefixed wp are English Wikipedia page IDs retrieved through [MediaWiki GeoSearch](https://www.mediawiki.org/wiki/API:Geosearch). File identifiers refer to positions from chennai_all_zones.json. The directory uses geographic facts and names. Neither a string match nor a map entry independently verifies that a place is operational.

Reference material included the [Directorate General of Lighthouses and Lightships](https://www.dgll.gov.in/DGLL-light-house-location/about-chennai/chennai-lighthouse), [Greater Chennai Corporation's Ripon Building description, page 66](https://chennaicorporation.gov.in/council/resolution/Council%20Resolution16.10.2021.pdf#page=66), [Santhome Church](https://santhomechurch.org/our-history.html), [Chennai district tourism](https://chennai.nic.in/tourist-place/marina/), [Chennai Central station](https://en.wikipedia.org/wiki/Chennai_Central_railway_station), [Schmidt Memorial reference](https://www.flickr.com/photos/balu/16523824731), and the [CMRL network map](https://ta.chennaimetrorail.org/wp-content/uploads/2024/06/Phase-1-With-Extension-Map-new.pdf). Shading, character rigs, cars and the [existing texture library](../VroomUnity/README.md) come from the local Vroom project.

## Regeneration

The checked-in runtime files allow offline play. Rebuilding from upstream data may produce different results. Run the following from the repository root with Python 3.14, Blender 5.2 and PowerShell 7 on Windows. Use a trusted local cache for the intermediate pickle file.

```powershell
python -m pip install osmium shapely numpy scipy mapbox_earcut Pillow requests rasterio pyproj tifffile
New-Item -ItemType Directory -Force .local
curl.exe -fL https://download.openstreetmap.fr/extracts/asia/india/tamil_nadu-latest.osm.pbf -o .local/tn.osm.pbf
python tools/chennai/extract.py
python tools/chennai/compile_map.py
python tools/chennai/geosearch.py
python tools/chennai/wikidata_places.py
python tools/chennai/atlas.py
python tools/chennai/clearance.py
python tools/chennai/verges.py
python tools/chennai/navigation.py
python tools/chennai/route_index.py
python tools/chennai/buses.py
python tools/chennai/mobility.py
./tools/chennai/signs.ps1
& 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe' -b --factory-startup --python-exit-code 1 -P art/chennai.py
python tools/chennai/architecture.py
python tools/chennai/grounds.py
python tools/chennai/check_architecture.py
python tools/chennai/satellite.py
python tools/chennai/roofprints.py
python tools/chennai/landcover.py
python tools/chennai/heights.py
python tools/chennai/neighbourhoods.py
python tools/chennai/water.py
python tools/chennai/junctions.py
python tools/chennai/transit_sites.py
python tools/chennai/plaza.py
python tools/chennai/road_signs.py
python tools/chennai/extract.py .local/tn.osm.pbf --directory
python tools/chennai/destinations.py
python tools/chennai/check_destinations.py --source
python tools/chennai/check_streets.py
python tools/chennai/check_districts.py
python tools/chennai/satellite_map.py
python tools/chennai/check.py
python tools/chennai/check_clearance.py
python tools/chennai/check_routes.py
python tools/chennai/check_mobility.py
```

The Blender script regenerates art/Chennai.blend and Models.gz. Save manual changes separately. **Vroom → Build Chennai for Windows** builds the saved scene. **Vroom → Create Chennai scene** regenerates the scene from the local Port Meridian rig and replaces scene edits. Run `./tools/chennai/verify_player.ps1` to run the checks on the built player. For manual diagnostics, launch the visible Windows build with `-chennaiTest <absolute-output-folder> -logFile <absolute-log-path>`. It visits 11 destinations, captures the guide and a walking view, tests movement, vehicle entry and takeover, route selection and recalculation, then exits. Search the log for “check failed” and exceptions before accepting the run.


### Regenerating landmark placements

Run the Windows player with `-batchmode -chennaiWeather <absolute-output-folder> -logFile <absolute-log-path>` to check the forecast, manual modes, indoor and map pauses, road drying and combined night lighting. The check saves 18 views and logs offscreen frame times from the same camera in dry and rainy weather. Look for `CHENNAI WEATHER COMPLETE` and check the log for failed checks, exceptions and shader errors. These timings include an explicit camera render and apply only to this test scene.

For a lighting check, run the Windows player with `-batchmode -chennaiLighting <absolute-output-folder> -logFile <absolute-log-path>` on a machine with graphics enabled. The player checks the fixed presets, midnight rollover, map and interior pauses and a full cycle. It saves 20 camera views across five locations. Check for `CHENNAI LIGHTING COMPLETE` and no failed checks, exceptions or shader errors.

The satellite scripts read public data into `.local`. The first footprint download is about 1.12 GB. The compiled Windows player works offline. Run the height and neighbourhood compilers again after any footprint or world data change. The district audit checks the final polygons in `Districts.bin` against buildings, map reserves, parks and one another. It also checks that `Heights.bin` leaves tagged buildings alone. These tests cover geometry and record placement. They cannot establish that the source detections are correct. The optional satellite map plot uses the Segoe UI fonts on Windows.

Launch the player with `-chennaiDistricts <absolute-output-folder> -logFile <absolute-log-path>` for 12 offscreen neighbourhood views. The [map credits](../VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt) ship with the game.

The [site table](../art/chennai-sites.csv) holds metre coordinates, orientation and camera settings for the 52 additional views. Blender writes local base geometry to `.local/bases.json`. Run the architecture and grounds scripts after each Blender or city rebuild. They bind models to atlas entries and identify which base-map objects to hide by their byte offsets in `World.bin`. Keep `Places.json`, `Grounds.bin`, `World.bin` and `Models.gz` from the same build.

The architecture compiler checks simplified ground outlines for these 52 models against one another and mapped driving and surface rail corridors, allowing at least 0.5 m from those corridors. This check excludes upper projections, pedestrians and moving vehicles. The offline architecture test reads the exported meshes, checks selected heights, and verifies the streaming offsets. Launch the player with `-chennaiLandmarks <absolute-output-folder> -logFile <absolute-log-path>` for one 1280 × 720 camera capture per model without the HUD.
Run `python tools/chennai/landmark_gallery.py <landmark-folder> <district-folder>` to check image dimensions and contrast and create a searchable local gallery in the landmark folder. Omit the second folder for a tour-only gallery.
