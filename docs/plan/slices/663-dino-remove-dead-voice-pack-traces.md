# Slice 663 — Dino: remove every trace of the old on-device voice packs, and fix the wrong language counts
**Product:** Dino

*In progress: part 663a merged as PR #2117 (251675db5; A4 and the first half of A5 done); A1, A2, the rest of A3 and the rest of A5, and part B, are open.*

**Touches:** `.github/workflows/packs.yml`, `CLAUDE.md`, `.github/CLAUDE.md`, `src/Dino/DinoReader.Core/CharacterRoster*.cs`, `src/Dino/DinoReader.Core/CastCharacters.cs`, `src/Dino/DinoReader.Core/CastEditor.cs`, `src/Dino/DinoReader.Core/VoiceCaster.cs`, `src/Dino/DinoReader.Core/StoryCast.cs`, `src/Shared/Sirous.Reading.Domain/Reading/SupertonicVoiceTable.cs`, `src/Shared/**/KokoroVoiceTable.cs`, `src/Shared/**/PackCatalogParser.cs`, `tools/dino/DinoReader.BookBuilder/**`, `tools/dino/voice-listen/**`, `tools/dino/sound-words-test/**`, `tools/desktop-vm/**`, `.maestro/dino/**`, `tests/**/Dino*/**`, `docs/plan/decisions.md`, `docs/plan/notes/**`, `docs/design/dino-reader/**`, `README.md`, `STORE.md`, `.claude/skills/create-dino-story/SKILL.md`, `.claude/skills/farsi-review-book/SKILL.md`, `.claude/skills/voice-pick/SKILL.md`, `content/dino/gingerbread-man/art.md`

**Why.** 2026-12-16, planning Slice 664: an investigation read `packs.yml`, `SupertonicVoiceTable.cs`, `StarterBuilder.cs:16` (`supertonic:M1`) and `Dumps.cs:17` (`kokoro:af_heart`) as if Dino still voiced its books with on-device engines, and the owner was asked which "engine" to use for new languages. Dino's on-device voice packs were removed by Slice 278 (part B) and the app no longer supports them; every book's audio is pre-made with Gemini TTS (Slice 246, `tools/dino/premade-audio`, `create-dino-story`). The owner, 2026-12-16: "it was deleted a long time ago and the app does not support it anymore! delete any mention of it in any files that you ... look into for investigation so you wont come up with a bull shit like this again". The same session found the language counts wrong in several places (owner: "the project notes still suggests that I dont have german").

**Decisions:**
1. (owner, 2026-12-16) Every Dino mention of on-device voice packs (Supertonic, Kokoro, Piper, MeloTTS, "storyteller" packs, phone voice) is deleted from current docs, skills, code, tests and flows. Dino audio is described in one way only: pre-made Gemini TTS clips.
2. (decided by the planning session) What the separate Read The Stupid Text app still uses stays: its packs in `packs.yml`, shared `PackConstants`, `IVoicePackService`, `InstalledVoiceCatalog`, and RTST text in `README.md` and `STORE.md`. The Dino music pack built by `packs.yml` (Slice 483) stays. Before deleting a shared member, `git grep` proves no RTST caller.
3. (decided by the planning session) `OldVoicePacks.cs` / `OldVoicePacksCleanup.cs` (which delete leftover packs on old installs) stay, with a one-line comment saying they are cleanup only.
4. (decided by the planning session) Slice files under `docs/plan/slices/` are history and are not edited; any note, decision or *Outstanding work* line that reads as current Dino voice-pack work is deleted or marked dropped.
5. Android and iOS: the cast/roster code is shared Core code, so removal covers both; no platform-only change.

