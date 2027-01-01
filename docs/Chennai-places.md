# Chennai street directory

Press **M** and enter a name, area, mapped street or category. For a quick shopping run, try **Max Chromepet**, **Trends Chromepet** and **Pantaloons Chromepet**. Search also accepts **Chrompet**. Try **Pothys T Nagar**, **Saravana Stores Padi**, **Bilal Triplicane**, **PVR Cinemas VR** or **Ashok Pillar bus stop** elsewhere in the city.

Select a result to drive or spawn nearby. **View street** places the camera in flight facing the shop or stop. Press **F** to return to your car. **Explore inside** opens an interpreted room where available. You can also approach the doorway on foot and press **E**. Press **E** or **Esc** to leave.

At 8× zoom and above, hover over a coloured pin to read its name and click to select it. Search shows matching pins at any zoom. Green marks bus stops and termini, pink marks cinemas blue marks apartments, purple marks offices and industry, and amber marks other destinations. Use the results list when several pins overlap.

Try **VR Mall Chennai**, **Express Avenue**, **Phoenix Marketcity Velachery** or **Spencer Plaza**. Search **Starbucks Phoenix** to select a tenant, then choose **View mall** to see the common entrance. For another side of the city try **Casagrand Asta**, **Cognizant**, **Alpha Industries** or **A2B Perambur**.

![Windows player views of malls, local businesses and apartments](chennai-frontages.jpg)

![Windows player views of the cinema and restaurant interiors, Ashok Pillar stop, Mount Road Bilal, Pothys, PVR Cinemas, Trends, Pantaloons, Saravana Stores and Max](chennai-directory.jpg)

## What the player loads

The [shop and dealer overlay](Chennai-showrooms.md) adds named walls and dealer displays, and hides generic trade labels from name searches. The counts below describe the base directory of 15,071 entries before this overlay. The street compiler adds 13,753 places and updates 89 existing entries. Search hides six older references to the same premises while retaining their route IDs.

| Selected categories | Mapped entries | Named walls |
| --- | ---: | ---: |
| Shops, fashion, jewellery, showrooms and shopping centres excluding malls | 3,588 | 2,222 |
| Restaurants, cafés and food counters | 1,451 | 934 |
| Malls | 22 | 22 |
| Cinemas and theatres | 110 | 87 |
| Apartments | 632 | 581 |
| Offices and commercial complexes | 783 | 612 |
| Industry and workshops | 192 | 89 |

The game places 8,152 frontages on building walls and 2,175 separate roadside signs. It also builds 905 full bus shelters and 28 compact stop signs for 995 transit pins. Each wall faces a nearby road. A point within an existing roof gets priority over placing it on a neighbouring building. Shorter storefronts on long walls are positioned along the edge toward the pin. A roadside sign can sit up to 12 metres from its pin. Some locations only have a pin.

The compiler links 208 tenants to 18 mall footprints by point containment. Up to six appear in each arcade. Another 142 tenants without individual wall space can use the mall entrance. The arcade represents a selection of stores, and floor numbers and shop bays are illustrative.

