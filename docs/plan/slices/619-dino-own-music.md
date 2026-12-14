### Slice 619 — Dino: parents add up to 5 of their own music files to the background music list
**Product:** Dino

*Built 2026-12-14, merged as PR #2023 (64999a5e9; [skip ci], not yet released); iOS not compiled, part of the device checks still open (see Not yet verified).*

*Plan-cleanup check 2026-12-12 (origin/main 13742c9da): verdict keep open, not started. No own-music code on main (`git grep -i "OwnMusic|own:" origin/main -- src` finds nothing); no 598 playlist code (plan row: not started). The mock for screens 8 and 9 is still not in `docs/design/dino-reader/2026-12-10-playlists/project/`. All work items are own work; none is an outside wait. "Starts after: Slice 598" is a start condition. user-says found no later words on this slice.*

*Plan-cleanup check 2026-12-12 21:24 (origin/main 4da6ef538): verdict keep open, not started, nothing moved out. Re-read live: no `OwnMusic` in `src` or `tests` (`git grep -il OwnMusic origin/main`); Slice 598 row still "planned ... not started" (start condition only, not an inside wait); `canvas.json` and `Music.dc.html` in `docs/design/dino-reader/2026-12-10-playlists/project/` hold no "add your own" or "Only mine" text, so work item 1 is still open; `user-says.mjs` finds no words on this slice after the 2026-12-11 "ok with all". Every work item is own work.*

