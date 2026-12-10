### Slice 564 — Dino: recorded voice doesn't match the text in four books (Japanese and Farsi), seen 2026-12-09
**Product:** Dino

*Plan-cleanup check 2026-12-09 (verdict keep open): after `git lfs pull` of the four manifests, `dotnet test ... --filter EveryMidBookStart` on `origin/main` passed for `lion-and-mouse` ja and `three-little-pigs` ja (the Slice 506 probe covers every ja book). The fa probe (`EveryMidBookStart_OfAFarsiRead_...`) lists only billy-goats-gruff, three-little-pigs and freddy-and-the-slipper, so `gingerbread-man` and `x-marks-the-treasure` in fa are not yet probed: item 1 is half done, items 2-3 remain. `dino-v1.137.3` and later tags exist (latest `dino-v1.138.1`). The Watch is moved to Outstanding work.*

*Planned 2026-12-09 from the owner's day summary. Owner, 2026-12-09: "definitly not for the audio doesnot match! add them!" The design below was decided by the planning session, not by the owner.*

split-ok: Slices 563, 564 and 565 are three different bugs found in one day's data, in different code (crash reporting, the clip packs, the purchase clients); each is useful alone.

**Touches:** `tests/Dino/DinoReader.Tests/PremadeAudioTests.cs`, `src/Dino/DinoReader.Core/StoryTranslation.cs`, `content/dino/three-little-pigs/audio/ja/`, `content/dino/lion-and-mouse/audio/ja/`, `content/dino/gingerbread-man/audio/fa/`, `content/dino/x-marks-the-treasure/audio/fa/`

## Why

Ninjalog `dino_usage`, 2026-12-09, `name=fallback detail="premade_audio:text_mismatch"`: 7 rows, all on Android **1.136.0**.
When this happens the app reads that piece with the live voice instead of the recorded one, so the book still plays but sounds
different.

| Book | Language | Country | Sessions | Rows |
|---|---|---|---|---|
| three-little-pigs (`966400017c49...`) | ja | JP | 1 | 1 |
| lion-and-mouse (`1ca50c6936cc...`) | ja | JP | 1 | 1 |
| gingerbread-man (`bee62232085d...`) | fa | SE | 2 | 4 |
| x-marks-the-treasure (`a02c0731b7ac...`) | fa | SE | 1 | 1 |

The fixes already merged for this kind of miss (Slice 476 fa position lookup #1545, Slice 505 fa line breaks #1552, Slice 506
ja/zh clips #1554) are first in tag `dino-v1.137.3`. 1.136.0 has none of them, so these rows may already be fixed on `main`.
Nobody has checked these four books in these two languages.

## Work

- [x] 1. Run the mid-book clip probes in `PremadeAudioTests.cs` (generalised to ja and zh by Slice 506) for these four books in ja and fa against their real packs on `main`. Add the four books to the probe if they are not covered. Write the result per book here.
  Result (2026-12-10, manifests pulled with `git lfs pull`, `--filter EveryMidBookStart`: 39 total, 22 passed, 0 failed, 17 skipped; the skips are all zh: the zh manifests are unpulled Git LFS pointers in this run, so the zh probes never ran and there is no evidence either way for zh): `three-little-pigs` ja pass, `lion-and-mouse` ja pass (the ja probe already covers every ja book), `gingerbread-man` fa pass and `x-marks-the-treasure` fa pass (both added as `[InlineData]` to the fa probe `EveryMidBookStart_OfAFarsiRead_FindsItsClipsByPlace`; none of the four was skipped).
- [x] 2. A book that still misses: find the cause (a text change after the pack was recorded, how the text is split, or the position lookup) and fix it at the source. That means re-recording the pack with the BookBuilder and bumping the book, or fixing `StoryTranslation.cs`, with a test that failed before the fix. Not needed: no book misses.
- [x] 3. If all four are clean on `main`, write that here and close the slice. What is left is a release reaching users (the Watch below). All four are clean on `main`; the 7 rows likely came from 1.136.0, which lacks the Slice 476, 505 and 506 fixes (first in `dino-v1.137.3`). The probes show only that current packs are clean, not that those fixes caused the rows, so the cause stays "likely" and is closed only when the Watch below shows zero rows on 1.137.3 or later.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` with the probes over the four books passing.
- *Watch* (Outstanding work, not this slice): after a build of 1.137.3 or later reaches Play and App Store users, no `premade_audio:text_mismatch` rows for these four books (Ninjalog query above with `version>=1.137.3`).

#### From review

- Skipped #3 (`reviews/s564-high.md`): "The two new fa cases skip silently where the LFS manifests are not pulled, so on a fresh clone or CI runner without `git lfs pull` the new guard reports skipped, not failed." - nit, out of scope: the fa folders for both books exist today and the missing `File.Exists` guard matches the three older fa rows.
