### Slice 522 — Dino: raise Play's DEX obfuscation score from 24% to at least 25%
**Product:** Dino

*In progress 2026-12-06: draft PR #1596. `-repackageclasses` gave no lift in obfuscation (resume note on the branch).*

*Plan-cleanup check 2026-12-08: keep open. Draft PR #1596 is OPEN (branch feat/s522, last push 2026-12-07 15:00Z, resume notes 1-5 on the branch). Own work left: item 3, the custom R8 target (`-keep,allowobfuscation` for non-JNI classes) plus the Release emulator smoke test. Nothing shipped on main. The Play read-back moved to a Watch line.*

**Touches:** `src/Dino/DinoReader.App/DinoReader.App.csproj` (R8 properties), the Dino ProGuard/R8 rules file it names, `docs/plan/slices/72-android-deps-r8-obfuscation.md` (record)

**Why.** Play Console's App bundle explorer for Dino 1.137.8 (read 2026-12-06 in the owner's Chrome) says "DEX code optimization: Low": optimization 53%, **obfuscation 24%**, shrinking 57%; R8 Full Mode and Resource Shrinking Optimized on, Repackage Classes off. Play's threshold is 25%, to be met by Feb 2027 (Slice 72). RTST is in maintenance mode (Slice 507) and is not touched.

**Work.**
1. Query context7 (.NET for Android R8 properties, R8 `-repackageclasses`) before any change.
2. Raise Dino's obfuscation with the smallest change: turn on class repackaging (`-repackageclasses` in the Dino R8 rules) or a wider `AndroidR8ObfuscationMode`, keeping every class that JNI, reflection or MAUI needs (Slice 72's keep rules).
3. Build the Release `.aab` and check the obfuscation proxy in `mapping.txt` (Slice 72's method) went up; smoke-test the Release build on the emulator (launch, open a book, play audio, store page).

**Done when.** The Release `.aab` built from the shipped change has a lower pinned-class share than baseline, and the Release emulator smoke test (launch, open a book, play audio, store page, logcat clean) passes. *(2026-12-08 plan-cleanup: the Play App bundle explorer read-back (>= 25%) after the next Dino release moved out of the slice as a Watch line; it is an outside event.)*
