# Vroom | Life in Port Meridian

**Free-roam crime sandbox plan · Windows / Unity**

## What's playable in the local build

See the [controls and build guide](../VroomUnity/README.md). The local Windows build starts in City Life. **M** opens the city directory, work and the separate Sandbox profile. The public v0.1.0 download predates this work.

| System | Current implementation |
| --- | --- |
| City | Six service locations, 98 residential buildings and one Sierra lodge. Both sides of each address connect to the street. The hotel has a rooftop terrace. |
| Interiors | First-person rooms use linked doors. Residences share a lobby and furnished suite. Offices and individual tower floors are not simulated. |
| Vehicles | Three enhanced drivable models. Walk up to a car to take it. Store, retrieve, buy, repair, paint or sell an eligible car at the garage. |
| Crime | Market robbery, reported theft, four response levels, officers on foot, searches, roadblocks, a helicopter, surrender, fines and impound. |
| Street life | Pedestrian reactions, waterfront taxi stop, street disputes, an optional dockside encounter, melee, dodge and Pulse combat. |
| Everyday play | Taxi fares, towing, market deliveries, courier work, shopping, treatment, a market stall, an apartment, wardrobe and a day/night cycle. |
| Saves | Separate local profiles. Save and resume persistent progress. Exact NPC routes, indoor position and the positions of active police units reset on reload. |

## Design direction

The scenes below describe the intended experience. Some details remain future work. For example, officers search outside rather than following the player through rooms, taxis and deliveries use the current legal vehicle, and a cab ride to your vehicle uses a quick transition. The city uses timed routines instead of full daily schedules for every resident. The five-player playtest at the end is still needed to judge how well the game holds attention.

Give the player the keys to a city. They can spend the afternoon taking cars, shopping, exploring rooftops, working a shift, getting into trouble or doing absolutely nothing at the pier. The city responds to what they choose. No mission is required to get started.

**First milestone — make one block of Sunpier worth exploring on foot.** Let a player walk into a shop, buy something or rob it, leave through either door, take a passing car, lose a patrol and return later to see the consequences. Every part of that story should also work on its own, in a different order, with no mission active.

## What the first ten minutes could feel like

You start outside Sunpier Market. Your coupe is parked nearby. A taxi drops someone off, a delivery van pulls into the alley and the lights come on inside a corner shop. The observation wheel turns above the buildings. There's no countdown or destination arrow.

You follow the delivery driver through the back door. Inside, you can buy food, talk to the clerk or take cash from the open till. If you take it, the clerk hits the alarm. A customer runs out the front. You hear a siren coming up the street.

You can give up, run through the alley or take a car. You grab a sedan and leave your coupe behind. A patrol spots you, follows you across town and loses sight of you around a corner. You ditch the sedan and slip into a hotel lobby. From the window you watch the patrol drive past, looking for the car you abandoned.

Later, you take a cab back. Your coupe is still there. The shop has its shutters down. There's a new delivery job at the next stall.

**The same ten minutes could be peaceful.** Take the taxi job, spend the fare on a jacket, ride the wheel at sunset and discover a rooftop overlooking the bay. Both players should find something worth coming back for.

## What already works

The [Unity edition](../VroomUnity/README.md) already starts in free roam. Players can walk, drive, get out, take parked or occupied vehicles, ride the wheel and visit Sierra Pass. The previous car stays in the world for the session. Those are the foundations of the sandbox.

