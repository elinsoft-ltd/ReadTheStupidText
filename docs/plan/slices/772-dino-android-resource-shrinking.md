### Slice 772 — Dino on Android: leave unused resources out of the release build
**Product:** Dino

*Plan-cleanup check 2026-12-31 (only the night-driver save-work line; work items not re-read): that line is not this slice's work and stays in plan.md Outstanding work. On ClaudeSkills `origin/main` (e32d65cc), `saveWork` in `skills/run-wave/wave-step.mjs` still picks worktrees by the slice's branch name with no check for a live session, and no ClaudeSkills plan row or slice naming this was found.*

*Built 2026-12-30, merged as PR #2820 (be58af663); checks in unverified.md, one Watch line in plan.md.*

**Untried:** R8's `--android-resources` in a .NET for Android 11 build (the SDK has no property for it), in the app bundle; whether the trimmed resource designer assembly lists exactly the resources .NET code still uses

**Analytics:** none: the app looks and behaves the same, only unused files leave the package

**Touches:** `src/Dino/DinoReader.App/Platforms/Android/R8/DinoR8Resources.targets` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Resources/raw/keep.xml` (new) (under 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `tests/Dino/DinoReader.Tests/AndroidResourceShrinkTests.cs` (new) (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines), `.github/scripts/dino-own-tests.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines)

## Why

Google Play, release 1.150.9 (owner, 2026-12-30), two "Memory usage" points:

1. "Improve your app's memory and performance with R8 optimization ... Resource shrinking isn't enabled."
2. "Improve your app's performance with bitmap image optimization": images downloaded and decoded by hand in `a52.e`, `lg2.t` and `ml0.e`.

## What is known (read 2026-12-30)

- Point 1 is true for the build: the SDK's build files (37.2.65) hand no resources to R8. Its `r8.jar` supports `--android-resources <input> <output>`, and the R8 task takes `AndroidR8ExtraArguments`. Play said "Resource Shrinking Optimized on" for 1.137.8 (Slice 522, read 2026-12-06); why it differs now is not known.
- The gain is small: `res/` is 1.39 MB and `resources.pb` 0.65 MB compressed, in a 28.2 MB bundle.
- Point 2 is library code, not ours. From the 1.150.9 mapping, `a52.e` is Glide's `GlideBitmapFactory`, `ml0.e` Glide's `HttpUrlFetcher`, `lg2.t` androidx `IconCompat`. Glide is an image library of the kind Google asks for, and Dino shows no picture straight from a web address (`ImageSource.FromFile` only).

## Decisions (owner, 2026-12-30: "agree")

- Turn resource shrinking on, protect what the app finds by name, and check the release build for missing pictures.
- Change nothing for the image point; it may stay on Google's page.
- If something cannot be protected, shrinking stays off and the reason is written here (in the plan the owner answered with "ship it").

## Work

**Found by the premise check (SDK 37.2.65 and r8.jar 9.5.26 read, 2026-12-30), and what it decides (decided by this session):**

- The order allows it: aapt2 links the resources into `$(_PackagedResources)`, then R8 runs, then the package is made from that file. The option reads only the proto format, which is the bundle's; the APK's is binary. **So only the bundle is shrunk.** Google Play gets the bundle; the APK is for our own tests and the GitHub download and stays as it is. Where items 1, 2 and 5 name the APK, this line wins.
- **R8 sees only Java code.** Resources that .NET code uses by number (MAUI's and AndroidX's layouts, `dino_icon`, `dino_wait`) look unused to it, and removing one crashes the app. So the kept list is made in the build from what the trimmed .NET assemblies still use (first candidate: the members left in the trimmed resource designer assembly), plus what is found by name: the strings of `google-services.json`, the splash style, the manifest's icons. The probe shows whether that list is complete. If it cannot be shown complete, shrinking stays off and the reason is written here.
- The app has no `GetIdentifier`; its fonts and sounds are assets, which this step never touches.
- **Two silent faults to rule out:** the SDK's R8 step does not run again when only resources changed, and a file shrunk in place would be shrunk again. The step writes to its own file, takes the resources as an input, and the build fails when the shrunk file is missing or older than its input.
- `Platforms/Android/R8/` exists already (`DinoR8Obfuscation.targets`, Slice 522); `.claude/test-map.json` changes only if its own check asks.

