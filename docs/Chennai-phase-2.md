# Chennai · Living City, Rounds 4–7

[Launch Chennai on Windows](../VroomUnity/Builds/ChennaiLiving/Chennai.exe) · [Chapter walkthrough](Chennai-round-2.md) · [Audio manifest](Chennai-audio.md) · [Phase report](../PHASE_2_LIVING_CITY.md)

Keep the executable and its companion folders together. On a fresh profile, press **P** to hear Madhavan's invitation, then **Enter** to meet him or **Esc** to wait. Step outside with **E**. Follow the marker to your friend and press **E**. The scene plays on its own. You can walk to the stall together or take a car.

## Play by ear

| Control | What happens |
| --- | --- |
| **P / O** | Answer a call or leave it for later. Once the opening invitation is resolved, P opens the phone between calls. |
| **I**, then **1–7** | Call a contact directly. Missed calls are flagged. A free route is set when no higher-priority task owns the GPS. |
| **Q** near a neighbour | Talk. **1** chats, **2** takes an available offer, **Esc** pauses the current line and **Enter** says goodbye. You can walk away while listening. |
| **Space / Esc** during a scene | Skip to the next decision or objective. **Enter** or **E** advances a single line. **1 / 2** makes a choice. |
| **U** | Switch bilingual dialogue and inbox text between English and romanized Tamil. Some new cues have English captions only. |
| **N / X** | Route to the objective or cancel navigation and an active fare. |
| **Z** in a car | Switch Madras Meter FM on or off. |
| **Home**, then **Enter** | Travel home for free. Active timed work can be resumed. |

Move between **Leads**, **Inbox**, **Activities**, **Replay**, **Contacts**, **Wallet** and **Audio** with left or right. Use up and down to page through messages or transactions. In Audio, keys **1–3** cycle speech, music and effects levels. **4** toggles captions and **5** toggles the station. Muting speech retains text for dialogue. Activities launches parcel delivery, groceries, race practice or a night drive using **1–4** as each unlocks.

The pacing draws on [GTA V's response to interruptions](https://www.gamesradar.com/the-5-most-impressive-yet-subtle-gta-5-innovations-open-world-games-and-beyond-are-only-just-catching-up-to/) and [Payback 3's choice of short driving events](https://play.google.com/store/apps/details?id=net.apex_designs.pb3). Here, a hard impact pauses the spoken line and restarts it after a short break. Phones and GPS lower the music. The cast, stories and audio belong to this Chennai setting.

## Police and money

Hold **F** at an unfamiliar sedan for 1.4 seconds to take it. Pedestrians with a clear view can flee and report the theft. An officer who sees the incident can pursue immediately. Break sight and move away from the last sighting on the map. A search expires after 18 seconds without reacquisition. Stop and press **B** to surrender. The fine is ₹50 per report, capped at your balance. You return home with your own car and retain your story items. Vikram's pursuer in M05 is separate.

Press **4** inside a home. The jacket costs ₹60, parking costs ₹180, the engine tune costs ₹240, a stall share costs ₹350 after M02 and the Mylapore loft costs ₹450. Repairs cost ₹40 when the car has wear. Select an owned item to change clothes, switch an unlocked car, route to the loft or start a supply run. A stall owner's completed ₹70 grocery delivery earns another ₹55. **Y** on foot near the Mylapore market opens an owned loft. The wallet also shows neighbourhood trust, professional reliability, racing respect and underworld standing. The M03 test ride earned ₹46 before its separate ₹80 bonus. Fares vary by trip.

## City encounters and Mylapore

One game hour normally takes two real minutes. Sleep at home with **1**. Check Meenakshi's doorstep for an airport request. In rain, stop by the yellow car near Durga Motors and approach on foot with **E** for ₹90. Returning to the garage at night with racing respect can trigger a practice offer. Press **Y** to join. Encounters have a cooldown and yield to critical objectives.

After M05, sleep until the next morning. **I**, then **7**, calls Malar. Head to Mylapore, walk up to her, press **Q** and take the jasmine with **1**. At the temple tank, stand near road access and press **E**. Sell to the hotel with **1** for ₹180 or donate with **2** for three points of neighbourhood trust. Either outcome is saved. If you reload during the job, step outside and press **N**.

## Save and authoring notes

The player reads versions 1–3 of **ChennaiLiving.json**, carries the existing balance into a version 4 ledger and keeps a backup on replacement. Checkpoints include choices, ownership, calls, transactions, audio options and district progress. A physical pursuit, traffic, damage and exact street position are temporary. Practice replay uses a separate in-memory snapshot. Port Meridian is independent.

[District delivery data](../VroomUnity/Assets/Chennai/Resources/Mylapore.asset) supplies the resident, colour, pickup, destination, goods, transaction ID and rewards. Use **Create → Chennai → District delivery** for another such asset. This build wires one expansion into the contact list and story. Additional simultaneous districts need registration and individual progress records. The existing mission and conversation catalogues remain in C#.

**Vroom → Living City inspector** in Unity Play mode previews clock, weather, mission step and relationships and shows recent events. The first preview edit disables saving for that Play session. **Vroom → Validate Living City** checks mission links, the district endpoints, the resident audio set and the length and import settings of each track.
