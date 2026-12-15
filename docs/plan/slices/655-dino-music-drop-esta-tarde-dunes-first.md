### Slice 655 — Dino: "Esta tarde vi llover" leaves the music list, Dunes plays first
**Product:** Dino

*Built 2026-12-15, awaiting merge; checked on the S21, not yet on iOS (see Not yet verified).*

**Touches:** `tools/dino/music/picks.json`, `tools/dino/music/music-lib.mjs`, `tools/dino/music/music.test.mjs`, `tools/dino/music/README.md`, `.github/workflows/packs.yml`, `src/Shared/Sirous.Reading.Application/Reading/PackConstants.cs`, `src/Dino/DinoReader.App/MusicPackStore.cs`, `src/Dino/DinoReader.App/BackgroundMusic.cs`, `src/Dino/DinoReader.App/Reading/BackgroundMusic.cs`, `src/Dino/DinoReader.Core/MusicPlaylist.cs`, `src/Dino/DinoReader.Core/MusicPackManifest.cs`, `tests/Dino/DinoReader.Tests/**`, this file.

Owner, 2026-12-15: "I dont want esta tarde (first in the music playlist) to be in the app anymore. make dunes the first one. it should also be the one playing in the on boarding where we show how the bg music works."

**Found in code (ground-in-code, origin/main 2026-12-15):**
- Play order is `tools/dino/music/picks.json` (`order[0]` Esta tarde, Dunes 5th); `music-lib.mjs` `PICK_COUNT = 10` makes any other count throw, pinned by `music.test.mjs:35-41`.
- No music is bundled; the music pack `dino-music-1.zip` ships in the `packs-12` release, found through the catalog URL in `PackConstants.cs:12`.
- `MusicPackStore.EnsureAsync` returns AlreadyInstalled when any version is on disk, so a phone that has music 1 never fetches a newer pack: without a change, installed phones keep Esta tarde.
- A saved per-user order keeps working: `MusicPlaylist` drops ids the pack does not know (`MusicPlaylist.cs:188`).
- The onboarding music step is not built yet: it is Slice 620 (planned), whose item 2 cuts "the first track of `picks.json`" into the app. With Dunes first, that step plays Dunes with no change to Slice 620's code.

