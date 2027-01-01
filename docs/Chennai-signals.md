# Signalised crossings in Chennai

Watch for amber poles, overhead lanterns and white stop bars. Traffic approaching on red slows to a stop behind the bar. On amber, vehicles close enough to need an emergency stop continue through. A separate walking phase holds both directions on red while pedestrians cross. The green walking figure flashes during the last three seconds. Late arrivals wait for the next crossing.

Press **B** or the horn control to ask the driver ahead for space. A nearby driver travelling in the same direction can slow and move towards the left kerb when space permits. Traffic still waits at red lights. Drivers blocked by a stationary player on an open approach can sound a short warning. The player controls their own braking.

## Coverage

[Signals.json](../VroomUnity/Assets/StreamingAssets/Chennai/Signals.json) groups 4,799 incoming approaches into 1,355 controllers at 1,516 sites. Of those sites, 363 directly match traffic signal nodes from [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). An additional 1,153 sites use inferred control at large junctions. Each mapped approach carries its original OSM node identifier in the source field. Inferred approaches have an empty source.

Lamp hardware, phases and zebra placement are simulated. The compiler skips elevated roads and short links inside divided junctions. Nearby arms can share one controller so opposing carriageways receive the same phase. At runtime the street generator checks for pole clearance and skips heads that cannot be placed safely. The lamps and pedestrian pool update near the observer. Traffic farther away uses the existing city simulation.

## Rebuilding and checking

From the repository root, run `python tools/chennai/signals.py` after rebuilding World.bin, Junctions.bin and Decks.bin. It also needs the Chennai OSM extract at `.local/chennai.ndjson`.

Launch the Chennai player with `-chennaiSignals` followed by an absolute output folder. The review visits OSM node [30037239](https://www.openstreetmap.org/node/30037239), captures Green, Amber, Red and Walk, and checks stopping clearance, release, pedestrian travel and horn response. The log ends with `SIGNAL REVIEW COMPLETE`.
