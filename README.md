# Vroom · Chennai

Explore Chennai from the clock tower at Central to the shore at Besant Nagar. Take the 58-stop landmark tour, drive across Kathipara or pick up a passenger and follow the route through traffic.

![The red clock tower and station frontage of MGR Chennai Central at 17:30](docs/chennai-central-sunset.png)

## Rain on Chennai streets

Chennai starts clear. After 45 seconds outdoors, clouds roll in for the first shower. Press **J** to switch from **Auto weather** to **Rain**, **Clear** and back to **Auto**. The forecast runs even when you pause the daylight clock.

| Tambaram · dry | Tambaram · heavy rain |
| --- | --- |
| ![Morning drive beside the elevated tracks before the rain](docs/chennai-tambaram-dry.png) | ![The same stretch of road reflecting a grey sky during a shower](docs/chennai-tambaram-rain.png) |
| **Chennai Central · morning shower** | **Pondy Bazaar · night drive** |
| ![Rain and mist in front of Chennai Central station](docs/chennai-central-rain.png) | ![Headlights and red tail lights on wet asphalt between the shops in T. Nagar](docs/chennai-pondy-bazaar-rain.png) |

Switch to **Clear** to watch puddles recede. A soaked road takes about a minute to dry. [Weather controls and timing](docs/Chennai.md#rain-and-wet-roads)

## Drive from morning into night

Press **K** to start the clock. A full day takes 12 minutes. Press **K** again to hold the light or **L** to jump between morning and evening. For a night drive, press **L** at startup, then **K**. Watch the windows light up as you pass under the tracks in Tambaram.

| Tambaram · 08:00 | Chennai Lighthouse · 17:30 |
| --- | --- |
| ![Driving beside the elevated tracks in Tambaram in daylight](docs/chennai-tambaram-morning.png) | ![Late afternoon light on the striped tower at Marina Beach](docs/chennai-lighthouse-afternoon.png) |
| **Kapaleeshwarar Temple · 19:00** | **Tambaram · 22:00** |
| ![The temple gateway against the sunset over Mylapore](docs/chennai-mylapore-dusk.png) | ![The same Tambaram road at night with lit windows and reflections](docs/chennai-tambaram-night.png) |

These screenshots come from the Chennai Windows player at 1280 × 720 with the HUD hidden.

## Play Chennai from source

1. Open [VroomUnity](VroomUnity/) in **Unity 6000.3.29f1**, load `Assets/Scenes/Chennai.unity` and press **Play**. The compiled city data and models are included.
2. Press **M** to choose a landmark, search for an area or drop a pin. Select **Drive there** for directions or **Spawn there** to jump to a nearby road.
3. Press **T** to toggle the tour and **←** or **→** to change stops. You can also select **View landmark** on a modelled destination. Press **F** to leave a stopped car. Stop near a passenger and press **G** to start a fare.

For a Windows build, choose **Vroom → Build Chennai for Windows** and run `VroomUnity/Builds/ChennaiMetro/Chennai.exe`.

[Explore on foot](docs/Chennai-streets.md) at Guindy Metro, Mambalam railway station and Chennai airport. Search the map for a station or terminal and select **Explore inside**.

**[City gallery](docs/Chennai-gallery.md) · [Controls and coverage](docs/Chennai.md) · [Blender scene](art/Chennai.blend) · [City data](VroomUnity/Assets/StreamingAssets/Chennai/)**

The Windows build uses satellite-derived building outlines, heights and tree cover. Compare the [neighbourhood views](docs/Chennai-gallery.md#above-the-neighbourhoods) with the [satellite reference map](docs/chennai-satellite.png). The [map credits](VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt) list data sources and licences.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The [geography notes](docs/Chennai.md#geography-and-architecture-references) cover licensing and sources. Transit runs in simulation time. Building facades and elevations are approximate.

[Earlier Windows and browser editions](LEGACY.md)
