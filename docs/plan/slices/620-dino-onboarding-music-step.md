### Slice 620 — Dino: onboarding gets a "Music" step between Listen and Your voice
**Product:** Dino

*Dropped 2026-12-21 (owner, in the request for [Slice 701](701-dino-onboarding-redesign.md): "Removed: the music step. Music only plays in playlists (Slice 598)."). Nothing of items 2-9 was built; do not build them.*

*Plan-cleanup check 2026-12-21 (origin/main b41d3e09d): verdict keep open, not started; unchanged. plan.md row 596 still "planned (not started; all 11 work items open)"; no open PR or remote branch for 596 or 620 (`gh pr list --search`, `git ls-remote --heads`); `git ls-tree` finds no `OnboardingMusic*` or `onboarding-sample` on main. Items 2-9 are own work. No outside waits, no owner decision open.*

*Plan-cleanup check 2026-12-18 (origin/main fetched): verdict keep open, not started; unchanged. plan.md row 596 still "planned (not started; no branch or PR)"; `gh pr list --state open --search "596 OR 620"` is empty; `git ls-tree` finds no `OnboardingMusic*` or `onboarding-sample` on main. Only item 1 ticked; items 2-9 are own work. No outside waits, no user decision open.*

*Plan-cleanup check 2026-12-16 (0303, origin/main ca26fbade): verdict keep open, not started; unchanged. Row 596 still "planned (not started; no branch or PR, 11 own-work items open)"; `gh pr list --state open --search "596 OR 620"` empty; no `OnboardingMusic*` or `onboarding-sample` on main. Only work item 1 is ticked; items 2-9 are all own work. No outside waits.*

