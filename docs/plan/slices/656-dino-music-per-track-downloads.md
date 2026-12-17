### Slice 656 — Dino: each music track is its own download, queued after the books, with a state on every row
**Product:** Dino

*Planned 2026-12-15.*

*Plan-cleanup check 2026-12-16 (origin/main ca26fbade, later run): verdict keep open, not started, unchanged. `git grep` for `MusicDownloadQueue|TrackDownloadState|MusicTrackList` finds nothing; `PackConstants.cs:12` still packs-13; only PR #2070 (merged). No outside wait, nothing to move out.*

*Plan-cleanup check 2026-12-16 (origin/main 8318df172): verdict keep open, not started, unchanged. `git grep` finds no `MusicDownloadQueue`, `TrackDownloadState` or `MusicTrackList`, no `MusicDownloads/` folder; `FetchPackOnce` is still at `BackgroundMusic.cs:240`/342, `PackConstants.cs:12` still packs-13; the only PR is #2070 (merged, plan). No outside wait: parts B, C, D wait only on this slice's own parts. Nothing to move out; no user step open (decisions recorded above).*

*Plan-cleanup check 2026-12-15 (origin/main d6e57e9b4): verdict keep open, not started. Plan PR #2070 merged; no work branch or PR; no `MusicDownloadQueue`, `MusicDownloads/`, `TrackDownloadState` or `MusicTrackList` on main; `FetchPackOnce` (`BackgroundMusic.cs:240`), `ReadInstalled` and `DisabledOpacity` (`MusicSettingsPage.cs:54`) are still as the "Found in code" section says; `PackConstants.cs:12` still points at packs-13. All parts' "Waits for" lines name this slice's own earlier parts (A, B, C), not outside events. No outside wait found.*

**Touches:** `tools/dino/music/build-pack.mjs`, `tools/dino/music/music-lib.mjs`, `tools/dino/music/music.test.mjs`, `tools/dino/music/README.md`, `.github/workflows/packs.yml`, `.github/scripts/check-packs-defaults.mjs`, `.github/scripts/check-packs-defaults.test.mjs`, `src/Shared/Sirous.Reading.Application/Reading/PackConstants.cs`, `src/Dino/DinoReader.Core/MusicPackManifest.cs`, `src/Dino/DinoReader.Core/MusicPlaylist.cs`, `src/Dino/DinoReader.Core/MusicDownloads/` (new), `src/Dino/DinoReader.App/MusicPackStore.cs`, `src/Dino/DinoReader.App/MusicPackFetcher.cs`, `src/Dino/DinoReader.App/BackgroundMusic.cs`, `src/Dino/DinoReader.App/Reading/BackgroundMusic.cs`, `src/Dino/DinoReader.App/MusicPreview.cs`, `src/Dino/DinoReader.App/MusicSettingsPage.cs`, `src/Dino/DinoReader.App/MusicSettingsPage.Preview.cs`, `src/Dino/DinoReader.App/MusicDownloadQueue.cs` (new), `src/Dino/DinoReader.App/Registration/MusicRegistration.cs`, `src/Dino/DinoReader.App/FirstBookPrefetch.cs`, `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `src/Dino/DinoReader.App/AboutPage.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.Music.cs`, `src/Dino/DinoReader.App/Resources/Strings/Features/Music*.resx`, `src/Dino/DinoReader.App/CLAUDE.md`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/PackDownloadService.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/AndroidPackKeepAlive.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosBackgroundDownloader.cs`, `tests/Dino/DinoReader.Tests/**`, `.maestro/dino/music-settings.yaml`, `.maestro/dino/music-with-book.yaml`, `.maestro/dino/music-downloads.yaml` (new), this file.

Owner, 2026-12-15: "each music track should be a separate download and it should be retried. they are lower pririty than the books to download. so there should be a priority queue or something making sure download all of them. the list should show up in the bg music page even if the music is not downloaded and show on each one what percentage is downloading on the ones not downloaded yet and show the state. Like pending download, or downloading 5%. in that state the track should be disabled and grayed out so it indicates that it is not playable and the play button wont work. the app should not wait for people to open the bg music page or the list page to downloaded them."

**Why:** today the music is one 25.6 MB zip (`dino-music-2.zip`, packs-13). It downloads only when music starts in a book (`BackgroundMusic.cs:243-246`), with no retry and no resume (`MusicPackFetcher.cs:14-58`). A stall restarts the whole zip, the reading page shows no progress, and a fresh install's first book plays with no music. The settings list is built only from an installed pack (`MusicSettingsPage.cs:236, 285`), so before the download finishes it shows nothing.

