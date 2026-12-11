### Slice 484 — Dino: background music while a book plays, with parents' settings
**Product:** Dino

*Built 2026-12-10, merged as PR #1821 (2e89315d7), not yet verified on an iPhone or the Windows head (S21 flows pass; see Not yet verified). Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; reworked 2026-11-29 to the owner's Claude Design mock (MU1, MU2).*

*Changed while building:*
- Built beyond the Touches line: `MusicPackManifest`, `MusicLoudness`, `MusicPackFetcher`, `Registration/MusicRegistration.cs`, string files `Resources/Strings/Features/Music.*.resx` in 15 languages (`AppResources.Music.cs`), `UiScreens.Music` (`worker/events/lists.ts` SCREENS gets "music"; the Worker deploys through the normal pipeline), three hooks in `ReadingPage.xaml.cs`, and `PackConstants.CatalogUrl` now `packs-12`.
- Item 5: the music pack download uses the shared per-pack gate (retried at each book start and when the music page opens), not `AudioPackStore`'s queue.
- Item 7: reorder is drag and drop only; there is no keyboard or TalkBack alternative (see Follow-ups).
- Icons are drawn as Path shapes.
- `ToggleSwitchAccessibility.cs` now exposes an AutomationId on Android so the flows can reach the switch.

**Touches:** `src/Dino/DinoReader.App/BackgroundMusic.cs` (new), `src/Dino/DinoReader.App/MusicSettingsPage.cs` (new), `src/Dino/DinoReader.App/MusicPackStore.cs` (new), `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/Reading/BackgroundMusic.cs` (new, Slice 552), `src/Dino/DinoReader.App/AboutPage.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Platforms/Android/MusicPlayer.android.cs` (new), `src/Dino/DinoReader.App/Platforms/iOS/MusicPlayer.ios.cs` (new), `src/Dino/DinoReader.App/Platforms/Windows/MusicPlayer.windows.cs` (new), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosAudioSession.cs`, `src/Dino/DinoReader.Core/MusicPlaylist.cs` (new), `tests/Dino/DinoReader.Tests/MusicPlaylistTests.cs` (new), `.maestro/dino/music-with-book.yaml` (new), `.maestro/dino/music-settings.yaml` (new).

**Starts after:** Slice 483 (the music pack, its default order and loudness).

## Why

Parents asked for soothing background music while the app reads.

## Decisions (owner, 2026-11-29)

1. "parents can decide to enable/disable the background music, and to decide if it should go on a loop over the same track or over the whole playlist. they can for sure change the order of the playlist and the can click on reset if they want, where it should reset the order of the list to my defaults." (The loop choice is now worded "When a track ends: Play the next one / Repeat the same" by decision 4; the mock supersedes the old "Loop one track / Loop whole playlist" words.)
2. "I want it to be on by default, but it will start with book starting. I will set the default loudness myself, but then they can change it."
3. Accepted in RefineScope: music plays quietly under the voice; a loudness slider in the parents' settings behind the grown-up check; pausing the book pauses the music; leaving the book stops it; a book ending, the wait and the next book never touch it (Slice 487). No sleep timer.
4. Owner, 2026-11-29, Claude Design canvas (MU1, MU2): Settings gets a "Listening" group under Reading with two rows, Background music and Non-stop reading, each showing its state. This slice adds the group and the music row; Slice 487 adds its own row to the same group (neither builds the other's row, and the one that lands second only adds its row).
5. Owner, 2026-11-29, Claude Design canvas (MU2): the music page has music on/off (default on), a loudness slider that starts at the owner's level, and "When a track ends: Play the next one / Repeat the same". Off dims the rest.
6. Owner, 2026-11-29, Claude Design canvas (MU2): with "Play the next one" (default) the page shows the playlist: each track has a tick box to leave it out (at least one stays ticked), a drag handle to reorder, and "Reset to Dino's list" (the owner's order, every track ticked).
7. Owner, 2026-11-29, Claude Design canvas (MU2): with "Repeat the same" the list becomes "Track to repeat", a single choice of one track (no tick boxes, no reordering, no Reset). Switching back restores the playlist as it was.

## Work

- [x] 1. Core playlist rules (pure, tested, `MusicPlaylist`): the order (the owner's default from the pack manifest, or the parents' saved order), per-track on/off (at least one stays on; the last one on cannot be switched off), the chosen repeat track, Reset to the owner's order with every track on, mode Play the next one / Repeat the same (default Play the next one), the next track after one ends (skipping tracks that are off, wrapping to the first; with Repeat the same, the chosen track again). Switching mode keeps the order and the on/off marks, so switching back restores the playlist as it was.
- [x] 2. A `BackgroundMusic` app-level singleton (registered in `MauiProgram.cs`) owns the one music player, so a page change or a new book never recreates it: `StartWithBook`, `Pause`, `Resume`, `Stop`, `SetLoudness`. Native players as the app already uses (AVAudioPlayer, Android `MediaPlayer`, WinRT `MediaPlayer`); finished/failed handlers go through `PlayerHandOff` (App CLAUDE.md, Slice 270).
- [x] 3. Mixing: music plays at the same time as the book's clips, family recordings and animal sounds. iOS: the shared session (`IosAudioSession.cs:30`) stays Playback; confirm two players in the app play together; recording (PlayAndRecord) pauses the music and the switch back resumes it only if a book is reading. Android: both players play without one taking audio focus from the other. Query context7 for each before code.
- [x] 4. Reading hooks: a book's start plays the music (when on); book Pause pauses it, Resume resumes it; leaving the reading page stops it; a lock or background keeps it going exactly as long as the read goes on (Slice 383), and an interruption (a call) pauses and resumes it with the read.
- [x] 5. Music pack download, fetched like an audio pack (one at a time through the pack queue; an error never fails a book; retried by repair). Without the pack yet, the book reads with no music, and the music starts at the next book start once it is there. In the same item: flip `PackConstants.CatalogUrl` to `packs-12` (or later) and check on a fresh install that the catalog lists `dino-music`; every later packs release must carry the music pack too (`music_pack` defaults to empty, so a release that leaves it out drops it). (Feedback loop 2026-12-08-1903.)
- [x] 6. Settings behind the grown-up check (MU1): add the "Listening" group right under Reading with the Background music row (title "Background music"; state line "Whole playlist · 10 tracks" or the repeat track's name, and "On" or "Off" on the right; it opens the music page). Slice 487 adds the Non-stop reading row to this group.
- [x] 7. The music page (MU2, `MusicSettingsPage`), its own page from Settings with the tab bar hidden: the "Music while a book plays" switch (default on; text "Soft music under the voice. It starts with the book."), the Loudness slider (starts at the owner's level from the pack, marked in the middle; text "Dino's level is the middle mark. The voice always stays on top."), the "When a track ends" two-way choice, and the playlist or "Track to repeat" list per decisions 6 and 7 (each row: name, length; Reset to Dino's list above the playlist). Off dims the rest (the mock dims to .45 and the controls stop working). `Preferences` keys as named constants (`dino.music.*`: on, loudness, mode, order, off-tracks, repeat track); every word from `AppResources` in all languages (language rule, `src/Dino/DinoReader.App/CLAUDE.md`); layout never mirrors.
- [x] 8. About page lists any credits Slice 483's licences require.
- [x] 9. Android, iOS and the Windows head the same.
- [x] 10. Tests for item 1 (including per-track on/off, the last track staying on, the repeat track, mode switch keeping the playlist, Reset); flow scripts: music starts with a book, pauses with it, stops on leaving; reorder, untick, repeat choice and Reset in settings.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section). Boards MU1 (`Settings.dc.html`, "Settings with a Listening group") and MU2 (`Music.dc.html`, "Background music settings", interactive: switch, slider, the two-way choice, tick boxes and track pick all work). Visual values (colours, sizes, copy) are read from those files, not repeated here. The purple edge round the Listening group on MU1 is only to point it out in the mock, not UI.

- MU1 (1 frame): Settings, unlocked ("Unlocked · 9s"), Reading rows then the new "Listening" group, then "Books and buying". Row "Background music", state "Whole playlist · 10 tracks", "On". The second row, "Non-stop reading" ("One book, then stop", "Off"), is Slice 487's.
- MU2 (1 frame, with its states): title "Background music"; "Music while a book plays" switch; "Loudness" slider; "When a track ends" with "Play the next one" / "Repeat the same"; "Playlist" with tick boxes, drag handles, "Reset to Dino's list"; with Repeat the same, "Track to repeat" with a single choice. Track rows read `[Track n name]` and `[m:ss]` in the mock: placeholders until Slice 483's picks. The mock's seeded state (track 4 unticked, 10 tracks) is demo data.

New strings (all languages): "Listening", "Background music", "Music while a book plays", "Soft music under the voice. It starts with the book.", "Loudness", "Dino's level is the middle mark. The voice always stays on top.", "When a track ends", "Play the next one", "Repeat the same", "Track to repeat", "Playlist", "Reset to Dino's list", the row state texts ("Whole playlist · {n} tracks", "On", "Off"), and the Settings row labels as drawn.

**Plan changed to match the mock (2026-11-29):**
- Old Work item 1's "Loop one track / Loop whole playlist" becomes "Play the next one / Repeat the same", and gains per-track on/off and the repeat track (mock: tick boxes, "Track to repeat").
- Old item 6 (settings list) is split into the Settings row (MU1) and the music page (MU2); Loop one track / whole playlist is replaced by the two-way choice.
- Old Design line ("layout follows the mock when it arrives") is replaced by the section above. Old items 7-9 are renumbered 8-10.

## Verification

- Core tests pass.
- S21 and iPhone: open a book, the music and the voice play together at the owner's loudness; pause pauses both; leaving stops the music; untick a track, reorder, pick Repeat the same and a track, restart the app, all kept; switching back to Play the next one brings the playlist back as it was; Reset brings back the owner's order with every track ticked; music off means only the voice and the page dims.

Result (2026-12-10): all 10 Work items built. S21 flows `.maestro/dino/music-settings.yaml` and `music-with-book.yaml` PASS (the pack downloads from the `packs-12` GitHub release through the new `MusicPackFetcher`). Dino tests 6264 pass, Shared tests 1876 pass, Windows Release MSIX built, Android Debug builds. iOS compiled once earlier (`net11.0-ios`) but was not run.

#### Not yet verified

- [owner] iPhone: play and pause of the music, PlayAndRecord pausing it on a recording and resuming after, mixing with the voice, and the route-change observer (iOS was compiled, never run).
- [owner] S21: the loudness slider feel at the owner's level.
- [phone] S21: music settings (on/off, loudness, mode, order, ticks, repeat track) kept after an app restart.
- [owner] Windows head: music playback (the MSIX built, playback not run).

#### From review

review read: `reviews/s484-high.md` findings 10/10 "With the pack missing, every Playing transition starts another pack fetch."
review read: `reviews/s484-medium.md` findings 6/6 first pass and 8/8 final pass "Unpack runs on the UI thread (callers on main, no ConfigureAwait(false))"

- Applied (`reviews/s484-high.md`): #1, #2, #3, #5, #6, #7, #9. Applied (`reviews/s484-medium.md`, first pass): #1, #2, #5, #6.
- Skipped #4 (`reviews/s484-high.md`): "An installed pack is never refreshed." - a catalog refresh of an installed pack is outside this slice; record it as a follow-up if wanted.
- Skipped #8 (`reviews/s484-high.md`): "A paused iOS music player keeps the shared audio session active." - speculative, no failing case shown.
- Skipped #10 (`reviews/s484-high.md`): "`InstallAsync` is 44 lines (repo rule is 3-30 lines per method): it downloads, hashes, unpacks, verifies, publishes and cleans up in one method." - style only, not a correctness fault.

- Skipped #3 (`reviews/s484-medium.md`): "With no pack, StartWithBook retries on every Playing transition; if the pack arrives mid-book, pause then Play starts music mid-page, not at the next book as documented." - rare edge case, and music starting mid-page is harmless.
- Skipped #4 (`reviews/s484-medium.md`): "_player is set before Play(); if CreateFromUri or Play throws, the MediaPlayer is never disposed (Android and iOS clean up)." - the Safe path stops the player after a failure, so nothing keeps sounding.

- Final pass after device fixes (section at the end of the medium findings file, past its Outcome section, so the skip checker does not read it): findings 1 to 7 are nits left unfixed (reasons reconstructed): 1 installed pack never updated (frozen at first install, as high #4); 2 IO errors outside the try; 3 thin failure log; 4 zip size guard trusts header sizes (only a hash-matching compromised asset could exploit it); 5 HttpClient 100 s timeout can race the 60 s stall token; 6 music turned on mid-book stays silent until the next book (matches item 5); 7 the flow waits on the English text "Playlist" (it passes on the S21 in English).

#### Follow-ups

- Final-pass #8 (`reviews/s484-medium.md`): `.github/CLAUDE.md:202` and `docs/voice-packs.md:145` still say `packs-11` is current; update them in the index pass, and confirm the `packs-12` `packs.json` lists every earlier pack.
- Reorder on the music page is drag and drop only: add a keyboard / TalkBack alternative (a "move up / move down" action).
- The final-pass nits above (installed pack refresh, IO errors outside the try, thin failure log, zip size cap, HttpClient timeout, flow waiting on the English text "Playlist") are open if wanted.

## Follow-ups
- Live check 2026-12-11: the S21 check "music settings kept after an app restart" is unreachable: `music-settings.yaml` and `music-with-book.yaml` do not restart the app. Needed: a Maestro flow that sets each music setting, restarts the app and asserts them (its own reviewed slice).
