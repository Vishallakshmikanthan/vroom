# Chennai · Madhava Lane

Launch **VroomUnity/Builds/ChennaiLiving/Chennai.exe** or press Play in **Assets/Scenes/Chennai.unity**. Arjun rents a flat in Triplicane. He starts with Rs 500, a sedan outside and a call from his best friend Madhavan.

Press **E** to walk out during the call. Explore as long as you like. Return on foot or press **Home**, then **Enter** for a free trip. Press **P** to call back, **Enter** to accept, then **E** outside by Madhavan. Walk south along the same pavement to Lakshmi Tea Stall, or drive there and get out. **E** at the stall starts breakfast. You can also ask Meenakshi next door for an introduction to Krishna Dispatch and work without accepting the invitation.

| Key | Action |
| --- | --- |
| P, O | Answer or call back, defer. P opens the journal after acceptance. An unanswered call becomes a missed call in 18 seconds of play. |
| Enter, Esc | Accept or continue, back out of the current screen |
| U | Switch English subtitles on or off. The original lines use Romanized Tamil and Tanglish. |
| Tab | Change view. Outdoors starts in third person. Interiors start in first person. The driver view hides the exterior shell. |
| M, N, X | Open the map outdoors, request directions to the current stop, cancel navigation or a fare. Search for **Madhava Lane** or **Marina route**. |
| Home, Enter | Return to the flat for free. Fares and timed runs stop. Invitations and deliveries remain available. |
| E, Y | Use the displayed interaction or door, use the secondary service at a stop |
| F, G | Enter or exit the car, offer a passenger a ride |
| 1, 2, 3 at home | Sleep until morning, shower, pay the Rs 80 phone bill |

Meals and rest each add 0.75 m/s to running speed. Showering and paying the bill add Rs 10 and Rs 15 per fare. A Rs 100 fuel top-up improves acceleration by 10%. Each bonus applies once per profile. None is required.

## Work

At Krishna Dispatch press **E** and choose a job with **1**, **2** or **3**. **Delete** on that board drops the active job. Each outcome pays once and leaves the other paths open. The first completion earns an office at dispatch and a GT at Durga Motors. Use **Y** on foot at either door.

* **Business** — Collect rice at Ganesha Groceries and deliver it to Annapurna Mess.
* **Racing** — Stop the car by Durga Motors and press **Y**. Pass Surya Fuel and reach Marina within 120 seconds. Leaving the car, spawning, flying, touring or running out of time resets the run. Retry at the garage.
* **Underworld** — Collect Vikram's ledger at Durga Motors and take it to Surya Fuel.

## Scene access

These are fictional gameplay sites on the existing Chennai street network. Coordinates are Unity X and Z in metres. The scene reuses the existing street shells. Dedicated workshop and fuel pump models would be new art.

| Site | Door or finish | Road access | Interior |
| --- | --- | --- | --- |
| Arjun's flat | 8053.27, 6756.86 | 8063.11, 6757.74 | Home with added furnishings |
| Meenakshi's door | 8052.92, 6765.68 | 8063.11, 6757.74 | Doorstep only |
| Lakshmi Tea Stall | 8048.67, 6678.83 | 8059.76, 6680.68 | Tea shop |
| Ganesha Groceries | 8048.92, 6682.50 | 8059.76, 6680.68 | Fruit market |
| Krishna Dispatch | 8035.66, 6504.09 | 8043.97, 6496.98 | Jobs outside, earned office inside |
| Durga Motors | 8269.54, 6468.22 | 8265.45, 6479.93 | Office and roadside car service |
| Annapurna Mess | 8316.61, 6467.36 | 8307.89, 6463.23 | Dining room |
| Surya Fuel | 8631.52, 6411.20 | 8637.25, 6399.65 | Office and roadside top-up |
| Marina finish | 8891.34, 6026.95 | 8891.34, 6026.95 | Road only |

## Checkpoints and verification

The single-player checkpoint **ChennaiLiving.json** lives in Unity's persistent data folder. It retains the last good version as **ChennaiLiving.json.bak**. The game resumes at home or outside the stall after breakfast. It saves decisions, deliveries, bonuses, balance, unlocks, car choice and subtitles. Traffic, exact roaming position, active fares, timed runs and weather reset on launch.

For a standalone regression run, pass **-livingTest** followed by an output folder to Chennai.exe. It uses a unique test checkpoint in that folder and logs **LIVING COMPLETE** with the failure count. The existing **-chennaiTest**, **-chennaiWeather** and **-chennaiRoadTest** switches still run the original scene checks in isolation.

The Windows x64 player passed 55 Round 1 checks on Unity 6000.3.29f1. These covered both call responses, returning on foot, meeting Madhavan, both breakfast routes, checkpoint reads, all nine access points, the drive to Marina, camera visibility, job outcomes, timeouts and free recovery. The existing road, weather and tour runs reported no failed checks. The new test saves camera renders. Hidden-window captures exclude the HUD.

The route probe uses the game's movement collision checks between road nodes. It checks static access. Live traffic can still block a particular approach. The race check advances a controlled timer along that path, so its result does not measure human difficulty. The 80-frame hidden-window samples at the lane, junction and Marina ran near the 90 fps cap. They are smoke checks only.
