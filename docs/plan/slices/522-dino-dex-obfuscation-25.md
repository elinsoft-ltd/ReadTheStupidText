### Slice 522 — Dino: raise Play's DEX obfuscation score from 24% to at least 25%
**Product:** Dino

*In progress (wave 2026-12-06), draft PR.*

**Touches:** `src/Shared/AndroidRelease.props` (R8 obfuscation mode), `src/Dino/DinoReader.App/DinoReader.App.csproj`, `src/Dino/DinoReader.App/Platforms/Android/Folding/proguard-window.cfg` (the Dino ProGuard file), `tests/Dino/DinoReader.Tests/**` (only if a pin test needs it), `docs/plan/slices/72-android-deps-r8-obfuscation.md` (record)

**Why.** Play Console's App bundle explorer for Dino 1.137.8 (read 2026-12-06 in the owner's Chrome) says "DEX code optimization: Low": optimization 53%, **obfuscation 24%**, shrinking 57%; R8 Full Mode and Resource Shrinking Optimized on, Repackage Classes off. Play's threshold is 25%, to be met by Feb 2027 (Slice 72). RTST is in maintenance mode (Slice 507) and is not touched.

**Work.**
1. Query context7 (.NET for Android R8 properties, R8 `-repackageclasses`) before any change.
2. Raise Dino's obfuscation with the smallest change: turn on class repackaging (`-repackageclasses` in the Dino R8 rules) or a wider `AndroidR8ObfuscationMode`, keeping every class that JNI, reflection or MAUI needs (Slice 72's keep rules).
3. Build the Release `.aab` and check the obfuscation proxy in `mapping.txt` (Slice 72's method) went up; smoke-test the Release build on the emulator (launch, open a book, play audio, store page).

**Done when.** The next Dino release shows obfuscation >= 25% in Play's App bundle explorer, read back in Chrome.