- [x] 1. Probe: one Release bundle and one Release APK with `--android-resources` passed to R8 and its output packaged. The bundle's resources are in the proto format; whether the APK's can be used is part of the probe. Write what worked and the exact step order here.
- [x] 2. The build step in `DinoR8Resources.targets`, Release and Android only, failing loudly when the SDK's step names change, so a build is never silently unshrunk.
- [x] 3. Protect every resource looked up by name: MAUI images, splash, icons, notification icons, fonts, raw sounds. The list comes from the code and from comparing the package before and after, not from memory. A test fails when a picture the app names is not in the kept list.
- [x] 4. Bundle size and resource count before and after, written here.
- [x] 5. Release build on the S21 (arm64 only): launch, shelf, reader, store, book page, settings, Dino Plus, the Sonos page, a notification and the lock-screen player, compared with the release before it for missing pictures.
  - Done 2026-12-30 with the shrunk bundle as a second app (`uk.sirous.dinoreader.dbg`, version 99.0.0, usage marker set, the owner's app not touched): first run, shelf, reader, store, a paid book's page, settings, playlists, the grown-up gate, Dino Plus, the Sonos page and the reading notification show every picture; no missing-resource or crash line in the app's log. Evidence: `reviews/s772-s21/`. Not reached: the lock-screen player (the phone has no lock screen) and the side-by-side with an unshrunk build (no time left). The second id has no Firebase strings, so push was not tried.

### Built (2026-12-30, items 1 to 4; SDK 37.2.65, R8 9.5.26)

**Step order that works (bundle only):** aapt2 links into `$(_PackagedResources)` (`_CreateBaseApk`) -> the ids in every `R.java` lose `final` -> javac -> `DinoR8PrepareResources` reads the ids from `resources.pb`, scans the trimmed assemblies, writes the kept list and adds it as `res/raw/dino_generated_keep.xml` to a copy of the linked file, and passes `--android-resources <in> <out>` -> R8 (`_CompileToDalvik`) -> the output is checked and `_PackagedResources` is pointed at it -> `_BuildApkEmbed` packages it -> the packaged module is compared with R8's output -> after `Build` (and `Publish`), outside an IDE, the build fails if any of this did not run. The APK was built after a bundle and keeps all its resources (1,030 files; the kept file itself is the extra one).

**What the probe corrected:**

- The first candidate for the list was wrong: the trimmer puts each resource number straight into the code and drops the property, so the trimmed designer assembly lists almost nothing. The list is every 4-byte value in the 97 trimmed assemblies that is a resource id: 170 resources. It can hold too much, not too little.
- R8 matches names with `_` for `.` and silently ignores a dotted name; the first run lost the `Maui.Material3` styles that way. The build now checks every kept name against R8's output.
- R8 calls shrinking with `final` ids unsupported and warned 16,162 times, hence the step on `R.java`. The removed set was the same either way.
- `AndroidR8ExtraArguments` goes into R8's response file as it is: one argument a line, no quotes.

**Why the list is complete:**

- .NET by number: of the 533 assemblies before trimming, 4 use the resource designer (MAUI 47 places, MAUI Controls 64, the app and Mobile.Shared only its base constructor); no AndroidX binding does. Of the 111 places, 94 hold the number, 14 are in code trimmed away, 3 concern `styleable` lists, 0 are missing.
- With nothing kept, R8 would have removed 48 resources .NET uses, among them `layout/navigationlayout` and `layout/flyoutcontent`.
- By name: MAUI pictures (`dino_icon`, `dino_wait`), icons, splash style and the Firebase strings are in `keep.xml`. Notification icons are Android's own. Fonts and sounds are assets: all 158 are unchanged.
- Java: 1,094 reads of resource fields in the final code, 0 of a removed one. 9,975 references between resources and from the manifest, 0 to a removed one.

| | Before | After |
|---|---|---|
| Resources with a value | 7,422 | 5,379 (190 of the 2,043 removed are `styleable` lists, only compiled into code) |
| Files in `res/` | 1,029 (1,391,240 bytes compressed) | 790 (1,277,523) |
| `resources.pb`, compressed | 651,865 bytes | 445,316 |
| Bundle, unsigned | 28,397,389 bytes | 28,055,993 (341,396 less, 1.2%) |

**Not yet verified:**

- [emulator] The lock-screen player and a push message with a shrunk release build that has the real app id (the Firebase strings are in the kept list, no push was tried).
- [phone] The same screens of an unshrunk build of the same commit beside `reviews/s772-s21/` (the 10 minutes ran out).

**Watch:** after the release, whether Google's page for that version says resource shrinking is on. GitHub's Android job on Linux builds the same bundle: 5,376 of 7,423 resources stay (run 52710356435).

*Read 2026-12-31 (plan cleanup): not fired. The public Play page serves 1.150.18, and the first tag holding #2820 (be58af663) is `dino-v1.151.0`. Fire when the public page serves 1.151.0 or later; Google's page is in Play Console (no API read used).*

*Read 2027-01-02 (plan cleanup): fired. The public Play page serves 1.152.4 (updated 1 January 2027). Google's page in Play Console was not read (this check had no browser tool); that read is the next step.*

**Verification:** `node .github/scripts/test-map.mjs run`, item 5's screenshots, and the item 4 numbers. After the release, a *Watch* line reads Google's resource-shrinking point again for that version.

#### From review

- Fixed #1 and #2 (`reviews/s772-high.md`): the new test is in `scan-tests-picked.test.mjs` and, so that a Mobile.Shared change runs it, on the picker's `SCANNER_READS` list (and so off `dino-scanners`), and the final guard hangs on `Build` and `Publish`.
- Fixed #7 (`reviews/s772-high.md`): the table says 2,043.
- Skipped #3 (`reviews/s772-high.md`): “with `-p:RuntimeIdentifier=android-arm64` the trimmed folder is doubled (`.../android-arm64/android-arm64/linked`) and the bundle build fails with "Slice 772: ... Designer.dll is not in".” - small, listed and not fixed here (ClaudeSkills Slice 114); no shipped or calling build passes a runtime identifier for a bundle, and it fails loudly.
- Skipped #4 (`reviews/s772-high.md`): “the SDK-names test always skips on GitHub (the Dino `test` job on ff34b6e62 logged "No .NET for Android SDK under /usr/share/dotnet/packs"), so it only checks on a PC with the workload.” - small, listed and not fixed here (ClaudeSkills Slice 114); since the fix of #2 a renamed target fails the release build itself.
- Skipped #5 (`reviews/s772-high.md`): “the whole class, with its dozen nested `dotnet msbuild` runs (30-50 s), is in `dino-scanners`, so every `src/Dino/**` change pays for it; only the source scans need to be there.” - small, listed and not fixed here (ClaudeSkills Slice 114); the class now takes about 46 s, and since the fix of #1 it runs for app and Mobile.Shared changes, no longer for every `src/Dino` change.
- Skipped #6 (`reviews/s772-high.md`): “every unknown `string/` name in keep.xml is tolerated, so a typo in `fcm_fallback_notification_channel_label` passes the build and the tests (the Firebase test covers only the google-services.json strings).” - small, listed and not fixed here (ClaudeSkills Slice 114).
- Skipped #8 (`reviews/s772-high.md`): “the CI build warns xUnit2029 on the `Assert.Empty(...Where(...))` calls (lines 31, 42, 49, 82, 84); use `Assert.DoesNotContain`.” - small, listed and not fixed here (ClaudeSkills Slice 114).
- Fixed #2 (`reviews/s772-medium.md`): the resume note a night script had added here is out.
- Fixed #3 (`reviews/s772-medium.md`): the comparison with an unshrunk build is under *Not yet verified*.
- Skipped #1 (`reviews/s772-medium.md`): “an aab archived inside Visual Studio is no longer guarded (the old SignAndroidPackage hook ran there).” - small, listed and not fixed here (ClaudeSkills Slice 114); releases are built by the workflow with `dotnet publish`, which is guarded.