The [artwork index](../VroomUnity/Assets/StreamingAssets/Chennai/Logos.json) lists 156 separate marks and their source URLs. The directory matches logos to 1,544 entries, including 1,009 named walls. The player also uses marks for rail stations, airport terminals and selected landmarks. Sources include the [VR Chennai store directory](https://vrchennai.com/), [dining directory](https://vrchennai.com/Home/Dine), company websites and Wikimedia files. The [VR Chennai gateway](https://swarajyamag.com/magazine/vr-chennai-fusing-the-past-with-the-present-and-the-future), [Phoenix Marketcity entrance](https://www.crest.in/phoenix-marketcity-chennai) and [Spencer Plaza facade](https://www.magicbricks.com/blog/spencer-plaza/130021.html) informed the game geometry. Marks belong to their respective owners. No redistribution permission or endorsement is implied. Review artwork rights before publication.

The source for 13,841 pins is the project's [OpenStreetMap extract](https://download.openstreetmap.fr/extracts/asia/india/), © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The extra Mount Road Bilal pin uses the [restaurant listing and coordinates](https://indiarestros.com/r/mount-road-bilal-royapuram-7a1f870m4b) and [Triplicane address](https://www.district.in/dining/chennai/mount-road-bilal-kebabs-and-biryani-triplicane). The Akkarai branch comes from OSM. The [satellite map](chennai-satellite.png) shows the underlying height and land-cover data. Of the named walls, 626 use [Google Open Buildings](https://sites.research.google/gr/open-buildings/) outlines and 7,526 use the base map. See the [geographic data credits](../VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt).

Branch references include [Pothys](https://www.pothys.com/pages/store-locator), [Super Saravana Stores](https://www.supersaravanastores.com/blank-1), [Max](https://stores.maxfashion.in/max-chromepet-chennai-gst-road-chromepet-chennai-max-shopping-centre-lakshman-nagar-chennai-105571/Home), [Pantaloons](https://stores.pantaloons.com/pantaloons/stores-in-chennai/stores-in-chromepet/pantaloons-in-chromepet-chennai--c6a09db6-0673-44f2-8b57-a73636b2316f/home) and [PVR at VR Chennai](https://www.vrchennai.com/Home/ShopDetails/1). [Pothys](https://www.masterlinestructures.com/), [Bilal](https://mindtrip.ai/restaurant/chennai-madras-tamil-nadu/mount-road-bilal/re-GuthOulH) and [bus shelter](https://tamil.oneindia.com/news/chennai/bus-stands-and-stops-are-going-to-be-changed-completely-in-chennai-in-next-3-months-660379.html) photos informed the colours and street details. The player combines original geometry, signs and third-party artwork. It works offline.

## Limits and checks

The compiler uses named points and mapped areas in the playable crop. It skips names without an ASCII rendering, so Tamil-only names can be missing. Nearby names can repeat on opposite platforms or at different branches. Most areas are the nearest neighbourhood centre. Some place names may be out of date. A shop inside a mall can appear on its outside wall. Sign colours, doorways, shop windows, interiors, platform positions and camera angles are approximations. Complex streets may have obstructed views.

Route endpoints use the connected motor graph. The median straight-line distance from road access to a new pin is 15.1 m and the 90th percentile is 54.5 m. Remote locations inside large sites can be over a kilometre from a road. The map displays this distance before travel.

Run the [map regeneration steps](Chennai.md#regeneration) before rebuilding the directory. The two reference scripts supplied with this request use a different origin. The directory compiler uses the game's projection and existing extract, without making a second copy of the city. Run `python tools/chennai/extract.py .local/tn.osm.pbf --directory` and `python tools/chennai/destinations.py` after changes to the world, districts, grounds, transport sites, routes or original directory. Keep the resulting `Destinations.json` with those assets. A positive record identifies a World.bin offset and a negative record identifies a Districts.bin offset.

Run `python tools/chennai/check_destinations.py` to check the packaged graph, wall endpoints and orientations, placement uniqueness, stop spacing and brand coverage. For a visual check, launch the player with `-chennaiPlaces <absolute-output-folder> -logFile <absolute-log-path>`. It tests search, routes, street views, interiors and a map click. Check for 23 PNGs, the completion message **CHENNAI PLACES COMPLETE** and no failed checks or exceptions.

Use `python tools/chennai/check_destinations.py --source` to verify map pins against the local extract. Run `python tools/chennai/venue_map.py` to create the standalone **Chennai Map.html** alongside the ChennaiStreets build. The map covers the 13,842 directory records and 62 tour landmarks. Select a pin for coordinates, an OpenStreetMap link and an artwork source where available. The white circle marks the venue. An orange square marks the wall or sign where present.

The checked-in logo atlas and index are runtime assets. To change artwork, use `tools/chennai/brands.py` for name matching and `tools/chennai/pack_logos.py` for packaging. Place approved transparent PNGs and their source URLs at `.local/branding/raw/<key>.png` and `.local/branding/raw/<key>.url`. The player never fetches logos over the network.