*Plan-cleanup check 2026-12-16 (origin/main 8318df172): verdict keep open, not started. Start condition 596 still unmet: plan.md row 596 "planned (not started; no branch or PR)", no open PR or remote branch for 596 or 620, `git ls-tree` finds no `OnboardingMusicPage` and no `onboarding-sample` on main. 598 and the mock are done (see 2026-12-15 note). The old "In progress (claimed)" line was stale and is removed (no open PR; the only 620 PR, #2077, was the merged design copy). No outside waits.*

*Plan-cleanup check 2026-12-12 (plan.md at 13742c9da): verdict keep open, not started. Start conditions unmet: Slice 596 row says "not started; no branch or PR, all 11 work items open" and Slice 598 row says "starts after 485; not started, no playlist code on main". On origin/main there is no `OnboardingMusicPage.cs`, no `onboarding-sample/` and no `Playlists/` folder; `OnboardingSteps.cs` and `OnboardingDemo.cs` were last changed by Slice 418 (five steps). No outside waits; the `Starts after` line is a start condition, not a wait.*

*Plan-cleanup check 2026-12-12 (2124, origin/main 4da6ef538): verdict keep open, not started. plan.md rows 596 and 598 still say not started (no 596 branch or PR; 598 starts after 485); `git ls-tree` finds no `OnboardingMusicPage`, no `onboarding-sample` and no `Playlists/` on main. No outside waits.*

*Plan-cleanup check 2026-12-13 (origin/main): verdict keep open, not started. plan.md row 596 still "not started; no branch or PR"; row 598 "in progress (draft PR #1991, state OPEN)", so neither start condition is met. `git ls-tree` finds no `OnboardingMusicPage`, `onboarding-sample` or `Playlists/` on main. No outside waits.*

*Plan-cleanup check 2026-12-13 (1448, origin/main): verdict keep open, not started; unchanged. Row 596 "planned (not started; no branch or PR)"; row 598 "in progress (draft PR #1991)", `gh pr view 1991` state OPEN, not merged. No `OnboardingMusic*`, `onboarding-sample` or `Playlists/` on main. No outside waits.*

*Plan-cleanup check 2026-12-15 (origin/main d6e57e9b4): verdict keep open, not started. Start condition 596 unmet: plan.md row 596 "planned (not started; no branch or PR)", no open PR for it, and `git ls-tree` finds no `onboarding-sample` and no `OnboardingMusicPage` on main. Start condition 598 met: built, merged #1991, now in slices-done. The "In progress (claimed)" line above is stale: no open PR or branch for 620 (the only 620 PR, #2077, was the merged design copy). Screen 10 mock is on main (`docs/design/dino-reader/2026-12-10-playlists/project/OnboardMusic.dc.html`), so the plan.md row's "mock not in repo" is wrong. Slice 655 (merged #2067) made Dunes the first track. `Playlists/` now exists on main (App and Core). No outside waits.*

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

#### Design (Dino Reader playlists mock, screen 10 "Onboarding step: background music", file `docs/design/dino-reader/2026-12-10-playlists/project/OnboardMusic.dc.html`, source https://claude.ai/artifact/DJDocwg3bVaHdXZFWtJUaj version 1797261163-29bf, added 2026-12-15)

One frame, 390 x 844, background `#FFF6E6`, font Fredoka. It agrees with the plan on the step, the page, the "Play" button, the switch and the slider; it adds a few elements and corrects the copy (listed below). The page picture is the straw-house picture ("The wolf at the straw house"), which is Slice 596's bundled page.

- Step bar (item 3): six segments, 5 px high, 3 px radius, 5 px gap; the first five `#5B57E8`, the sixth `#e6e0d4`; caption 12.5 px, weight 600, `#5a5470`: "Step 5 of 6 · Music".
- Title and body (items 3, 9): title 24 px, weight 600: "Soft music under the story". Body 14.5 px, `#5a5470`: "Listen: this is how stories sound with music. Pick on or off and how loud." (The mock supersedes any earlier wording of the title and body.)
- No "Skip": the only button is Next. Nothing in the frame lets the parent leave the step except Next.
- Picture (item 3): rounded 18 px, fills the space between the body and the control card, margin 12 px 14 px 0, image cover, centred at 38 % from the top.
- "Music playing" chip (new, not in the plan; item 5): top-left of the picture, 10 px in, white at 92 %, 14 px radius, 12.5 px weight 600 `#3f3bc4`, music-notes icon 16 px in `#5B57E8`. Shown while the cut is playing; hidden when the switch is off (the mock draws only the on state, so the off state is derived from decision 5).
- "Play" button (item 4): top-right of the picture, 10 px in, 48 px high, 24 px radius, `#FF7A59`, bottom shadow `0 3px 0 #E2583A`, white label "Play" 16 px weight 600, white filled play triangle 20 px at the left; aria label "Play the page again".
- Text card over the picture (item 3): 8 px in from left, right and bottom, white at 95 %, 16 px radius, Andika 18 px, line height 1.55. The three sentences read: "He knocked on the door. Knock, knock, knock! " (greyed `#6f6884`), "“Little pig, little pig, let me come in!” said Wolf." (spoken now, background `#FFE27A`), "“No, no, no! Not by the hair of my chinny chin chin!” said Pip." The highlight follows the voice as on Listen.
- Control card (items 5, 6): below the picture, white, 16 px radius, margin 12 px 20 px 0, padding 12 px 14 px, 12 px gap.
  - "Background music" switch row: music-notes icon 22 px `#5B57E8`; label 16 px weight 600 "Background music" with 12.5 px sub-line "Turn off to hear the story alone"; switch 48 x 28 on the right, on state `#5B57E8` with a white 22 px knob at the right. Switch comes first, slider second.
  - Loudness: header row, "Loudness" 14 px weight 600 on the left and the value word "Medium" 14 px `#5a5470` on the right (the word follows the slider; the mock draws only the middle, 45 %). Slider row: speaker-low icon 18 px at the left, track 6 px `#e8e2f6` with fill `#5B57E8` to 45 %, thumb 22 px white with a 3 px `#5B57E8` ring, speaker-high icon 18 px at the right; aria label "Music loudness".
  - Footnote 12 px `#5a5470`: "Saved for your playlists. Change it any time in Playlists."
- Next (item 3): full-width pill, 56 px high, 28 px radius, `#FF7A59`, shadow `0 4px 0 #E2583A`, white 18 px weight 600 "Next"; 20 px side margin, 26 px bottom padding.
- Icons are inline SVG strokes (music, play, speaker), not Phosphor; build them as the app's icon set's nearest equivalents (music-notes, play fill, speaker-low, speaker-high). The Fredoka and Andika web-font link is canvas furniture to render the mock; the app uses its own fonts.
- Not drawn, kept from the plan: the switch's off state, the slider at other positions and its other value words, the pressed states, and the Farsi and Arabic layout (the "Play" button stays top-right, decision 9).
- New strings in all 15 languages: "Soft music under the story", the body above, "Music", "Music playing", "Turn off to hear the story alone", "Saved for your playlists. Change it any time in Playlists.", the loudness value words ("Medium" and its neighbours), plus the plan's "Background music", "Loudness", "Play", "Next".

**Plan changed to match the mock (2026-12-15):**

- Title and body are the mock's words above (work item 9 lists them); the step has no "Skip" (mock: only Next).
- The switch sits above the slider inside one white card under the picture, with a sub-line, the loudness value word and a footnote (items 5, 9).
- A "Music playing" chip is added at the picture's top-left (item 5).
- Work item 1 is done. Nothing was removed from the plan's work items.

## Work

- [x] 1. Copied screen 10 into `docs/design/dino-reader/2026-12-10-playlists/project/OnboardMusic.dc.html` (source https://claude.ai/artifact/DJDocwg3bVaHdXZFWtJUaj, version 1797261163-29bf) and corrected this slice to the mock: title and body, no "Skip", switch above slider in one card (see Design).
- [ ] 2. The cut: a script under `tools/dino/music/` cuts the first track of `picks.json` from 0:20 (about 45 s, with a fade at the loop point) into the bundled sample folder; its licence line goes where the pack's does.
- [ ] 3. Smallest end-to-end thing: the route gains `music` between `listen` and `voice` (`OnboardingSteps*.cs`), `OnboardingMusicPage` shows the bundled page, plays the three sentences over the cut, and Next goes to Your voice. The step bar reads "Step n of 6" on every step.
- [ ] 4. The "Play" button on the picture's top-right: replays the three sentences; the music keeps going under them.
- [ ] 5. The "Background music" switch and the Loudness slider (same control and mapping as the music list: middle is 0.45): both act live on the playing cut. The switch is above the slider in one card; the "Music playing" chip shows on the picture while the cut plays (Design).
- [ ] 6. On Next, save: the switch to the playlists' default (decision 9), the slider to `dino.music.loudness`. Leaving them untouched saves on and the middle.
- [ ] 7. Usage: `intro_step` gains the name `music` in `OnboardingDemo.cs` and `worker/events.ts`, counted only on production builds as the other steps are.
- [ ] 8. Android task, iOS task and Windows task: the cut mixes under the voice (no audio focus taken from it), stops when the step is left or the app goes to the background, and the page fits the phone, the tablet and the Windows window.
- [ ] 9. Strings in all 15 languages: the step name, title, body, "Background music", "Loudness", "Play", and the mock's other strings listed in Design.

## Verification

- Unit tests: the route order with six steps; resume at `music`; a finished onboarding stays finished; the saved values on Next for each switch and slider position.
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.
- Device checks (Android, iOS, Windows), fresh install: after Listen comes "Step 5 of 6 · Music"; the three sentences play over music that starts mid-track; "Play" replays them; the switch off stops only the music; the slider changes the music under the voice; Next, then the Playlists tab shows the built-in playlist's music as set and the music list's Loudness as set.

#### Not yet verified

_(none yet)_
