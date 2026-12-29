# Exploring Chennai's colleges

Press **M** and search for **Sairam** or **Sai Ram**. Select **Sri Sairam Engineering College** first. **View campus** looks over the water garden. **Aerial view** shows both courtyards. **Walk here** puts you in front of the portico. **Drive there** follows the in-game roads from your car.

![The engineering college, reflecting pool and veena sculpture in the Windows build](campuses/Sairam.png)

| Engineering college from above | Institute of Technology |
| --- | --- |
| ![Courts and campus roads](campuses/Sairam-aerial.png) | ![Institute of Technology entrance and roundabout](campuses/SairamInstitute.png) |

## How the Sairam buildings were made

The [west block](https://www.openstreetmap.org/relation/10230998) and [east block](https://www.openstreetmap.org/relation/10230999) have interior courts. The game builds separate ranges around these openings. It uses the mapped orientation and stepped ends, with some corners simplified into straight runs. The [National Science Day brochure](https://sairamit.edu.in/wp-content/uploads/2022/02/NATIONAL-SCIENCE-DAY-INVITATION-1-1.pdf#page=4) and [conference brochure](https://www.icpects2026.com/BROCHURE.pdf#page=4) informed the cream portico, pediment, glazed entrance, palms, fountain and Saraswati sculpture. The reference material was available through indexed photo descriptions. The geometry, planting, floor heights and lighting are estimates.

The [Institute of Technology](https://sairamit.edu.in/wp-content/uploads/2024/08/SIT-PG-BIG-DATA-SYLLABUS-BOOK-19-08-24.pdf#page=122) uses a grey and white exterior around [a deep internal court](https://www.openstreetmap.org/relation/10232013). A central passage leads from the roundabout. The [Siddha Medical College photograph](https://sairamsiddha.edu.in/wp-content/uploads/2019/03/WOMENS-DAY-SIDDHA-MAGAZINE-2023-1-compressed.pdf#page=28) informed three storeys of arched balconies, yellow borders and the glazed centre. The [Polytechnic](https://www.openstreetmap.org/way/740619001) has two long parallel wings and a cross block. Its finishes and garden layout are illustrative.

The game's motor network includes the campus service drives and an added 17 m connector across a gap in the map. The real service drives are tagged private. This route is for gameplay only. The four destination cameras, route endpoints and walking approaches are separate. The generic group pin and duplicate engineering building names are excluded from search.

## What the map covers

The [directory audit](Chennai-campus-coverage.csv) lists **333 source entries** in the playable map, including aliases, individual departments, campus facilities and 12 added directory entries. The number of entries is larger than the number of distinct colleges.

| Map evidence | Entries | In-game treatment |
| --- | ---: | --- |
| Building | 141 | An identified roof or a point inside that roof |
| Campus | 149 | A mapped block in the campus area, usually the largest available block |
| Landmark | 8 | An existing named landmark or one of its aliases |
| Boundary | 18 | An overhead view of the area |
| Point | 17 | An overview centred on the recorded pin |

The CSV records the map match before the hand-built models and duplicate filtering are applied. **View area** is used where a distinct building could not be verified. No neighbouring wall is given the college name. A campus view can show a teaching wing without identifying it as the administration building.

The compiler found **2,595 eligible building records** in 168 mapped areas or individual sites. It leaves 57 other records with their existing school, hospital and other uses. Special campus models take priority at their assigned locations. The other buildings retain the city mesh footprints and use shared architectural details such as shaded corridors, parapets, windows, entrance canopies and night lighting. Out-of-map sites, exact architectural plans and room-by-room interiors are outside this coverage.

## Other campus references

| Campus | Details used |
| --- | --- |
| [Presidency, Loyola and Madras Christian College](Chennai-historic-colleges.md) | Clock dome and portico at Presidency, church at Loyola and the colonnaded main block at MCC |
| [College of Engineering, Guindy](https://commons.wikimedia.org/wiki/File:Ceg_red_building.jpg) and [University of Madras](https://commons.wikimedia.org/wiki/File:Madras_clocktower.jpg) | Projecting brick and cream entry, clock faces and roof lanterns |
| [IIT Madras](https://heritage.iitm.ac.in/photographs/gajendra-circle-and-the-administrative-building) and [main gate](https://commons.wikimedia.org/wiki/File:IIT_Madras_campus_main_gate.jpg) | Administration block, entrance and paired elephants at Gajendra Circle |
| [Sathyabama](https://sist.sathyabama.ac.in/website/download/Sathyabama%20Institutional%20Development%20Plan_2026-2030.pdf#page=4) | Domed corner pavilions, arcades and double gateway |
| [Women's Christian College](https://wcc.edu.in/wp-content/uploads/2022/Handbook-2022-2023.pdf#page=1) and [Stella Maris](https://www.openstreetmap.org/way/28207796) | Doveton House columns and tile roofs, Stella Maris main block with projecting ends |
| [Panimalar](https://panimalar.ac.in/assets/pdf/NEWSLETTER.pdf#page=1) and [Crescent](https://crescent.education/wp-content/uploads/2023/09/Best-Practices-19_20.pdf#page=1) | White arcades at Panimalar and pointed upper openings above horizontal glazing at Crescent |
| [Easwari](https://12512380909996160319.googlegroups.com/attach/25596857c57774/brochure-apr.pdf?part=0.1&vt=AF4Y-qVEck0vtBzc907zIG0wsfHislef9fb9v2-bQ49LYYgnlsOVpfSDLIS5ze1n602mjPSvplm9_b7ClNSaXFcLnZmWAPv7brsddZuMTejObRfkCfu5rQk#page=1), [Jeppiaar](https://jeppiaarcollege.org/AICTE%20MANDATORY/Admission%20Prospectus%20-%20Policy%20-Original%20Docs%20retention%20-%20%20Fee%20Details-converted.pdf#page=3) and [St Joseph's](https://www.stjosephs.ac.in/Department%20Brochure/Infrastructure%20Brochure%202026-2027%201.pdf#page=1) | Cream walls at Easwari, glass bands at Jeppiaar and pale outer walls at St Joseph's |
| [KCG](https://kcgcollege.ac.in/wp-content/uploads/2026/03/KCG-Brochure-2026.pdf#page=12) and [Velammal](https://static.collegedekho.com/media/institutes/prospectus/Velammal_Engineering_College_VEC_Chennai_brochure.pdf#page=1) | Brick panels and vertical red sections between balcony runs |
| [MIT Chromepet](https://www.mitindia.edu/src/assets/MIT_Brochure.pdf#page=5) and [Queen Mary's](https://drive.queenmaryscollege.edu.in/api/v1/file-entries/13264?password=null&shareable_link=368&thumbnail=#page=1) | Ochre plaster and white columns at MIT, white balconies at Queen Mary's |
| [The New College](https://thenewcollege.edu.in/uploads/SSR_reports/2807220833599.%20Physics%209.%2027-02-2021-Research%20Day%20-%20Dr.%20S.%20Gunasekaran.pdf#page=2), [Vivekananda](https://rkmvc.ac.in/wp-content/uploads/2023/08/AI-International-Conference-Brochure.pdf#page=1) and [Indian Maritime University](https://www.imu.ac.in/images/Academic%20Brochure%20FINAL.pdf#page=1) | Arches with green windows, peach walls with blue openings and tall columns respectively |

![Presidency College from the road](campuses/Presidency.png)

## Rebuild and check

The game reads the checked-in data offline. To regenerate a modified map, run `python tools/chennai/navigation.py` then `python tools/chennai/route_index.py` against the project's Tamil Nadu extract. After compiling destinations, run `python tools/chennai/colleges.py` with the local Chennai NDJSON and the map compiler dependencies. The script checks roof assignments and frontage positions and writes both the CSV and `Colleges.json`.

Build the Chennai scene in Unity. Launch the Windows player with `-batchmode -chennaiArchitecture <output-folder>` for the sampled camera, shop and vehicle checks. Add `-allCampuses` to exercise lookup, streaming and walking at the searchable campus entries. The optional audit also reports any blocked walking approaches to the player log. Use `-chennaiRoadTest <output-folder>` and `-chennaiPlaces <output-folder>` separately for the driving and directory checks.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The screenshots show the game's own geometry. See also the [shop and mall studies](Chennai-retail.md) and [car dimensions and references](Chennai-vehicles.md).
