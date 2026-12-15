### Slice 620 — Dino: onboarding gets a "Music" step between Listen and Your voice
**Product:** Dino

*Planned 2026-12-11 from the owner's brief (canvas "Dino Reader playlists", row "2026-12-11", screen 10), settled in RefineScope the same day; not started.*

*Plan-cleanup check 2026-12-12 (plan.md at 13742c9da): verdict keep open, not started. Start conditions unmet: Slice 596 row says "not started; no branch or PR, all 11 work items open" and Slice 598 row says "starts after 485; not started, no playlist code on main". On origin/main there is no `OnboardingMusicPage.cs`, no `onboarding-sample/` and no `Playlists/` folder; `OnboardingSteps.cs` and `OnboardingDemo.cs` were last changed by Slice 418 (five steps). Screen 10 of the canvas is still not in `docs/design/dino-reader/` (work item 1 stays open). No outside waits; the `Starts after` line is a start condition, not a wait.*

*Plan-cleanup check 2026-12-12 (2124, origin/main 4da6ef538): verdict keep open, not started. plan.md rows 596 and 598 still say not started (no 596 branch or PR; 598 starts after 485); `git ls-tree` finds no `OnboardingMusicPage`, no `onboarding-sample` and no `Playlists/` on main. No outside waits; work item 1 (screen 10 mock) still open.*

*Plan-cleanup check 2026-12-13 (origin/main): verdict keep open, not started. plan.md row 596 still "not started; no branch or PR"; row 598 "in progress (draft PR #1991, state OPEN)", so neither start condition is met. `git ls-tree` finds no `OnboardingMusicPage`, `onboarding-sample` or `Playlists/` on main; no screen 10 file under `docs/design/dino-reader/` (work item 1 open). No outside waits.*

*Plan-cleanup check 2026-12-13 (1448, origin/main): verdict keep open, not started; unchanged. Row 596 "planned (not started; no branch or PR)"; row 598 "in progress (draft PR #1991)", `gh pr view 1991` state OPEN, not merged. No `OnboardingMusic*`, `onboarding-sample` or `Playlists/` on main; screen 10 mock still absent (only `LockScreen*.dc.html` under `2026-12-10-playlists/project/`). No outside waits.*