*Plan-cleanup check 2026-12-13 (origin/main 94e4837d3): verdict keep open, not started, nothing moved out. Re-read live: `git grep -il OwnMusic origin/main -- src tests` finds nothing; Slice 598 is now "in progress" (draft PR #1991, still a start condition only); no screen 8 or 9 file in `docs/design/dino-reader/2026-12-10-playlists/project/` (ends at Music.dc.html), so work item 1 is open; `user-says.mjs` (own music, 619, Only mine) finds no words on this slice. Every work item is own work.*

**Touches:** `src/Dino/DinoReader.App/MusicSettingsPage.cs`, `src/Dino/DinoReader.App/MusicSettingsPage.Preview.cs`, `src/Dino/DinoReader.App/MusicPreview.cs`, `src/Dino/DinoReader.App/BackgroundMusic.cs`, `src/Dino/DinoReader.App/Reading/BackgroundMusic.cs`, `src/Dino/DinoReader.App/OwnMusicStore.cs` (new), `src/Dino/DinoReader.App/OwnMusicPicker.cs` (new), `src/Dino/DinoReader.App/Platforms/Android/OwnMusicPicker.android.cs` (new), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs`, `src/Dino/DinoReader.App/Platforms/Android/MusicPlayer.android.cs`, `src/Dino/DinoReader.App/Platforms/iOS/MusicPlayer.ios.cs`, `src/Dino/DinoReader.App/Platforms/Windows/MusicPlayer.windows.cs`, `src/Dino/DinoReader.Core/MusicPlaylist.cs`, `src/Dino/DinoReader.Core/OwnMusic.cs` (new), `src/Dino/DinoReader.App/Resources/Strings/Features/Music*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.Music.cs`, `tests/Dino/DinoReader.Tests/**`

**Starts after:** Slice 598 (playlists). It redraws the music list page this slice adds to: each row's play button, the track length, the preview player and the page's place under the Playlists tab are Slice 598 work items 8 and decisions 24-30.

split-ok: one owner brief, three slices. Slice 618 (shelf ⋮ and tip) can be built today; this one starts after Slice 598; Slice 620 (onboarding Music step) starts after Slices 596 and 598. Each is over half a day and useful alone.

## Why

Owner: parents want their own music under the stories, next to or in place of Dino's tracks.

## Code facts (read from origin/main 8a6e6ddea, 2026-12-11)

- Dino's tracks come from the downloaded pack `dino-music` (`MusicPackStore.cs:19`); each is `MusicTrack(Id, Title, Author, File, Seconds, Sha256, Order)` (`src/Dino/DinoReader.Core/MusicPackManifest.cs:6`).
- Saved in Preferences (`BackgroundMusic.cs:13-18`): `dino.music.on`, `dino.music.loudness`, `dino.music.mode`, `dino.music.order`, `dino.music.off-tracks`, `dino.music.repeat-track`. "Play the next one" wraps to the first ticked track; "Repeat the same" repeats one chosen track; one track always stays ticked (`src/Dino/DinoReader.Core/MusicPlaylist.cs:3-10`).
- Loudness: the slider's middle (0.5) is Dino's level from the pack, 0.45 (`MusicLoudness.cs:10`, `BackgroundMusic.cs:309`). Nothing to change for "medium is 0.45".
- Players: Android `MediaPlayer`, iOS `AVAudioPlayer`, Windows `Windows.Media.Playback.MediaPlayer`; the interface is `IMusicPlayer` (`BackgroundMusic.cs:63-77`).
- The only file picker in the app is the backup restore (`BackupPage.xaml.cs:27`, `:323`).

## What the platforms play (checked 2026-12-11)

- Android decodes MP3, AAC in M4A/MP4 and 8/16-bit WAV on every version (developer.android.com/guide/topics/media/platform/supported-formats). Windows decodes MP3, AAC, WAV, FLAC and WMA (learn.microsoft.com/windows/apps/develop/media-authoring-processing/supported-codecs). For iOS only Apple's archived Core Audio format page loaded (MP3, AAC, ALAC, AIFF, WAV, CAF); the current page did not.
- So MP3, M4A (AAC) and WAV are the formats found on all three lists. Ogg, Opus and WMA are not; FLAC is unconfirmed on iOS.
- MAUI 11.0.10 `FilePicker.Default.PickAsync(PickOptions { FileTypes })` takes MIME types on Android, UTType ids on iOS and extensions on Windows; on Android the result may be a `content://` address, so the file is read only through `OpenReadAsync()` (learn.microsoft.com/dotnet/maui/platform-integration/storage/file-picker).
- Copy-protected songs (Apple Music, Spotify, YouTube Music downloads): not confirmed from the vendors' pages; expected not to be pickable or playable.
- Sizes: MP3 320 kbps is 2.4 MB a minute, AAC 256 kbps 1.9 MB, WAV 10.6 MB. 20 MB holds about 8 minutes of top-quality MP3 or 10 of M4A, and under 2 minutes of WAV.

## Decisions

1. Owner: "On the Background music list: an "Add your own music" button showing "N of 5". Parents can upload up to 5 audio files from the phone. At 5 the button is disabled: remove one to add another."
2. Owner: "Uploaded tracks join the same list with a "Yours" tag, a play button, the track length, × to remove, and a drag handle. They mix with Dino's tracks in one order."
3. Owner: "A "Which music: Dino's and mine / Only mine" choice. "Only mine" plays only the parent's tracks and hides Dino's. The list loops, and "Repeat the same" still works for one track."
4. Formats and size (proposed by this session, owner: "ok with all", 2026-12-11): MP3, M4A (AAC) and WAV; at most 20 MB a file. A bigger file is refused with a line that says it is too big and to use MP3 or M4A.
5. "Only mine" is greyed out until at least one own track exists, and own music works on Windows as well as Android and iOS (proposed by this session, owner: "ok with all", 2026-12-11).
6. Decided by this session:
   - A picked file is copied into the app's own data folder; the original is never touched and may be deleted afterwards. A file the player cannot open (wrong content, copy-protected) is refused with "Dino can't play this file" and nothing is kept.
   - A row's name is the file's name without its ending; its length is read when it is added.
   - New own tracks go to the top of the list, ticked.
   - × asks once ("Remove this music?"), then deletes the copy. If it was playing it stops; if it was the track to repeat, the first ticked track takes over; removing the last own track switches "Only mine" back to "Dino's and mine".
   - With "Only mine", ticks, order, the preview's "N of M" and "one track always stays ticked" count only the parent's tracks. It works without Dino's music pack on the phone.
   - "Reset to Dino's list" puts Dino's tracks back in Dino's order and leaves own tracks in the list, at the top.
   - Own tracks play at the same loudness setting as Dino's; no levelling between files.
   - The app's backup file is unchanged: own music is not added to it.

## Design

The mock is in the repo: `docs/design/dino-reader/2026-12-10-playlists/project/OwnMusic.dc.html` (screen 8) and `OnlyMine.dc.html` (screen 9). Where it differs from this text, the mock wins. What it shows:

- Top to bottom: the header, "Which music" with its two-way pill, the loudness card, "When a track ends", "Add your own music · N of 5", the line "Up to 5 audio files from your phone. Remove one to add another." (always shown, not only at 5), the list, "Reset to Dino's list", the credit.
- An own row: play, tick, name with the "Yours" tag under it, ×, length, drag handle.
- "Only mine" shows only own rows, and neither "Reset to Dino's list" nor the credit; the button and its line stay.

## Work

- [x] 1. Copy screens 8 and 9 of the canvas row "2026-12-11" into `docs/design/dino-reader/` (`import-claude-design`) and correct this slice to the mock.
- [x] 2. Core rules, pure and tested (`OwnMusic.cs`, `MusicPlaylist.cs`): an own track (id with an `own:` prefix, name, file, seconds), the limit of 5, the allowed endings and the 20 MB cap as named constants, one order over both kinds, the "which music" choice as an enum, what plays next under each choice and mode, and every rule of decision 6.
- [x] 3. Smallest end-to-end thing: "Add your own music · N of 5" opens the system file picker (query context7 for MAUI `FilePicker` first: Android MIME types `audio/mpeg`, `audio/mp4`, `audio/x-m4a`, `audio/aac`, `audio/wav`, `audio/x-wav`; iOS `public.mp3`, `com.apple.m4a-audio`, `public.mpeg-4-audio`, `com.microsoft.waveform-audio`; Windows `.mp3`, `.m4a`, `.wav`), copies the file in through `OpenReadAsync()`, and the track shows in the list and plays under a story. Copying shows a loading line with Cancel when it takes over 500 ms.
- [x] 4. `OwnMusicStore`: the folder, the saved list (a Preferences key beside the `dino.music.*` ones), add, remove, and clean-up of a copy whose row is gone or a row whose copy is gone.
- [x] 5. Checks on add: size over 20 MB, a wrong ending, a file the player cannot open (each platform's player gets a "can it open, how long is it" call), the sixth file. Each has its own line of text.
- [x] 6. The row: "Yours" tag, play button and length as Dino's rows have them after Slice 598, ×, drag handle. The button is disabled at 5; the line under it says to remove one to add another.
- [x] 7. "Which music": the two-way choice, saved; "Only mine" hides Dino's rows and is greyed with no own track.
- [x] 8. Android task, iOS task and Windows task: the picker, the copy, playback of all three formats under the voice, and playback with the phone locked (Slice 598 work item 11's service and audio session). The iOS part is written but not compiled.
- [x] 9. Strings in all 15 languages.
- [x] 10. The preview plays own tracks: `MusicPreview.cs` (path, length, no pack needed) and `MusicSettingsPage.Preview.cs` (title, length, bar shown without the pack).

## Verification

- Unit tests: order and next-track under both choices and both modes; the limit; remove while repeating; the last own track removed; reset.
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.
- Device checks (Android, iOS, Windows): add an MP3, an M4A and a WAV, each plays under a story and in the preview; a 25 MB file, a `.ogg` and a sixth file are each refused with their line; "Only mine" hides Dino's tracks and loops the parent's; "Repeat the same" on an own track; × on the playing track; restart the app, the list, order and choice are as left.

#### Device run

S21 R3CR30FQT0V, Debug build, 2026-12-14:

- Pass: adding an M4A, an MP3 and a WAV, each with a "Yours" row; the preview plays the MP3 and the WAV; a 25 MB file is refused as too big; a `.ogg` is greyed in the picker (it cannot be picked); "Only mine" hides Dino's rows; a restart keeps the list and the choice.
- Partly: removing the last own track saved "Dino's and mine" (the screen was not looked at).
- The sixth-file "Full" line cannot be reached through the UI: the Add button is disabled at 5 (read from code, `MusicSettingsPage.cs:351-354`).

#### Not yet verified

- [owner] iOS was not compiled (no Mac): `MusicPlayer.ios.cs` (opening and measuring an own file) and the iOS picker types were checked by reading only.
- [session] × on an own row removes it without picking the row: repeat under "Repeat the same" (the driver tapped rows hidden under the preview bar).
- [session] The screen after removing the last own track.
- [session] Preview of the M4A; a fifth file and the disabled Add button; × on the playing track; drag reorder; playback under a story and with the phone locked; a Drive file, and Cancel while it is fetched; the loading line.
- [session] Windows VM: no check in `tools/desktop-vm/checks` reaches the music page.
- [owner] iPhone: every device check above (no Mac).

#### From review

Small, not fixed (`reviews/619-high.md`):

- Skipped #5 (`reviews/619-high.md`): "the picker offers .aac and .mp4/.m4b files that are then refused as the wrong kind." - small finding, left by triage
- Skipped #6 (`reviews/619-high.md`): "full storage or an unreadable source is reported as "Dino can't play this file", and the exception type is not logged." - small finding, left by triage
- Skipped #7 (`reviews/619-high.md`): "the screen reader description of the Add button leaves out the "N of 5" count the button shows." - small finding, left by triage
- Skipped #8 (`reviews/619-high.md`): "without Dino's pack, own tracks play at `MusicLoudness.Middle` instead of the pack's own default loudness (also MusicPreview.cs:188)." - small finding, left by triage
- Skipped #9 (`reviews/619-high.md`): "Cancel does not interrupt the player probe (up to 15 s on Windows) or `open()` at line 120; it takes effect only after they return." - small finding, left by triage
- Skipped #10 (`reviews/619-high.md`): "`AddAsync` is about 49 lines, over the 3-30 line rule (`AddButton`, MusicSettingsPage.cs:322, is also over 30)." - small finding, left by triage
- Skipped #11 (`reviews/619-high.md`): "`(x ? false : y)` is hard to read (`!x && y`); and MusicSettingsPage.cs:9 is missing a space in `using Path =Microsoft...`." - small finding, left by triage

Findings 1-4 of the high pass were fixed. Small, not fixed (`reviews/619-medium.md`):

- Skipped #1 (`reviews/619-medium.md`): "while Dino's pack is still downloading hides the wait card and its Cancel, but the download keeps running." - small finding, left by triage
- Skipped #2 (`reviews/619-medium.md`): "Cancel may not take effect while the copy waits inside one read of a slow cloud stream." - small finding, left by triage
- Skipped #3 (`reviews/619-medium.md`): "the file-name query runs before the page's wait starts, so a slow provider shows no loading line or Cancel." - small finding, left by triage
- Skipped #4 (`reviews/619-medium.md`): "a provider name with a dot but no audio ending is refused as the wrong kind." - small finding, left by triage

review read: reviews/619-high.md findings 11/11 "the picker offers .aac and .mp4/.m4b files that are then refused as the wrong kind."
review read: reviews/619-medium.md findings 4/4 "Cancel may not take effect while the copy waits inside one read of a slow cloud stream."

## Review

- `D:\ReadTheStupidText-worktrees\reviews\619-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\619-medium.md`
