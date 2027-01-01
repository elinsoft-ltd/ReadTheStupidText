### Slice 801 — Dino: the audio pack language always matches the language the book opens in
**Product:** Dino

*In progress (2027-01-01). The app part may be built once the emulator reproduction is recorded below. Nothing live (store list, packs, workflows) changes in this slice.*

**Analytics:** a book kept closed, or opened without sound, with the reading language, the reason (hidden by this app's reader version is its own reason, not `no_pack`), which pack languages the phone holds, and how the wait ended (sound arrived, failed, or the person left).

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/ShelfArrivals.cs` (over 20 lines), `src/Dino/DinoReader.Core/PackExpectation.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (over 20 lines), `src/Dino/DinoReader.App/ArrivingCover.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), every other way into a read found below, `worker/events.ts` (under 20 lines), Dino tests and strings.

**Owner's answers (2027-01-01), to four scope questions:** "1-ok 2- what do you mean? it should not open it should be disabled if the full download is not finished for it. we even have a fucking design for it. why it was not the fucking case? 3 and 4 ok"

**Decisions from those answers** (the session's wording):

1. The pack language always matches the language the book opens in: every book, Android, iOS and Windows, also after a language change.
2. A store book whose sound in the reading language is not on the phone stays closed, whatever the reason: still coming, failed, offline, or hidden from this app version. The proposal to open it and wait inside was rejected. The existing design rules: Slice 596 ("A book is ready when its pictures and its main-language sound are in"; dark cover; a tap only shakes). Every other way into a read follows the same rule. A book already on the phone with an older working pack stays open; an own book with no store pack is not affected. When the sound exists only for a newer app, the cover says so and leads to the update (the nearest drawn state if the design has none, noted here).
3. Phones already in this state repair themselves at the next start or shelf show.
4. Analytics as in the line above.

The live store list (ways out below) is a separate decision, still with the owner.

**Owner's words (2027-01-01):** "Bug: Dino, Android. A German user's books open in German but play silently, because the app downloads the English audio pack." ... "State the confirmed cause, with file and line, before changing anything. If you cannot reproduce it, say so and stop. Do not ship a guess." Done when: "The audio pack language always matches the" (the message was cut off here; read as: the language the book opens in).

#### Evidence (Ninjalog, index `dino_usage`, 2026-12-31 21:27 to 2027-01-01 00:01 UTC, as the owner gave it)

- One phone, inferred: Android 17, country DE, `uiLang=de`, 1.150.18, fresh install; `intro_step story_languages:skipped`.
- 10 opens of the four free books, each `language=de` and `premade_audio:no_pack`; every `audio_pack_download` is `language=en` and `done`; no German pack at later launches either.

#### Work

- [ ] Reproduce on an Android emulator (1.150.18, German, Continue with no pick, free book, open).
- [ ] Cause with file:line, written below.
- [ ] Fix per the four decisions, on Android, iOS and Windows, with every way into a read listed here (`PackWait.ReadWithoutPack`, playlists, continue reading, deep links, a language change with the book already on the shelf, and any other).
- [ ] Tests that fail before the fix; analytics; device flows on Android, the iOS simulator and the Windows VM; before and after.

#### Cause

Confirmed from the code at tag `dino-v1.150.18`, the live store list and the app's own events (read 2027-01-01). Emulator run: see *Reproduction*.

**The app does not pick the wrong language.** It asks for German, the store list holds no German pack for its reader number, so it asks for nothing and logs nothing; the English it downloads is the book's own language, added when a book is opened.

- 1.150.18 is reader 2 (`src/Dino/DinoReader.Core/ReaderSchema.cs:12`); it takes a pack only when the pack is reader 2 or lists 2 as compatible (`:42`, `StoreCatalog.cs:92-93`).
- Slice 782 raised the reader to 3 and republished the packs (30 to 31 December). The packs of `de`, `fr`, `it`, `pl`, `pt` list no older reader, on purpose, so that "an app without this change keeps the pack it has" (Slice 782, item 3). The store serves only the newest pack, so an install with no pack yet gets none.
- Download: `AudioPackDue.cs:10-15` asks for the family's languages (`de`); the store has none for reader 2, so nothing is wanted. Opening a book also asks for the book's own language, `en` (`OpenedBookAudio.cs`, `ShelfAudioPacks.cs:132`), which reader 2 may read: every `audio_pack_download` is `en`.
- No fetch on open: `PackExpectation.cs:31` says no pack is expected, so the repair never runs, at this or any later launch.
- German text comes from the book's own translation, not from a pack, so the book opens in German and is silent.
- No change in these paths between 1.150.9 and 1.150.18 causes it; the store changed. Skipping the story-languages page has no part in it (the events hold no `story_languages` skip row either; only the page's "shown").

**Who is affected (live list, 2027-01-01):**

| App reader | Missing sound |
| --- | --- |
| 2 (1.150.x and older) with no pack on the phone yet | `de`, `fr`, `it`, `pl`, `pt` on all 29 books; also `fi`, `ro`, `ru`, `uk` on 13 (among them the free Gingerbread Man) |
| 3 (1.152.0 to 1.152.5) | `fi`, `ro`, `ru`, `uk` on those 13 |
| 4 (1.152.6) | every language on 16 books not yet republished (publish run 53098138804 still going) |

Every `release-dino.yml` run since 31 December failed at `schema-packs-gate`, so nothing newer than the 1.150 line was sent on to testers outside the team or to store review; what the public stores serve was not read.

The iOS Polish `no_pack` session (1.149.13) is the same rule.

**Ways out (for the owner; none built).** An app change cannot help phones that keep 1.150.18.

1. The store lists the new packs of the nine languages as readable by reader 2 (a `meta.json`-only publish). By the code an old app would then play every line but the spoken "story of" lines, which it passes over. Not tried; `check-schema` refuses such a listing today.
2. The store serves the old packs to old readers beside the new ones (needs the Worker to know the app's reader; the released app does not send it).
3. Get the newer app out and force the update (the owner's rule of 2026-12-13: no server fallback for old readers).

**For the app whatever is chosen:** a pack hidden because it is too new should log its own reason (not `no_pack`) and tell the parent to update.

#### Reproduction

Pending.
