# Vroom

For Chennai, open **Assets/Scenes/Chennai.unity** and press Play. Use **Vroom → Build Chennai for Windows** for a standalone player under **Builds/ChennaiMetro**. The [Chennai guide](../docs/Chennai.md) covers navigation, car controls, data sources and limitations.

## Port Meridian

Open **Assets/Scenes/PortMeridian.unity** in Unity 6000.3.29f1 and press Play. The locally built Windows player is **Builds/Windows/Vroom.exe**. Keep the rest of its folder beside it. The player works without Blender, Godot, or either MCP server.

## Drive and explore

You start by the market stalls in Port Meridian. Press **F** to get out. Cross the road toward the lit Sunpier Market entrance and press **E**. Walk to the counter and press **E** to shop. Hold **F** there to rob the till instead. Either door leads back to a real street. Police who saw you arrive can wait at the entrance.

Press **M** for the city directory. Select a destination with **W/S** or the arrows and **Enter**. A white dot and compass point the way. **Esc** closes the menu. An active job takes priority over a destination.

Graphics default to **High**. Switch to **Performance** in the pause menu for a lower render scale, shorter shadow distance and lighter real-time reflections.

| Keys | Action |
| --- | --- |
| WASD or arrows | Walk or drive |
| Mouse | Look on foot, or hold right mouse to orbit the car |
| F | Exit a stopped car or get back into a familiar vehicle |
| Hold F | Take an unfamiliar car, or rob the market at the counter |
| E | Use a door or counter, ride the wheel, or start the optional sprint at South Bridge |
| Shift / Space | Run / jump outdoors. Space applies the handbrake in a car |
| J / K | Strike / dodge outdoors on foot |
| T / left mouse | Draw or holster the Pulse / fire while drawn |
| B | Surrender during a search |
| G | Toggle the guide to six gold records |
| R | Get unstuck nearby, or recover on the sprint line |
| M or Esc | Pause, find work, set a destination, save, switch profiles or quit |
| Enter / Tab during sprint | Restart / leave the race |
| V / H / L / Tab in Sandbox while driving | Change car / travel to Sierra Pass / change the lighting / return to Sunpier |

### Your neighborhood

- Visit the market for food, deliveries and a stall that pays income. An alarm closes the shop temporarily. Lose sight of the patrol or surrender. Longer pursuits can bring backup, a roadblock and air support.
- Rent a room or buy an apartment at Motel 07. Change your jacket, rest or visit the suite. Take the Tide Hotel elevator to the roof. Residential lobbies connect the street to the alley.
- Walk up to the Waterfront Garage counter to manage the last car you drove. Repair or paint it, store it, sell a stolen car or buy a vehicle. Look for the mint marker when you leave. The patrol livery is fixed.
- Get treatment at the clinic. After an arrest, visit the police desk to retrieve an impounded personal car. The market, motel, garage, hotel, clinic and station have colored map dots.
- Choose taxi, delivery, towing or courier work from **M**. Stop on the white dot in a legal vehicle. Jobs have no time limit. Stealing a car or attracting police pauses work. End a job from the menu.
- Follow the waterfront west for an optional confrontation near the freight yard. Drive north along the highway for the Sierra lodge. Collect all six records to unlock a reusable gold finish.

### Saves and play styles

**City Life** remembers your location, vehicle history, money, property, clothing, job, alert status and shop closure. The separate **Sandbox** profile has unlimited spending, vehicle switching, travel shortcuts and a police toggle in **Sandbox tools**. Switch back from the same menu. Both profiles save locally on major actions, periodically during roaming and on quit. On Windows the files are under %USERPROFILE%/AppData/LocalLow/Vroom/Vroom. An indoor save resumes by the exterior entrance. Live pedestrian movement and exact pursuit positions reset.

## Scene sources

[promenade.py](../art/promenade.py) generates the rider parts, market, observation wheel, cabins, record and Sunpier collision footprints. Unity imports these with the city. The rider uses procedural joint animation and the traffic handoff preserves the vehicle object. Pedestrian paths and driver exits are simulated, with a brief camera transition when changing vehicles.

The newer interior and vehicle kits are loaded at runtime. [Venues.blend](../art/Venues.blend) contains the linked room, storefront and lodge models. Run Blender 5.2 in background mode with --factory-startup --python-exit-code 1 -P art/venues.py to regenerate that file, Assets/Resources/Venues.bytes and VenueLayout.json. Regeneration replaces manual edits. [Customs.blend](../art/Customs.blend) contains the enhanced cars, articulated actors, aircraft and props. Export edits with Blender -b art/Customs.blend -P art/customs.py. Use art/PortMeridian.blend as input instead to rebuild the kit from the original models. Keep the original mesh names and pivots.

[District.cs](Assets/Meridian/District.cs) binds the kits at startup. The entrances use the existing scene collider footprints. Interiors reuse floor plans on a separate stage, with a first-person view and indoor shading. The hotel terrace is placed above its building. [CityLife.cs](Assets/Meridian/CityLife.cs) manages profiles and ownership. [Law.cs](Assets/Meridian/Law.cs) and [WestQuay.cs](Assets/Meridian/WestQuay.cs) handle pursuits and street encounters.

