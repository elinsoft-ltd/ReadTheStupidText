### Slice 522 — Dino: raise Play's DEX obfuscation score from 24% to at least 25%
**Product:** Dino

*In progress (wave 2026-12-06), draft PR.*

**Touches:** `docs/plan/slices/522-dino-dex-obfuscation-25.md` (the only file this slice changes so far). Read-only so far: `src/Shared/AndroidRelease.props`, `src/Dino/DinoReader.App/DinoReader.App.csproj`, `src/Dino/DinoReader.App/Platforms/Android/Folding/proguard-window.cfg`, `docs/plan/slices/72-android-deps-r8-obfuscation.md`; a follow-up change to the first three would be re-declared here.

**Why.** Play Console's App bundle explorer for Dino 1.137.8 (read 2026-12-06 in the owner's Chrome) says "DEX code optimization: Low": optimization 53%, **obfuscation 24%**, shrinking 57%; R8 Full Mode and Resource Shrinking Optimized on, Repackage Classes off. Play's threshold is 25%, to be met by Feb 2027 (Slice 72). RTST is in maintenance mode (Slice 507) and is not touched.

**Work.**
1. [x] Query context7 (.NET for Android R8 properties, R8 `-repackageclasses`) before any change.
2. [x] Raise Dino's obfuscation with the smallest change: tried class repackaging (`-repackageclasses ''` in the Dino R8 rules); it gave no lift (see *Built*), so it was removed. A wider `AndroidR8ObfuscationMode` does not exist.
3. [ ] Next smallest option (a new change, not yet built): the SDK's generated `proguard_xamarin.cfg` starts with `-keep,allowshrinking,allowoptimization class **`, which pins every class name. Measure whether a Dino-side rule can loosen that pin (for example `-keep,allowobfuscation` for classes no JNI, reflection or MAUI lookup reaches) or whether the SDK/R8 mode must change; compare with the same before/after method as below, then keep the change only if the numbers rise. The Release smoke test on the emulator (launch, open a book, play audio, store page) belongs to the device stage after both reviews, for whichever change ships.

**Built (wave 2026-12-06).** context7 (/dotnet/android): `AndroidR8ObfuscationMode` has only `private-members`, `disabled` and `runtime-remapping` (no wider mode). Tried `-repackageclasses ''` in Dino's `proguard-window.cfg`. Measured two Release `.aab` publishes (`dotnet publish -f net11.0-android -c Release -p:AndroidPackageFormat=aab`), each with R8 forced to rerun (`_CompileToDalvik` "Building target completely"), one with and one without the rule: their `mapping.txt` files are byte-identical (30,725,161 bytes). Both have 8749 classes, of which 237 are `R8$$REMOVED$$CLASS$$n` markers; 216 are really renamed and 133 of those sit in the root package (1.5% of 8749; an earlier note said "370 moved, 4.2%", which counted the removed-class markers). Slice 72's member metric (renamed / total members): 130,704 of 267,651 = 48.8% both with and without the rule. So `-repackageclasses ''` gives no measurable lift (the 133 root-package classes are the unpinned anonymous/merged inner classes R8 already moves), and the rule was removed; the cfg is unchanged from `main`. Play's percentage was not re-read and is expected to stay at 24%.

**resume:** Measured: `-repackageclasses ''` gave zero lift (A/B Release `.aab`, byte-identical `mapping.txt`, 48.8% members renamed both ways), so the rule was removed and the cfg equals `main`. Next: loosen the SDK's `-keep,allowshrinking,allowoptimization class **` pin (`proguard_xamarin.cfg`) with a Dino rule such as `-keep,allowobfuscation`, measured the same A/B way (force `_CompileToDalvik` to rerun, compare `mapping.txt`). Risk: JNI-by-name lookups (MAUI Essentials, ML Kit, WindowManager) crash in Release only (NoSuchFieldError, ClassNotFoundException), so the change needs the Release smoke test on the emulator (launch, open a book, play audio, store page, logcat) before it ships. Item 3 stays unticked.

**Done when.** The next Dino release shows obfuscation >= 25% in Play's App bundle explorer, read back in Chrome.

#### From review

- Skipped #4 (`reviews/s522-dex-obfuscation-high.md`): "The Release smoke test is not done (launch, open a book, play audio, store page are "owed to the device stage")." - the smoke test belongs to the device stage after both reviews, not the fixer; the repackaging rule is also removed now, so it applies to whichever change replaces it.
- Skipped #5 (`reviews/s522-dex-obfuscation-high.md`): "A global option (`-repackageclasses ''`, affects every class) sits at the end of a file named and documented for the fold feature's WindowManager keep rules." - moot: the rule gave no lift and was removed; also `proguard-window.cfg` is the only Dino R8 rules file wired at `DinoReader.App.csproj:182`, and a new file would need a csproj change.
