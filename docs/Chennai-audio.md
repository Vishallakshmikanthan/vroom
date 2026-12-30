# Chennai · Voices and Madras Meter FM

[Back to the game guide](Chennai-phase-2.md) · [Script and timing manifest](Chennai-voice-lines.json) · [Unity assets](../VroomUnity/Assets/Chennai/Resources/Meter/)

## Cast and sources

The production uses eight original fictional voices saved privately in Sound with the project owner's permission. Sound generated Tamil and Tanglish performances from original scripts. The saved cast covers Arjun, Madhavan, Lakshmi, Meenakshi, Krishna, Durga, Vikram and the Madras Meter FM host. No voice samples, recordings, music or dialogue from the reference games were imported.

The JSON manifest lists each voice asset's ID, speaker, script and measured duration. The file for an ID is `Meter/<id>.wav`. The 107 clips total 468 seconds, including 46 resident lines. Unity compresses the performances in memory. The originals and paired continuation data stay outside the Windows build.

Additional instructions, including GPS, dispatch, Malar and variable prompts, use English Windows speech synthesis via [ChennaiSpeech.cpp](../tools/windows/ChennaiSpeech.cpp). The player uses installed voices locally. It falls back to text if the synthesis request fails. The game synthesizes the phone's two vibration pulses. Its in-car engine and effects use existing project audio.

## Ten-minute pilot

| Broadcast time | Asset | Original instrumental | Source |
| --- | --- | --- | --- |
| 00:00–02:30 | Drive0.ogg | Meter Running | Sound generation for Vroom |
| 02:30–05:00 | Drive1.ogg | After Marina | Sound generation for Vroom |
| 05:00–07:30 | Drive2.ogg | Coastal Keys | Sound generation for Vroom |
| 07:30–10:00 | Drive3.ogg | Market Horns | Sound generation for Vroom |

Each track streams from a 150-second Ogg Vorbis asset. The broadcast clock uses the same time as the city. Re-entering the car joins the current track. The host introduces the station on first tune, then speaks over the music in short slots. Weather follows the rain state. The traffic tip, night-shift dedication, breakfast chat and two fictional local ads alternate with news. News about Lakshmi, the Marina winner or the parcel incident is eligible only after the corresponding event. A saved ID suppresses repeated bulletins. The phone retains the next lead.

## Rebuild and checks

Run [BuildChennaiSpeech.cmd](../tools/windows/BuildChennaiSpeech.cmd) on Windows with the Visual Studio x64 C++ build tools and Windows SDK to rebuild the included plug-in. In Unity use **Vroom → Validate Living City** before making a player. The build also runs this validation automatically.

The audio files were decoded and checked for length, nonzero signal and peak levels. All 107 scripts matched the filenames and durations within 0.005 seconds. The four tracks total 600 seconds. The player test checks a synthesized direction, recorded greeting, station ID, ducking, a resumed line and news eligibility. These checks cannot judge Tamil pronunciation, performance or the perceived mix.