The original city and vehicles are in [PortMeridian.blend](../art/PortMeridian.blend). The original vehicle kit is [Vroom.blend](../art/Vroom.blend). The updated car meshes are in the Port Meridian scene. [StreetTree.blend](../art/StreetTree.blend) and [SierraFir.blend](../art/SierraFir.blend) hold the detailed trees. Unity uses their transparent canopy renders on crossed planes to keep forest geometry manageable. The current scene already contains Unity meshes, including separate wheel pivots. Buildings are exterior models. The distant Sierra backdrop in Blender is omitted from Unity so the streamed terrain can be driven.

1. To bring Blender edits over, open the Port Meridian scene and run [transfer.py](../art/transfer.py) as a file in Blender. It writes SourceArt/Meridian.bin.gz. Keep the scene, vehicle and wheel names intact. The layout generator [harbour.py](../art/harbour.py) also exports SourceArt/Obstacles.json. Update this file alongside hand-edited building or trunk positions to keep collision boxes aligned. Vertex colours encode albedo and the alpha channel selects the material treatment.
2. Save any open Unity edits. **Vroom → Import Port Meridian** rebuilds the generated scene and Baked assets. Keep hand edits in separate scenes or extend the builder before regenerating.
3. **Vroom → Build Windows** creates the standalone player. Unity resolves the editor packages from [manifest.json](Packages/manifest.json) on the first import. The standalone build runs independently of these tools.

## Terrain

The committed Relief.bytes file contains 1,024 × 1,024 little-endian unsigned samples at 511 units per metre. [terrain.gd](../art/terrain.gd) imports a seamless noise field into [Terrain3D 1.1.0](https://github.com/TokisanGames/Terrain3D) in Godot 4.5.1, then reads back heights using its [terrain data API](https://terrain3d.readthedocs.io/en/stable/api/class_terrain3ddata.html). To rebake, run [Bake-Terrain.ps1](../art/Bake-Terrain.ps1) with -Godot pointing to the console executable and -Addon pointing to the extracted terrain_3d add-on directory.

Highlands.cs combines the samples at two scales and orientations. It grades the road, lowers the bay and uses a pool of 49 meshes covering 2.24 km per side. Global coordinates use doubles. The camera, vehicles and landscape periodically move together around a new local origin. This is procedural streaming with a repeating source field. Road travel has no designed endpoint.

## Material and lighting sources

The texture library uses [Poly Haven CC0 assets](https://polyhaven.com/license). The city uses [asphalt](https://polyhaven.com/a/asphalt_02), [paving](https://polyhaven.com/a/concrete_pavement_02), [cast concrete](https://polyhaven.com/a/concrete_wall_004) and a [Kloofendal sky](https://polyhaven.com/a/kloofendal_38d_partly_cloudy_puresky). The landscape uses [grass](https://polyhaven.com/a/grass_ground), [aerial rocks](https://polyhaven.com/a/aerial_rocks_02) and the [island tree leaf textures](https://polyhaven.com/a/island_tree_02). The night lights and wet road are shader effects. Reflections use a moving cubemap with approximate building reflections on windows.

## Windows packaging

After building in Unity, run the following from the repository root in PowerShell on 64-bit Windows. The [packaging script](../tools/windows/Package.ps1) uses the .NET Framework compiler and compression libraries.

```powershell
.\tools\windows\Package.ps1
```

Under `VroomUnity\Builds`, the script writes `Vroom-Windows.zip`, a [launcher](../tools/windows/Player.cs) named `Vroom.exe` with the ZIP embedded, and `SHA256SUMS.txt`. The launcher unpacks each build once under `%LOCALAPPDATA%\Vroom\Players`. The ZIP also works on its own after extraction.

Run the packaged game checks from the repository root.

```powershell
.\tools\windows\VerifyCity.ps1
```

The script creates a new folder under .local for each run. It verifies 210 doors, vehicle handoffs, job payments, police responses, menu selection, keyboard movement, the optional sprint and other gameplay. It also checks that the test saved 1600 × 900 screenshots. The launcher exits after testing. Use the -CheckOnly and -OutputDirectory parameters to inspect an existing run.

## Optional editor connection

If two Blender MCP connectors need separate ports, [start-bridge.py](../art/start-bridge.py) starts the Antigravity MCP Connector v2 add-on on port 9877. Enable the add-on and stop its server before running the script in Blender. The other connector can keep port 9876.

## Windows gameplay captures

| Leaving the car | Sunpier Market |
| --- | --- |
| ![Player outside the car](../docs/sunpier-exit.png) | ![Market promenade](../docs/sunpier-market.png) |
| **Park** | **On foot** |
| ![Exploring the park](../docs/meridian-park.png) | ![Walking in Port Meridian](../docs/meridian-walk.png) |
| **Waterfront** | **Evening drive** |
| ![Waterfront](../docs/meridian-waterfront.png) | ![Port Meridian at night](../docs/meridian-evening.png) |
