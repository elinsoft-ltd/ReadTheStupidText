### Slice 806 — Dino: every app version you still allow keeps the newest books, sounds and previews it can read
**Product:** Dino

*Planned (2027-01-01), refined with the owner the same day. Later that day the owner took the daily cleanup (part C) out; there is no part C.*

**Untried:** a Worker route on `files.elinsoft.co.uk`, the R2 custom domain of the public bucket: that it runs before R2 and the cache, and that our Worker's own read of a free file still arrives (the two hosts are in different zones, so that read passes the route too)

**Analytics:** `needs_app_update_shown` when a Store card, a book page or a shelf cover says a book needs a newer app (`place`, book, language): how many people meet it, where and for which book; `needs_app_update_tapped` when that text is tapped (`place`, book): how many go on to update; each book file request in the Ninjalog index `api_requests` gets `schema`, `book`, `language` and `copy` (`newest` or `older`): how often an older copy was sent, and of which book; people per schema come from the app version on today's events, by a saved query (D5)

**Migrations:** `worker/schema/books.sql`, new tables only

**Starts after:** part B: none. Part A: Slice 800 part B, Slice 804 part A. Part D: Slice 801.

**Once part A's server (#3009) is merged:** part D may start (Slice 801 is merged too) and Slice 789 part B may start (Slice 776 is merged too). Neither waits for the probe's live read or the unbuilt half of A6; `needsNewerApp` only appears once books have editions.

What each wait is for: 800 part B changes the reader fields of the live `meta.json`, which A1 copies; 804 part A puts previews up before `meta.json` and serves older previews, which A1 and A3 rely on; 801 brings the "needs a newer app" cover and its tap to update, which part D reuses.

