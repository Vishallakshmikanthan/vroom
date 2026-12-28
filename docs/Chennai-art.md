# Chennai · Visual references

These are photo references for the Blender modelling and street materials. The photographs are not packaged with the game. Blender and Unity geometry approximate the details visible in these views. Repeated storefronts are illustrative, with Tamil and English labels added separately.

| Place | Reference photographs | Details studied |
| --- | --- | --- |
| T. Nagar | [Ranganathan Street](https://commons.wikimedia.org/wiki/File:RanganathanStreet_April2023.jpg), [Pondy Bazaar](https://commons.wikimedia.org/wiki/File:Pondy_Bazaar_01.jpg), [shopping street at night](https://commons.wikimedia.org/wiki/File:Chennai_Shopping.jpg) | Closely spaced shops, merchandise, projecting signs and shade awnings |
| Chennai Central | [Station](https://commons.wikimedia.org/wiki/File:Chennai_Central.jpg), [panorama](https://commons.wikimedia.org/wiki/File:Chennai_Central_Station_panorama.jpg) | Paired arches, roof trim, clock and canopy |
| Ripon Building | [Street elevation](https://commons.wikimedia.org/wiki/File:Ripon_Building_Chennai.JPG) | Central entrance, parapet, cornices and columns |
| Marina | [Lighthouse](https://commons.wikimedia.org/wiki/File:Chennai_Light_House.jpg) | Ventilation screens and lantern railings |
| Elliot’s Beach | [Karl Schmidt Memorial](https://commons.wikimedia.org/wiki/File:Schmidt-Memorial-2.JPG) | Plaque, steps and lattice panels |
| San Thome | [Basilica](https://commons.wikimedia.org/wiki/File:Santhome_Basilica.jpg) | Gothic pinnacles, lancets and spire |
| Mylapore | [Kapaleeshwarar Temple](https://commons.wikimedia.org/wiki/File:Mylapore_Kapaleeshwarar_temple_facade.jpg) | Gateway tiers, finials and projecting niches |

## Additional exteriors

[Landmark geometry](../art/landmarks.py) and the [placement table](../art/chennai-sites.csv) separate the shape of each model from its location and camera. The source column identifies an atlas entry. The footprint column records a reference feature where available. Some entries are points or approximate areas. Ground plans are simplified to fit the driving map.

| Models | Reference details |
| --- | --- |
| Civic buildings | The asymmetric tower of [Victoria Public Hall](https://en.wikipedia.org/wiki/Victoria_Public_Hall), the paired towers of the [General Post Office](https://en.wikipedia.org/wiki/General_Post_Office,_Chennai) and the dome and arcades of the [Madras High Court](https://en.wikipedia.org/wiki/Madras_High_Court) |
| Railway and university buildings | The entrance and roofline of [Egmore Station](https://en.wikipedia.org/wiki/Chennai_Egmore_railway_station) and the corner towers of [Senate House](https://en.wikipedia.org/wiki/Senate_House_(University_of_Madras)) |
| Monuments and towers | The chariot and wheels at [Valluvar Kottam](https://en.wikipedia.org/wiki/Valluvar_Kottam) and the spiral at [Anna Nagar Tower Park](https://en.wikipedia.org/wiki/Anna_Nagar_Tower_Park) |
| Contemporary buildings | Glazing and floor bands at [TIDEL Park](https://en.wikipedia.org/wiki/Tidel_Park) and stepped volumes at [Anna Centenary Library](https://en.wikipedia.org/wiki/Anna_Centenary_Library) |
| Temples | Gateway profiles at [Triplicane](https://en.wikipedia.org/wiki/Parthasarathy_Temple,_Triplicane) and [Thiruvanmiyur](https://en.wikipedia.org/wiki/Marundeeswarar_Temple). Towers share simplified ornament and figure designs. |

The George Town twin temples are an estimate. The [street and entrance description](https://www.newindianexpress.com/cities/chennai/2017/may/09/name-of-namma-ooru-comes-from-this-temple-1603009.html) and [shared tank account](https://chennaimadras.blogspot.com/2009/09/town-temple-twin.html) help locate the complex. The nearby mapped building used for placement still needs confirmation. Other uncertain details include rear elevations, roof outlines and the arrangement of shrines within temple courts.

## Model kit

`art/chennai.py` builds the landmark scene. `art/streetkit.py` creates mesh modules for six shop trades with two layouts each, twelve window and balcony assemblies and eight street vehicles including the sedan body. The MTC bus is built in `art/chennai.py`. The program exports them alongside the landmarks in Models.gz. The Unity runtime draws nearby modules in the perspective of each facade. The earlier Frontages.png sheet is unused. Shop sign lettering and general surface materials still use textures. These are illustrative exteriors with shallow shop displays. The models do not reproduce individual properties or store inventories.

`art/mapicons.py` renders the landmark models from an elevated angle against transparency. The guide places them beside their map pins and provides direct routing.
