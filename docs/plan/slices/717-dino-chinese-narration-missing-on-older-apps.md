### Slice 717 — Dino: Chinese books play with no voice on every app older than 1.149.9
**Product:** Dino

*Planned (new 2026-12-23, owner ask; no outside waits). Live now: do item 1 first, it reaches phones without an app update.*

**Untried:** the cause is read from the code and the live list; it has not been reproduced on a device.

**Touches:** `worker/stories.ts`, `worker/stories*.test.mjs`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `tests/Dino/DinoReader.Tests/**`, `worker/CLAUDE.md`

**Migrations:** none

**Overlaps:** Slice 664 part G (Hindi) adds the 22nd audio language: item 1 merges before it publishes.

**Why.** Owner, 2026-12-23: "why we have cases you say with no sound?", then "cant u add a silce to the plan?". Two new Android users that day read in Chinese with no narration: Hong Kong on 1.140.4 (session `1df094c767e52dfe84ee629743e8af49`) and Malaysia on 1.148.0 (`58d3e83f6e6143d5d204486d8eabe2c8`). Both logged `premade_audio:no_pack` on every book they opened and no `audio_pack_download` at all, while the book packages arrived. The Malaysian user left the book after 8 seconds.

**Code and live facts** (read 2026-12-23, `origin/main` e044b0ed2)

- `StoreCatalog.AudioOf` reads only the first `MaxTitleLanguages` entries of a book's `audio` map (`.Take(MaxTitleLanguages)`, before the supported-language check). Later ones are dropped with no log line.
- The constant is **20** in every tag from `dino-v1.130.0` to `dino-v1.149.8`, and 40 from `dino-v1.149.9` (Slice 664 part D).
- The live `GET /api/stories` lists `audio` alphabetically, 21 languages in the entries read: ar da de en es fa fi fr it ja ko nb nl pl pt ro ru sv tr uk **zh**. Chinese is number 21, so an older app never sees it. It then has no pack to ask for, no failure to report and nothing to retry.
- Live versions on 2026-12-23: App Store 1.149.1 and Play production 1.148.0, both with the limit of 20. So iPhones are affected too.
- `previewAudio` has the same 21 languages in the same order. `blurbs` too, so older apps likely show the English blurb in Chinese. `titles` has 20 (no `en`), so Chinese titles still fit.
- Last `zh` pack download in `dino_usage` is 2026-12-20. Korean, the 21st language, merged 2026-12-22T13:46Z (#2291), and a store publish run succeeded at 20:49Z (51164725061). Likely the moment it broke, not proven.
- Korean ships first in 1.149.9, the same release as the limit of 40. No app with the limit of 20 can use it, so listing it last costs nobody anything.

**Decisions**

- Decided by this session: fix the order in the Worker first. It reaches every installed app at once, with no store review.
- Decided by this session: the Worker's order rule is by language, not by app version. Nothing new is sent by the app.

**Work items**

- [ ] **1.** Worker: in `toListItem`, every per-language map (`audio`, `previewAudio`, `titles`, `creditsByLanguage`, `blurbs`) lists the languages older apps know first, and the languages first shipped with the limit of 40 last (`ko` now, `hi` when it comes). One named list and one ordering function; an unknown new language also goes last.
- [ ] **2.** Worker test: with all 21 languages, and again with `hi` added, the first 20 `audio` keys hold every language that an app up to 1.149.8 supports (`en ar da de es fa fi fr it ja nb nl pl pt ro ru sv tr uk zh`). This test must fail on today's order.
- [ ] **3.** App: `AudioOf` drops unsupported languages before it counts, as the text maps already do, so a language this app does not know can never push out one it does. Audio gets its own limit name instead of borrowing the titles one. If a limit is ever hit, report it as a fallback instead of dropping it silently.
- [ ] **4.** App test: a list with 45 languages, most of them unknown, still gives the `zh` pack. A test ties the app's and the Worker's limits to the number of languages in `AppLanguage`, so adding a language past a limit fails the build.
- [ ] **5.** Check that a phone that already has silent books recovers by itself: after item 1 is live, the next launch or opening the book downloads the `zh` pack (`PackRepair`, `ShelfAudioPacks`). If it does not, fix that here.
- [ ] **6.** `worker/CLAUDE.md`: one line on the order rule, for whoever adds the next language.

**Device check (the S21 is connected, owner 2026-12-23)**

- Only the dev app `uk.sirous.dinoreader.dbg`, through `tools/phone/run-checks.ps1` or `run-flows.ps1`. Never clear or uninstall the store app `uk.sirous.dinoreader`: it may hold family recordings.
- Before item 1 is live: a build from `dino-v1.148.0`, clean first run, Chinese picked, opens The Three Little Pigs with no `zh` pack. After item 1 is live: the same build downloads it and plays.
- How the language is chosen should not matter. The earlier idea that a regional tag (`zh-HK`) was the cause does not hold: `BundledTranslations.Key` already reduces it to `zh`.

**Verification**

- `node .github/scripts/test-map.mjs run` is green, with the new Worker test in it.
- After the Worker deploy: in the live `/api/stories`, `zh` is within the first 20 `audio` keys of every book.
- Ninjalog, the week after: `index=dino_usage language=zh name=audio_pack_download detail=done` has rows again on versions below 1.149.9, and `detail="premade_audio:no_pack" language=zh` has none from new sessions.

**Not in this slice**

- Three sessions with some books silent while other packs downloaded. English, Farsi and Swedish are all within the first 20, so this is a different cause: `d7e7de905ed597045c2226f00115b90d` (2026-12-11, 1.136.0, sv), `24300cd10fd5136790d8ead79092e8eb` (2026-12-19, 1.140.4, fa), `afb82819639316769bf5de9779dc1196` (2026-12-22, 1.140.5, en).
