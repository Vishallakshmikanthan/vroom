# Chennai · Round 2 — Chapter 1 (Namma Area)

Launch **VroomUnity/Builds/ChennaiLiving/Chennai.exe** or press Play in **Assets/Scenes/Chennai.unity**. Round 2 builds the full five-mission **Chapter 1 — Namma Area** arc, declarative mission state machine, skippable in-engine cutscenes, Chapter 1 activities, Blender-authored mission props, and the morning-after Chapter Payoff on top of Round 1's Madhava Lane foundation.

> **Cast continuity:** `PHASE_2_LIVING_CITY.md` notes its placeholder names as working defaults. Round 2 keeps the established Round 1 Madhava Lane cast and street signs: **Arjun** (player), **Madhavan** (Kavin, best friend), **Lakshmi** (Revathi, Lakshmi Tea Stall), **Meenakshi / Meena akka** (Meena, next-door neighbour), **Durga** (Nila, Durga Motors), **Krishna** (Arul, Krishna Dispatch), and **Vikram** (courier client).

## Chapter 1 — Namma Area

| Mission | Playable sequence | Consequence and recovery |
| --- | --- | --- |
| **M01 · Machan, Enga Irukka?** | Answer Madhavan (`P`) or call back after roaming. Leave the flat, meet him downstairs and reach Lakshmi Tea Stall on foot or by car. | Walking or driving works; Madhavan waits at the stall if separated. Skipping either scene applies the same state and unlocks M02, Tea Stall Hangout and Meenakshi's airport request. |
| **M02 · Tea Kadai Talks** | Meet Lakshmi at Lakshmi Tea Stall (`E`), pick up her grocery crate at Ganesha Groceries and return it to her stall. Choose **1 — Take Rs 150 cash** or **2 — Credit Meenakshi's tab**. | Payment/goodwill commits once via unique transaction ID (`m02:Cash` / `m02:NeighbourTab`). If Ganesha Groceries is closed (`22:00`–`06:00`), the order is reserved for `06:00` reopening instead of failing. Tomorrow Lakshmi recalls your exact choice. |
| **M03 · Petrol Kaasu** | Accept Krishna's cab lead at Krishna Dispatch (`E`), pick up a street passenger (`G`), drop them off and visit Surya Fuel (`E`). Choose **1 — Fuel bonus (-Rs 100, +10% accel)** or **2 — Keep the money**. | Shared rupee wallet records each fare with a unique `fare:<id>` transaction. Cancelling a fare (`X`) safely returns M03 to passenger pickup without erasing story progress. |
| **M04 · Marina Midnight** | Meet Durga at Durga Motors after dark (`19:00`–`05:00`) and race the 4-gate **Marina Midnight Loop** (*Triumph of Labour → Chepauk Stadium → Surya Fuel → Marina Finish*) against her rival GT. | Arriving early offers an immediate **Time Skip to 20:00** or a reminder. Winning earns rival respect (`+Rs 250`); losing opens **Race Practice** (`+Rs 75`) and **still advances Chapter 1 to M05**. Spawning/flying suspends the race so teleporting can never win. |
| **M05 · Wrong Parcel** | Take Vikram's courier job at Krishna Dispatch and inspect the parcel at Durga Motors. Choose **1 — Warn Madhavan** or **2 — Protect client's confidence**, then evade the pursuing fixer SUV and meet your branch contact (`Lakshmi Tea Stall` or `Surya Fuel`). | Commits branch, trust/standing, and unlocks a distinct follow-up lead (*Madhavan's Cooperative Garage Lead* vs *Vikram's Harbour Contract*). Wrecking or being boxed in retries cleanly from the **M05 Decision Checkpoint**. |
| **Chapter Payoff** | Sleep at the flat (`1`) until the morning after M05. | Madhavan's morning message reflects your M05 branch, **Madras Meter FM** (`Z`) airs a non-naming morning news bulletin, and Lakshmi remembers your M02 choice. Skipping the radio never hides the next lead — it is always delivered to your Phone (`P`). |

## Mission rules and controls

