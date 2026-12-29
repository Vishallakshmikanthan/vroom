# Chennai vehicle design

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