The biggest gaps are what happens **after** taking a car, what lies **behind** a door and what **changes** because the player was there. Buildings are exterior shells, collecting records is the main guided activity and progress resets on exit. The separate [browser edition](../LEGACY.md#browser-edition) has pursuit and job systems worth studying. Their Unity counterparts still need to be built.

## 1. Make the city easy to explore

- **Start in the world.** Keep Sunpier as the starting neighborhood. Let players choose to spawn on foot or in their last personal vehicle after their first visit.
- **Show opportunities through the scenery.** A lit doorway with a handle means it opens. A driver leaning against a taxi offers work. A garage with its shutters up accepts cars. Give closed places clear signs or opening hours.
- **Keep the screen quiet.** Show a minimap, cash when it changes, health when hurt, and one nearby action. Show the wanted level only while police are involved. Make the gold record guide opt-in.
- **Use familiar controls.** Keep F for vehicles, E for doors and conversations, and Esc for pause. Tap to do the ordinary action. Require a clearly labeled hold for theft or robbery so players never commit a crime by trying to shop.
- **Keep the city open.** Let players reach every district immediately. Move the sprint to an optional event at the bridge. Remove the global Enter shortcut so it can't pull someone out of free roam by accident.

## 2. Open buildings that change what players can do

Build a small set of useful interiors first. Choose actual storefronts in the scene, then place entrances where the doors meet the pavement. Start with the market block and expand outward.

| Place | Ordinary use | What makes it interesting during trouble |
| --- | --- | --- |
| Corner shop | Buy food, talk to the clerk, pick up a delivery | Rob the till, trigger an alarm, leave through the stockroom |
| Motel 07 | Rent a room, change clothes, save and sleep | Reach a rear stairwell or watch a search from a balcony |
| Waterfront garage | Store, repair, paint and retrieve personal cars | Sell an eligible stolen car once the search ends |
| Tide Hotel | Visit the lobby, ride the elevator, reach the roof | Cross the building between streets or get trapped upstairs |
| Clinic | Restore health and recover after a knockout | Get back into the world quickly, with a modest treatment bill |
| Police station | Pay fines and recover an impounded car | Surrender voluntarily and see where confiscated vehicles went |

**First interior standard.** The corner shop needs a front door, a usable counter, a clerk, shelves, a stockroom and a back door leading to a real alley. A player should be able to enter from either side and walk through without buying or stealing anything. Test the camera in tight corners. A doorway transition must preserve the car outside, pedestrians, alarms and police search.

**Long-term coverage.** Open the public ground floors first. Make every building on the eventual map either accessible or visibly explain why a door is locked. Reuse apartment, shop and office floor plans with different furniture, occupants, loot and exits. Prioritize places with meaningful interactions over empty rooms.

## 3. Make taking a vehicle a decision

| Vehicle | What the player can do | How the world responds |
| --- | --- | --- |
| Personal car | Enter, customize, park and retrieve it | It keeps its identity, color, condition and last parking spot |
| Unattended car | Hold F to steal it | A nearby witness can report the theft. An unseen theft can go unnoticed |
| Occupied car | Hold F beside a stopped or slow vehicle to take it | The displaced driver reacts and can call police. Other drivers may pull away |
| Taxi or delivery van | Drive it and accept optional work | Legitimate work requires an authorized vehicle. Stolen vehicles remain usable for roaming |
| Patrol car | Take it if the opportunity arises | Police recognize it immediately when spotted. Its radio reveals nearby dispatch activity |

Give vehicles persistent identities and ownership. Getting back into your own car must never count as theft. Let players keep a favorite car, abandon another and sell an eligible stolen vehicle for cash. Prevent selling the same vehicle twice.

Move instant vehicle switching, teleporting to Sierra Pass and free recovery into an optional **Sandbox** menu. In the normal city, players can use garages, taxis and towing. Keep a free unstuck option that moves the player to nearby safe ground without ending a pursuit.

## 4. Make police reactions believable and fair

**Prototype with one patrol and two wanted levels.** Add more units only when losing one officer is already fun on foot and in a car.

| State | What the player sees | What the simulation does |
| --- | --- | --- |
| Unnoticed | No warning | No witness, alarm or officer detected the incident |
| Reported | A witness calls or an alarm sounds | Dispatch receives a location and whatever the witness actually saw |
| ★ Investigating | A nearby patrol approaches | Officers check the reported area and try to identify the suspect |
| ★★ Pursuit | Sirens and a visible pursuit indicator | Officers follow the person or vehicle they can see |
| Searching | A shrinking search area around the last sighting | Patrols check nearby streets and exits. A new sighting restarts pursuit |
| Clear | Search ends and the HUD fades | Normal activities resume. Stolen cars remain stolen and the shop remembers the robbery |

- **Give the player options.** Hide out of sight, change vehicles unseen, escape on foot or surrender. Entering a building never clears the search automatically. If an officer saw the entrance, they check it.
- **Let mistakes create stories.** A disabled car can turn a pursuit into a foot chase. An arrest costs a capped fine and the stolen vehicle. The player returns near the station with their home, clothes and owned cars intact.
- **Avoid unfair surprises.** No patrols appearing directly in view, tracking through walls or instant recognition of an unseen car swap. Keep time to escape understandable through radio chatter and map cues.
- **Expand later.** Add roadblocks, coordinated patrols and helicopter searches at higher levels. Each escalation should change the player's options, not just increase enemy health.

## 5. Give people lives and the streets variety

Start with a few people whose behavior is easy to understand. A clerk serves customers, reacts to a robbery and closes the shop. A driver parks, walks to a store and comes back. A taxi stops for passengers. Residents notice a disturbance, move away, call for help or watch from a distance.

Let these routines create unscripted events. A delivery blocks an alley. A parked car's owner returns. A street argument draws a crowd. A patrol responding to someone else's trouble passes the player. These events can happen even when the player ignores them.

Give each area a reason to visit.

| District | Character and activities |
| --- | --- |
| Sunpier | Busy stalls, tourists, small shops, delivery jobs and the observation wheel |
| West Quay | Warehouses, loading yards, working vans and waterfront shortcuts |
| Northbank | Hotels, rooftops, expensive cars and more visible patrols |
| Sierra Pass | Quiet roads, cabins, off-road exploration and remote hideouts |

Use sound to tell players what's nearby. Let shop bells, footsteps overhead, a car alarm, market chatter and distant sirens be audible before the source comes into view.

## 6. Give players freedom, money and something to keep

**Earning money.** Offer taxi fares, deliveries, towing, odd jobs, shop robberies and stolen vehicle sales. Let players walk away from a job without resetting the world. Peaceful play should be enough to afford a home and a favorite car.

**Spending money.** Start with food, outfits, repairs and paint. Add garage slots, vehicles, apartments and businesses once the first economy works. Aim for a first purchase after one short job and a useful permanent upgrade after a few. Avoid forced grinding.

**Combat and survival.** Add player health, unarmed fighting, dodging, surrender and simple NPC self-preservation before adding ranged weapons. Give the player ways to leave a confrontation. Later, support optional gang conflicts and police responses that use the same witness and search rules. A knockout sends the player to the clinic. Keep ordinary exploration possible without constant attacks.

**World memory.** Save cash, clothes, property, cars, collected records and temporary shop closures. Autosave after meaningful changes. Reload into a consistent world without duplicating cash or deleting a parked car. Keep test saves separate.

**Two ways to play.** The normal city remembers money, ownership and consequences. A separate optional Sandbox profile offers vehicle spawning, unlimited cash, time controls and a police toggle. Players who just want to cause chaos can do so without affecting their normal save.

## Build roadmap

Finish each playable milestone before expanding the map. The first three let players try the theft and escape using the shop and alley. The taxi ride and hotel escape come later.

| Order | Build | Acceptance check |
| --- | --- | --- |
| **1. One open block** | One shop with two entrances, an alley, a clerk, purchases, cash and basic saving | Walk in, buy food, leave by the other door and return to the same parked car after relaunch |
| **2. Actions and consequences** | Owned and stolen vehicles, theft prompts, till robbery, witnesses, alarms and temporary shop closure | An unseen theft and a witnessed theft produce different outcomes. A robbed till cannot pay twice |
| **3. The first escape** | One patrol, two wanted levels, foot and car pursuit, search, arrest and surrender | Escape by changing transport or crossing the shop. Get caught on another attempt. Neither outcome requires a mission or restart |
| **4. A reason to stay** | Garage, motel, first taxi and delivery jobs, clothing and vehicle customization | A peaceful player can earn, spend, save and come back to their own room and customized car |
| **5. A living district** | NPC routines, health, fights, clinic, hotel roof, station and street events | A ten-minute walk produces several optional interactions and at least one event the player didn't initiate |
| **6. Expand the city** | More interiors, additional districts, deeper police response, businesses and separate Sandbox profile | Each new area offers a distinct activity, useful destination and route to discover |

### Unity implementation notes

- Extend [StreetCars.cs](../VroomUnity/Assets/Meridian/StreetCars.cs) at the existing vehicle handoff. Track an owner and stable vehicle ID separately from the rendered car. Report a theft once, only after a successful transfer.
- Extend [Explore.cs](../VroomUnity/Assets/Meridian/Explore.cs) for on-foot interaction and indoor movement. The current building collision checks need doorway openings or linked interior spaces. Keep exterior and interior locations connected for NPCs and police.
- Author entrance anchors and interior geometry separately from generated city assets, or add them to the [scene builder](../VroomUnity/Assets/Meridian/Editor/MeridianBuilder.cs) so a city rebuild preserves them.
- Keep [Drive.cs](../VroomUnity/Assets/Meridian/Drive.cs) focused on driving and input. Separate interaction selection, crime reports, police searches, economy and saving into testable systems. Share the interaction prompt with [Sunpier.cs](../VroomUnity/Assets/Meridian/Sunpier.cs) so a door, vehicle and wheel never compete for the same key.
- Review the browser edition's [pursuits](../src/pursuit.js) and [jobs](../src/jobs.js) for existing design ideas. Adapt behavior to Unity's walking, car handoffs and building entrances.
- Extend [StreetReview.cs](../VroomUnity/Assets/Meridian/StreetReview.cs) with day and night checks for both shop entrances, correct vehicle ownership, obstructed witnesses, losing sight indoors, arrest, save and reload. Keep the existing wheel, walking, traffic and optional sprint checks passing.

## How to know the sandbox is working

Give five new players ten minutes each and one instruction — *“The city is yours. Do whatever you feel like.”* Don't explain the shop, point them toward crime or ask them to start a mission.

- Can at least four discover and enter a building on their own?
- Do players find different things to do, including at least one peaceful way to earn and spend money?
- Can players who get chased explain who saw them and how they escaped or got caught?
- Can someone leave their car, cross a building, take another vehicle and later find the first one?
- When asked what they would try next, do players name something they thought of themselves?

If everyone drives aimlessly, improve the street signs, people and usable doors. If everyone repeats the same robbery, give the other activities more interesting choices and rewards. If pursuits feel unfair, fix what officers can see and remember before adding more police.

**The strongest sign of success is hearing different stories from people who all started on the same street.**
