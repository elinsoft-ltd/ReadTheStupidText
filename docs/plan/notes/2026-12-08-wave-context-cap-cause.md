# Why waves 2 and 3 of night 2026-12-06-0113 hit the 200k context cap (Slice 520 item 19)

Read 2026-12-08 from the two wave sessions' transcripts (`84ee76bd-...` wave-2 and `6bffe22d-...` wave-3 under `~/.claude/projects/D--ReadTheStupidText/`; wave-2's copy is also under `~/.claude-b/`) and `status.json` of the night. Both ended "stopped at the 200k context cap with nothing merged" (`wave-2.log`, `wave-3.log`) and a handover session finished each.

**What filled the context (tokens are from the transcripts' own usage fields, characters from their blocks):**

- **The session started at about 75k tokens** (first turn: wave-2 74,996, wave-3 74,775) before it had read anything of the wave: instructions, memory and skill list. That is over a third of the cap.
- **Growth was about 1.2k tokens per turn for 109 to 115 turns** (wave-2 reached 216k, wave-3 208k). Wave-2 was at 99k at turn 10, 136k at turn 50.
- **By characters, the largest block was the session's own text** (about 290k characters in each: the coordinator's narration plus agent reports and notices that arrive as text), then tool results (162k and 154k characters), then `Agent` briefs (41k and 26k) and `Edit` calls (21k and 17k).
- **Largest single tool results (the starting reads):** wave-2: `cat SKILL.md all-waves-wave.md` 29.9k characters, the ledger tail plus resume-failed output 15.1k, `claim.md` 14.2k, slice 512's file 13.6k, `pick-wave.md` and coordinator rules 8.6k. Wave-3: `Read run-wave/SKILL.md` 25.7k, `coordinator-rules.md` plus `pick-wave.md` 20.9k, four slice files 20.4k, `all-waves-wave.md` 15.2k, `gate.md` 9.9k, `build.md` 8.4k. About 100k characters (roughly 25k tokens) of run-wave instructions were read in the first minutes of each wave and then carried through every later turn.
- Four slices at once (512, 508, 494, 490 in wave-2; 513, 406, 518, 519 in wave-3) meant four briefs, four review rounds and four fix rounds in one thread.

**Cause in one sentence:** a 75k-token start plus about 25k tokens of re-read instructions left about 100k tokens of room, and four slices' worth of briefs, reports and narration used it in roughly 110 turns.

**What lowers the load (already done, not part of this slice):** Slice 90 and 91 (ClaudeSkills #662, merged 2026-12-07) replaced the four-slice wave session with one session per slice (`/run-all-waves slice <N>`, started with `--autocompact 200000` so it compacts and continues from the wave ledger instead of handing over). One slice per session is the "fewer slices" fix; nothing further was changed here. Not read: whether the first turn's 75k can be cut (it is the account's global instructions, memory and skill list, not the wave).