**Decisions (decided by this session, from the owner's words):**
1. Esta tarde is removed from `picks.json` (9 tracks); `licences.json` keeps it as a candidate (it is the candidate list, not the app's list).
2. New order: Dunes, then the other eight in their old order.
3. Phones that already have music 1 get music 2 on their next music start (the old pack folder is replaced; own music is a separate folder and is kept). Old app builds that read the `packs-12` catalog keep music 1 until they update (owner rule: old apps are made to update, no server fallback).
4. Slice 620's track is the first of `picks.json`, now Dunes; recorded in Slice 620's file in the index pass.

**Work items**
- [x] 1. `picks.json`: drop `esta-tarde-vi-llover-solo-piano-arrageme-1d89336f`, put `dunes-0ce95b3a` first. `PICK_COUNT` becomes 9; `music.test.mjs`, the `packs.yml` "10" wording and `README.md` follow; `node --test tools/dino/music/music.test.mjs` passes.
- [x] 2. Music update for installed phones (shared code, so Android, iOS and Windows alike): when the catalog's `dino-music` version is higher than the installed one, `MusicPackStore` downloads and installs it, replacing the old pack folder, never touching the own-music folder; a failed download keeps the old pack playing. Unit tests: newer version replaces, same version does nothing, failed download keeps the old one, a saved order holding the removed id plays without it and Dunes first for a fresh order.
- [x] 3. Release (done 2026-12-15: `packs-13` published by `packs.yml` run 49509665684 from `feat/s655`, `music_pack` = 2, kokoro carried over from `packs-12`; read back: `dino-music-2.zip` holds 9 tracks in the order dunes, soundscape-dust, relaxing-piano, petricore, summer21, ambient-space-texture, space-ambient-voyage, celestial-melody, forgivenes, no esta-tarde; `packs.json` lists 36 packs, every other version as in `packs-12`): run `packs.yml` for the next `packs-<n>` with `music_pack` = `2` (built from this branch's `picks.json`) and every other pack carried over from `packs-12`, as the workflow's carry-over inputs allow (standing approval: packs releases need no ask). Read back the release: `dino-music-2.zip` lists 9 tracks, Dunes first, no Esta tarde.
- [x] 4. `PackConstants.cs`: the catalog URL points at the new `packs-<n>`.

**Verification**
- Tool tests and `DinoReader.Tests` / `Shared.Tests` pass.
- S21 (Android, phone already holding music 1): open the app, start music: it fetches music 2, the music list shows 9 tracks with Dunes first and no Esta tarde, playback starts with Dunes (fresh order). iOS: the same check on the next TestFlight build (shared code; listed under *Not yet verified* if no iPhone run is reachable).

*Changed while building:*
- `picks.json` holds 9 tracks, Dunes first; `PICK_COUNT` is 9.
- `MusicPackStore.UpdateAsync`: a newer catalog version replaces the pack (unpack to `.tmp`, check, rename; older versions deleted; own music untouched; a failure keeps the old pack).
- `BackgroundMusic` checks for an update on the first music start of a visit, rebuilds the playlist on `pack.Changed`, resolves the track at play time and skips tracks no longer on the phone (only ticked tracks as the fallback).
- `PackConstants` catalog URL points at `packs-13`.
- Decision (decided by this session, 2026-12-15): a track already playing when the update lands finishes once (also across a pause), then is never picked again; not changed.

*Checks:* music tests 23/23; `DinoReader.Tests` 6745 passed, 0 failed; `Shared.Tests` 1887 passed; Android Debug build 0 errors.

*Device (S21, 2026-12-15; logcat `D:/ReadTheStupidText-worktrees/reviews/s655-device/logcat.txt`):* music 1 to 2 update installs and removes music 1 (pass); after a restart Dunes plays first (pass); update while playing: playlist rebuilt, no stop, esta-tarde never chosen again (pass); update right after a pause: resume carries on the track already open, no crash (pass with note, see the decision above); own-music file untouched (pass, dummy file only).

*From review:*
- review read: `reviews/s655-medium.md` findings 7/7 "The catalog URL points at `packs-13`, which does not exist yet"
- review read: `reviews/s655-check.md` findings 5/5 "RebuildPlaylist leaves _waitingPath pointing into the deleted old pack folder"
- review read: `reviews/s655-check2.md` findings 3/3 "PlayableFrom fallback ignores ticked state and a null id"
- review read: `reviews/s655-check3.md` findings 2/2 "is written even when ResumePlayback found no playable track"
- Important findings applied: medium #1 (publish `packs-13`, item 3 above) and #2 (playlist rebuild on `pack.Changed`); check #1, check2 #1, #2, #3 applied. Medium #6 and check #2, #4 applied as small fixes.
- Skipped #3 (`reviews/s655-medium.md`): "Publish deletes the older folders before ForgetInstalled" - small finding, listed not fixed under the review gate (small ones are listed, not fixed).
- Skipped #4 (`reviews/s655-medium.md`): "fetched at every music start for an installed pack" - small finding, listed not fixed under the review gate.
- Skipped #5 (`reviews/s655-medium.md`): "The usage comment still says" - small finding, listed not fixed under the review gate.
- Skipped #7 (`reviews/s655-medium.md`): "No test for a failed `Directory.Move`" - small finding, listed not fixed under the review gate.
- Skipped #3 (`reviews/s655-check.md`): "no AudioPackLog line, no fallback report in a release build" - small finding, listed not fixed under the review gate.
- Skipped #5 (`reviews/s655-check.md`): "nothing tests the BackgroundMusic subscription" - small finding, listed not fixed under the review gate.
- Skipped #1 (`reviews/s655-check3.md`): "is written even when ResumePlayback found no playable track" - small finding (debug log only), listed not fixed under the review gate.
- Skipped #2 (`reviews/s655-check3.md`): "reads `_playlist.Order` (builds a new list each read)" - small finding (a few small allocations), listed not fixed under the review gate.
- Also left as is (brief): `MusicPackFetcherTests.cs` fixture URL still says `packs-12`.
- Review files are under `D:/ReadTheStupidText-worktrees/reviews`; the skip check needs `--root D:/ReadTheStupidText-worktrees`.

#### For CLAUDE.md
- A music pack change reaches installed phones only through a higher `music_pack` version in the catalog: `MusicPackStore.UpdateAsync` (`src/Dino/DinoReader.App/MusicPackStore.cs`) replaces the pack on the first music start of a visit, and `BackgroundMusic` resolves a track at play time and skips ids no longer on the phone. A new `picks.json` therefore needs a `packs.yml` run with a new `music_pack` and the `PackConstants.cs` catalog URL on that release. (Slice 655: docs/plan/slices/655-dino-music-drop-esta-tarde-dunes-first.md)

#### Not yet verified
- [phone] An update that lands well before a pause (only right after a pause was run on the S21).
- [phone] Update with real own-music tracks (only a dummy file was used).
- [phone] iOS: no iPhone run; check on the TestFlight build after merge.
