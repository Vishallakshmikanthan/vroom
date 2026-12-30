# Chennai workplaces

Press **M → Workplaces**. Choose **Hubs**, **Software**, **Industry** or **South · 3D**, or replace the search text with a company and area. Select a park and open **Companies** to browse the organisations listed there. A search for **IBM Manapakkam** opens DLF Cybercity. **TCS Tharamani** finds listings at TIDEL and Intellion Park. Try **Freshworks Perungudi**, **HCL Guindy**, **Ashok Leyland Ennore** or **ICF Perambur**.

For a destination in the driving map, **Drive there** follows the existing motor network. **Spawn there** uses road access. The card reports the remaining distance to the actual pin. **View workplace** frames the building or park. **View area** is available when a specific roof could not be matched. **F** returns to the car. Street and interior options retain their original door assignments.

| Perungudi · World Trade Center | Pattabiram · TIDEL Park |
| --- | --- |
| ![Copper fins and twin towers](workplaces/WorldTradeCenter.png) | ![Garden, trusses and curtain wall](workplaces/Pattabiram.png) |
| Siruseri · TCS | Estancia · Zoho |
| ![Siruseri central atrium and paired canopies](workplaces/Siruseri.png) | ![Curved office blocks at Estancia](workplaces/Estancia.png) |

These are Windows player captures. Reference photos informed the shape, materials and colours. No downloaded photo is used as a building face.

## Coverage

The [city directory](Chennai-employment.csv) has **1,362 rows**. Search includes multiple branches, park and tower names, alternative names for the same site, and organisations sharing a campus. These counts describe directory entries. The data cannot establish how many distinct firms operate in Chennai today or which are hiring.

| Layer | Count | What it measures |
| --- | ---: | --- |
| City locations | 1,006 | Includes the existing 975 office, commercial complex, industrial and workshop entries, three landmark or alternate entries and 28 additional OSM places |
| Building or campus views | 761 | Entries linked to a mapped roof, group of buildings or the existing TIDEL landmark |
| Area views | 245 | No confirmed building match in this layer |
| Building records | 2,795 | Distinct existing footprints given 3D exterior geometry, including multi-building sites |
| Company listings | 356 | Organisations linked to 19 sites, including 166 IIT Madras Research Park clients |
| [Southern sites](Chennai-south.geojson) | 24 | Separate orbit views with 844 building outlines including surrounding context |

Use **South · 3D** to visit sites in Siruseri, Navalur, Estancia and Potheri. Drag to orbit the model, scroll to zoom and press **Esc** to return. Preview sites keep their projected coordinates beyond the last road tile. They cannot be driven to, selected for a fare or used as spawn points.

The software filter uses industry tags, source categories, company names and aliases. It can miss companies with generic names and include other technical businesses. A company at a park shares its site pin and camera unless it has an independent mapped entry. No floor or suite is inferred. Older listings may describe previous tenants or former brands. Neighbourhood labels outside the curated sites generally use the nearest mapped locality. Some large sites, particularly the port, are far from public roads.

## References

The [employer table](../tools/chennai/employers.csv) identifies the source of each association. The directory is an offline snapshot. Confirm current addresses with the employer before visiting.