**Touches:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/book-editions.ts` (new) (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines); each part below has its own full line

## The owner's words (2027-01-01)

- "we should keep the latest versions of the books, package, preview and etc that is compatible with the live versions of the app. So if version 1.100 to 1.150 use schema v1, and version 150 to 1.180 use schema v2 and 1.180+ use v3, and all of them are active, then we should keep all the 3 versions. if we set the min version to 1.160, then we only need to keep v2 and v3 and if I set it to any version above 1.180 then it would only need to keep v3"
- "no release pipeline or anything from my pc or gihub should delete the files. We should have a CRON job to do the clean up. It should run every 24 hours and check the requirements and the min version, then do a clean up."
- "there should be an API to get the proper version of the schema by the client, then it should pass that when calling the opther apis to get the content like books and audio."
- On the shop: "if they want to download a book that only contains a new version, the "get" button would be dsabled with a warning text beside it saying "get the new version of the app to listen to this book""
- Later the same day, taking back the cleanup: "I change my mind. dont want to cleanup anything yet. remove the cron job part from the plan"

## Found (read in the code 2027-01-01)

- **One listing per book.** A book has one `meta.json` and one row in the tables. Publishing a version the older apps cannot read takes the old one away from them, though its files are still in the bucket: nothing found in the repo deletes an older package, pack or preview from the private bucket.
- **Old copies cannot be fetched.** A package is served at any `?v=` whose file is held, sound only at the listed version and the one below it, a preview only at the listed version (`worker/stories.ts`: `serveDownload`, `servesAudioVersion`; the preview part is Slice 804 A4).
- **A first download is never checked.** In 1.140.4, 1.150.18 and 1.152.5 the shop shows a new book whose sound the app cannot read, Get downloads it, and the sound is skipped. `ReaderGate` runs only for updates.
- **Schemas and apps** (`ReaderSchema.Version` at the tags): 1 from 1.139.7, 2 from 1.149.11, 3 from 1.152.0, 4 from 1.152.6. The minimums today (`/api/app-config`: Android and iOS 1.140.4, Windows 1.149.0) still allow all four.
- **What an app sends.** The label `X-Dino-Client` (platform and version) is in 1.152.6 and in none of 1.139.7, 1.140.4, 1.149.0, 1.149.11, 1.150.6, 1.150.18 and 1.152.3. No app sends its schema.
- **What deletes store files:** `publish-store-books.mjs` (`removeFromBucket` in `runDeletions` for a withdrawn book; `deletePublicBook`, `deletePaidPublicFiles`, `deleteBeforeDelisting` for public copies, with a CDN purge) and `tools/dino/upload-store-story.ps1` (`Remove-PublicBook`). The Worker deletes none and has no binding to the public bucket.
- **Cloudflare's documentation** (read 2027-01-01): a route runs in front of a hostname's origin (<https://developers.cloudflare.com/workers/configuration/routing/routes/>). Nothing found says it for an R2 custom domain, hence the probe in A1.

## Decisions

Agreed with the owner, 2027-01-01:

1. **The app sends its own schema number; it does not ask the server for it.** It is in the address, `?schema=4`, not a header: caches keep answers by address, so one app's list can never be handed to another. The app version stays in its header, for statistics.
2. **Apps that send no schema are one group** and get the newest copy that every old schema still allowed can read.
3. **A changed book:** an older app gets the new version when the automatic test says it can read it, else it keeps the last one that worked, with its own sound, pictures and preview.
4. **A book it cannot read at all** says "update the app" on its cover. On the book page the Get button is disabled with the owner's text beside it.
5. **No cleanup for now** (owner, later on 2027-01-01). No job deletes store files and every old copy stays in the store. The minimum versions decide only which schemas are tested and served: a schema is allowed while the minimum of any platform is below the first app of the next schema.
6. **Nothing deletes store files:** no release job, no script on the PC, no GitHub job. A withdrawn book, or one that changes from free to paid, is blocked from download at once; its files stay in the store.
7. The counts in the Analytics line.

Decided by the planning session:

8. **A copy is called an edition:** one published state of a book's text (with its pictures), sounds and preview, which belong together (Slice 313: text and sound always match). Titles, descriptions, price, free or paid, tags, credits and the shop's own pictures (cover, inside pictures) come from the newest `meta.json`, for every app.
9. **Which edition a schema gets:** the newest complete one that loses no language. An edition loses a language when an older edition had sound this schema could read in it and this one does not. A language no edition ever had for that schema holds nothing back. "Can read" is the rule of Slice 801 A1: every story sentence has its clip; only the spoken title and ending may be missing.
10. **This replaces "We dont care about more than 2 versions before"** (owner, 2026-12-13, Slice 641): the minimum versions now decide. Every schema they allow is tested, schema 1 included.
11. **Released apps cannot show the new text.** A book they cannot read in any language is left out of the list they get, instead of downloading without sound.
12. **The app's own check stays** (`ReaderGate`, `BookSchema.Supports`): the server choosing wrongly must not put an unreadable pack on a phone.
13. **The server never guesses.** When it does not know which app first had a schema, that schema and every older one that may still be in use count as needed.

## Work

**A. The server keeps the editions and gives each app its own**

*In progress: part A built in PR #3009, not merged (2027-01-01): A2 to A5 done; A1 (live read of the probe) and A6 (older editions, live fill) open.*
**Touches, part A:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `tools/dino/upload-store-story.ps1` (over 20 lines), `.github/scripts/check-hidden-packs.mjs` (over 20 lines), `.github/scripts/check-hidden-packs.test.mjs` (over 20 lines), `.github/scripts/check-schema-packs.mjs` (under 20 lines), `.github/scripts/fetch-live-audio-packs.mjs` (under 20 lines), `.github/scripts/fetch-shelf-packages.mjs` (under 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `tools/dino/DinoReader.BookBuilder/ReaderCompatibility.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (over 20 lines), `worker/book-editions.ts` (new) (over 20 lines), `worker/book-editions.test.mjs` (new) (over 20 lines), `worker/schema/books.sql` (over 20 lines), `worker/book-sync.ts` (over 20 lines), `worker/book-sync.test.mjs` (over 20 lines), `worker/book-tables.ts` (over 20 lines), `worker/book-list.ts` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-audio.test.mjs` (over 20 lines), `worker/api-timing.ts` (under 20 lines), `site/dino/books.html` (under 20 lines), `site/dino/stats.html` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `.github/scripts/first-app-schemas.mjs` (new) (over 20 lines), `.github/scripts/first-app-schemas.test.mjs` (new) (over 20 lines), `.github/scripts/fill-editions.mjs` (new) (over 20 lines), `.github/scripts/fill-editions.test.mjs` (new) (over 20 lines), `.github/scripts/older-editions.mjs` (new) (over 20 lines), `.github/scripts/older-editions.test.mjs` (new) (over 20 lines), `worker/sonos/catalogue.ts` (under 20 lines), `worker/alexa.ts` (under 20 lines), `tools/dino/DinoReader.BookBuilder/CheckSchema.cs` (under 20 lines), `.github/scripts/compare-live-store.mjs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs` (under 20 lines), `tools/dino/paperbacks/paperbacks.mjs` (under 20 lines), `tools/dino/new-books-push/send.mjs` (under 20 lines), `.github/scripts/upload-worker-secrets.mjs` (under 20 lines)
**Waits for:** none

- [ ] **A1.** *(Editions built in every upload path: CI publish, the reader-field refresh, the PC script. Probe merged in PR #3015: a route on `files.elinsoft.co.uk` for book `bee62232085d4c1ab50cdf574530f473` only, answering `.../probe-806` itself and passing the rest through. Left: its live read, which waits for the next batch release to deploy the Worker. Read: `HEAD .../story-v36.dino` (baseline 200, `cf-cache-status: DYNAMIC`), `Range: bytes=100-199` (206), `.../probe-806` (200 "slice 806a route probe", header `X-Dino-Probe: route`), a download through `dinoreader.sirous.uk` and `dino.elinsoft.co.uk`, and the Worker log lines `files_probe` / `free_files fallback`.)* **First a probe, for part B:** put a route on a test path of `files.elinsoft.co.uk` through the normal deploy and read: does it answer before R2 and the cache, does our Worker's own read of a free file still arrive, and do resumed downloads still work. Write the result here. **Then the edition:** each publish also writes `edition-<UTC time>.json` in the book's folder, before `meta.json`: the versions of the text, each sound and the preview, with their reader fields. Every upload path writes it, the PC script too. Slice 800's refresh of the reader fields updates the edition with the same files. Never overwritten otherwise. Tests: upload order; a refresh adds no edition.
- [x] **A2.** *(built; `check-schema --allowed` not built. `check-schema` accepts an old pack record that only omits reader 1.)* **The builder tests every schema the minimums allow** (today 1 to 4), not the last two nor only from 2. Test: at schema 5 with minimum 1.140.4, a pack that schema 1 can read lists 1.
- [x] **A3.** *(built: `worker/book-editions.ts`, table `book_editions`, `?schema=` on `/api/stories`; what meta.json says now is always the newest candidate; a sound version named by an edition is served; the publisher, the site pages and the checks read `?schema=latest`; Ninjalog `api_requests` rows carry `schema`, `book`, `language`, `copy`.)* **The choice.** The book update reads the editions into new tables, and decision 9 picks one per schema. `GET /api/stories?schema=N` answers with those; no schema follows decision 2 (1.152.6, known by its label, gets 4); `schema=latest` gives the newest, used by our site pages and scripts; Alexa and Sonos keep the newest. A wrong number is a 400. Each list is kept and cached per schema, the fallback list too. Any version of a sound or preview in a needed edition is served, not only the listed one; the paid check is as today. Tests: four schemas and the old group; a new text whose Farsi schema 2 cannot read leaves schema 2 the whole old edition; an incomplete edition is never chosen; two schemas asked in turn never get each other's list.
- [x] **A4.** **A book with no readable edition:** with a schema it stays in the list, marked `needsNewerApp` and with no files; without one it is left out (decision 11). Tests for both.
- [x] **A5.** *(built: the job `record-reader-schema` in `release-dino.yml` and `first-app-schemas.mjs`. No owner step and no seed flag: at the next release the job writes the live first-apps file itself, adding every missing known entry.)* **Which app first had each schema:** the release job writes the schema and version to a live file once the release is out, filled now with the four of *Found*. Tests: decision 13 for a missing entry and for an unreadable file.
- [ ] **A6.** *(Built: `node .github/scripts/fill-editions.mjs`, read-only; it writes only with `--apply`, which no workflow passes. Built in the claim branch `feat/s806a-fill` (2027-01-01, not run against live data): `.github/scripts/older-editions.mjs` rebuilds an older edition from the committed pack records in the content repo's git history (`--content-repo <dir>`) and the files the private bucket holds (`--held-file <json>` or `--held-from-bucket`, a read-only listing), only when every file of that state is held (a paid book's preview too), with an id older than today's and than every edition already in the folder, and only when `chooseEdition` would give it to an allowed schema; `fill-editions.mjs` prints (and `--report <file>` writes) each edition it would write and every book, language and schema no edition reads, with why; `check-hidden-packs` counts a language for a book that HAS an edition only when the schema reads it in its own edition, and stays as strict as before for a book with none or an unreadable bucket or edition file (`dino-store.yml` blanks the bucket credentials on that step on purpose, so the relaxed rule needs a saved listing there before it is on); the `reader-schema-bump` steps follow. Only the live write is left, and it needs the owner's go. Dry run on the live list, 2027-01-01 about 23:00Z: 32 books, one edition each would be written; 44 (book, language) pairs schema 1 cannot read: Hindi 32, Arabic 6, Farsi 6 (schemas 2 to 4 read everything). Schema 1 apps do not get them from today's list either.)* **Fill in today's editions:** one from each live `meta.json`, and, where an allowed schema cannot read a language there, the newest older edition rebuilt from the files still held and the committed pack records. List here every book, language and schema with no readable copy left. `check-hidden-packs` then fails a publish only when an allowed schema would lose a language it has in its own edition. The steps and the release wait in `reader-schema-bump` follow.

*Changed while building (part A):* also built beyond the list: `check-schema` accepts an old pack record that only omits reader 1; Sonos, Alexa and the scripts ask `schema=latest`.

**B. No script deletes, and a closed book is blocked at once**
**Touches, part B:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/r2-wrangler.mjs` (under 20 lines), `.github/scripts/check-no-store-deletes.mjs` (new) (over 20 lines), `.github/scripts/check-no-store-deletes.test.mjs` (new) (over 20 lines), `.github/workflows/pr-gate.yml` (under 20 lines), `tools/dino/upload-store-story.ps1` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/index.ts` (under 20 lines), `worker/stories-cdn.test.mjs` (over 20 lines), `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** A (uses the result of its probe)

