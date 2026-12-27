# Vroom · Chennai

Explore Chennai from the clock tower at Central to the shore at Besant Nagar. Take the 58-stop landmark tour, drive across Kathipara or pick up a passenger and follow the route through traffic.

[Explore on foot](docs/Chennai-streets.md) at Guindy Metro, Mambalam railway station and Chennai airport. Search the map for a station or terminal and select **Explore inside**.

**[City gallery](docs/Chennai-gallery.md) · [Controls and coverage](docs/Chennai.md) · [Blender scene](art/Chennai.blend) · [City data](VroomUnity/Assets/StreamingAssets/Chennai/)**

The Windows build uses satellite-derived building outlines, heights and tree cover. Compare the [neighbourhood views](docs/Chennai-gallery.md#above-the-neighbourhoods) with the [satellite reference map](docs/chennai-satellite.png). The [map credits](VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt) list data sources and licences.

![Chennai Central in the Windows player](docs/chennai-central.png)

| Kathipara Interchange | Route 29C in Otteri |
| --- | --- |
| ![Elevated ramps and surface roads at Kathipara](docs/chennai-bridge.png) | ![MTC bus displaying Besant Nagar and Otteri](docs/chennai-bus.png) |
| **Kapaleeshwarar Temple** | **Chennai Metro** |
| ![The temple gateway in Mylapore](docs/chennai-temple.png) | ![A blue and white train on elevated tracks](docs/chennai-metro.png) |

## Play Chennai from source

1. Open [VroomUnity](VroomUnity/) in **Unity 6000.3.29f1**, load `Assets/Scenes/Chennai.unity` and press **Play**. The compiled city data and models are included.
2. Press **M** to choose a landmark, search for an area or drop a pin. Select **Drive there** for directions or **Spawn there** to jump to a nearby road.
3. Press **T** to toggle the tour and **←** or **→** to change stops. You can also select **View landmark** on a modelled destination. Press **F** to leave a stopped car. Stop near a passenger and press **G** to start a fare.

For a Windows build, choose **Vroom → Build Chennai for Windows** and run `VroomUnity/Builds/ChennaiMetro/Chennai.exe`.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The [geography notes](docs/Chennai.md#geography-and-architecture-references) cover licensing and sources. Transit runs in simulation time. Building facades and elevations are approximate.

[Earlier Windows and browser editions](LEGACY.md)