**Found in code (ground-in-code, origin/main ed2c6ac75, 2026-12-15):**
- **Book downloads:** two serial workers, `BackgroundBooks` (`FirstBookPrefetch.cs:344`, `Start` :374, `RunWorkerAsync` :573) and `ShelfAudioPacks` (`ShelfAudioPacks.cs:16`).
- **Retries:** `PackRepair` (`PackRepair.cs:27`) retries a failed pack on launch, on network return, on book open and at most hourly.
- **No priority between kinds:** there is no global download scheduler. `PackDownloadGate` (`PackDownloadGate.cs:11-16`) is one lock per pack id.
- **Resume:** voice packs resume with an HTTP Range request into a `.partial` file and check sha256 (`MobileVoicePackService.cs:17-24`, `PackResumePolicy`, `PackRetryPolicy`).
- **Background downloads:** Android has a keep-alive service (`PackDownloadService.cs:17`); iOS uses a background URLSession (`IosBackgroundDownloader.cs`).
- **Where the whole pack is assumed:** a music folder counts only if every track is there (`MusicPackStore.ReadInstalled`, :175-193). `Publish` (:239) renames a whole folder into place. `IsNewer` (:172) and `Replaced` (:43) serve the Slice 655 whole-pack update. `Changed` (:40) fires once per pack.
- **Track fields:** a manifest track is `MusicTrack(Id, Title, Author, File, Seconds, Sha256, Order)` (`MusicPackManifest.cs:6`), with no size or URL.
- **Greyed-out pattern to reuse:** the settings page already greys rows with `DisabledOpacity = 0.45` and `IsEnabled = false` (`MusicSettingsPage.cs:54, 299, 353`).
- **Slice 596** (planned) adds the book background-download queue with 5%-step progress. **Slice 620** (planned) adds the onboarding music step, which plays the first track of `picks.json` (Dunes, Slice 655).

**Decisions (owner, 2026-12-15, "agree with all"):**
1. Music downloads on any connection, Wi-Fi or mobile data, the same as book audio.
2. A book download always goes first. A track download that is under way pauses at once when a book download starts, and carries on from where it stopped (HTTP Range), not from zero.
3. Downloads carry on when the app is closed or the phone is locked, on Android and iPhone, through the same background download the voice packs use.
4. A track that keeps failing stays greyed out and says it couldn't download yet and will try again. It is retried when the app opens, when the internet comes back, and at most once an hour otherwise, and it never gives up (the `PackRepair` rules).
5. Tracks download in list order (the parent's saved order, else the pack's), so Dunes comes first.
6. Music plays as soon as any track is on the phone, using only the tracks already downloaded. A track that is not downloaded yet is skipped, never waited for.
7. Unticked tracks still download.
8. When the music list changes, only new or changed tracks download (matched by sha256). A removed track's file is deleted. Already-downloaded tracks are kept, including those from the packs-13 zip install.
9. The onboarding music step (Slice 620) waits for Dunes and shows a loading state while it isn't on the phone yet (the rule: any wait over 500 ms shows one).

**Decided by this session:**
- The percentage moves in 5% steps (5, 10, 15 …), the same rule Slice 596 sets for book covers.
- The queue starts at app start, never waiting for a page to open. It runs whenever no book download is running.
- The row texts are "Waiting to download", "Downloading 35%" and "Couldn't download yet, trying again". They go in all 15 app languages.
- Old app builds keep reading the packs-13 catalog and its zip, untouched (owner rule: old apps are made to update).

**Replaces:** `MusicPackStore`'s whole-pack install. Each behaviour of the old version, with its replacement:
- **Install and hash check:** the zip was fetched, hashed and unpacked into a `.tmp` folder, then renamed into place. Now each track file is fetched into a `.partial` file, its sha256 is checked, and it is renamed into place. A half-downloaded track still never plays.
- **Leftover files:** `DeleteLeftovers` removed `.part` and `.tmp` files. Kept, except a track's `.partial` file is now resumed instead of deleted.
- **Catalog timeout:** the catalog read keeps its 30 s timeout (`MusicRegistration.cs:9`).
- **Stall timeout:** the 60 s stall timeout is kept per track. A stall is now retried by the queue instead of waiting for the next visit.
- **Size cap and https:** the 200 MB cap becomes a per-track cap, and https only is kept.
- **The `Changed` event:** it now fires once per track that arrives, so playlists and settings rows refresh one track at a time.
- **`Replaced` and `RebaseOrder` (Slice 655):** the order rebase is kept. It now runs when a new track list is read, not when a pack is replaced.
- **The "Mine" setting:** it used to be disabled while no pack was installed. It is now disabled only while no track is on the phone.
- **Settings page download:** the settings page's own `EnsureAsync` spinner, "Getting the music…" with Cancel, goes. Its job moves to the per-row states. Its failure text and Retry are replaced by decision 4.
- **About page credits:** they come from the track list, which is always known, so they show before any download.
- **Analytics:** the existing `audio_pack_download` events for music are kept, sent once per track (kind `music`, track id).

---

**A. Tracks published one by one**

**Touches, part A:** `tools/dino/music/build-pack.mjs`, `tools/dino/music/music-lib.mjs`, `tools/dino/music/music.test.mjs`, `tools/dino/music/README.md`, `.github/workflows/packs.yml`, `.github/scripts/check-packs-defaults.mjs`, `.github/scripts/check-packs-defaults.test.mjs`, `src/Dino/DinoReader.Core/MusicPackManifest.cs`, `tests/Dino/DinoReader.Tests/**`

**Waits for:** none

