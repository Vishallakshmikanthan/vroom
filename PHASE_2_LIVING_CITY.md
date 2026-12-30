# Vroom Chennai • Phase 2 — The Living City

**Archived proposal · Removed from the Chennai player**

The targets below are historical. Use the [current guide](README.md) for the active build.

Build one neighbourhood where people recognise the player, give them reasons to travel and remember what happened. The first proof is a breakfast invitation that turns into a paid favour. Come back the next morning and the tea shop owner should have something different to say.

The seven rounds record the design decisions. **Build in milestone order** at the end of this file. The first release target is one complete five-mission chapter. The larger catalogues guide later releases. Names, locations and tuning values below are working defaults.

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

**Phone.** Start with contacts, incoming calls, missed calls, messages, jobs and GPS links. Accept, decline or call back. Queue calls during conversations and cutscenes. Keep a short objective summary after each important call. Add a camera, gallery, banking and event listings later.

**Radio.** Launch one fictional station, *Madras Meter FM*. Build a ten-minute pilot with an original station ID, two RJ segments, weather and traffic reports, fictional ads, original or licensed tracks and conditional news. Follow with independent music and talk stations. Track asset rights in the content manifest.

- Give each bulletin an event ID, eligibility condition, expiry and repeat limit. Never announce a race result before it happens. Resume the station at its current broadcast time when returning to the car.
- Fade radio under calls, dialogue and navigation. Offer station selection, off, separate voice/music/effects levels and captions. Keep critical information accessible in text.
- Start with subtitled dialogue and temporary original audio. Record final lines after branches stabilise. Let NPCs exchange short conversations that can reveal optional leads.

**Pass when** a call interrupts the radio cleanly, declining creates a usable callback, and only the correct post-mission bulletin plays after a reload.

## Round 5 — Crime, police and consequences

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

- Use one rupee wallet and a transaction history. Route existing fares, rewards, purchases and fines through it. Give each completed job instance a unique transaction ID so retries cannot pay twice.
- Start with a rented flat, access to a basic car and ₹500. Trial values are ₹20 for tea, ₹150 for the grocery favour and ₹100 for an optional fuel top-up. Measure actual fare earnings before pricing upgrades.
- Progress from clothing, meals and repairs to vehicle upgrades, garage spaces, better homes and businesses. Homes offer a wardrobe, rest, saves and parking. Businesses unlock staff, supply jobs and income tied to activity.
- Track neighbourhood trust, professional reliability, racing respect and underworld standing separately. Show why an opportunity unlocked. Offer alternate routes for players who turn down criminal work.

**Pass when** balance and ownership reconcile after saving, restarting and cancelling. A broke player can always walk home and access a paying job.

## Round 7 — City simulation and technical priorities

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

### Proposed implementation

1. Put independent C# rules under `Assets/Chennai/LivingCity/`. Use small adapters in the existing partial Chennai class. Keep authored missions, characters, dialogue and broadcasts in ScriptableObjects with stable string IDs. Validate links, duplicate IDs, missing destinations and unreachable steps before building.
2. Publish events such as `FareCompleted`, `ChoiceCommitted` and `DayChanged`. Consumers update the journal, wallet, relationships and bulletin queue once per event. Keep mission logic independent of scene object names.
3. Write a versioned Chennai save under Unity's persistent data directory. Include clock, safe spawn, vehicle, mission checkpoint, choices, residents, wallet, transactions, property, messages and bulletin history. Write to a temporary file, replace safely and retain a backup. Restore interrupted scenes at the last safe checkpoint.
4. Add developer controls for time, rain, mission step, trust and event history. Keep these out of release UI. Define how map spawning, fly mode and tours suspend objectives. Teleporting must never count as driving a race or completing a fare.
5. Record baseline frame times and memory on the same Windows machine at the lane, rush-hour junction and Marina. Compare identical routes after each milestone. Investigate a greater than 10% increase in 95th-percentile frame time or sustained memory growth before expanding crowd density.

## Build order and release gates

Each milestone ends in a playable Windows build. Check the box only after its gate passes. Record the build path, test results and known issues alongside the checklist.

| Done | Milestone | Exit gate |
|---|---|---|
| [ ] | **B0 · Baseline and locations** | Build the current scene, profile the route, verify entrances and record exact spawn points. Smoke-test walking, driving, map, fare, interior, weather and tour. |
| [ ] | **B1 · Breakfast** | Build minimum clock, interaction, phone, dialogue, checkpoint and journal support for M01. Decline, call back, meet Kavin and reach breakfast on foot or by car. Reload at the stall. |
| [ ] | **B2 · A remembered favour** | Complete M02, wallet, resident schedules and next-day dialogue. Test both choices, duplicate reward protection and Meena's optional request. |
| [ ] | **B3 · A working neighbourhood** | Complete M03, fare integration, fuel bonus, rain encounter and radio pilot. Test cancellation, interrupted audio and zero cash. |
| [ ] | **B4 · Marina at night** | Complete M04 with time skipping, race checkpoints, rival reactions, win, loss and rematch. Test camera switching on foot and in vehicles. |
| [ ] | **B5 · Consequences** | Complete M05, client pursuit, police prototype and next-day reactions. Verify both branches, escape, surrender and save recovery. |
| [ ] | **B6 · Chapter 1 release** | Polish performances, subtitles, audio, cutscenes and controls. Run the complete chapter on a fresh profile and a resumed save. Repeat B0 checks and profile comparisons. |
| [ ] | **B7 · Expansion** | Add a second neighbourhood using the same authoring tools. Prove a new resident, job and story branch work without changing core systems before scaling the catalogue. |

### First development session

Start with **B0**, then build the shortest complete M01 path. Capture a baseline using [the Chennai build guide](VroomUnity/README.md). Walk the proposed lane, test both routes to breakfast and record any missing geometry. Create the first playable save with only Kavin, one incoming call, a meeting point and the breakfast destination. Leave the wider job catalogue for its scheduled waves.
