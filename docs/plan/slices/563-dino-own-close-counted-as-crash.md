### Slice 563 — Dino: closing the app with its own "Close?" question is reported as a crash
**Product:** Dino

*Planned 2026-12-09 from the owner's day summary. Owner, 2026-12-09: "we need to add bugs in the slices for the findings ... I dont think we ahve anything for the crashes ... add them!" The design below was decided by the planning session, not by the owner.*

*Plan-cleanup check 2026-12-09: keep open, nothing built. On origin/main `GalleryPage.xaml.cs:2421` still calls `Application.Current?.Quit()` with no run-marker call before it; `CrashReporter.cs:281` still clears the marker only on `Stopped`; no `close-question-no-crash.yaml` exists. All six items are own work and open. Item 1: `node tools/crashes/report.mjs -App dino -Since 2026-11-27` printed nothing in this run, so it still needs the builder's run.*

split-ok: Slices 563, 564 and 565 are three different bugs found in one day's data, in different code (crash reporting, the clip packs, the purchase clients); each is useful alone.

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs`, `tests/Shared/Shared.Tests/Crash*Tests.cs`, `.maestro/dino/close-question-no-crash.yaml` (new)

## Why

On 2026-12-09 the only Dino crash row (`app_crashes`, Android 1.136.0, Japan, kind `unclean_exit`) came from a new tablet whose
first launch (session `07a976689a539a6ec7437eb8cd592119`, Ninjalog `dino_usage`) ended at 184 s with `close_question:confirm`,
the grown-up pressing Back on the shelf and answering "yes, close". Its next launch (session `a10c54607b08ab7f19ff5af534d54fee`,
3 s) is the one that sent the report.

The code agrees (read 2026-12-09): the confirm calls `Application.Current?.Quit()` (`GalleryPage.xaml.cs:2421`), and the run
marker is cleared only by the window's `Stopped` event (`CrashReporter.cs:281`, `SetRunning(false)`). If the process ends before
`Stopped` arrives, the marker stays and the next launch reports an unclean exit. This is **likely, not proven**: item 1 proves
or disproves it. Slice 400's plan-cleanup checks counted 8 Android `unclean_exit` rows with no crash pair (2026-12-05 to
2026-12-08), so some of them may be this rather than real crashes.

## Work

- [ ] 1. Proof first: read every Dino `unclean_exit` since 2026-11-27 from the crash store (`node tools/crashes/report.mjs -App dino -Since 2026-11-27`) and count those whose last page (Slice 424 item 4) is `CloseQuestionPage` or `GalleryPage` right after a `close_question:confirm` in Ninjalog. Write the counts here.
- [ ] 2. Android: the confirmed close marks the run as ended (`MarkNotRunning` through a small public `CrashReporter` call) before `Quit()`, so our own close is never a crash.
- [ ] 3. Windows head: the same close path (Esc on the shelf, `GalleryPage.xaml.cs:1310`) gets the same call; check that the Windows head keeps a run marker at all, and write what was found.
- [ ] 4. iOS: there is no Back button and no `Quit()` on iOS (git grep 2026-12-09 finds the one call above), so nothing changes there. Check this again at build time and write the grep result here; a new iOS close path gets the same call.
- [ ] 5. A unit test: a confirmed close leaves no run marker, and the next start reports no unclean exit.
- [ ] 6. A scripted emulator flow `close-question-no-crash.yaml`: Back on the shelf, confirm, start again, and expect the Debug "no unclean exit" marker line.

## Verification

- Items 5 and 6 pass; `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`.
- *Watch* (Outstanding work, not this slice): after a release with this fix reaches users, Android `unclean_exit` rows whose last page is the close question drop to zero.
