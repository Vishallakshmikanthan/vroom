# Chennai streets and water

Traffic draws from [the showroom collection](Chennai-vehicles.md) as well as local vehicle types. [Traffic lights and horn responses](Chennai-signals.md) share pedestrian crossings with the street simulation.

| Crossing on the walking phase | Street planting |
| --- | --- |
| ![Pedestrians crossing on a red light for traffic](streets/Walk.png) | ![Crotons and ixora](streets/Ixora.png) |

![Pallavaram street trees and roadside planting](streets/StreetCanopy.png)

## Planting and motion

The street generator places rain trees, neem, ashoka, gulmohar, cassia, trumpet trees and coconut palms. Shrubs include croton and ixora. Ground planting uses grass clumps and tree pits. The shapes and planting mix are artistic approximations.

Wind moves the tips of branches and grass more than the trunks. Rain increases the sway. Nearby grass bends away from the player. An impact near a trunk triggers a brief, damped recoil through the foliage. The trunk stays rooted. Mapped trunks use collision geometry where the street generator adds it. Decorative planting is visual.

## Water

| Surf at Marina | Temple tank |
| --- | --- |
| ![Shallow water and breaking waves on the beach](streets/Marina.png) | ![Building reflections across a tank](streets/Tank.png) |

The sea uses three travelling wave trains, a displaced mesh near the shore, depth-dependent foam and a wake. Inland water uses smaller ripples and a low-resolution reflected view of the opposite bank. Reflections update periodically as the camera moves. These are real-time approximations. The game uses its underlying depth map for driving and walking.

The `-chennaiLite` launch option reduces planting distance and skips the displaced sea grid and reflected bank camera. The surface shader still runs.

## Player checks

Launch the Windows player with one option and an absolute output directory. Each check captures game views, writes a summary to the player log and exits.

| Option | What it checks |
| --- | --- |
| `-chennaiRoaming` | Catalogue rotation, unique active cars, traffic meshes, simulation time and selected vehicle finishes |
| `-chennaiSignals` | Green, amber, red, stopping distance, crossings, pedestrian movement and horn response |
| `-chennaiPlanting` | Trees, flowering canopies, grass and ornamental borders |
| `-chennaiWaterReview` | Coastline, rivers, tanks and wake |
| `-chennaiStudy` | Frame samples in dry and wet weather at 11 locations |