| Source label | Evidence |
| --- | --- |
| IITMRP | [IIT Madras Research Park R&D client directory](https://respark.iitm.ac.in/rd-client-directory). Sectors are shortened for the guide. |
| TIDEL 2023 | [TIDEL technical bid, Annexure II, pp. 81–82](https://www.tidelpark.com/manage/uploads/file/insurance-technicalbid.pdf#page=81). Repeated units are grouped. |
| MEPZ archive | [MEPZ operational units, Annexure II](https://mepz.gov.in/wp-content/uploads/2025/04/RTI_389_Ann-2.pdf). Historical selections from DLF, MEPZ Tambaram and Shriram Gateway. |
| SEZ units | [MEPZ 2021 SEZ unit register, p. 17](https://mepz.gov.in/PDFs/List%20of%20SEZ%20Units-9.6.2021.pdf#page=17). The original PDF was indexed but the old download link now returns 404. |
| DLF 2020 | [DLF Cybercity Chennai newsletter, p. 10](https://www.dlf.in/pdf/Newsletter_Chennai.pdf#page=10) |
| Olympia, Amazon, Intellion | [Olympia Technology Park](https://www.olympiagroup.in/olympia-technology-park/index.html), [Amazon offices](https://www.aboutamazon.in/workplace/corporate-offices), [Intellion Park](https://www.intellion.in/commercial-projects/chennai/park) and [the former Ramanujan name](https://media.tatarealty.in/investor-documents/October2025/Unu49mxlLvS6Ol5r2HbX.pdf#page=2) |
| ELCOT site | [Wipro site list](https://www.wipro.com/content/dam/nexus/en/investor/corporate-governance/policies-and-guidelines/iso-certificates/isoiec-277012025-privacy-information-management-system.pdf#page=8) and OSM campus labels |
| Park directory | Supplementary historical associations from the [list of tech parks in Chennai](https://en.wikipedia.org/wiki/List_of_tech_parks_in_Chennai). These have lower confidence than direct employer listings. |

Exterior studies include [Brigade’s WTC photographs](https://www.brigadegroup.com/commercial/projects/chennai/world-trade-center), [TIDEL Pattabiram’s project sheet](https://www.tidelpark.com/manage/uploads/file/pdf-tidel-projects-2_compressed.pdf#page=2), [DLF’s Chennai aerial](https://www.dlf.in/pdf-copporate/October-30-Schedule-of-Earnings-Webcast.pdf#page=26), [IITMRP’s annual report](https://respark.iitm.ac.in/documents/IITMRP%20Annual%20Report.pdf#page=5), [Edifice’s Ramanujan project](https://www.edifice.co.in/Images/Project/PDF/Edifice_Ramanujan_IT_City.pdf), [NCC’s Siruseri construction feature](https://ncclimited.com/magazine/samashti-issue-60.pdf#page=40) and [the Zoho campus cover photo](https://security.gallagher.com/-/media/Bynder/Security/Document/Case-Study/Zoho-Case-Study-original.pdf#page=1). Windows, roof equipment, planting, materials, floor heights and entrances are interpretations. Most buildings use shared designs fitted to their footprint.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The [map credits](../VroomUnity/Assets/StreamingAssets/Chennai/MapCredits.txt) cover Google Open Buildings, ESA WorldCover, the ODbL geographic data and artwork licences.

## Rebuild and verify

Keep the generated JSON files in StreamingAssets. The player needs no network connection. After the [city](Chennai.md), [directory](Chennai-places.md) and [college](Chennai-campuses.md) bakes, use the same local extract and Python environment, including Shapely 2.1 or newer and mapbox-earcut.

```powershell
python tools/chennai/workplaces.py
python tools/chennai/south_parks.py
python tools/chennai/check_workplaces.py
python tools/chennai/check_routes.py
python tools/chennai/check_destinations.py --source
```

The compiler converts longitude and latitude to metres east and north of 80.2° E, 13° N. It tests point containment and area coverage against the shipped roof rings. It protects teaching blocks and other specialised buildings and assigns each exterior once. Positive IDs are byte offsets in World.bin and negative IDs address Districts.bin. Cameras can be shared across aliases. The original road nodes, landmark order and street IDs remain in place.

Build with **Vroom → Build Chennai for Windows**. Run the player with `-batchmode -force-d3d11 -chennaiWorkplaces <absolute-output-folder> -logFile <absolute-log-path>`. Look for 16 frames and `WORKPLACES COMPLETE errors=0`. Repeat with `-chennaiLite`. The review checks searches, all tenant links, representative routes and views, entry to the regional viewer and return to the original drive.
