# Marina walk

Press **M → Marina walk**. Choose a result, then select **Explore on foot**, **View landmark**, **Spawn there** or **Drive there**. For a south-to-north visit, start at Gandhi near the lighthouse and finish by crossing the Cooum. The map shortcut filters four stops. Each leg uses the ordinary directions system.

| Gandhi Statue | Triumph of Labour |
| --- | --- |
| ![Gandhi with staff on a stone plinth](marina/Gandhi-front.png) | ![Four workers moving a boulder](marina/Labour-front.png) |
| **75th Independence Pillar** | **Napier Bridge** |
| ![The column and its lotus, lions and wheel](marina/Independence-front.png) | ![The northbound crossing](marina/Napier-north.png) |
| **Walking at the Gandhi Statue** | **The bridge at night** |
| ![Walking up to the monument](marina/Gandhi-walk.png) | ![Illuminated spans over the Cooum](marina/Napier-night.png) |

## How the sites fit the map

- **Gandhi Statue** retains the [original Marina pin](https://www.openstreetmap.org/node/310981680). The staff, glasses, shawl and roughly 3.66 m pedestal interpret the 1959 monument. The game keeps the historical location through the [temporary Metro relocation reported by DT Next](https://www.dtnext.in/city/2023/03/08/gandhi-statue-on-marina-beach-relocated-for-metro-work).
- **Triumph of Labour** uses its [existing map pin](https://www.openstreetmap.org/node/310981471). The composition interprets [Debi Prasad Roy Chowdhury’s four workers and rock](https://commons.wikimedia.org/wiki/File:Triumph_of_Labour.JPG). The lettering and poses are original game artwork.
- **75th Independence Pillar** stands at the [mapped traffic island](https://www.openstreetmap.org/node/9789561219). The roughly 18 m column and crown follow the [reported height and arrangement of the lotus, four lions and Ashoka Chakra](https://tamil.oneindia.com/news/chennai/what-are-the-important-things-in-memorial-pillar-ahead-of-75th-independence-430407.html).
- **Napier Bridge** uses the [west](https://www.openstreetmap.org/way/28295242) and [east](https://www.openstreetmap.org/way/24888589) carriageways. The [Chennai Metropolitan Development Authority bridge inventory](https://www.cmdachennai.gov.in/pdfs/SeminarOnwaterways/5.pdf#page=33) lists six 23 m spans. The arches follow the existing game ramps and road widths. The road approach for directions is separate from the centre pin.

Locations use the bundled OpenStreetMap extract and Vroom's metre projection. See [map credits](../VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt). The models, planting, paving and fixtures are interpretations. Individual details and present-day construction were not surveyed. Reference image previews were unavailable during this pass.

## Rebuild and check

The runtime reads the checked-in [Marina pack](../VroomUnity/Assets/StreamingAssets/Chennai/Marina.gz) separately from the city meshes. Rebuild it in a background Blender 5.2 process with `blender -b --factory-startup --threads 4 --python-exit-code 1 -P art/marina.py`. The script initializes an empty scene in that process. [Napier's arches](../VroomUnity/Assets/Chennai/ChennaiNapier.cs) are constructed from the deck grid at startup.

Run the Windows player with `-chennaiMarina <capture-folder> -logFile <log-file>`. Add `-chennaiLite` for the lower tier. The Unity 6000.3.29f1 release player produced 26 views per tier at 1280 × 720. Both runs reported four guide matches, 62 tour stops and zero failed checks. Checks cover routing from Central, road spawns, walking, approaches to the three plinths and centreline traversal over both ramps in each direction. The bridge test moves the player in controlled steps, so it cannot establish safety under every traffic condition.

The full `-chennaiLandmarks` run wrote 62 views. The release `-chennaiRoadTest` run reported zero failures and 0.468 ms per radar paint. The [earlier driving study](Chennai-driving.md) covers the wider city changes before the Marina additions. These captures do not establish mobile performance or a fresh GPU benchmark.
