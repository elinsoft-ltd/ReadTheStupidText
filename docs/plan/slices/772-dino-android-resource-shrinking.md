### Slice 772 — Dino on Android: leave unused resources out of the release build
**Product:** Dino

*In progress (wave 2026-12-30), draft PR.*

**Untried:** R8's `--android-resources` in a .NET for Android 11 build (the SDK has no property for it), in the app bundle; whether the trimmed resource designer assembly lists exactly the resources .NET code still uses

**Analytics:** none: the app looks and behaves the same, only unused files leave the package

**Touches:** `src/Dino/DinoReader.App/Platforms/Android/R8/DinoR8Resources.targets` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Resources/raw/keep.xml` (new) (under 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `tests/Dino/DinoReader.Tests/AndroidResourceShrinkTests.cs` (new) (over 20 lines), `.claude/test-map.json` (under 20 lines)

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

- [ ] 1. Probe: one Release bundle and one Release APK with `--android-resources` passed to R8 and its output packaged. The bundle's resources are in the proto format; whether the APK's can be used is part of the probe. Write what worked and the exact step order here.
- [ ] 2. The build step in `DinoR8Resources.targets`, Release and Android only, failing loudly when the SDK's step names change, so a build is never silently unshrunk.
- [ ] 3. Protect every resource looked up by name: MAUI images, splash, icons, notification icons, fonts, raw sounds. The list comes from the code and from comparing the package before and after, not from memory. A test fails when a picture the app names is not in the kept list.
- [ ] 4. Bundle size and resource count before and after, written here.
- [ ] 5. Release build on the S21 (arm64 only): launch, shelf, reader, store, book page, settings, Dino Plus, the Sonos page, a notification and the lock-screen player, compared with the release before it for missing pictures.

**Verification:** `node .github/scripts/test-map.mjs run`, item 5's screenshots, and the item 4 numbers. After the release, a *Watch* line reads Google's resource-shrinking point again for that version.
