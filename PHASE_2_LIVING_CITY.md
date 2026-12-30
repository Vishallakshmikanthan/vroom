# Vroom Chennai • Phase 2 — The Living City

**Windows x64 · Single-player · Chapter 1 and Mylapore expansion**

[Play the Windows build](VroomUnity/Builds/ChennaiLiving/Chennai.exe) · [Controls and saves](docs/Chennai-phase-2.md) · [Audio credits and scripts](docs/Chennai-audio.md) · [Milestones and verification](#build-order-and-release-gates)

Answer Madhavan's call, leave your flat and meet him downstairs. The story plays aloud. Scenes advance automatically, movement lets you leave ordinary conversations and **Space** skips a scene without choosing for you. Use **I** for a callback and **N** for directions. You can follow the chapter with captions switched off.

The seven rounds below record the design. The first playable chapter includes five missions, the next morning's consequences and one branching job in Mylapore. The later activity waves, additional radio stations, multiplayer and further chapters remain future work. The cast follows the existing Madhava Lane game. Madhavan, Lakshmi, Meenakshi, Durga and Krishna correspond to the design names Kavin, Revathi, Meena, Nila and Arul.

## Round 1 — Identity and player experience

An ordinary young Chennai renter gets drawn into racing, local business disputes and an underworld story through his friends. Mix everyday comedy, friendship, betrayal and action with the rhythm of Tamil cinema. Write original characters and fictional organisations. Use natural Tanglish and Tamil with optional English subtitles.

- Start in a rented flat with a call from the player's best friend. Let the player ignore it, explore Chennai and call back later.
- Keep the city open from the start. Earn introductions, special interiors, vehicles, property and opportunities. Support careers in legitimate business, racing and the underworld, with different endings.
- Support switching between first and third person on foot and in cars. Preserve the existing camera defaults until each new view passes collision and visibility tests.
- Make meals, sleep, showers, fuel and bills optional sources of benefits. Missing breakfast never stops a mission. Keep a free way home.
- Ship single-player first. Keep game rules independent of camera, input and UI so future co-op remains possible. Defer networking.

**First neighbourhood — Triplicane, with a route to Marina.** Verify walkable pavement, reachable entrances and road access in the scene before placing markers. Use a fictional residential lane for the flat, neighbour's door, tea stall and grocery shop. Put a restaurant, mechanic, fuel stop and job pickup along the driving route. Mark which sites reuse interiors and which need new assets.

**Pass when** a new player can leave home, explore without accepting a quest, return, and resume the invitation without restarting.

## Round 2 — Missions, jobs and activities

### Chapter 1 — Namma Area

| ID and title | Playable sequence | Consequence and recovery |
|---|---|---|
| M01 · Machan, Enga Irukka? | Answer Kavin or call back. Leave the flat, meet him downstairs and travel to breakfast together. | Walking or driving works. If separated, Kavin waits at the stall. Unlock his contact and the tea shop. |
| M02 · Tea Kadai Talks | Meet Revathi, collect a grocery order and deliver it to her stall. Choose cash or leave the money toward a neighbour's tab. | Record payment or goodwill once. Tomorrow Revathi recalls the choice. If the shop closes, reserve the order for reopening. |
| M03 · Petrol Kaasu | Accept a cab fare, collect a passenger, drop them off and visit the fuel stop. | Pay through the shared wallet. Offer a fuel bonus or keep the money. A cancelled fare can be rebooked. |
| M04 · Marina Midnight | Meet Nila after dark, hear the rules and race a marked loop near Marina. | A win earns a rival's respect. A loss opens practice and still advances the story. Offer a time skip if early. |
| M05 · Wrong Parcel | A courier job goes wrong. Warn Kavin or protect the client's confidence, then evade a pursuing vehicle and meet your contact. | Save the branch, change trust and unlock a different follow-up lead. Retry from the decision checkpoint after a wreck. |

**The chapter payoff** is the morning after M05. Kavin's message reflects the decision, the RJ discusses the incident without naming the player, and Revathi remembers M02. A player who skipped the radio can still discover the next lead by phone.

### Mission rules

- Discover work through people, messages, calls, overheard clues, map markers and encounters. Keep one tracked objective with a journal of pending leads. GPS, spoken guidance and optional markers agree on the destination.
- Use explicit states for available, offered, active, suspended, completed and failed. Each step declares its trigger, checkpoint, recovery, rewards and next steps. Commit decisions and rewards together. Replaying a story mission in practice mode cannot change the main save.
- Give important appointments a reminder and a new time if missed. Let recoverable errors change the next objective. Reserve checkpoint restarts for genuine dead ends.
- Use short, skippable in-engine scenes. Add voice performances, expression, gestures and camera blocking progressively. Skipping applies the same story changes and returns control.
- Expand toward 40–60 authored story missions across chapters after testing Chapter 1. Alternate social comedy, investigation, stealth, races, pursuits, combat and emotional decisions. Track branches through friendships, rivals, business ties and endings.

### Activity backlog in release order

| Wave | Work and side stories | Recreation |
|---|---|---|
| Chapter 1 | Cab fares, parcel jobs, grocery favour, street race, neighbour's airport request | Tea stall hangout, nighttime drive, race practice |
| Neighbourhood expansion | Auto-rickshaw, food delivery, mechanic, towing, shopkeeping, photography, underground courier jobs | Street cricket, carrom, chess, gym, shopping, cinema, photography |
| City expansion | Bus, ambulance, IT office, real estate, fishing, police career, fictional heists, vehicle theft, gang disputes and fighting tournaments | Beach volleyball, bowling, arcades, fishing, rooftop parties, festivals and drives with friends |
| After the story | Repeatable contracts, businesses, evolving friendships, territory changes and mission replay | Weekly competitions, neighbourhood gatherings and city events |

**Pass when** both M02 choices, a lost race and both M05 branches survive reload. A missed appointment, cancelled job or skipped scene cannot strand the chapter.

## Round 3 — Neighbours, friends and memory

Give named residents stable identities separate from the moving street crowd. Start with five people, each with a routine and a reason to return.

| Resident | Routine | First interaction → later change |
|---|---|---|
| Kavin, best friend | Home lane mornings, garage afternoons | Breakfast call → confides in you or questions your silence after M05 |
| Revathi, tea shop owner | Breakfast and evening rush | Grocery favour → mentions the money or introduces the neighbour you helped |
| Meena, next-door neighbour | Shops mornings, home evenings | Asks for an airport drop → sends thanks or finds another ride |
| Nila, mechanic and racer | Garage by day, race meets on selected nights | Offers practice → comments on your finish and offers a rematch |
| Arul, local driver | Cab stand by day, restaurant at night | Introduces fares → refers better work after reliable trips |

- Offer context-sensitive greetings, chat, favours, invitations and a polite exit. Give important choices a clear intention. For example, Revathi asks “Kaasu venuma, illa Meena akka kanakkula serthudalaama?” Show English options “Take payment” and “Credit Meena's tab.”
- Store trust per person, important memories, last conversation day and recent line IDs. Prioritise story reactions over greetings. Avoid repeating lines until the pool cycles. Ambient strangers need only short-lived reactions.
- Reserve actors during active scenes. Off-screen schedules update their next location. Spawn them at a safe entrance out of view. Allow friends to become companions, rivals or estranged contacts. Add optional adult romance later with mutual interest and a friendship-only route.

**Pass when** the correct resident appears once, remembers a choice across days and reloads, and can resume a conversation after interruption.

## Round 4 — Phone, radio and conversations

**In the build** · Eight fictional voices cover 107 Tamil and Tanglish clips. Windows supplies supporting English speech and directions. **P** answers, **O** defers, **I** opens Contacts and **Z** toggles the radio. Inbox and Wallet have pages. The Audio tab controls three levels and captions. The [broadcast log](docs/Chennai-audio.md) lists four original tracks. A collision interrupts speech and the current line restarts. Mission outcomes affect which news can air.

**Phone.** Start with contacts, incoming calls, missed calls, messages, jobs and GPS links. Accept, decline or call back. Queue calls during conversations and cutscenes. Keep a short objective summary after each important call. Add a camera, gallery, banking and event listings later.

**Radio.** Launch one fictional station, *Madras Meter FM*. Build a ten-minute pilot with an original station ID, two RJ segments, weather and traffic reports, fictional ads, original or licensed tracks and conditional news. Follow with independent music and talk stations. Track asset rights in the content manifest.

- Give each bulletin an event ID, eligibility condition, expiry and repeat limit. Never announce a race result before it happens. Resume the station at its current broadcast time when returning to the car.
- Fade radio under calls, dialogue and navigation. Offer station selection, off, separate voice/music/effects levels and captions. Keep critical information accessible in text.
- Start with subtitled dialogue and temporary original audio. Record final lines after branches stabilise. Let NPCs exchange short conversations that can reveal optional leads.

**Pass when** a call interrupts the radio cleanly, declining creates a usable callback, and only the correct post-mission bulletin plays after a reload.

## Round 5 — Crime, police and consequences

**In the build** · A single patrol responds to observed vehicle theft. It searches around the last sighting after losing visual contact. Escape or stop and press **B** to surrender. The fine is capped at the cash on hand. The safe return preserves story progress.

Separate immediate police attention from lasting local reputation. Give players a lawful path through the story. M05's pursuing vehicle belongs to the fictional client. Police respond separately to observed offences.

| State | Trigger and behaviour | Exit |
|---|---|---|
| Clear | No active report | A witness reports an incident or an officer observes it |
| Investigating | Patrol checks the reported area and description | Report expires or police identify the player |
| Pursuit | Identified suspect in sight, escalating response for serious incidents | Surrender or break sight |
| Search | Patrols investigate the last known area, shown on the map | Reacquisition resumes pursuit. An expired search clears attention |

Start with one patrol and a witnessed vehicle theft. Add fines, surrender, arrest recovery and escalating response later. Explain the reason on screen. Preserve story items and provide a recovery route when the wallet is empty. Give witnesses fear, flight and reporting reactions. Limit persistent reputation changes to people or groups who learn what happened.

**Pass when** witnessed and unseen incidents differ, police cannot track a hidden player continuously, and surrender or escape restores a playable world.

## Round 6 — Money, property and progression

**In the build** · Press **4** at home for clothes, repairs, a tune, parking, the loft and the stall share. The supply run pays ₹70 plus ₹55 for an owner. The version 4 wallet records each payment and migrates older balances. The [player guide](docs/Chennai-phase-2.md) records prices and the test fare.

- Use one rupee wallet and a transaction history. Route existing fares, rewards, purchases and fines through it. Give each completed job instance a unique transaction ID so retries cannot pay twice.
- Start with a rented flat, access to a basic car and ₹500. Trial values are ₹20 for tea, ₹150 for the grocery favour and ₹100 for an optional fuel top-up. Measure actual fare earnings before pricing upgrades.
- Progress from clothing, meals and repairs to vehicle upgrades, garage spaces, better homes and businesses. Homes offer a wardrobe, rest, saves and parking. Businesses unlock staff, supply jobs and income tied to activity.
- Track neighbourhood trust, professional reliability, racing respect and underworld standing separately. Show why an opportunity unlocked. Offer alternate routes for players who turn down criminal work.

**Pass when** balance and ownership reconcile after saving, restarting and cancelling. A broke player can always walk home and access a paying job.

## Round 7 — City simulation and technical priorities

**In the build** · The shared story clock runs at two minutes per game hour. A stranded driver appears near the garage in rain, race invitations depend on respect and time, and the airport reminder checks availability. After M05 sleep at home, call Malar with **I → 7**, and find her in Mylapore. Deliver her flowers and choose between ₹180 and local trust. The [district asset](VroomUnity/Assets/Chennai/Resources/Mylapore.asset) holds the delivery endpoints and rewards.

### World rules

- Use one clock for lighting, shops, schedules, appointments and broadcasts. The existing outdoor pace is one game hour per 30 real seconds. Trial two real minutes per game hour in story play, with time skipping at home. Pause during menus and important dialogue. Test missed windows before settling the pace.
- Select events using district, time, rain, relationships and story flags. Start with the airport request, a stranded motorist in rain and a race invitation. Run one nearby encounter at a time, with a cooldown and no interruptions during critical objectives.
- Expand to diversions, roadside crowds, tourist requests, festival activity and changing traffic. Simulate distant residents through schedules. Pool nearby actors and vehicles. Avoid loading the entire city to keep one resident active.

### Unity integration map

Work in `VroomUnity/Assets/Scenes/Chennai.unity`. Paths below are relative to [the Chennai scripts](VroomUnity/Assets/Chennai/). Keep Port Meridian and its saves separate.

| Existing code | Planned integration |
|---|---|
| `Chennai.cs`, `ChennaiInteriors.cs` | Resolve one focused interaction before doorway handling, including inside rooms. Route inputs to the topmost UI first. Preserve E for doors, F for vehicles and Esc for back. |
| `ChennaiLife.cs`, `ChennaiTraffic.cs` | Attach named actors and patrols through dedicated controllers. Keep ordinary crowd and traffic spawning intact. |
| `ChennaiContacts.cs`, `ChennaiDirections.cs`, `ChennaiRadar.cs` | Connect passenger fares to jobs and wallet. Give route ownership to the tracked task. Preserve G for pickup and X for fare or route cancellation. X must never erase story progress. |
| `ChennaiLighting.cs`, `ChennaiWeather.cs` | Share time and rain state with schedule and encounter rules. Ensure indoor and map early returns cannot silently skip required events. |
| `ChennaiDriver.cs`, `ChennaiCockpit.cs` | Integrate camera switching, passenger presentation and vehicle audio. Check visibility and clipping in every supported car. |

### Technical design

1. Put independent C# rules under `Assets/Chennai/LivingCity/`. Use small adapters in the existing partial Chennai class. Keep authored missions, characters, dialogue and broadcasts in ScriptableObjects with stable string IDs. Validate links, duplicate IDs, missing destinations and unreachable steps before building.
2. Publish events such as `FareCompleted`, `ChoiceCommitted` and `DayChanged`. Consumers update the journal, wallet, relationships and bulletin queue once per event. Keep mission logic independent of scene object names.
3. Write a versioned Chennai save under Unity's persistent data directory. Include clock, safe spawn, vehicle, mission checkpoint, choices, residents, wallet, transactions, property, messages and bulletin history. Write to a temporary file, replace safely and retain a backup. Restore interrupted scenes at the last safe checkpoint.
4. Add developer controls for time, rain, mission step, trust and event history. Keep these out of release UI. Define how map spawning, fly mode and tours suspend objectives. Teleporting must never count as driving a race or completing a fare.
5. Record baseline frame times and memory on the same Windows machine at the lane, rush-hour junction and Marina. Compare identical routes after each milestone. Investigate a greater than 10% increase in 95th-percentile frame time or sustained memory growth before expanding crowd density.

## Build order and release gates

Checks below record the playable Windows scope verified by the automated runs. Listening quality and on-screen review are listed separately below.

| Done | Milestone | Exit gate |
|---|---|---|
| [x] | **B0 · Baseline and locations** | Build the current scene, profile the route, verify entrances and record exact spawn points. Smoke-test walking, driving, map, fare, interior, weather and tour. |
| [x] | **B1 · Breakfast** | Build minimum clock, interaction, phone, dialogue, checkpoint and journal support for M01. Decline, call back, meet Kavin and reach breakfast on foot or by car. Reload at the stall. |
| [x] | **B2 · A remembered favour** | Complete M02, wallet, resident schedules and next-day dialogue. Test both choices, duplicate reward protection and Meena's optional request. |
| [x] | **B3 · A working neighbourhood** | Complete M03, fare integration, fuel bonus, rain encounter and radio pilot. Test cancellation, interrupted audio and zero cash. |
| [x] | **B4 · Marina at night** | Complete M04 with time skipping, race checkpoints, rival reactions, win, loss and rematch. Test camera switching on foot and in vehicles. |
| [x] | **B5 · Consequences** | Complete M05, client pursuit, police prototype and next-day reactions. Verify both branches, escape, surrender and save recovery. |
| [x] | **B6 · Chapter 1 release** | Polish performances, subtitles, audio, cutscenes and controls. Run the complete chapter on a fresh profile and a resumed save. Repeat B0 checks and profile comparisons. |
| [x] | **B7 · Expansion** | Add a second neighbourhood using the same authoring tools. Prove a new resident, job and story branch work without changing core systems before scaling the catalogue. |

### Verification record

The Windows player is **VroomUnity/Builds/ChennaiLiving/Chennai.exe**. Build with Unity 6000.3.29f1 using **Vroom → Build Chennai for Windows** and set `CHENNAI_BUILD_PATH` to `Builds/ChennaiLiving/Chennai.exe`. The [location survey](docs/Chennai-round-1.md) lists all nine access points. The [chapter walkthrough](docs/Chennai-round-2.md) and [resident guide](docs/Chennai-round-3.md) cover earlier decisions.

Each test switch takes a separate output folder. The tests use their own profiles. The chapter survey simulates player inputs and moves between set locations to exercise mission transitions. Its checks measure recovery and progression. They do not measure race difficulty or prove a human can navigate every route without assistance.

| Windows run | Result |
| --- | --- |
| `-livingTest` | 281 checks passed. The chapter reached the morning after M05 twice, once from a fresh profile without reloading and once after loading the M02 checkpoint. The suite also exercised both M02 and M05 branches, missed calls, timed scenes, radio interruption, police sight, wallet migration, the rain encounter, both Mylapore outcomes and backup recovery. |
| `-chennaiRoadTest` | Zero failed checks. Three offscreen camera images saved. |
| `-chennaiWeather` | Completed with no failed checks. Offscreen dry and rainy 95th-percentile frame times were 11.37 and 11.14 ms. |
| `-chennaiTest` | Completed with no failed checks across the tour, map and route logic, walking, vehicles, passenger interaction and street checks. |

The [Windows ZIP](VroomUnity/Builds/Vroom-Chennai-Phase-2-Windows-x64.zip) contains the player, its runtime files and a quick-start guide. The local test runs wrote logs into `.local/phase2-<switch>/log.txt`. The backup test deliberately corrupts a temporary checkpoint and verifies that the previous one loads.

| Same-machine sample | Round 3 p95 | Phase 2 p95 | Round 3 allocated | Phase 2 allocated |
| --- | ---: | ---: | ---: | ---: |
| Madhava Lane | 11.11 ms | 11.11 ms | 325.6 MB | 330.3 MB |
| Junction | 11.11 ms | 11.11 ms | 325.4 MB | 330.7 MB |
| Marina | 11.12 ms | 11.11 ms | 323.0 MB | 328.4 MB |

Each sample uses 80 frames after 30 warm-up frames in a hidden player near the 90 fps cap. All three stayed within the 10% frame-time threshold. These short samples cannot establish long-session memory behaviour.

### Scope and remaining review

- The build contains the Chapter 1 activity wave, one station, one police patrol and one Mylapore delivery. The new district uses a configurable delivery asset, the existing schedule and encounter loop, wallet, phone and navigation. Its contact and save state are registered in code. Adding a second concurrent expansion will require more registration work. Authored missions and resident dialogue still use C# catalogues.
- The 107 voice files and four music tracks passed signal and duration checks. The test player produced offline speech and played the expected clip IDs. Tamil pronunciation, acting and the perceived music mix still need a listening pass. Windows speech varies with installed voices.
- Offscreen camera images cover the world. They exclude the final interface overlay. The controls were exercised with synthetic input. A visible-window review of subtitle placement and legibility remains open.