**A. Code and tools: Dino stops naming on-device voices**
**Touches, part A:** `src/Dino/DinoReader.Core/CharacterRoster*.cs`, `src/Dino/DinoReader.Core/CastCharacters.cs`, `src/Dino/DinoReader.Core/CastEditor.cs`, `src/Dino/DinoReader.Core/VoiceCaster.cs`, `src/Dino/DinoReader.Core/StoryCast.cs`, `src/Shared/Sirous.Reading.Domain/Reading/SupertonicVoiceTable.cs`, `src/Shared/**/KokoroVoiceTable.cs`, `src/Shared/**/PackCatalogParser.cs`, `tools/dino/DinoReader.BookBuilder/**`, `tools/dino/voice-listen/**`, `tools/dino/sound-words-test/**`, `.github/workflows/packs.yml`, `tests/**/Dino*/**`
**Waits for:** none
- [ ] **A1.** BookBuilder: remove the Supertonic/Kokoro casting (`StarterBuilder.cs:16, 28-29, 161, 180`, `Dumps.cs:17, 42, 81, 106` `dump-voices`, `StoreValidation.cs:201`). Where a book's `cast` is still needed for `StoryJson`, keep the shape but take character ids from `audio-cast.json` (the Gemini cast), not a roster of engine voices. Drop the `dump-voices` command if nothing in `create-dino-story` or `voice-pick` still uses it.
- [ ] **A2.** Delete the Dino roster files that only list engine voices (`CharacterRosterKokoroLanguages.cs`, `CharacterRosterPackVoices.cs`, `CharacterRosterTenVoice.cs`, Kokoro/Supertonic/Melo ids in `CharacterRoster*.cs`, `CastCharacters.cs`, `CastEditor.cs`) and their tests; keep what the reader still uses at runtime (check each type's callers first).
- [ ] **A3.** Shared: remove Dino-only members (`Storyteller`, `SupportsStorytellerPacks`, Kokoro tables if no RTST caller); `SupertonicVoiceTable.cs` keeps only what RTST uses, and its "keep equal to packs.yml" comment no longer implies Dino.
- [x] **A4.** `packs.yml`: remove the `kokoro-en` pack (inputs, build, catalog entry, sample wav); fix the header so it names RTST packs and the Dino music pack only.
- [ ] **A5.** Delete `tools/dino/voice-listen/`; replace the Piper/Supertonic review audio in `tools/dino/sound-words-test` with the Gemini path (or delete it if `farsi-review-book` no longer needs it). *First half done:* `tools/dino/voice-listen` deleted, and the `voice-listen` command and `VoiceListenExport` removed from BookBuilder. `sound-words-test` stays (see `resume:`).

*Changed while building (part A):* `packs.yml` no longer builds `kokoro-en`; its header names the RTST packs and the Dino music pack. `check-packs-defaults.mjs` got a `RETIRED_PACKS` list because the pinned packs-13 catalog still lists `kokoro-en`; drop it once a new packs release moves `PackConstants.CatalogUrl`. A3 got comment fixes only, in `KokoroVoiceTable.cs` and `SupertonicVoiceTable.cs`. Tests: Shared 1886 pass, Dino 6760 pass / 46 skipped, `.github/scripts` 718/718, actionlint ok. No device run: workflow and tooling change only.

*resume:* A1, A2, the rest of A3 and the rest of A5 are not built.
- `CharacterRoster` is still used at runtime by `src/Dino/DinoReader.App/StoryVoicing.cs:394-402` (`AnimalsOf`), `AnimalSounds.cs`, `AnimalSoundCharacters.cs`, `StarterUpdate.cs`, `CastSheet.cs` and `CharacterTraits.cs`. Removing the engine voice ids needs those files added to part A's Touches, a `StoryCast.ToMembers` overload without `VoiceCast`, and BookBuilder `CastOf` writing empty `VoiceId`/`Flavour`. That changes `story.json`; `book.json` is hashed by `BookHash`, so the `reader-schema-bump` skill may apply.
- `dump-voices` stays until part B edits `.claude/skills/create-dino-story/SKILL.md:175` and `.claude/agents/dino-story-writer.md:54`.
- `sound-words-test` stays: `farsi-review-book/SKILL.md:48-65` uses `engines.build_piper` and `regen_review_audio.py`.
- A3 members `StorytellerOffer` (`FirstBooksPage.Views.cs:241`, `PackDownloadHost.cs:228`), `SupportsStorytellerPacks` and `KokoroVoiceTable` (`IVoicePackService`, `MobileVoicePackService`, `InstalledVoiceCatalog`, `VoiceChoices`, `KokoroFiles`, `SherpaEngineFactory`) have live callers outside Touches.
- The Decision-3 comment on `OldVoicePacks.cs` (Core) and `OldVoicePacksCleanup.cs` (App) is outside Touches and was not added.
- Next part-A session: widen part A's Touches to those files in this slice file first.

*Part B follow-ups from review:* docs still naming `kokoro_*` inputs (`.github/CLAUDE.md:155`, `:216`, `docs/voice-packs.md:158`, Infrastructure `CLAUDE.md:17, 43`); `voice-pick` `SKILL.md:28` and `.claude/agents/voice-pick.md:16` point at the deleted `voice-listen/out`; `tools/desktop-vm/_common.ps1:302` and `tools/phone/test-phone-lib.ps1:166` Dino preflight still require the `kokoro-en` pack (reachable once the pack leaves the catalog).

#### From review (part A)
review read: D:/ReadTheStupidText-worktrees/reviews/663a-high.md findings 6/6 "Docs still name the removed `kokoro_carry_over_from` / `kokoro_pack_version` inputs"

review read: D:/ReadTheStupidText-worktrees/reviews/663a-medium.md findings 4/4 "RETIRED_PACKS has no test and no removal check"

No important finding in either pass; the small findings follow, one line each:
- Skipped #1 (`reviews/663a-high.md`): "Docs still name the removed `kokoro_carry_over_from` / `kokoro_pack_version` inputs" - docs outside part A's Touches; recorded as a part B follow-up above.
- Skipped #2 (`reviews/663a-high.md`): "The skill and agent still point at the deleted `tools/dino/voice-listen/`" - `voice-pick` files are part B work; recorded as a part B follow-up above.
- Skipped #3 (`reviews/663a-high.md`): "A1 says to drop `dump-voices` if nothing uses it; it is kept" - deferred A1 work, listed in `resume:` above; B4 expects the hit.
- Skipped #4 (`reviews/663a-high.md`): "The summary contradicts itself." - `KokoroVoiceTable` still has live callers until A2/A3 land; open small item for the next part-A session.
- Skipped #5 (`reviews/663a-high.md`): "`RETIRED_PACKS = ['kokoro-en']` has no test" - open small item for the next part-A session.
- Skipped #6 (`reviews/663a-high.md`): "the Dino VM preflight still requires a `kokoro-en` pack folder" - `tools/desktop-vm/_common.ps1` is part B (B2); recorded as a part B follow-up above.
- Skipped #1 (`reviews/663a-medium.md`): "stale text still describes the deleted kokoro_carry_over_from input" - docs outside part A's Touches; part B follow-up above.
- Skipped #2 (`reviews/663a-medium.md`): "RETIRED_PACKS has no test and no removal check" - same item as high #5; open for the next part-A session.
- Skipped #3 (`reviews/663a-medium.md`): "carry_over() `sample` argument is dead" - harmless leftover argument; kept so a later pack can reuse the sample branch.
- Skipped #4 (`reviews/663a-medium.md`): "nothing ties PackConstants.StorytellerPackId to a catalog that no longer builds kokoro-en" - `KokoroVoiceTable`/`KokoroFiles` stay until A2/A3; parked with the RTST maintenance mode.

**B. Docs, skills, flows and wrong counts**
**Touches, part B:** `CLAUDE.md`, `.github/CLAUDE.md`, `.maestro/dino/**`, `tools/desktop-vm/**`, `docs/plan/decisions.md`, `docs/plan/notes/**`, `docs/design/dino-reader/**`, `README.md`, `STORE.md`, `.claude/skills/create-dino-story/SKILL.md`, `.claude/skills/farsi-review-book/SKILL.md`, `.claude/skills/voice-pick/SKILL.md`, `content/dino/gingerbread-man/art.md`
**Waits for:** A
- [ ] **B1.** Delete Dino voice-pack text: `.github/CLAUDE.md:216` (`kokoro-en` rule) and the root `CLAUDE.md` licence line naming the `kokoro-en` pack; `docs/plan/decisions.md` 61-71 and 166 marked superseded by Slice 246/278; notes lines that read as open work ("Slice 114 listening" etc.); Dino lines in `STORE.md` 441, 446, 468, 805-865; Batch 22-24 and 37 pack copy in `docs/design/dino-reader/*.dc.html` (finish Slice 278 part C); `content/dino/gingerbread-man/art.md`; skills `farsi-review-book`, `voice-pick` lines about pack engines.
- [ ] **B2.** `.maestro/dino/*.yaml` and `.maestro/dino/needs-file/store-shot-*.yaml` flows that open voice pickers or packs (about 35, e.g. `store-shot-ios-2-voices`, `usage-fallback-speech`, `farsi-speaker-first-join`): delete the ones testing removed screens; fix the ones that only mention them. Same for Dino strings in `tools/desktop-vm/Invoke-DesktopTest.ps1` and `_common.ps1`.
- [ ] **B3.** Wrong counts: `README.md:45` ("9 languages" for Windows; the app ships 15), `create-dino-story/SKILL.md:39, 53, 125, 181, 186, 187` ("13", "14", "15" — write them as "every language in `UiLanguage.Supported`", no number), `docs/store-listings/dino/play.md:3` ("17 Play locales" — read the live count and correct it). No new count anywhere: Slice 664 sets 22.
- [ ] **B4.** Final sweep: `git grep -n -i -E "supertonic|kokoro|piper|melo|voice pack|storyteller pack"` over every non-slice, non-RTST path returns nothing for Dino; paste the output into this file.

**Verification:** `dotnet build` and the Dino test projects green; `npm test` (the `.github/scripts` suites, `ship-targets.test.mjs`) green; BookBuilder `build` and `check` on one starter and one store book give the same `book.json` as before apart from removed cast fields; `packs.yml` dry run (`workflow_dispatch` with the repo's dry-run input, or `actionlint`) passes; the B4 sweep is empty. No device run needed beyond the reader opening a book on Android and iOS (the cast change touches Core).