| Key | Action |
| --- | --- |
| **P** | Open **Arjun's Phone & Journal** with 4 tabs (`Left/Right` or `A/D`): **1. Chapter Leads** (`1–5` to track), **2. Messages**, **3. Activities** (`1–4` to launch), **4. Practice Replay** (`1–5` to replay completed story missions without mutating main save). |
| **Space** (in cutscene) | Skip the current in-engine scene. Skipping applies the exact same story transitions and jumps directly to any required decision sheet. |
| **Z** (while driving) | Toggle **Madras Meter FM** conditional radio pilot on or off. |
| **N** | Plot GPS directions to the single tracked objective (GPS, radar dot and 3D world marker stay in sync). |
| **X** | Cancel GPS route or current cab fare without erasing story progress. |
| **1** (at flat) | Sleep until `08:00` the next morning, advancing the unified day clock (`DayChanged`) and triggering next-day dialogue and payoffs. |

### Practice mode isolation

Replaying any completed Chapter 1 story mission (`M01`–`M05`) from tab 4 of the Phone snapshots the current `ChennaiStory` JSON in memory and guards `SaveStory()` as a no-op until practice finishes or is exited (`Backspace`/`Delete` in tab 4). Cash, choices, branches, transaction IDs and `ChennaiLiving.json` on disk remain untouched.

## Chapter 1 activities

* **Cab fares** (`G` near street pedestrians while driving) — shared wallet with unique transaction IDs and `X` cancellation recovery.
* **Courier parcel runs** (Krishna Dispatch option `4` or Phone Activities tab `1`) — repeatable Triplicane deliveries (`+Rs 110`).
* **Neighbourhood grocery favours** (`Y` at Ganesha Groceries or Phone Activities tab `2`) — repeatable supply drops (`+Rs 70`).
* **Meenakshi's airport request** (`E` at Meenakshi's door after M01) — drive her to Chennai International Airport (`+Rs 300`); declining or missing the day resolves cleanly with a polite message.
* **Tea stall hangout** (`Y` at Lakshmi Tea Stall after M01) — hear rotating overheard neighbourhood clues, refresh the Meal perk and advance 1 hour.
* **Nighttime drive** (Phone Activities tab `4` after `19:00`) — un-timed scenic Marina cruise (*Marina Beach → Triumph of Labour → Gandhi Statue*, `+Rs 60`).
* **Race practice** (unlocked at Durga Motors / Marina after M04 win or loss) — re-run the 4-gate Marina loop to beat your personal best without altering `m04Outcome`.

## Additive Blender props

[art/living_props.py](../art/living_props.py) runs under Blender 5.2 in background mode (`--background --factory-startup --python-exit-code 1 --python art/living_props.py`) and writes `VroomUnity/Assets/StreamingAssets/Chennai/LivingProps.gz` without modifying `Models.gz`, `Marina.gz`, or `Places.json`:

* `RaceGate` — illuminated Marina Midnight checkpoint gantry (`11.6 m` clear span, `4.9 m` height)
* `CourierParcel` — taped kraft courier parcel with red urgent seal and ledger envelope
* `GroceryCrate` — slatted market crate with rice sack, plantain leaves and spice bags

## Verification

Rebuilt **VroomUnity/Builds/ChennaiLiving/Chennai.exe** on Unity 6000.3.29f1 (`CHENNAI BUILD OK`, 0 errors, 0 warnings):

* `-livingTest`: **122 / 122 checks passed (`failures=0`)**, preserving all 55 Round 1 checks plus 67 Round 2 checks covering `MissionCatalog.Validate`, Blender `LivingProps.gz` loading, cutscene skipping, M02 closed-shop reservation, both M02 choices + duplicate-reward guard + reload + next-day recall, M03 cancelled-fare recovery + rebooking + both fuel choices, M04 time skip + 4-gate road connectivity + teleport anti-cheat + lost-race progression + reload, M05 both branches + wreck checkpoint retry + evasion + reload, Morning-After Chapter Payoff (with radio off and on, no premature spoilers), Practice Replay disk/state isolation, and all Chapter 1 activities.
* `-chennaiRoadTest`: exited `0` (legacy driving/UI regression unaffected).
* Frame time & memory vs Round 1 baseline:
  * Lane `(8053, 6757)`: `p95 11.11 ms` (baseline `11.11 ms`), `325.2 MB` (baseline `324.7 MB`)
  * Junction `(8316, 6467)`: `p95 11.11 ms` (baseline `11.11 ms`), `325.4 MB` (baseline `324.4 MB`)
  * Marina `(8891, 6027)`: `p95 11.11 ms` (baseline `11.11 ms`), `323.1 MB` (baseline `322.1 MB`)
