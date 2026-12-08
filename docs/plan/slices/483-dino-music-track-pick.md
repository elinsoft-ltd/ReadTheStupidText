### Slice 483 — Dino: pick the background music (20 free tracks, the owner keeps 10 and sets the order and loudness), hosted as a music pack
**Product:** Dino

- Park note (night 2026-12-07-2319, moved back to planned by the feedback loop so the next night retries): outside: the owner's listening pick (item 3, page https://claude.ai/artifact/UFDU6qHuFxQeQy497E9WKM); item 4 (build and publish the music pack) follows the pick; items 1, 2, 5 built in #1647 and #1667.

*Plan-cleanup check 2026-12-05: keep open, unstarted. Read origin/main: no `content/dino/music/`, no `tools/dino/music/`, no music pack workflow change, no commit for this slice. No outside wait inside the work (item 3 is the owner's listening pick, an owner step by design, made through the voice-pick agent). Slice 484 starts after this.*

*Built 2026-12-08: all five items done. PRs #1647, #1667, #1677, #1679, #1682, #1684 and #1685 (packs build fixes) and #1686 (docs: music pack published as packs-12). Merged.*

**Touches:** `tools/dino/music/` (new: fetch, licence record, encode and pack scripts), the packs release workflow under `.github/workflows/` (only to add the music pack).

**Starts after:** none. Its work starts with the owner's listening choice (`voice-pick` agent).

## Why

Parents asked for soothing background music while books play (Slice 484 plays it). This slice chooses the tracks and makes them downloadable.

## Decisions (owner, 2026-11-29)

1. "we should have a list of soothing music that is free and we should have an ordered playlist that would play one after each other."
2. "pick 20, so I can take 10 out of." The owner keeps 10 and sets the default order.
3. Accepted in RefineScope: the tracks are downloaded once, like audio packs, not built into the app.
4. "I will set the default loudness myself."
5. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice has no app screen; the owner's listening page is made by the `voice-pick` agent.
6. CC BY 3.0 is accepted as credit-only (2026-12-08; Colorless Aura, N16).
7. The per-author cap (3) limits only the new candidates `--extend` adds; entries already in `licences.json` are never removed (round-1 tracks, some already picked by the owner), even when an author already has more than 3.

## Work

- [x] 1. Find 20 calm instrumental tracks (lullaby, soft piano, ambient; no words, no sudden loud parts; 2-6 minutes) whose licence allows use in a paid app: CC0 or equivalent first, a licence asking only for a credit second. No GPL/LGPL, CC-BY-SA, NC or ND licences (repo licence rules). Record each track's source URL, author, licence text and date in `tools/dino/music/licences.json`.
- [x] 2. Encode all to AAC `.m4a` (like the animal sounds) at the same loudness, with a short fade at start and end so a track change is smooth.
- [x] 3. Listening page through the `voice-pick` agent: each of the 20 tracks, and one track under a page read in the narrator voice at several music loudness levels. The owner picks 10, sets their order and picks the default loudness. Write the answers under *Owner's picks*.
- [x] 4. Build the music pack from the 10 picks in the owner's order (manifest: track id, title, length, hash, default order, default loudness), publish it as a `packs-<n>` release (no ask needed), and record the URL here. Track ids and titles are what Slice 484's music page lists (MU2). Run 48044151071 failed here with `MUSIC_CARRY_OVER_FROM: unbound variable` (set -u, no `@tag` given); fixed by reading it as `${MUSIC_CARRY_OVER_FROM:-}`, and `check-packs-defaults.mjs` now flags a conditionally exported env var read bare.
  - Item 4 fix needed (run 48040317782): `packs.yml` pinned `sentencepiece==0.2.0`, which has no cp313 wheel, so pip built it from source on Python 3.13 and CMake 4 refused it; pinned `0.2.1` (ships cp313 manylinux wheels) so the translation pack step installs again with the same models.
  - Published 2026-12-08 as packs-12 (packs.yml run 48048338692, success): https://github.com/elinsoft-ltd/ReadTheStupidText/releases/tag/packs-12, asset dino-music-1.zip (28,255,791 bytes).
- [x] 5. Any credit a licence asks for is recorded here for Slice 484's About page item.

## Design

No screen change in the app (canvas note `noscreen`): "483 music pick: the owner's listening page, made by the voice-pick agent." The track names shown on the music page board (MU2, `Music.dc.html`, `[Track n name]` and `[m:ss]`) are placeholders until this slice's picks; the real titles and lengths come from the pack manifest. Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/`.

## Listening page, round 2 (made 2026-12-08 by the voice-pick agent; answered 2026-12-08 10:05 UTC)

- Update 2026-12-08: answered (see *Owner's picks*); the tooling PR merged as #1679. The paragraph below is the page as made.
- page: https://claude.ai/artifact/EpRauVFm6hKhhhdRM1cz6Q (slug 6fe5e919-b103-414d-8665-4e660b762a35; answers under `answers/tracks` {order: the first 10 track ids in the owner's order, all: every id in order}, `answers/done`). Only new tracks, 45 s excerpts, plus one order list of the 7 kept tracks and the new keeps. The owner needs 3 more to reach 10 and may keep more. No loudness question (settled). 17 new tracks are on the page: 20 new candidates were added to `licences.json` in this round (now 40 entries; that file and the `--extend`/`--missing` script options are in a separate tooling PR from branch `chore/s483-tools2`, which needs the two review passes before it merges) after dropping ones that were MIDI files (2), failed the licence re-read (2), or were field recordings or off-mood by title; ffmpeg measurement then left off 3 (2020-04-12 Keys: 14.8 s of silence; Ambient Piano Guitar Texture G Sharp: 11.3 s of silence; Returning to the Surface: 9.1 s of silence). 6 of the 17 are CC BY 4.0 (credit only, allowed by the repo rules): their credit line goes into the pack's `credits` and Slice 484's About page if the owner keeps one.

*Earlier page (round 1), answered 2026-12-08:* https://claude.ai/artifact/UFDU6qHuFxQeQy497E9WKM (16 tracks; 4 of the first 20 were left off by ffmpeg measurement: Emotional Spiritual Soundtrack - Respect 14.6 s of silence; Poseidon Above, Chopin Op. 15 no. 1 and no. 2 loudest moments over 12 LU above the median).

## Owner's picks

Round 1, owner, 2026-12-08 (in chat, on page https://claude.ai/artifact/UFDU6qHuFxQeQy497E9WKM, tracks numbered as the page numbered them): "track 2,5,6,7,9,10 and 12 are ok, loudness is medium." These 7 are accepted and final; never ask about them again. The order is not given yet. Note: pick no. 12 (`passeggiataviennese-ar14-3-01-a466e46b`) was left out of the pack by the owner's own round-2 order of 10 (answers/tracks, 2026-12-08 10:05 UTC); it is kept but not in the pack.

| Page no. | Track id | Title |
|---|---|---|
| 2 | `ambient-space-texture-20502270` | Ambient Space Texture |
| 5 | `dunes-0ce95b3a` | Dunes |
| 6 | `petricore-ar16-2-41-25c0f2ea` | Petricore-AR16-2_41 |
| 7 | `summer21-737c48e5` | Summer21 |
| 9 | `space-ambient-voyage-021f9690` | Space Ambient Voyage |
| 10 | `celestial-melody-4b498380` | Celestial Melody |
| 12 | `passeggiataviennese-ar14-3-01-a466e46b` | PasseggiataViennese-AR14-3_01 |

- Default loudness: **medium = 0.45** (the page's middle value: quiet 0.2, medium 0.45, loud 0.8). Owner, 2026-12-08: "loudness is medium." Settled.
- Owner, 2026-12-08: "you gave me 16 expecting me to be able to select 10? give me more". Answered by the round 2 page above (3 more needed to reach 10).

Round 2, owner, 2026-12-08 10:05 UTC (page https://claude.ai/artifact/EpRauVFm6hKhhhdRM1cz6Q, answers/tracks; note empty). Final 10, in the default play order (also written to `tools/dino/music/picks.json`):

1. `esta-tarde-vi-llover-solo-piano-arrageme-1d89336f` (CC0)
2. `soundscape-dust-ambient-guitar-682d4663` (**CC BY 4.0, Tri-Tachyon: credit in the manifest `credits`**)
3. `relaxing-piano-ar22-2-43-6232f717` (CC0)
4. `petricore-ar16-2-41-25c0f2ea` (CC0)
5. `dunes-0ce95b3a` (CC0)
6. `summer21-737c48e5` (CC0)
7. `ambient-space-texture-20502270` (CC0)
8. `space-ambient-voyage-021f9690` (CC0)
9. `celestial-melody-4b498380` (CC0)
10. `emotional-original-soundtrack-forgivenes-549c050a` (CC0)

Kept too, but past 10, so not in the pack: `passeggiataviennese-ar14-3-01-a466e46b` (the round 1 pick no. 12), `andrew-kn-at-the-edge-of-space-ii-74d58601`, `drops-e3914c30`, `amberque-3dc439e0`.

## Verification

- `licences.json` lists every candidate (40 after round 2) with licence text; the published pack manifest holds the 10 picks in the owner's order with the owner's loudness; every file's hash matches.

#### Built (agent work, items 1, 2, 4 scripts, 5)

- Item 1 done: `tools/dino/music/licences.json` holds 20 tracks (all CC0 1.0, 2-5 min), each with source page, download URL, author, licence text and URL, date and the download's sha256. `find-candidates.mjs` picks them from Openverse (CC0, PDM, CC BY only; Jamendo left out because its pages do not show the licence to a script); `fetch-tracks.mjs` re-reads each licence on the source page before downloading (all 20 confirmed). The track choice is automatic by title/length/licence, so a few may not be calm: the owner's listening decides.
- Item 2 done: `encode-tracks.mjs` encodes to AAC `.m4a` (96 kb/s stereo, 44.1 kHz), loudnorm to -20 LUFS (checked: -21 LUFS on one track), 2 s fade in and out. All 20 encoded (54 MB, in the git-ignored `tmp/`; the audio is never committed).
- Item 4 scripts done, not run: `build-pack.mjs` builds the `dino-music` pack (`music.json`: track id, title, length, sha256, order, default loudness; plus `LICENCES.json`) from `tools/dino/music/picks.json` (not under `content/dino/`: BookBuilder treats every folder there as a book and CI's audio-alignment check failed on `content/dino/music`), which item 3 writes. `.github/workflows/packs.yml` has a new optional input `music_pack` (empty = no music pack; `<version>` builds; `<version>@<tag>` carries over; one input because workflow_dispatch allows only 10) and a build step; the catalog entry is `kind: music`. No packs release was published.
- Item 5: of the final 10 picks, 9 are CC0 and 1 is CC BY 4.0 (Soundscape Dust by Tri-Tachyon), so the manifest's `credits` list holds one line, as build-pack writes it: `"Soundscape - Dust - Ambient Guitar" by Tri-Tachyon, Creative Commons Attribution (CC BY) 4.0 (https://creativecommons.org/licenses/by/4.0/). Adapted: loudness-normalised, faded in and out.` Slice 484's About page must show it.
- Tests: `tools/dino/music/music.test.mjs`, run with `node --test tools/dino/music` (12 pass after the review fixes). Suite record: `D:/ReadTheStupidText-worktrees/reviews/s483-suite.md` (PASS).

*Changed while building (review fixes):* the licence re-check on the source page now matches the exact deed URL (no "Attribution" or "CC0" word match); `find-candidates.mjs` refuses to overwrite `licences.json` without `--force`; `packs.yml` has the input `music_pack` (a later packs release carries the music entry over, like Kokoro); `picks.json` is checked before any download and only picked ids are fetched and encoded (`--picks`); ffmpeg is installed on the runner if missing and a missing binary gives a clear error; `creditLine` throws for a CC BY pick with no author or attribution; title filter uses word boundaries; downloads retry on network errors and 5xx.

#### Not yet verified

- Settled 2026-12-08, no check left: item 3 (the owner's picks, #1682) and the CI music step (packs.yml run 48048338692 success, packs-12) are done; the two lines below are history.
- (done) `[owner]` Item 3, the listening pick: not done and not published. Route: the `voice-pick` agent builds a listening page with the 20 tracks (encode first: `node tools/dino/music/fetch-tracks.mjs <dir>` then `encode-tracks.mjs <dir> <out>`) and one narrator-voice page at several music loudness levels; the owner picks 10, their order and the default loudness, written to *Owner's picks* and to `tools/dino/music/picks.json`. Then item 4's publish: run the packs workflow with `music_pack` set to a version (a packs release, no ask needed once picks exist).
- (done) `[agent]` The packs workflow music step has not run on CI (ffmpeg on the ubuntu runner, 20 downloads from freesound and Wikimedia at about 75 KB/s from this PC); first run needs `picks.json` on `main`.

#### Follow-ups

From the medium review (`reviews/s483-medium.md`), nits not fixed:

- `music_pack` is validated late (at the carry-over step), after the other packs have built; validate it in the first step.
- The catalog licence string for `dino-music` is hardcoded in `packs.yml`; derive it from the picked tracks.
- CI accepts a pick with no `sourceSha256` pin (the hash is recorded from the download); in `--picks` mode fail when a pick has no pin.
- `music.test.mjs` is not wired into CI (`tools-selftests.yml`).
- `--picks` is missing from the usage text of `fetch-tracks.mjs` and `encode-tracks.mjs`, and a leading `--picks` is read as a directory.

From the check pass (`reviews/s483-check.md`, no blockers, none fixed; do these when the first music release is cut):

- `dino-music` has no entry in `check-packs-defaults.mjs`; that check fails once a catalog release lists it.
- `music_pack` defaults to empty, so a later default packs release drops `dino-music` from `packs.json`; pass `<version>@<tag>` every time.
- No workflow runs `tools/dino/music/music.test.mjs`; the `music_pack` value is not validated; the catalog licence string is hardcoded.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s483-check.md findings 5/5 "`dino-music` has no entry in check-packs-defaults.mjs INPUT_PACKS". No blockers; all recorded under Follow-ups.

- review read: D:/ReadTheStupidText-worktrees/reviews/s483-high.md findings 10/10 "A normal (non --dry-run) run overwrites licences.json with fresh Openverse results." Eight findings fixed, two skipped (the skip lines follow).
- review read: D:/ReadTheStupidText-worktrees/reviews/s483-medium.md findings 5/5 "Music carry-over inputs are validated late and only partly." No blockers; all 5 nits recorded under Follow-ups, none fixed.

- Skipped #6 (`reviews/s483-high.md`): "The catalog license string is hardcoded "CC0-1.0 and CC-BY-4.0 tracks"; the code accepts pdm and any CC BY version (ALLOWED_LICENSES has no version check), and today all 20 tracks are CC0." - the licence string and catalog shape follow the existing packs.yml entries; nothing breaks.
- Skipped #10 (`reviews/s483-high.md`): "Tests are thin and not run in CI: tools-selftests.yml runs node --test on specific folders and this file is not wired in." - CI wiring of a new selftest belongs to the repo's selftest workflow, outside this slice's Touches.
