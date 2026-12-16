### Slice 655 — Dino: "Esta tarde vi llover" leaves the music list, Dunes plays first
**Product:** Dino

*Built 2026-12-15, merged as PR #2067 (42b5399ac, 2026-12-15); checked on the S21, not yet on iOS (see Not yet verified).*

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

- Saved order (from high review #3): `MusicPackStore.Replaced` event fires before `Changed`; `MusicSettings.RebaseOrder` (`BackgroundMusic.cs`), subscribed in `MusicRegistration.cs`, rewrites a saved order the parent never changed with `MusicPlaylist.RebaseOnNewPack(saved, oldDefault, newDefault)`, so Dunes is first there too; a real reorder is kept; own and unknown ids keep their slots.

*Checks:* music tests 23/23; `DinoReader.Tests` 6751 passed, 0 failed; `Shared.Tests` 1887 passed; Android Debug build 0 errors (after the saved-order fix).

*Device (S21, 2026-12-15; logcat `D:/ReadTheStupidText-worktrees/reviews/s655-device/logcat.txt`):* music 1 to 2 update installs and removes music 1 (pass); after a restart Dunes plays first (pass); update while playing: playlist rebuilt, no stop, esta-tarde never chosen again (pass); update right after a pause: resume carries on the track already open, no crash (pass with note, see the decision above); own-music file untouched (pass, dummy file only).

*Device run 2 (S21, 2026-12-15; logs `D:/ReadTheStupidText-worktrees/reviews/s655-device2/`):* PASS saved default order with summer21 unticked, music 1 to 2: Dunes first, no esta-tarde, tick kept. PASS parent reorder kept (minus esta-tarde). The state was set by writing prefs in `MusicSettings.Save`'s format, not through the UI; the tick state was read only from prefs.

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
- review read: `reviews/s655-high.md` findings 5/5 "Publish deletes older folders before ForgetInstalled/Changed"
- review read: `reviews/s655-check4.md` findings 4/4 "A parent's own track that was moved among or below Dino's tracks"
- review read: `reviews/s655-check5.md` findings 0/0 "own ids and unknown ids stay in their saved slots"
- High pass: 0 important as written. Finding 3 ("Dunes plays first" holds only for a phone with no saved order; any settings change saves the order) was promoted to important by the session because the owner asked for Dunes first. Fixed: `MusicPackStore.Replaced` fires before `Changed`; `MusicSettings.RebaseOrder` rewrites a saved order the parent never changed with `MusicPlaylist.RebaseOnNewPack(saved, oldDefault, newDefault)`; a real reorder is kept.
- check4 #1 (own track moved below a Dino track went back to the top) applied: own and unknown ids keep their slots, old Dino slots take the new default in turn. check5: 0 important.
- Skipped #1 (`reviews/s655-high.md`): "Publish deletes older folders before ForgetInstalled/Changed" - small, carried over from medium #3, listed not fixed under the review gate.
- Skipped #2 (`reviews/s655-high.md`): "an update landing while a track plays can leave a half-deleted old pack folder" - small (Windows only, playback stays correct), listed not fixed.
- Skipped #4 (`reviews/s655-high.md`): "StartForPlaylistCore now runs about 43 lines" - small, listed not fixed.
- Skipped #5 (`reviews/s655-high.md`): "Stale wording" - small: `tools/dino/music/fetch-tracks.mjs:2` says "10 picks", `.maestro/dino/music-settings.yaml:3` says packs-12; listed not fixed.
- Skipped #2 (`reviews/s655-check4.md`): "A throwing `Replaced` handler escapes InstallAsync" - small (the only handler is a Preferences write), listed not fixed.
- Skipped #3 (`reviews/s655-check4.md`): "the next start has no `replacing`" - small (process kill between publish and rebase, microseconds wide), listed not fixed.
- Skipped #4 (`reviews/s655-check4.md`): "have no test: removing the subscription" - small (`RebaseOrder` and the `Replaced` wiring untested), listed not fixed.
- Also left as is (brief): `MusicPackFetcherTests.cs` fixture URL still says `packs-12`.
- Review files are under `D:/ReadTheStupidText-worktrees/reviews`; the skip check needs `--root D:/ReadTheStupidText-worktrees`.

#### For CLAUDE.md (lifted 2026-12-15)
- A music pack change reaches installed phones only through a higher `music_pack` version in the catalog: `MusicPackStore.UpdateAsync` (`src/Dino/DinoReader.App/MusicPackStore.cs`) replaces the pack on the first music start of a visit, and `BackgroundMusic` resolves a track at play time and skips ids no longer on the phone. A new `picks.json` therefore needs a `packs.yml` run with a new `music_pack` and the `PackConstants.cs` catalog URL on that release. (Slice 655: docs/plan/slices/655-dino-music-drop-esta-tarde-dunes-first.md)

#### Not yet verified
- [phone] An update that lands well before a pause (only right after a pause was run on the S21).
- [phone] Update with real own-music tracks (only a dummy file was used).
- [phone] The unticked state (summer21) shown in the music settings list after the update (device run 2 read it only from prefs).
- [phone] iOS: no iPhone run; check on the TestFlight build after merge.
- [ ] Needs a committed flow (Slice 660 item 6, 2026-12-16): no `.maestro` flow or phone check installs an old music pack and then updates it (a pause in the middle, real own-music tracks, the unticked `summer21` row in the music settings list), so the live-check run marked the four `[phone]` lines above `unreachable: no flow, Slice 655`. Write one so the device stage can run it.
