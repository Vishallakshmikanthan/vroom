# Vroom · Port Meridian

Open **Assets/Scenes/PortMeridian.unity** in Unity 6000.3.29f1 and press Play. The locally built Windows player is **Builds/Windows/Vroom.exe**. Keep the rest of its folder beside it. The player works without Blender, Godot, or either MCP server.

## Drive and explore

The game opens in free roam beside Sunpier Market. Stop and press F to step outside. Use the mouse to turn the third-person camera, then walk up to a parked car or stand beside a traffic lane. Drivers slow down near you. Press F when the prompt appears to take the driver's seat. The previous car stays where you left it for this session. The mint map marker shows your most recent ride.

Follow the blue marker to the observation wheel. Walk up to the Sunpier entrance and press E for a 36-second ride over the waterfront. Press E again to leave early. Use L to see the city lights. Find six gold records around Port Meridian to turn your current car gold. The guide shows the direction and distance to the nearest remaining record. Progress and vehicles reset when the game closes.

Explore the alleys, park lawns and surrounding hills. Solid obstacles, the harbour and bridge barriers limit travel. Buildings have exterior models only.

| Input | Action |
| --- | --- |
| W / S or up / down | Accelerate, brake and reverse |
| A / D or left / right | Steer |
| Right mouse drag | Look around the car |
| F | Exit when stopped or take the nearest available vehicle |
| E | Board or leave the observation wheel |
| G | Toggle the record guide and map markers |
| WASD, mouse, Shift | Walk, look around and run |
| Space | Handbrake in a car or jump on foot |
| V | Cycle the coupe, civilian sedan and patrol car |
| L | Switch between daylight and evening |
| H | Jump to Sierra Pass |
| R | Recover on the highway or the optional racing line |
| Esc | Pause or resume |
| Enter | Opt into the Meridian Sprint while driving |
| Tab | Leave the sprint or return to Sunpier from free roam |

The highway continues north and south. The island, city and marina occupy one part of a much larger streamed landscape. The optional sprint passes seven checkpoints and ends back on the bridge.

## Scene sources

[promenade.py](../art/promenade.py) generates the rider parts, market, observation wheel, cabins, record and Sunpier collision footprints. Unity imports these with the city. The rider uses procedural joint animation and the traffic handoff preserves the vehicle object. Pedestrian paths and driver exits are simulated, with a brief camera transition when changing vehicles.

The editable city and vehicles are in [PortMeridian.blend](../art/PortMeridian.blend). The original vehicle kit is [Vroom.blend](../art/Vroom.blend). The updated car meshes are in the Port Meridian scene. [StreetTree.blend](../art/StreetTree.blend) and [SierraFir.blend](../art/SierraFir.blend) hold the detailed trees. Unity uses their transparent canopy renders on crossed planes to keep forest geometry manageable. The current scene already contains Unity meshes, including separate wheel pivots. Buildings are exterior models. The distant Sierra backdrop in Blender is omitted from Unity so the streamed terrain can be driven.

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

To run the scripted gameplay checks and capture 1280 × 720 screenshots, choose an empty output directory and run the packaged launcher with the test switch.

```powershell
$captures = Join-Path $PWD '.local\playtest'
Start-Process -FilePath '.\VroomUnity\Builds\Vroom.exe' -ArgumentList "-vroomTest `"$captures`"" -Wait
Select-String -Path "$captures\player.log" -Pattern 'SUNPIER (pass|failed)|VROOM RACE|Exception'
```

Look for eleven Sunpier passes, no failures or exceptions, and a race finish at gate seven. The player exits when the run ends.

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
