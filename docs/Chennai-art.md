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

## Model kit

`art/chennai.py` builds the landmark scene. `art/streetkit.py` creates mesh modules for six shop trades with two layouts each, twelve window and balcony assemblies and five vehicles. The program exports them alongside the landmarks in Models.gz. The Unity runtime draws nearby modules in the perspective of each facade. The earlier Frontages.png sheet is unused. Shop sign lettering and general surface materials still use textures. These are illustrative exteriors with shallow shop displays. The models do not reproduce individual properties or store inventories.

`art/mapicons.py` renders the landmark models from an elevated angle against transparency. The guide places them beside their map pins and provides direct routing.
