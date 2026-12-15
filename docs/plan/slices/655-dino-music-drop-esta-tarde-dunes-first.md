### Slice 655 — Dino: "Esta tarde vi llover" leaves the music list, Dunes plays first
**Product:** Dino

*Planned 2026-12-15; build right away (owner: "plan and implement it right away").*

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
- [ ] 1. `picks.json`: drop `esta-tarde-vi-llover-solo-piano-arrageme-1d89336f`, put `dunes-0ce95b3a` first. `PICK_COUNT` becomes 9; `music.test.mjs`, the `packs.yml` "10" wording and `README.md` follow; `node --test tools/dino/music/music.test.mjs` passes.
- [ ] 2. Music update for installed phones (shared code, so Android, iOS and Windows alike): when the catalog's `dino-music` version is higher than the installed one, `MusicPackStore` downloads and installs it, replacing the old pack folder, never touching the own-music folder; a failed download keeps the old pack playing. Unit tests: newer version replaces, same version does nothing, failed download keeps the old one, a saved order holding the removed id plays without it and Dunes first for a fresh order.
- [ ] 3. Release: run `packs.yml` for the next `packs-<n>` with `music_pack` = `2` (built from this branch's `picks.json`) and every other pack carried over from `packs-12`, as the workflow's carry-over inputs allow (standing approval: packs releases need no ask). Read back the release: `dino-music-2.zip` lists 9 tracks, Dunes first, no Esta tarde.
- [ ] 4. `PackConstants.cs`: the catalog URL points at the new `packs-<n>`.

**Verification**
- Tool tests and `DinoReader.Tests` / `Shared.Tests` pass.
- S21 (Android, phone already holding music 1): open the app, start music: it fetches music 2, the music list shows 9 tracks with Dunes first and no Esta tarde, playback starts with Dunes (fresh order). iOS: the same check on the next TestFlight build (shared code; listed under *Not yet verified* if no iPhone run is reachable).
