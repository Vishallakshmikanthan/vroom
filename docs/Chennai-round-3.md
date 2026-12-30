# Chennai · Round 3 — Neighbours, friends and memory

Run **VroomUnity/Builds/ChennaiLiving/Chennai.exe** or open **Assets/Scenes/Chennai.unity**. The five neighbours keep their names and Chapter 1 history from [Round 2](Chennai-round-2.md).

## Try a conversation

Walk up to the person named in the **Q** prompt. Press **Q** to talk, **1** for another line, **2** for the displayed invitation or favour, and **U** to toggle English subtitles. **Enter** says goodbye. **Esc** pauses the conversation. Return to the same person and press **Q** to pick up again, even after restarting. A new story reaction takes priority over unfinished small talk.

For a quick test, finish Lakshmi's grocery delivery and choose cash or credit. Sleep at the flat with **1**, then visit the tea stall at 08:00. Press **Q** to hear her reaction. Press **1** to chat, then **Esc** to pause. Restart and press **Q** near her again to resume the same line. **E** still handles mission steps and doorway prompts.

## Where to find people

| Resident | Usual routine | What changes |
| --- | --- | --- |
| Madhavan | Outside the flat from 06:00 to noon, then Durga Motors until 19:00 | After breakfast, invite him to walk with you. Ask him to part ways, enter a building or car, or move over 18 m away to end the walk. If you warn him in M05, he confides in you. Staying silent leaves him estranged and unavailable for walks. |
| Lakshmi | Tea stall from 06:00 to 11:00 and 16:00 to 22:00 | Join her for an hour of tea after breakfast. She recalls the M02 choice, and Meenakshi can thank you for crediting her tab. |
| Meenakshi | Ganesha Groceries from 07:00 to noon, otherwise next door | Ask about the airport while she shops or use the original door prompt. She remembers the lift or finding another ride. |
| Durga | Garage from 06:00 to 19:00. Marina on odd-numbered evenings from 19:00 until 05:00 the following morning | Win or lose M04, she reacts to the finish and offers a practice rematch. Accepting takes you to the starting grid. The story result stays intact. |
| Krishna | Dispatch from 06:00 to 19:00, then Annapurna Mess | After three completed fares, take his one-time referral. The next completed fare pays Rs 50 extra. If you cancel a fare, the bonus carries over to the next trip. |

Mission appointments override ordinary routines. Residents change locations out of view or across scene transitions. The crowd and taxi passengers use separate actors. A walk with Madhavan ends on reload.

## Checkpoints

ChennaiLiving.json v3 reads v1 and v2 checkpoints. Trust comes from the chapter's existing per-person counters and completed fares. Each resident also saves the last conversation day, acknowledged story lines, recent greetings and chats, and any paused line. The existing practice replay snapshot includes this state. The automated surveys use separate test files.

## Windows verification

Unity 6000.3.29f1 built the Windows player successfully. The final `-livingTest` run passed all 168 checks, including 46 for Round 3. The `-chennaiRoadTest` run exited successfully with zero failed checks. The three reference locations measured 11.11–11.12 ms at the 95th percentile, compared with 11.11 ms in Round 2. Allocated memory ranged from 323.0 to 325.6 MB.

The hidden player produced a usable camera capture of the tea stall. The dialogue overlay and road screenshots could not be visually verified in that window. The conversation controls were exercised with simulated input, and all 46 bilingual line pairs fit the dialogue area when measured with the project fonts.