- [ ] **B1.** The public host answers only for a book that is listed and free; anything else is a 404 at once, also when the file is still in the bucket or the cache. If A1's probe failed: our Worker reads free files from the public bucket by a binding, keeps them in its own cache, and the public address is switched off. Tests: free, paid, withdrawn, unknown; a resumed download.
- [ ] **B2.** A withdrawn book gets `withdrawn` in its `meta.json` instead of losing the file, and is then a 404 everywhere, as today. The limits on how many books one run may withdraw stay. A book that comes back is listed again by an ordinary publish.
- [ ] **B3.** Every delete in the publisher and the PC script goes (the five named in *Found*), after B1 and B2 work. The Watch line of Slice 570 in `plan.md` (the purge path of `deletePaidPublicFiles`) is dropped in the index pass after this merges: the function is gone.
- [ ] **B4.** A check in the pull request gate fails when a script, tool or workflow deletes from either store bucket. Test: each way the repo has used, and a clean repo.

**D. The app says which schema it has, and says so when a book needs a newer app**
**Touches, part D:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/StorePage.Tour.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/*.resx` (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreSchemaTests.cs` (new) (over 20 lines), `.maestro/dino/store-book-needs-newer-app.yaml` (new) (over 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** A (its list understands `schema` and sends `needsNewerApp`)

- [ ] **D1.** Every request to our store carries `schema=<ReaderSchema.Version>`, from one place in the code. A list saved by an older app is read again after an update before anything is downloaded from it. Tests: each request kind; no request goes without it.
- [ ] **D2.** **The book page:** when the book's sound in the language it would open in needs a newer app, Get is disabled, with the text beside it: "Get the new version of the app to listen to this book", in all 22 languages. The same for Buy, so nobody pays for a book the app cannot read, and for the preview. Tapping the text opens the app's store page, through the grown-ups' gate as Slice 801's update tap does.
- [ ] **D3.** **The cover** of such a book in the Store says "Update the app", with the look Slice 801 gives the shelf.
- [ ] **D4.** The check sits in `GetAsync` as well as on the button: the automatic download, the check after buying, the thank-you page and the tour use it too. Tests: each of them fetches nothing for such a book.
- [ ] **D5.** The two events, each with a test that it fires once with its fields, and the saved query for sessions per schema and platform (the store of events holds no device number, so it counts sessions, not people).

Android, iPhone and Windows share all of part D.

## Changes to other slices

- **Slice 789:** its file addresses gave "always the newest", which an older app may not be able to read. They take `schema` and give the newest that schema can read (its B1 to B4 are changed in that file).
- **Slice 800 A3** lists older readers "from 2" and at most 10. A2 here adds schema 1 while the minimum allows it.

## Verification

- `node .github/scripts/test-map.mjs run` green.
- **The break of 2026-12-31 again, on a test book:** publish a sentence that only schema 4 reads. Apps 1.150.18 and 1.152.5 on the Android emulator, installed new, still get the old text, its sound and its preview, and read to the end.
- Live after part A: `/api/stories` without a schema, and with 1, 2, 3 and 4: every book each of them had before is there, with sound in the same languages. Compared by script with the list saved just before the deploy; a difference is explained here.
- Android (S21 or emulator), iPhone simulator and Windows VM: a test book that needs a newer app shows the cover text, the disabled Get and the text beside it in English and Farsi; nothing downloads; the tap opens the store page.
- `check-no-store-deletes` passes on `main`.

#### Not yet verified

Part A:

- [phone] The test-book break on the Android emulator, apps 1.150.18 and 1.152.5; needs a test book published to a store.
- [session] The live before/after list comparison after the deploy; the before list is `D:/ReadTheStupidText-worktrees/reviews/s806a-live-before.json`.
- [session] The live read of the probe (commands in A1), after the next batch release deploys the Worker.

#### Small review findings (not fixed)

Part A:

- `worker/stories.ts:1394` `serveAudio` answers 404 for a language the newest `meta.json` dropped, even if an older edition holds it (reviews/s806a-high.md #4)
- Fixed before the merge: the kept list file written before editions still answers an outage between the deploy and the first book update (reviews/s806a-high.md #5)
- `worker/stories.ts:1206` `sameFiles` compares versions only (reviews/s806a-high.md #7)
- `worker/stories.ts:852` every book update re-reads all edition files (reviews/s806a-high.md #8)
- `worker/api-timing.ts:162` `api_requests` rows now carry the book id, while `docs/analytics/ninjalog-queries.md` and the header comment of `worker/api-timing.ts` still say no book id; `worker/CLAUDE.md` already names the `book` field (reviews/s806a-high.md #9)
- `.github/scripts/compare-live-store.mjs:60` the slice comment is placed before the statement's `;` (reviews/s806a-medium-2.md #1)

#### From review

Part A. Every important finding was applied; no fixer report file was read.

- review read: reviews/s806a-high.md findings 9/9 "which drops listening tracks once an older edition is chosen"
- review read: reviews/s806a-medium.md findings 5/5 "so once an edition exists they get the older app's copy, not the newest books"
- review read: reviews/s806a-medium-2.md findings 3/3 "so it ends only by automatic semicolon insertion"
- review read: reviews/s806a-probe-high.md findings 5/5 "The route forces a 30-day edge cache"
- review read: reviews/s806a-probe-medium.md findings 3/3 "The replaceable-file check is a deny-list tested on the raw pathname"
- Applied: reviews/s806a-high.md #1 to #3 (Sonos and Alexa read the newest list, so does the fill, a book with no sound is never marked), confirmed by the check pass reviews/s806a-medium.md.
- Applied: reviews/s806a-probe-high.md #1 (the probe no longer caches the cover for 30 days), confirmed by reviews/s806a-probe-medium.md.