**Touches:** `src/Dino/DinoReader.App/Onboarding*.cs`, `src/Dino/DinoReader.App/OnboardingMusicPage.cs` (new), `src/Dino/DinoReader.App/BackgroundMusic.cs`, `src/Dino/DinoReader.App/Resources/Raw/onboarding-sample/` (new, Slice 596), `src/Dino/DinoReader.App/Playlists/` (new, Slice 598), `src/Dino/DinoReader.Core/Playlists/` (new, Slice 598), `src/Dino/DinoReader.Core/OnboardingDemo.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `worker/events.ts`, `tools/dino/music/**`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `tests/Dino/DinoReader.Tests/**`

**Starts after:** Slice 596 (the Three Little Pigs page and its three sentences shipped inside the app; this step shows the same page) and Slice 598 (playlists: "music on/off becomes the default for playlists" has nothing to save into before it).

split-ok: one owner brief, three slices. Slice 618 (shelf ⋮ and tip) can be built today; Slice 619 (own music) starts after Slice 598; this one starts after Slices 596 and 598. Each is over half a day and useful alone.

## Why

Owner: new parents should hear a story over music in the first minutes, and set the music and its loudness there.

Slice 488 planned an onboarding music switch and Slice 598 dropped it (its *Replaces* table: "the setting it wrote no longer exists"). This step is the owner's new form of it, written against Slice 598's settings.

## Code facts (read from origin/main 8a6e6ddea, 2026-12-11)

- Five steps today: language, story languages, books, listen, your voice; `OnboardingStepBar` draws "Step n of 5 · name". Listen is `ReadingPage` in onboarding mode with `OnboardingListenPage.cs`; then `OnboardingVoicePage`.
- State: `dino.onboarding.step.v1` holds `listen` or `voice` (`OnboardingSteps.cs:16-35`); absent means not running or finished, so people who finished never see an added step.
- The `intro_step` usage event names each step (`src/Dino/DinoReader.Core/UsageEvent.cs:22`, `OnboardingDemo.cs:87-94`, mirrored in `worker/events.ts`).
- Loudness: the slider's middle (0.5) is Dino's level from the music pack, 0.45 (`MusicLoudness.cs:10`, `BackgroundMusic.cs:309`); the key is `dino.music.loudness`.
- Dino's music is a downloaded pack, not in the app. `IMusicPlayer` has no "start from" call (`BackgroundMusic.cs:63-77`).

## Decisions

1. Owner: "New step "Music", between Listen and Your voice (steps become 6)."
2. Owner: "Shows the same bundled Three Little Pigs straw-house page as Listen, with the voice reading the three sentences over background music."
3. Owner: "The music starts 20 s into the track, not from its start."
4. Owner: "A "Play" button on the picture (top-right) replays the three sentences over the music."
5. Owner: "A "Background music" on/off switch. Off stops the music; the story keeps playing."
6. Owner: "Below it, a Loudness slider (default medium, 0.45), the same as on the Background music list. Moving it changes the music's loudness live, under the voice."
7. Owner: "On Next, save both: music on/off becomes the default for playlists, and the loudness becomes the background music loudness. Both can be changed later in the Playlists tab / Background music list."
The track is Dunes, the first track of picks.json since Slice 655 (owner, 2026-12-15).
8. Parents who already finished onboarding never see the step (proposed by this session, owner: "ok with all", 2026-12-11).
9. Decided by this session, to tell the owner:
   - The music is a short cut of the first track of Dino's list, from 0:20, shipped inside the app next to the bundled page, and it loops. The full pack is a download that a new phone may not have yet at this step, and Slice 596's rule is no waiting. This also gives "starts 20 s in" without a new "start from" call in the three players.
   - The switch starts on. Turning it back on starts the cut again from its beginning.
   - "The default for playlists" is the music switch of the built-in "All books on the shelf" playlist and the starting position of the switch on a new playlist (Slice 598 work items 1 and 3).
   - The step plays by itself on arrival, as Listen does. Leaving the app and coming back returns to this step (`dino.onboarding.step.v1` gains `music`).
   - The top-right "Play" button never moves to the left for Farsi and Arabic (the app's "never mirror" rule).

## Design

The mock (screen 10) is **not in the repo**: `docs/design/dino-reader/2026-12-10-playlists/project/` ends at screen 7, and this session could not open the canvas (https://claude.ai/artifact/DJDocwg3bVaHdXZFWtJUaj answered "not found" to the artifact tools and 403 to a plain fetch, 2026-12-11). Work item 1 copies the mock in; where it differs from this text, the mock wins.

## Work

- [ ] 1. Copy screen 10 of the canvas row "2026-12-11" into `docs/design/dino-reader/` (`import-claude-design`) and correct this slice to the mock: the step's title and body, whether it has "Skip", the places of the switch and slider.
- [ ] 2. The cut: a script under `tools/dino/music/` cuts the first track of `picks.json` from 0:20 (about 45 s, with a fade at the loop point) into the bundled sample folder; its licence line goes where the pack's does.
- [ ] 3. Smallest end-to-end thing: the route gains `music` between `listen` and `voice` (`OnboardingSteps*.cs`), `OnboardingMusicPage` shows the bundled page, plays the three sentences over the cut, and Next goes to Your voice. The step bar reads "Step n of 6" on every step.
- [ ] 4. The "Play" button on the picture's top-right: replays the three sentences; the music keeps going under them.
- [ ] 5. The "Background music" switch and the Loudness slider (same control and mapping as the music list: middle is 0.45): both act live on the playing cut.
- [ ] 6. On Next, save: the switch to the playlists' default (decision 9), the slider to `dino.music.loudness`. Leaving them untouched saves on and the middle.
- [ ] 7. Usage: `intro_step` gains the name `music` in `OnboardingDemo.cs` and `worker/events.ts`, counted only on production builds as the other steps are.
- [ ] 8. Android task, iOS task and Windows task: the cut mixes under the voice (no audio focus taken from it), stops when the step is left or the app goes to the background, and the page fits the phone, the tablet and the Windows window.
- [ ] 9. Strings in all 15 languages: the step name, title, body, "Background music", "Loudness", "Play".

## Verification

- Unit tests: the route order with six steps; resume at `music`; a finished onboarding stays finished; the saved values on Next for each switch and slider position.
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.
- Device checks (Android, iOS, Windows), fresh install: after Listen comes "Step 5 of 6 · Music"; the three sentences play over music that starts mid-track; "Play" replays them; the switch off stops only the music; the slider changes the music under the voice; Next, then the Playlists tab shows the built-in playlist's music as set and the music list's Loudness as set.

#### Not yet verified

_(none yet)_
