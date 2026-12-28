# Chennai on foot

These are captures from the Windows player. Open the map with **M**, search for **Guindy Metro** and choose **Explore inside**. Walk with **WASD** and turn with the mouse. The stairs along the right wall lead to an upper gallery. **E** or **Esc** returns you outside.

To explore from the road, stop the car and press **F**. Approach a signed station pavilion, an open shop or a residential doorway. Press **E** when the prompt appears. Closed shutters have no entrance. **F** still handles vehicle doors. In flight, **E** still means climb.

## From Mambalam to Pondy Bazaar

[The Indian Express photo report](https://indianexpress.com/article/cities/chennai/chennai-pedestrian-plaza-pondy-bazaar-vendors-shoppers-6126823/) and the [street design guide](https://ccmc.gov.in/img/upload/Comprehensive_road_street_design_guidelines.pdf#page=8) guided the wide tiled paths, colorful seating and shopfronts. The map compiler clips pedestrian strips on Sir Thyagaraya Road against mapped roads and buildings. The 78 seats occupy estimated clear areas. The shop names and displays mix mapped businesses with fictional examples.

![Pondy Bazaar streetscape](chennai-pondy.png)

In Mylapore the [heritage walk photographs](https://www.incognitoframes.org/weddingphotographychennai/tag/Street%2Bphotography) informed the plaster, painted shutters and projecting eaves. The game selects frontage directions from nearby named roads. It falls back to a long wall where street data runs out. The neighbourhood rules vary rooflines and finishes. Shops, windows, station bays and indoor furnishings share Blender modules, so repeated elements remain visible.

![Mylapore fruit stall](chennai-fruit-stall.png)

## Rail and Metro

The map pass matched 63 railway sites and 50 Metro sites. It uses rail proximity to classify 30 Metro sites as elevated and shows an entrance at the other 20. Site counts include mapped infrastructure without an operating-status check. Entrance positions use mapped points where available, adjusted for clearance. Roof lengths, spans and colors are approximations. The [Egmore station photograph](https://commons.wikimedia.org/wiki/File%3AChennai_Egmore_Railway_Station_%28view_from_the_east%29.jpeg) and [CMRL's Guindy station information](https://chennaimetrorail.org/station-information/guindy/) provide exterior and platform references.

![Mambalam trackside canopy](chennai-mambalam.png)

Moving trains slow down and dwell where a simulated track passes within 12 m of a compatible station and the consist fits on the route. The underground network has no running trains. Coaches inside the walkable halls are static scenery. There is no passenger boarding or timetable simulation.

![Guindy Metro ticket hall and platform](chennai-guindy-hall.png)

## Meenambakkam

Search **Terminal 2** for the check-in hall or **Chennai Airport Metro** for the station. Airport terminals 1, 2 and 4 follow OpenStreetMap ways [158081445](https://www.openstreetmap.org/way/158081445), [1061239870](https://www.openstreetmap.org/way/1061239870) and [158081441](https://www.openstreetmap.org/way/158081441). Runways and taxiways follow 117 mapped ways. Widths, aircraft stands, roof vaults and glazing are modeled estimates. The [terminal design reference](https://interio.com/business/project-details-chennai-airport) informed the interior finishes.

![Terminal 2 roof and public frontage](chennai-terminal2.png)

The game loads a separate first-person room on entry. Eleven interior types cover airport, railway, Metro, shop, mall, home, office, library, temple, church and public hall visits. They share a stair and gallery design with different displays and furnishings. These are gameplay interpretations. Many buildings still have no interior. No floor plan, gate, access route or sign should be relied on for real travel.

![Passenger terminal check-in](chennai-checkin.png)

## Driving and water

The street compiler identifies 187,574 road joins and bends. Unity fills gaps at shared vertices, trims paint near intersections and adds crossings on longer approaches. Vehicles anticipate turns, curve through lane changes and yield to closer vehicles approaching the same node. This does not repair missing source links, enforce all real turn restrictions or resolve all crossing conflicts.

![Driving under the Guindy viaduct](chennai-guindy-road.png)

Green signs show directions and driving distances to nearby destinations. At this approach, continue straight for Island Grounds or turn right for Express Avenue.

![Overhead directions from the chase camera](chennai-directions.png)

The traffic models have curved body panels, individual grilles and lamp clusters. The sedan keeps its working wheel rig. Approach a stopped sedan on foot and hold **F** to drive it.

![SUV, driveable sedan and hatchback in a test lineup](chennai-sedan.png)

![Estate, taxi, SUV, auto-rickshaw and compact](chennai-npc-fleet.png)

Water depth is a gameplay estimate from bank distance on a 2 m grid, capped at 7 m inland and 12.5 m at sea. Mapped road corridors cut through the grid so bridges and causeways stay passable. The player car samples the front, centre and rear. Shallows slow it down. Deeper water floods the cabin, stalls the engine and pulls the car under. Press **R** to recover to dry ground. NPC traffic remains road-bound. The model omits tides, measured bathymetry, current-driven drift and boat handling.

![Car wake and partial immersion by the shore](chennai-shallows.png)

## Repeating the checks

Rebuild the map layers in the order in [Chennai.md](Chennai.md). Run `python tools/chennai/check_streets.py` from the repository root. Launch the Windows executable with `-chennaiStreets <absolute-output-folder> -logFile <absolute-log-path>` for the street, platform, indoor and water checks. The log should end the review with `CHENNAI STREETS COMPLETE` and contain no `check failed` messages or exceptions. The regular driving tour is a separate check.