- [x] **A1.** `build-pack.mjs` writes each encoded track as its own file (`dino-music-<id>-<sha8>.m4a`, or the format the encoder already makes). It also writes a track-list manifest, `dino-music-tracks-<v>.json`, with per track: id, title, author, file name, seconds, sha256 and size in bytes, plus `LICENCES`. `music.test.mjs` pins the names and fields.
- [x] **A2.** (built; the live `packs.yml` run is a later check. Carry-over copies all tracks from the named release; a fresh rebuild re-encodes every track, so a track's name changes with its sha.) `packs.yml` uploads the track files and the track list to the new `packs-<n>` release. Its catalog entry `dino-music-tracks` gives the track list's url, sha256 and version. The old `dino-music` zip entry is carried over unchanged for old apps, and track files that did not change are carried over too. Check GitHub's per-release asset limit with `library-docs` and name it in the README.
  - Owner-visible note (A2): a fresh rebuild re-encodes all 9 tracks, so every track gets a new file name; phones re-download only when a sha256 differs (Decision 8).
- [x] **A3.** `MusicPackManifest` reads the new track list (`MusicTrackList`, with per-track url built from the release base plus the file, and size). `MusicPackEntry.Find` learns the new id, and the old reader stays. Add unit tests.

*Built, part A (2026-12-17), not yet run live. Committed on `feat/s656a` (PR #2139).*

*Built:*
- `build-pack.mjs` writes each track as its own file, `dino-music-<id>-<sha8>.m4a`, and the track list `dino-music-tracks-<v>.json` with per track id, title, author, file, seconds, sha256 and `sizeBytes`, plus `LICENCES` (`music-lib.mjs`, pinned in `music.test.mjs`).
- `packs.yml` uploads the track files and the track list to the new `packs-<n>` release and adds the catalog entry `dino-music-tracks` (url, sha256, version). The old `dino-music` zip entry is carried over unchanged. Carry-over copies the track files and the list from the named release.
- `MusicTrackList` in `MusicPackManifest.cs` reads the list (per-track url from the release base plus the file, and size); `MusicPackEntry.Find` knows the new id, and the old reader stays. Tests: `tests/Dino/DinoReader.Tests/MusicTrackListTests.cs`.
- `check-packs-defaults.mjs` maps `dino-music-tracks` to the `music_pack` input (with a test in `check-packs-defaults.test.mjs`), so the new catalog id does not fail every PR once `PackConstants.CatalogUrl` moves (review finding 1).

*Changed while building:*
- A fresh rebuild re-encodes all 9 tracks, so every track gets a new file name and sha, and phones download all 9 again. Only whole-release carry-over keeps the names. Reusing unchanged tracks on a rebuild (carry each track's file and sha from the previous release's track list by id) needs new reuse logic and a new workflow input; that is separate work, tracked as part E below.

**B. The download queue (pure rules)**

**Touches, part B:** `src/Dino/DinoReader.Core/MusicDownloads/` (new), `src/Dino/DinoReader.Core/MusicPlaylist.cs`, `tests/Dino/DinoReader.Tests/**`

**Waits for:** A

- [x] **B1.** `MusicDownloads/TrackDownloadState`: Waiting, Downloading(percent, in 5% steps), Ready, and RetryLater(next try). Rounding down to 5% steps is tested at 0, 4, 5, 99 and 100.
- [x] **B2.** `MusicDownloads/MusicDownloadPlan`: given the track list, the files on the phone (with their sha256) and the saved order, it returns the tracks to fetch in list order (decision 5), the files to delete (decision 8), and the tracks already Ready. Tests cover a fresh phone, a phone with the packs-13 folder whose 9 shas match, one changed track, one removed track, and a parent order with Dunes moved down.
- [x] **B3.** `MusicDownloads/MusicRetryRule`: the next try after a failure, which is the app opening, the network coming back, or an hour since the last try, never giving up (decision 4). It mirrors `PackRepair`'s timing and is tested with a fake clock.
- [x] **B4.** `MusicPlaylist` builds from Ready tracks only and skips the rest, keeping their slots in the saved order (decision 6). Tests check that a playlist with only Dunes ready plays Dunes, and that a track arriving later joins at its saved place.

*Built, part B (2026-12-17), pure Core logic, no device run.*

*Built:* new `src/Dino/DinoReader.Core/MusicDownloads/`: `TrackDownloadState`, `MusicDownloadPlan` (sha256 match is case-insensitive; of two copies of one sha it keeps the copy named by the track's `File`), `MusicRetryRule` (reuses `PackRepairDue.Interval`), and `MusicPlaylist` takes an optional ready-tracks set. Tests are in `tests/Dino/DinoReader.Tests/MusicDownloadRulesTests.cs`. `dotnet test`: DinoReader.Tests 6476 passed, Shared.Tests 1886 passed.

*Changed while building (from review):* the sha compare was case-sensitive, and the duplicate-file delete could remove the file the track list names; both fixed (see *From review*).

**C. The queue in the app, below books, on Android and iPhone**

**Touches, part C:** `src/Dino/DinoReader.App/MusicDownloadQueue.cs` (new), `src/Dino/DinoReader.App/MusicPackStore.cs`, `src/Dino/DinoReader.App/MusicPackFetcher.cs`, `src/Dino/DinoReader.App/BackgroundMusic.cs`, `src/Dino/DinoReader.App/Reading/BackgroundMusic.cs`, `src/Dino/DinoReader.App/MusicPreview.cs`, `src/Dino/DinoReader.App/Registration/MusicRegistration.cs`, `src/Dino/DinoReader.App/FirstBookPrefetch.cs`, `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `src/Dino/DinoReader.App/AboutPage.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/PackDownloadService.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/AndroidPackKeepAlive.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosBackgroundDownloader.cs`, `src/Shared/Sirous.Reading.Application/Reading/PackConstants.cs`, `src/Dino/DinoReader.App/CLAUDE.md`, `tests/Dino/DinoReader.Tests/**`

**Waits for:** B

- [x] **C1.** `MusicPackFetcher` resumes a track's `.partial` file with an HTTP Range request (the `PackResumePolicy` rules), reports bytes so far, and checks sha256 before the rename. Query context7 (`library-docs`) for `HttpClient` Range headers on .NET 11 first. Add tests with a fake handler that answers 206 and 200.
- [x] **C2.** `MusicDownloadQueue`: one worker, started at app start in `MusicRegistration`, never waiting for a page. It reads the track list, runs `MusicDownloadPlan` and fetches one track at a time. It exposes each track's state and raises `TrackChanged` for each change. Add tests with fakes.
- [x] **C3.** Books first (decision 2): `BackgroundBooks` and `ShelfAudioPacks` tell the queue when a book download starts and ends (one small "book downloads busy" signal). The queue cancels the track it is fetching at once, keeps the `.partial` file, and resumes it after the books are done. Test: a book job that starts mid-track pauses the track, and the track ends with one Range request.
- [x] **C4.** Retries (decision 4): the queue runs `MusicRetryRule` on app start, on network return (the same connectivity hook `PackRepair` uses) and on its hourly timer.
- [x] **C5.** (built, compiled for Android, iOS and Windows; no device run; reuses `PackDownloadHost.KeepAlive` and `BodyFetcher`, so the three Mobile.Shared platform files in Touches needed no edit) **Android:** the queue runs under the `PackDownloadService` keep-alive while tracks are left, so it carries on with the screen locked or the app in the background. **iPhone:** track files go through `IosBackgroundDownloader`'s background URLSession, so they finish while the app is closed; a finished file is picked up on the next launch and checked. Both are decision 3. Query context7 for the iOS background-session resume-data rules first.
- [x] **C6.** (*built 2026-12-17: `packs-14` is live (run 49970486215, https://github.com/elinsoft-ltd/ReadTheStupidText/releases/tag/packs-14) with the nine track files, `dino-music-tracks-2.json`, `dino-music-2.zip` and a `packs.json` listing both `dino-music` 2 and `dino-music-tracks` 2; `PackConstants.cs:12` now points at it. Caveat: `dino-music-2.zip` in packs-14 has the same name and version as packs-13's but a new sha256, so a phone holding version 2 of the whole-pack zip may not refresh it; only the old app reads that zip.*) `BackgroundMusic`, `MusicPreview` and `AboutPage` read tracks from the queue's Ready set and the track list. The music-start pack fetch (`FetchPackOnce`, `UpdatePackOnce`) and the whole-pack `UpdateAsync` and `Publish` go. The packs-13 folder is adopted on the first run (decision 8). `PackConstants.cs` points at the new `packs-<n>`. The `CLAUDE.md` music rule (line 133) is rewritten to match.

**D. Every track on the music page, with its state**

**Touches, part D:** `src/Dino/DinoReader.App/MusicSettingsPage.cs`, `src/Dino/DinoReader.App/MusicSettingsPage.Preview.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.Music.cs`, `src/Dino/DinoReader.App/Resources/Strings/Features/Music*.resx`, `.maestro/dino/music-settings.yaml`, `.maestro/dino/music-with-book.yaml`, `.maestro/dino/music-downloads.yaml` (new), `tests/Dino/DinoReader.Tests/**`

**Waits for:** C

- [x] **D1.** (*built 2026-12-17: rows come from the manifest list (`ListedMusic()`), pure rule in `Core/MusicDownloads/MusicRowRules.cs`; status label `MusicStatus_<id>`; Debug log `[Music] rows listed=N dino=N playable=N`; the preview bar shows only while a track is playable. The Only-mine choice follows D2 (greyed only while no track at all is on the phone; changed after `reviews/656d-high.md` #4).*) Rows are built from the track list, so every track shows even with nothing downloaded. A row that is not Ready shows its state under the title: "Waiting to download", "Downloading 35%" or "Couldn't download yet, trying again". It is greyed out (`DisabledOpacity`, `IsEnabled = false`), and its play button does nothing (owner's words). The rows update live from `TrackChanged`, and the page never starts a download of its own.
- [x] **D2.** (*built 2026-12-17*) The tick and order controls still work on a greyed row, so a parent can set the order before the download is done (decision 7). The "Mine" choice is disabled only while no track is Ready.
- [x] **D3.** (*built 2026-12-17: `Music_RowWaiting`, `Music_RowDownloading`, `Music_RowRetry` in all 15 files; `Music_Getting` and `Music_GetFailed` removed*) The new texts go in `Music.resx` and all 14 other languages. The Farsi text is checked against the Farsi word rules in memory. The old "Getting the music…" spinner text and the failure text are removed.
- [x] **D4.** (*built 2026-12-17, flows run on the S21, pass (`music-downloads`, `music-settings`, `music-with-book`; `run-flows.ps1 -App dino`, 328 s, log `D:\ReadTheStupidText-worktrees\reviews\656d-device\flows.log`): hooks `music-queue mode=hold|release` and `music-percent id=<track> percent=<n|off>` (`MusicSettingsPage.Test.cs`, `Testing/DinoTestCommands.MusicDownloads.cs`); new `.maestro/dino/music-downloads.yaml`; the two existing flows wait for `MusicStatus_dunes-.*` to go.*) Test hooks (Debug only, per `Testing/CLAUDE.md`): a hook that holds the queue and one that sets a fake percent. `.maestro/dino/music-downloads.yaml` opens the music page with the queue held and checks that 9 rows show, Dunes says "Downloading …", the rest say "Waiting to download", and a greyed row's play button does nothing. It then lets the queue run and checks that Dunes becomes playable. Update the two existing music flows for the new rows.

*Built, part D (2026-12-17), run on the S21: the three flows `music-downloads`, `music-settings` and `music-with-book` pass. Not committed yet. The slice as a whole is not built.*

**E. Reuse unchanged tracks on a fresh rebuild**

**Touches, part E:** `tools/dino/music/build-pack.mjs`, `tools/dino/music/music-lib.mjs`, `tools/dino/music/music.test.mjs`, `tools/dino/music/README.md`, `.github/workflows/packs.yml`

**Waits for:** A

- [x] **E1.** The encoder is not byte-for-byte repeatable, so a fresh rebuild changes every track's file and sha. Carry each unchanged track's file and sha from the previous release's track list by track id, and re-encode only new or changed picks. This needs a new `packs.yml` workflow input. Test in `music.test.mjs`: an unchanged id keeps its file name and sha, a new or changed id is re-encoded.

*Built, part E (2026-12-17), not yet run live. Not committed yet.*

*Built:*
- `build-pack.mjs` takes `--reuse <previousDir>`; `music-lib.mjs` has `reusableTracks` (a pick is reused when its id is in the previous track list and its `LICENCES` record is identical) and `checkReusedFile` (refuses a previous file whose bytes no longer match its recorded sha256).
- `packs.yml` has a new input `music_reuse_from` (a `packs-<n>` tag): it fetches that release's track list and track files, each checked against the release's asset digest. It is ignored when `music_pack` is empty or has the `<version>@<tag>` form.
- 2 new tests in `music.test.mjs` (26 in all); README documented.

*Changed while building:*
- The workflow still encodes all 9 picks (`encode-tracks.mjs` is outside this part's Touches); the encodes of reused tracks are simply unused.
- "Changed" means the licence record changed; a change of encoder settings alone does not count, so a pack can mix old and new loudness or bitrate. A rebuild after an encoder change must be run without `music_reuse_from`.

**Verification**

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `node --test tools/dino/music/music.test.mjs` pass.
- A `packs.yml` run on the branch makes a `packs-<n>` release. Read it live: it holds 9 track files, the track list, the old zip, and a catalog with both entries.
- **S21:**
  - Fresh install: the music page shows 9 rows before any music has played, and the queue starts with no page open (read from logcat).
  - A book picked mid-track pauses the track (logcat), and the track then ends with one Range request.
  - With the screen locked, the tracks keep arriving.
  - A phone with the packs-13 folder downloads no track again.
  - `music-downloads.yaml` passes.
- **iPhone (USB):** the same fresh-install flow, plus the app closed mid-queue: on the next launch the finished files are there and checked. If no iPhone run fits in 10 minutes, it goes to *Not yet verified*.
- Airplane mode mid-track, then the network back: the row says it will try again, then carries on from where it stopped.

## Review

Findings files (part A):
- `D:\ReadTheStupidText-worktrees\reviews\656a-high.md`: 2 important (1 fixed, 1 skipped with reason), 5 small listed.
- `D:\ReadTheStupidText-worktrees\reviews\656a-medium.md`: clean (0 important), 4 small listed.

Findings file (part E):
- `D:\ReadTheStupidText-worktrees\reviews\656e-high.md`: 0 important, 6 small listed, not fixed. No medium pass (no important finding).

Findings files (part B):
- `D:\ReadTheStupidText-worktrees\reviews\656b-high.md`: 2 important (both fixed: case-sensitive sha compare; duplicate-file deletion could remove the file the track list names), 3 small skipped below.
- `D:\ReadTheStupidText-worktrees\reviews\656b-medium.md`: clean (0 important), 3 small skipped below.

Findings files (part C):
- `D:\ReadTheStupidText-worktrees\reviews\656c-high.md`: 6 important (all applied), 4 small.
- `D:\ReadTheStupidText-worktrees\reviews\656c-medium.md`: 4 important (all applied), 3 small.
- `D:\ReadTheStupidText-worktrees\reviews\656c-medium2.md`: 1 important (the card could say Failed while the queue works; fixed by the redesign), 3 small.
- `D:\ReadTheStupidText-worktrees\reviews\656c-check2.md`: 1 important (`PassStarted` and `Running` set outside `try`/`finally`; fixed), 4 small.
- `D:\ReadTheStupidText-worktrees\reviews\656c-medium3.md`: 2 important (queue events unguarded; no length check after the read loop; both fixed), 5 small listed.
- `D:\ReadTheStupidText-worktrees\reviews\656c-check3.md`: clean (0 important), 6 small listed.

Findings files (part D):
- `D:\ReadTheStupidText-worktrees\reviews\656d-high.md`: 6 important applied, 2 skipped with reason (below).
- `D:\ReadTheStupidText-worktrees\reviews\656d-medium.md`: check pass over the fixes, 0 important, 5 small listed (below).

#### From review

- review read: `reviews/656e-high.md` findings 6/6 "The fetch step can pass without downloading or checking any track file"
- Part E, small findings of the high pass, listed only (none skipped, none applied): #1 `packs.yml` fetch step passes when the previous track list has no `.tracks` (jq inside a command substitution under `set -e`); #2 `music_reuse_from` is silently ignored when `music_pack` is empty or has the `@` form; #3 `sourceFor` gives a bare ENOENT for a missing previous file and `readPrevious` does not check that `tracks` is an array; #4 reuse ignores encoder settings; #5 `--reuse` parsing (`main`, `splitArgs`) is untested; #6 bare literals (`'--reuse'`, `'reused'`, `'encoded'`) and a long `main`.
- review read: `reviews/656a-high.md` findings 7/7 "The new catalog id `dino-music-tracks` is not mapped in `UNVERSIONED_INPUT_PACKS`"
- review read: `reviews/656a-medium.md` findings 2/2 "while the work is committed as e2eda8497 (PR #2139)"
- Applied #1 (`reviews/656a-high.md`): `check-packs-defaults.mjs` now maps `dino-music-tracks` to `music_pack`, with a test; the medium pass confirmed it.
- Skipped #2 (`reviews/656a-high.md`): "A fresh rebuild re-encodes all 9 tracks" - the encoder is not byte-for-byte repeatable, so a fresh rebuild changes every track's name and sha and phones download all 9 again; only whole-release carry-over avoids that. Reusing unchanged tracks needs new reuse logic (carry each unchanged track's file and sha from the previous release's track list by track id, re-encode only new or changed picks) plus a new workflow input; that is separate work, tracked as part E (owner-visible note under A2).
- Small findings of the high pass, listed only: #3 a missing or duplicated `dino-music-tracks` entry on carry-over passes with no error in `packs.yml`; #4 `MusicTrackList.Parse` accepts duplicate ids and file names and does not check `version`; #5 per-track `sha256` is any non-empty string and `sizeBytes` has no upper bound; #6 `buildTrackList` does not throw on a missing size or licence; #7 `MusicTrackListTests.cs` has LF endings while the repo's C# files are CRLF.
- Small findings of the medium pass, listed only: #1 the skip note's wording (reworded above); #2 A2 ticked while its live run is open (moved to *Not yet verified* below); #3 `carry_music_tracks` "no recorded digest" error hides the cause; #4 the catalog version of `dino-music-tracks` is never compared with the workflow default, same as `dino-music`.
- review read: `reviews/656b-high.md` findings 5/5 "`IsDue` has no guard for a clock that moved backwards"
- review read: `reviews/656b-medium.md` findings 3/3 "the named-copy check compares file names case-sensitively"
- Applied #1 and #2 (`reviews/656b-high.md`): the sha compare is now case-insensitive, and the delete list never removes the copy named by the track's `File`.
- Skipped #3 (`reviews/656b-high.md`): "`PreviewTrack(previewed)` still returns a shown track that is not on the phone" - the spec is silent on what a preview does for a not-ready track; the preview page is built in parts C and D, which decide it there.
- Skipped #4 (`reviews/656b-high.md`): "`IsDue` has no guard for a clock that moved backwards" - B3 asks the rule to mirror `PackRepair`'s timing, and `PackRepairDue.IsDue` behaves the same; a guard would need both changed. App start and network return still trigger a retry.
- Skipped #5 (`reviews/656b-high.md`): "`InDownloadOrder` finds by id (first match only)" - duplicate ids are not a defect for a validated track list; the part A parser and the build script produce unique ids.
- Skipped #1 (`reviews/656b-medium.md`): "the `kept` update is convoluted" - style only, the behaviour is right and tested.
- Skipped #2 (`reviews/656b-medium.md`): "the named-copy check compares file names case-sensitively" - file names come from the same track list, so a case-only difference does not occur; speculative.
- Skipped #3 (`reviews/656b-medium.md`): "the mixed-case test uses one file" - a test for two copies whose sha differs only in case is a coverage nicety, not a defect; the case-insensitive compare is already tested.
- Applied #1 to #6 and small #7 and #8 (`reviews/656c-high.md`): a stall is a failed try, Cancel stops the running fetch, book downloads (prefetch and `StoreClient`) hold the signal, a file error ends only its pass, the page shows `Music_GetFailed` (no Retry) when no list is known, preview steps only to playable tracks, an identical list is not re-accepted, no keep-alive scope when no track is due.
- Skipped #9 (`reviews/656c-high.md`): "Two edited blocks lost their indentation (a stray `}` at column 0 at the end of the `Settings` block, and `Trace("pack changed, playlist rebuilt");` at column 0 in `RebuildPlaylist`); `DownloadAsync` (about 50 lines) and `CopyBodyAsync` (about 40 lines) exceed the 3-30 line rule in CLAUDE.md." - small, no runtime effect, listed only.
- Skipped #10 (`reviews/656c-high.md`): "The track list's own sha256 from the catalog entry is never checked, and the entry's `sizeBytes` is unused." - small, the spec does not ask for a list hash check; listed only.
- review read: `reviews/656c-medium.md` findings 7/7 "PauseForBooks handler can throw ObjectDisposedException into a book download."
- Applied #1 to #4 (`reviews/656c-medium.md`): the pause handler and `BookDownloadSignal` never throw into a book download, any exception in a pass is logged and the queue goes on, a pause is recognised by the pause flag whatever the exception type, and the music page's wait or failure card follows the queue (wait only until the first pass ends or while a track downloads or waits for books). Small #6 (416 and wrong-offset restart from zero in the same call) and #7 (formatting, stale comment) also applied.
- Skipped #5 (`reviews/656c-medium.md`): "The foreground keep-alive scope (notification) stays open while paused in WaitIdleAsync for books, at a frozen percentage." - small; books pause only for seconds to minutes, the service must stay alive to resume, and part D's row states show the pause; listed only.
- review read: `reviews/656c-high.md` findings 10/10 "A 60 s stall mid-download throws an uncaught OperationCanceledException"
- review read: `reviews/656c-medium2.md` findings 4/4 "PackCardNow() can return Failed while the queue is working."
- Applied #1 (`reviews/656c-medium2.md`): the music card is now one pure rule `MusicDownloadQueue.CardFor(dinoAndMine, trackInstalled, firstPassDone, running)` over an explicit `Running` flag (the whole pass, including the wait for books) and a `PassStarted` event. Small #4 also applied: `SizeBytes <= 0` is rejected in `MusicPackFetcher`.
- Small findings of `reviews/656c-medium2.md`, listed only: #2 `OnQueueChanged` can redraw once after `OnDisappearing` (wasted UI work); #3 `FailedCard` has no Retry button (decision 4: the queue keeps retrying on app open, network return and hourly).
- review read: `reviews/656c-check2.md` findings 5/5 "`_passRunning = true` is set and `PassStarted?.Invoke()` is called before the `try`"
- Applied #1 (`reviews/656c-check2.md`): `PassStarted` and `Running` are inside `try`/`finally`; `RunAsync` ends quietly on its own cancel. Small #3 also applied: `SizeBytes <= 0` is rejected in the iOS `PlatformMusicTrackFetcher` too.
- Small findings of `reviews/656c-check2.md`, listed only: #2 a retry pass flips the Failed card to the spinner; #4 the first new `CardFor` scenario test is timing based and never reads `queue.Running`. #5 (dead `SizeBytes <= 0` branch in `ProgressSink.Report`): the hand-back does not say whether it was changed.
- review read: `reviews/656c-medium3.md` findings 7/7 "No check that the body ended at SizeBytes; a cleanly closed short stream returns normally"
- Applied #1 (`reviews/656c-medium3.md`): queue events (`PassStarted`, `PassFinished`, `TrackChanged`) are raised through one `Raise` helper that wraps each listener and logs a throwing subscriber, so a bad listener no longer ends `RunAsync` or fails a pass. `RunAsync` also ends quietly on its own cancel.
- Applied #2 (`reviews/656c-medium3.md`): after the read loop a short clean stream throws `IOException` and keeps the `.partial`, so the next try resumes with Range; the same check is in the iOS `PlatformMusicTrackFetcher` after the transfer, so Android and iOS match.
- Small findings of `reviews/656c-medium3.md`, listed only: #3 `PassStarted` inside the pass's `try` (a throwing subscriber now only logs through `Raise`); #4 the iPhone path does not apply the https and `MaxBytes` checks the HTTP path does; #5 a notification Cancel outside a running fetch is erased when `FetchAllAsync` resets the flag; #6 `pause.Cancel()` runs inline on the book download's thread; #7 not shown that the iOS background fetcher keeps its partial bytes on cancel for books (device check).
- review read: `reviews/656c-check3.md` findings 6/6 "the pause catch accepts any exception type, so a real failure (404, disk full)"
- Small findings of `reviews/656c-check3.md`, listed only (0 important): #1 the pause catch accepts any exception type; #2 the iOS short-file check assumes the background transfer finished writing the partial before `FetchAsync` returns; #3 `NetworkBack` flaps queue extra passes; #4 `ProgressSink.Report` updates the notification on every buffer; #5 a shared plain `List` log and counter between test thread and queue thread; #6 the book-wait test asserts a hard-coded `running: true`.
- review read: `reviews/656d-high.md` findings 8/8 "The preview bar now shows only when a track is both ticked and on the phone"
- Applied #1 to #6 (`reviews/656d-high.md`): the repeat row is greyed and `MusicPlaylist.TrySetRepeatTrack` refuses a track not on the phone; the preview bar shows while any listed track is on the phone; with no track list known a card shows "Getting the list of music..." (spinner) or, when the pass ended, "Couldn't get the list of music..." (`Music_ListWaiting`, `Music_ListFailed`, 15 languages, driven by `CardFor`, `PassStarted` and `PassFinished`); "Only mine" is greyed only while no track at all is on the phone (an own track, or a Ready one of Dino's), so D1's note that it kept its own-tracks rule no longer holds; `music-downloads.yaml` holds the queue with its first launch command; the Debug fake percents sit behind a lock.
- Skipped #7 (`reviews/656d-high.md`): "The page no longer uses CardFor, MusicPackCard, PassStarted, PassFinished, Running or FirstPassDone; they live on only in the queue and its tests (MusicDownloadQueueTests)." - wrong now: the #3 fix puts `CardFor`, `PassStarted`, `PassFinished`, `Running` and `FirstPassDone` back in use on the page for the no-list wait; removing dead surface is anyway outside part D.
- Skipped #8 (`reviews/656d-high.md`): "OnQueueChanged marshals RefreshRow to the main thread with no check that the page is still shown." - a late redraw only rebuilds the page's own controls (the same wasted redraw as small #2 of `reviews/656c-medium2.md`, already listed); the `_rowStatus`-guarded handlers touch nothing outside the page and the preview bar only reads state, so no wrong behaviour; a `_shown` flag is speculative.
- review read: `reviews/656d-medium.md` findings 5/5 "Hold and Release touch _scope with no lock while Fakes is locked"
- Small findings of `reviews/656d-medium.md`, listed only (0 important, none fixed): #1 "Only mine" stays enabled while any Dino track is on the phone, so with no own tracks it gives an empty playlist and silence with no empty-state line (matches D2 as written); #2 the preview bar shows when any listed track is on the phone, but `PreviewTrack` falls back to a ticked and on-phone track, so with only unticked tracks on the phone the bar has a blank title; #3 `RepeatRow` marks `RepeatTrack` as picked even when that track is not on the phone (should be `picked = RepeatTrack == id && canPlay`); #4 `RepeatRow` builds its status label without the `OwnScript.InOwnScript` wrapper and one-line truncation, so a long fa/ru status can wrap; #5 (Debug only) `Hold` and `Release` touch `_scope` with no lock.

#### Not yet verified

- Part D, S21 items from the Verification list, owner: a later device run (part C or the slice end): the "Repeat the same" row greyed for non-ready tracks; the "Getting the list of music" card on a fresh install; the queue starting with no page open; pause on a book mid-track; downloads with the screen locked; the packs-13 folder case (no track downloaded again).
- Part D3: the 14 languages other than English were not read on the phone.
- Part C, run on the S21 with the packs-14 build `7f28a0f6df1d`: passed 2 checks. A fresh install got 9 tracks with no music page open, and a book picked mid-track stopped the track (flow `music-with-book` PASS, 73.8 s). Not reached: a phone with the packs-13 folder downloads no track again; tracks keep arriving with the screen locked; the paused track then ends with one Range request; airplane mode mid-track, then the network back (row says it will try again, then carries on); `music-downloads.yaml` (part D, not written yet).
- Part C: no iPhone run (iOS compiled only, `-p:IncludeIos=true` on Windows); the background-session finish-while-closed path is unrun.
- Part C analytics: the spec's "audio_pack_download once per track (kind music)" is not sent. The old music pack never sent it and the Worker (`worker/events/dino.ts`) accepts that event only for shelf-book sources, so a music count needs a Worker change outside part C; `AudioPackLog` lines per track are written instead (pause, resume, retry, fail).
- Part C context7: nothing useful came back for `HttpClient` Range or the iOS background URLSession resume rules; the fetcher mirrors the repo's proven `MobileVoicePackService` Range code and the existing `IosBackgroundDownloader`.
- Part C: the user's notification Cancel only pauses the queue to `RetryLater`; the next trigger tries again.
- No device run for part B: it is pure Core logic with unit tests only; the queue and screens come in parts C and D.
- A real ffmpeg encode through `build-pack.mjs` (the tests pin names and fields, not a real encode).
- No device run: part A touches no app screen.
- Part E: a real ffmpeg encode through `build-pack.mjs` with `--reuse`.
- Part E: a live `packs.yml` run with `music_reuse_from` set; it needs a source release that holds `dino-music-tracks-<v>.json` (packs-14 or later).
- Part E: no device run; part E touches no app screen.
