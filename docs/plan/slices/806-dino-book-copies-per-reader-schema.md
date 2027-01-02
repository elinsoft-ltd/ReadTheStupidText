### Slice 806 — Dino: every app version you still allow keeps the newest books, sounds and previews it can read
**Product:** Dino

*In progress: part A merged (#3009, probe #3015, A6's code #3031), A1 to A6 done (the live fill ran 2027-01-02); part B done (B1 to B4), merged as PR #3055 (ba9b2d13f) and PR #3070 (ba57ed9e8); part D built (D1 to D5) in PR #3071, what is left to check is under Not yet verified. Planned 2027-01-01, refined with the owner the same day. Later that day the owner took the daily cleanup (part C) out; there is no part C.*

**Untried:** none (the Worker route on `files.elinsoft.co.uk`, the R2 custom domain of the public bucket, was read live on 2027-01-02: see A1)

**Analytics:** `needs_app_update_shown` when a Store card, a book page or a shelf cover says a book needs a newer app (`place`, book, language): how many people meet it, where and for which book; `needs_app_update_tapped` when that text is tapped (`place`, book): how many go on to update; each book file request in the Ninjalog index `api_requests` gets `schema`, `book`, `language` and `copy` (`newest` or `older`): how often an older copy was sent, and of which book; people per schema come from the app version on today's events, by a saved query (D5)

**Migrations:** `worker/schema/books.sql`, new tables only

**Starts after:** part B: none. Part A: Slice 800 part B, Slice 804 part A. Part D: Slice 801.

**Part A's server merged on 2027-01-01 (#3009):** part D may start (Slice 801 is merged too) and Slice 789 part B may start (Slice 776 is merged too). Neither waits for the live fill of A6; `needsNewerApp` only appears once books have editions.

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

*In progress: part A merged as PR #3009 (705fa27e1), its probe as PR #3015 (05b135e3e), 2027-01-01: A1 to A5 done (the probe and the before/after lists read live 2027-01-02) and A6 done (older editions built in PR #3031; live fill 2027-01-02). No work item of part A is open.*

The [phone] test-book break is still under *Not yet verified*.
**Touches, part A:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `tools/dino/upload-store-story.ps1` (over 20 lines), `.github/scripts/check-hidden-packs.mjs` (over 20 lines), `.github/scripts/check-hidden-packs.test.mjs` (over 20 lines), `.github/scripts/check-schema-packs.mjs` (under 20 lines), `.github/scripts/fetch-live-audio-packs.mjs` (under 20 lines), `.github/scripts/fetch-shelf-packages.mjs` (under 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `tools/dino/DinoReader.BookBuilder/ReaderCompatibility.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (over 20 lines), `worker/book-editions.ts` (new) (over 20 lines), `worker/book-editions.test.mjs` (new) (over 20 lines), `worker/schema/books.sql` (over 20 lines), `worker/book-sync.ts` (over 20 lines), `worker/book-sync.test.mjs` (over 20 lines), `worker/book-tables.ts` (over 20 lines), `worker/book-list.ts` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-audio.test.mjs` (over 20 lines), `worker/api-timing.ts` (under 20 lines), `site/dino/books.html` (under 20 lines), `site/dino/stats.html` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `.github/scripts/first-app-schemas.mjs` (new) (over 20 lines), `.github/scripts/first-app-schemas.test.mjs` (new) (over 20 lines), `.github/scripts/fill-editions.mjs` (new) (over 20 lines), `.github/scripts/fill-editions.test.mjs` (new) (over 20 lines), `.github/scripts/older-editions.mjs` (new) (over 20 lines), `.github/scripts/older-editions.test.mjs` (new) (over 20 lines), `worker/sonos/catalogue.ts` (under 20 lines), `worker/alexa.ts` (under 20 lines), `tools/dino/DinoReader.BookBuilder/CheckSchema.cs` (under 20 lines), `.github/scripts/compare-live-store.mjs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs` (under 20 lines), `tools/dino/paperbacks/paperbacks.mjs` (under 20 lines), `tools/dino/new-books-push/send.mjs` (under 20 lines), `.github/scripts/upload-worker-secrets.mjs` (under 20 lines)
**Waits for:** none

- [x] **A1.** *(Editions built in every upload path: CI publish, the reader-field refresh, the PC script. Probe merged in PR #3015: a route on `files.elinsoft.co.uk` for book `bee62232085d4c1ab50cdf574530f473` only, answering `.../probe-806` itself and passing the rest through; read live 2027-01-02, result below.)* **First a probe, for part B:** put a route on a test path of `files.elinsoft.co.uk` through the normal deploy and read: does it answer before R2 and the cache, does our Worker's own read of a free file still arrive, and do resumed downloads still work. Write the result here. **Then the edition:** each publish also writes `edition-<UTC time>.json` in the book's folder, before `meta.json`: the versions of the text, each sound and the preview, with their reader fields. Every upload path writes it, the PC script too. Slice 800's refresh of the reader fields updates the edition with the same files. Never overwritten otherwise. Tests: upload order; a refresh adds no edition.
  - **Probe result, 2027-01-02 03:20Z (read-only).** Live Worker: the last successful Workers Builds deploy is `main` 0695b2e28 (01:31Z, active version 833468a7), which holds #3009 and #3015.
  - `.../probe-806`: 200, body "slice 806a route probe", `X-Dino-Probe: route`, so the route runs before R2 and the cache.
  - `HEAD .../story-v36.dino`: 200, `cf-cache-status: DYNAMIC` (same as the baseline). `Range: bytes=100-199`: 206, cache `HIT`. Both carry `X-Dino-Probe: route`, so resumed downloads still work.
  - Download of that free book through `dinoreader.sirous.uk` and `dino.elinsoft.co.uk`: 200, full 3627047 bytes (and 206 on a range), same ETag as the CDN, no `free_files fallback` log line, so the Worker's own read of the free file still arrives. That read does not pass through the route: only the direct requests logged `files_probe` lines, all with `cf-worker=none`.
  - **Verdict for B1: the route works; part B may start and may use it.**
- [x] **A2.** *(built; `check-schema --allowed` not built. `check-schema` accepts an old pack record that only omits reader 1.)* **The builder tests every schema the minimums allow** (today 1 to 4), not the last two nor only from 2. Test: at schema 5 with minimum 1.140.4, a pack that schema 1 can read lists 1.
- [x] **A3.** *(built: `worker/book-editions.ts`, table `book_editions`, `?schema=` on `/api/stories`; what meta.json says now is always the newest candidate; a sound version named by an edition is served; the publisher, the site pages and the checks read `?schema=latest`; Ninjalog `api_requests` rows carry `schema`, `book`, `language`, `copy`.)* **The choice.** The book update reads the editions into new tables, and decision 9 picks one per schema. `GET /api/stories?schema=N` answers with those; no schema follows decision 2 (1.152.6, known by its label, gets 4); `schema=latest` gives the newest, used by our site pages and scripts; Alexa and Sonos keep the newest. A wrong number is a 400. Each list is kept and cached per schema, the fallback list too. Any version of a sound or preview in a needed edition is served, not only the listed one; the paid check is as today. Tests: four schemas and the old group; a new text whose Farsi schema 2 cannot read leaves schema 2 the whole old edition; an incomplete edition is never chosen; two schemas asked in turn never get each other's list.
- [x] **A4.** **A book with no readable edition:** with a schema it stays in the list, marked `needsNewerApp` and with no files; without one it is left out (decision 11). Tests for both.
- [x] **A5.** *(built: the job `record-reader-schema` in `release-dino.yml` and `first-app-schemas.mjs`. No owner step and no seed flag: at the next release the job writes the live first-apps file itself, adding every missing known entry.)* **Which app first had each schema:** the release job writes the schema and version to a live file once the release is out, filled now with the four of *Found*. Tests: decision 13 for a missing entry and for an unreadable file.
- [x] **A6.** *(Built: `node .github/scripts/fill-editions.mjs`, read-only; it writes only with `--apply`, which no workflow passes. Built in PR #3031, branch `feat/s806a-fill` (2027-01-01): `.github/scripts/older-editions.mjs` rebuilds an older edition from the committed pack records in the content repo's git history (`--content-repo <dir>`) and the files the private bucket holds (`--held-file <json>` or `--held-from-bucket`, a read-only listing), only when every file of that state is held (a paid book's preview too), with an id older than today's and than every edition already in the folder, and only when `chooseEdition` would give it to an allowed schema; `fill-editions.mjs` prints (and `--report <file>` writes) each edition it would write and every book, language and schema no edition reads, with why; `check-hidden-packs` counts a language for a book that HAS an edition only when the schema reads it in its own edition, and stays as strict as before for a book with none or an unreadable bucket or edition file (`dino-store.yml` blanks the bucket credentials on that step on purpose, so the relaxed rule needs a saved listing there before it is on); the `reader-schema-bump` steps follow. Only the live write is left, and it needs the owner's go.)* **Fill in today's editions:** one from each live `meta.json`, and, where an allowed schema cannot read a language there, the newest older edition rebuilt from the files still held and the committed pack records. List here every book, language and schema with no readable copy left. `check-hidden-packs` then fails a publish only when an allowed schema would lose a language it has in its own edition. The steps and the release wait in `reader-schema-bump` follow.
  - **Built (PR #3031):** the older-editions rebuild (`fill-editions.mjs`, `older-editions.mjs`), the list of what is left, `check-hidden-packs` relaxed only for books with editions, the `reader-schema-bump` skill. Reviews: `D:/ReadTheStupidText-worktrees/reviews/s806a-fill-high.md` (important 1, fixed) and `s806a-fill-medium.md` (important 2, fixed).
  - **Dry run, 2027-01-02, read-only, live list and bucket:** 33 books; 33 of today's editions would be written, 0 older editions, 0 skipped, nothing written. 45 (book, language) pairs have no copy schema 1 can read; schemas 2 to 4 have none. Today's server has the same gap, so nothing is lost. The private archive history adds no older edition.
  - **No readable copy, schema 1, `hi` (33, every book):** first recorded 2026-12-24 with schema 2, so no older copy ever existed. Books: `291aa28a4eca4770982efcac94d29bdb`, `d5a6a8a4ef9e48fa935f4ae910882a0c`, `0642a1608ff048a48cdba0e38ebe14ec`, `1770ecc5b52e452388d5ca5ae89455d1`, `71cb93ca795bfce4366704b532a948a2`, `fa02a0890cd5424c855338ca308b28a5`, `56edf9345d434292958a395198224109`, `ebcb8853ae6f42c8be72cf06954cf6c1`, `c2107b4c416e40b98741f1c46ea5a940`, `e814899ffbfa42968b773fad4139caaa`, `a3fd4f4e34644e82a14cd037b9aec402`, `1c186e2a1c7b4a75ababca528035d5fd`, `1aa47428a14a45bb9ce7d1935639d874`, `05099c1dc42c49ee90bcbcb03d31bd07`, `8b223ff191e94e13b4940d45f21ed7ad`, `bee62232085d4c1ab50cdf574530f473`, `966400017c494fb5b045786f53852c9e`, `1ca50c6936cc44788b992726784e8132`, `5cc5d42c940d4da882d236116fa8e55f`, `639d5792418c4460a10541a3b1856c06`, `9b77e4f2c83247fcbb16eef03d94ffd3`, `af402c9974294fcb91a2c8a985c17558`, `a02c0731b7ac475a896e9184f3575e7b`, `61bb25b8f132413c82a4208827c7563b`, `0fa29ae0d09643a9a16a5e586e8c7119`, `67695905c10a46bd81aa498beab9609e`, `e2fb7f5de4ab4c4eb8bd2bb97c91accc`, `1f0f0cb207b244368b7aef26028f4ac5`, `34efea95400343ac998e9ed99158d370`, `6eff8d779a9542fcafa76ae58ba1e96b`, `32d04b935a5649088293314cc648c825`, `67dfb7db7c1c418c811cfed88876327f`, `6f592017f08446eeae7adafa22318660`.
  - **`ar` and `fa`, schema 1, no reader-1 record ever (6):** `d5a6a8a4ef9e48fa935f4ae910882a0c`, `56edf9345d434292958a395198224109`, `ebcb8853ae6f42c8be72cf06954cf6c1`.
  - **`ar` and `fa`, schema 1, reader-1 record exists (6):** `af402c9974294fcb91a2c8a985c17558` (package v8), `e2fb7f5de4ab4c4eb8bd2bb97c91accc` (v15), `1f0f0cb207b244368b7aef26028f4ac5` (v15). The only missing files are `preview-v8.dino` / `preview-v15.dino`: previews did not exist at those versions (earliest held v17 and v22) and a paid edition needs one. Building those three previews would take 45 down to 39.
  - **Live write (owner's go only; from a worktree of `main`, with a `dino-content` clone):** `CLOUDFLARE_API_TOKEN=<write token> CLOUDFLARE_ACCOUNT_ID=<id> node .github/scripts/fill-editions.mjs --content-repo <dino-content clone> --held-from-bucket --report <file> --apply`
  - **Live fill, 2027-01-02 08:40Z** (owner, 2027-01-02: "806 ok", to "your OK to add the 33 record files to the live book storage"): after publish run 53255130342 ended, `--apply` once wrote 27 edition files (today's state, 0 older); 6 books already had one from that day's publish runs, so all 33 folders hold an edition (read back: 0 left to write, 33 skipped). Nothing overwritten or deleted. Written with the PC's wrangler login (the secrets store has no write token for this bucket).
  - **Read back, 2027-01-02 09:09Z (after the 09:07 book update):** D1 `book_editions` holds 33 rows for 33 books; `/api/stories` with schema 1, 2, 3, 4 and `latest`, before and after: the same 33 books, 726 book and language pairs, the same package, sound and preview versions and product ids, `needsNewerApp` 0: no difference.
  - A later publish run, `dino-store.yml` 53276935604 (main 04f5b0b4), started 09:13Z, after this write and read-back; it was still running when this was written, and its result was not read.
  - **Live, 2027-01-02 03:20Z (read-only):** D1 database `dino-stats` has the table `book_editions`, with 0 rows: no edition has been written live yet (the fill waits for the owner's go, and nothing was published with an edition since).

*Live list comparison, 2027-01-02 03:20Z (read-only), against `D:/ReadTheStupidText-worktrees/reviews/s806a-live-before.json`:* with no schema and with schema 1, 2, 3 and 4, all 32 books of the before list are there with the same languages (704), package versions, sound versions and previews; `needsNewerApp` is 0. The live list now has 33 books and 726 languages (one book added since). No difference to explain.

*Changed while building (part A):* also built beyond the list: `check-schema` accepts an old pack record that only omits reader 1; Sonos, Alexa and the scripts ask `schema=latest`.

**B. No script deletes, and a closed book is blocked at once**

*Done: B1 and B2 merged as PR #3055 (ba9b2d13f, 2027-01-02) and read live the same day; B3 and B4 merged as PR #3070 (ba57ed9e8, 2027-01-02). What is left to check is under Not yet verified. The owner's go for B3 (removing the code that deletes book files) was given on 2027-01-02 ("806 ok").*

**Touches, part B:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/r2-wrangler.mjs` (under 20 lines), `.github/scripts/check-no-store-deletes.mjs` (new) (over 20 lines), `.github/scripts/check-no-store-deletes.test.mjs` (new) (over 20 lines), `.github/scripts/check-hidden-packs.test.mjs` (under 20 lines), `.github/workflows/pr-gate.yml` (over 20 lines), `tools/dino/upload-store-story.ps1` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/index.ts` (under 20 lines), `worker/stories-cdn.test.mjs` (over 20 lines), `worker/files-gate.ts` (new) (over 20 lines), `worker/files-gate.test.mjs` (new) (over 20 lines), `worker/files-probe.ts` (removed), `worker/files-probe.test.mjs` (removed), `worker/stories-withdrawn.test.mjs` (new) (over 20 lines), `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

*Part B may start (2027-01-02): what it waited for was the result of A's probe, which is known (the route works, see A1). A6's live fill does not hold it.*

- [x] **B1.** *(Built in PR #3055, batch 1: `worker/files-gate.ts` replaces the probe; the route is now `files.elinsoft.co.uk/*`. The host serves only `story-v<n>[.hd|.quick].dino`, `audio-<lang>-v<n>.zip`, `cover.jpg` and `inside-1..9.jpg` of a book whose meta.json parses, is free and is not withdrawn; everything else, a paid or withdrawn or unknown book, an encoded or odd path, is a 404 with `no-store`; a lookup that fails is a 503 for every book, free too (fail closed; the Worker's own reads do not pass through the route, so apps still get free files; only direct downloads from the public host wait for the lookup). Kinds found in the public bucket: package, high-res, quick, audio packs, cover, inside pictures (every upload path); nothing else (meta.json, editions, listening tracks, previews are private; a paid book's cover and pictures are served by the Worker from the private bucket, not by this host). Tests: `worker/files-gate.test.mjs`. Live check: not yet verified, after the deploy.)* The public host answers only for a book that is listed and free; anything else is a 404 at once, also when the file is still in the bucket or the cache. If A1's probe failed: our Worker reads free files from the public bucket by a binding, keeps them in its own cache, and the public address is switched off. Tests: free, paid, withdrawn, unknown; a resumed download.
- [x] **B2.** *(Built in PR #3055, batch 1: `withdrawnMetaText` and `withdrawInBucket` in the publisher rewrite the live meta.json with `withdrawn: true` and `withdrawnAt`; `runDeletions` takes `withdraw(id)` and removes no preview file; the Worker reads any `withdrawn` value but absent, null or false as withdrawn (`isWithdrawnMeta`), offers nothing of it and does not count it as unreadable for the book update. The limits (`MAX_DELETIONS`, half the list) are unchanged. Tests: `publish-store-books.test.mjs`, `worker/stories-withdrawn.test.mjs`.)* A withdrawn book gets `withdrawn` in its `meta.json` instead of losing the file, and is then a 404 everywhere, as today. The limits on how many books one run may withdraw stay. A book that comes back is listed again by an ordinary publish.
- [x] **B3.** *(Built in PR #3070: `freeBucketApi`, `lazyFreeBucketApi`, `deletePublicBook`, `deletePaidPublicFiles`, `deleteBeforeDelisting`, `planPaidCleanup`, `cleanUnpublishedPaid`, `removeFromBucket`, `wranglerDeleteArgs` and `Remove-PublicBook` are gone, with the CDN purge. What `planPaidCleanup` also did is kept as `blockUnknownAccess`: a book about to go up whose built meta.json cannot be read is not sent and is an error. The PC script needs no Cloudflare API token for a paid book any more. Tests: `publish-store-books.test.mjs` (free turned paid, withdrawal, only get and put), `worker/files-gate.test.mjs` (a leftover public copy is a 404). `CLOUDFLARE_PURGE_TOKEN` in `dino-store.yml` is read by nothing now.)* Every delete in the publisher and the PC script goes (the five named in *Found*), after B1 and B2 work. The Watch line of Slice 570 in `plan.md` (the purge path of `deletePaidPublicFiles`) is dropped in the index pass after this merges: the function is gone.
- [x] **B4.** *(Built in PR #3070: the job `no-store-deletes` in `pr-gate.yml` runs `.github/scripts/check-no-store-deletes.mjs` on every pull request, and `all-checks` waits for it. The skip rule no longer leaves out `tools/dino/content/` (only the root folders `docs/` and `content/`), Python and the other script endings are judged, and so is a helper that takes the method as an argument (`call('DELETE', path)`).)* A check in the pull request gate fails when a script, tool or workflow deletes from either store bucket. Test: each way the repo has used, and a clean repo.

**D. The app says which schema it has, and says so when a book needs a newer app**

*Built 2027-01-02 in PR #3071: D1 to D5 done; what is left to check is under Not yet verified.*
**Touches, part D:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/StorePage.Tour.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/*.resx` (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreSchemaTests.cs` (new) (over 20 lines), `.maestro/dino/store-book-needs-newer-app.yaml` (new) (over 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `worker/books-api.ts` (under 20 lines), `worker/books-api.test.mjs` (over 20 lines), `src/Dino/DinoReader.Core/BookListPlan.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookListSyncTests.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ReaderSchema.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (under 20 lines), `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.NeedsUpdate.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.VisitCounts.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StoreRow.Pill.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StoreCardView.cs` (over 20 lines), `src/Dino/DinoReader.App/ArrivingCover.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.BookPage.cs` (under 20 lines)
**Waits for:** none

The server half of D2 (`/api/books` marks a sound or preview sound this reader cannot read with `needsNewerApp: true`; the mark is only added, every other field and answer stays) is live only after a Worker build of a merge without the skip marker. Until then, and for a list saved before the app's update, a missing mark means "readable", and the sound's own schema fields still stop the download in `GetAsync`.

- [x] **D1.** Every request to our store carries `schema=<ReaderSchema.Version>`, from one place in the code. A list saved by an older app is read again after an update before anything is downloaded from it. Tests: each request kind; no request goes without it.
- [x] **D2.** **The book page:** when the book's sound in the language it would open in needs a newer app, Get is disabled, with the text beside it: "Get the new version of the app to listen to this book", in all 22 languages. The same for Buy, so nobody pays for a book the app cannot read, and for the preview. Tapping the text opens the app's store page, through the grown-ups' gate as Slice 801's update tap does.
- [x] **D3.** **The cover** of such a book in the Store says "Update the app", with the look Slice 801 gives the shelf.
- [x] **D4.** The check sits in `GetAsync` as well as on the button: the automatic download, the check after buying, the thank-you page and the tour use it too. Tests: each of them fetches nothing for such a book.
- [x] **D5.** The two events, each with a test that it fires once with its fields, and the saved query for sessions per schema and platform (the store of events holds no device number, so it counts sessions, not people).

*Changed while building (part D):* the Store cover says "Update the app" (new string `BookPage_UpdateApp`), while the shelf cover keeps Slice 801's "Dino needs an update"; `/api/books` now sends `needsNewerApp`; a kept preview still opens when the older list cannot be read again; the Store cover's dark layer did not show on Windows and was fixed in `75b539cfd`. Built on the PC: the cloud run could not be started (RemoteTrigger create denied in the headless claude-b session).

*Checked on devices (part D):* the S21 (Android Debug) flow passed in English and Farsi, and the Windows VM passed with a throwaway test-only patch (the harness has no hook to mark such a book). After the dark-layer fix (`75b539cfd`) both were checked again and passed in English and Farsi: on the S21 and on the Windows VM the cover is dimmed with the words, and one tap on them opens the book page. On the phone the dimming was only seen over the test store's blank beige covers; on Windows it was over real cover art. Screenshots: `D:/ReadTheStupidText-worktrees/reviews/806d-*.png`.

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

#### Waiting on the user

- The Dino Plus button stays live on a book only a newer app can read (`src/Dino/DinoReader.Core/BookPagePlan.cs:132-133`). Should it be hidden there?

#### Not yet verified

Part A:

- [phone] The test-book break on the Android emulator, apps 1.150.18 and 1.152.5; needs a test book published to a store.

Part B (after the release's deploy; all read-only, nothing here writes). `FREE=bee62232085d4c1ab50cdf574530f473` is a free book; take a paid id from `curl -s 'https://dinoreader.sirous.uk/api/stories?schema=latest'` (an item with `"access":"paid"`). The ticked ones passed live on 2027-01-02 05:38 UTC (200, 206, 404, 404, 404, 404, 405, 200).

- [x] `curl -s -o /dev/null -w '%{http_code}\n' -I https://files.elinsoft.co.uk/dinoreader/stories/$FREE/story-v36.dino` gives 200.
- [x] `curl -s -o /dev/null -w '%{http_code}\n' -r 100-199 https://files.elinsoft.co.uk/dinoreader/stories/$FREE/story-v36.dino` gives 206 (resumed download).
- [x] `curl -s -o /dev/null -w '%{http_code}\n' https://files.elinsoft.co.uk/dinoreader/stories/$FREE/meta.json` gives 404.
- [x] `curl -s -o /dev/null -w '%{http_code}\n' https://files.elinsoft.co.uk/dinoreader/stories/00000000000000000000000000000000/story-v1.dino` gives 404 (unknown book).
- [x] `curl -s -o /dev/null -w '%{http_code}\n' https://files.elinsoft.co.uk/dinoreader/stories/<PAID id>/story-v1.dino` gives 404.
- [x] `curl --path-as-is -s -o /dev/null -w '%{http_code}\n' "https://files.elinsoft.co.uk/dinoreader/stories/$FREE/%2e%2e/<PAID id>/story-v1.dino"` gives 404.
- [x] `curl -s -o /dev/null -w '%{http_code}\n' -X POST https://files.elinsoft.co.uk/dinoreader/stories/$FREE/story-v36.dino` gives 405.
- [x] `curl -s -o /dev/null -w '%{http_code}\n' -I "https://dinoreader.sirous.uk/api/stories/$FREE/download?v=36"` gives 200 (read 2027-01-02 05:38 UTC). That the Worker log has no `free_files fallback` line was not read then.
- [ ] After the first publish run that withdraws a book `W`: `curl -s 'https://dinoreader.sirous.uk/api/stories?schema=latest' | grep -c "<W>"` gives 0, `https://dinoreader.sirous.uk/api/stories/<W>/cover` and `https://files.elinsoft.co.uk/dinoreader/stories/<W>/story-v<n>.dino` give 404.

Part D:

- [cloud] iPhone simulator: nothing of part D was run.
- [phone] A tap on the words on the book page reaches the app's store page through the grown-ups' gate (on the S21 it opened Android's store chooser with the app unlocked).
- [phone] The dimmed Store cover over real cover art (seen only over the test store's blank covers).
- [phone] A kept preview opens offline after an update.
- [session] Windows VM: nothing downloads for a book that needs a newer app.
- [session] The Worker's `needsNewerApp` on `/api/books` is live only after a Worker deploy.

#### Small review findings (not fixed)

Part A:

- 14 lines, moved to docs/plan/small-findings.md (`reviews/s806a-high.md` #5 was fixed before the merge)

Part D:

- src/Dino/DinoReader.Core/BookPagePlan.cs:104 Buy is held still for a lapsed or unbought book already on the shelf (reviews/s806d-high.md #2)
- src/Dino/DinoReader.Core/BookPagePlan.cs:133 The Dino Plus button stays live on a book only a newer app reads, asked under Waiting on the user (reviews/s806d-high.md #3)
- src/Dino/DinoReader.App/Store/StorePage.Search.cs:317 A Store search result shows the cover with no update words (reviews/s806d-high.md #5)
- src/Dino/DinoReader.App/Store/StoreCardView.cs:82 A card counts as shown when loaded, not when scrolled into view (reviews/s806d-high.md #6)
- src/Dino/DinoReader.App/StoreClient.ReaderSchema.cs:83 Only the first caller after an update drops what it planned from the old list (reviews/s806d-high.md #8)
- src/Dino/DinoReader.App/StorePage.xaml.cs:2049 Restore purchases can end with no message when the only book to fetch needs a newer app (reviews/s806d-high.md #9)
- src/Dino/DinoReader.App/Store/StorePage.NeedsUpdate.cs:156 The tappable words are a Label with a gesture, not a button (reviews/s806d-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.Preview.cs:152 A preview opened from the kept copy fetches no sound until it is closed (reviews/s806d-medium.md #1)
- src/Dino/DinoReader.App/Store/StorePage.Preview.cs:58 A kept preview can open silent offline although another language's sound is kept (reviews/s806d-medium.md #2)
- site/dino/privacy.html:87 A space is lost: "from fixed lists);whether" (reviews/s806d-privacy-medium.md #1)

#### From review

Part B, batch 1 (PR #3055). No fixer report file was read; the fix was read in the commit.

- review read: reviews/s806b-high.md findings 7/7 "Withdrawal still deletes public files first and depends on that delete succeeding"
- review read: reviews/s806b-medium.md findings 3/3 "a failed public cleanup of a withdrawn book is reported once and never retried"
- Applied: reviews/s806b-high.md #1 in `611870195` (withdraw first, the public cleanup only reports), confirmed by reviews/s806b-medium.md (0 important).
- Small, not fixed: s806b-high.md #2 to #7 and s806b-medium.md #1 to #3 (the CLAUDE.md wording before B3 and B4 are done, `withdrawnAt` rewritten by a second withdrawal, no cache of the not-found verdict in `files-gate.ts`, a broad skip regex in `check-no-store-deletes.mjs`, the cleanup error text "retried next run" and a missing mixed-failure test; B3 removes the cleanup).

Part B, B3 and B4 (PR #3070). No fixer report file was read.

- review read: reviews/s806b-b3-high.md findings 6/6 "A binding delete written in the Worker's own style (`env.DOWNLOADS?.delete(key)`) passes the new gate"
- Applied: reviews/s806b-b3-high.md #1 (the binding-delete rule takes `?.`, `!.` and the bracket forms). Not caught still: `["delete"]` and a call split over two lines.
- Skipped #2 (`reviews/s806b-b3-high.md`): "Other delete spellings also pass" - small.
- Skipped #3 (`reviews/s806b-b3-high.md`): "The publish job still gets the purge token that nothing reads" - small.
- Skipped #4 (`reviews/s806b-b3-high.md`): "The rule file still says a delisted story has its `meta.json` deleted" - small, reworded in the index pass.
- Skipped #5 (`reviews/s806b-b3-high.md`): "The comment points to `freeBucketApi.remove`" - small.
- Skipped #6 (`reviews/s806b-b3-high.md`): "Comments still speak of deletes that no longer happen" - small.
- Known: if a book turns paid and its publish then fails, the public host serves its last free files until the paid `meta.json` is up (the book is still listed as free until then).

Part A. Every important finding was applied; no fixer report file was read.

- review read: reviews/s806a-high.md findings 9/9 "which drops listening tracks once an older edition is chosen"
- review read: reviews/s806a-medium.md findings 5/5 "so once an edition exists they get the older app's copy, not the newest books"
- review read: reviews/s806a-medium-2.md findings 3/3 "so it ends only by automatic semicolon insertion"
- review read: reviews/s806a-probe-high.md findings 5/5 "The route forces a 30-day edge cache"
- review read: reviews/s806a-probe-medium.md findings 3/3 "The replaceable-file check is a deny-list tested on the raw pathname"
- Applied: reviews/s806a-high.md #1 to #3 (Sonos and Alexa read the newest list, so does the fill, a book with no sound is never marked), confirmed by the check pass reviews/s806a-medium.md.
- Applied: reviews/s806a-probe-high.md #1 (the probe no longer caches the cover for 30 days), confirmed by reviews/s806a-probe-medium.md.

Part A, A6 (PR #3031). No fixer report file was read; the fixes were read in the commits and the code.

- review read: reviews/s806a-fill-high.md findings 8/8 "a rerun plans and writes the same older editions again"
- review read: reviews/s806a-fill-medium.md findings 4/4 "a failure between them leaves a book that a rerun skips for good"
- Applied: reviews/s806a-fill-high.md #1 in `9ef65b810` (no fixer report file), checked by reviews/s806a-fill-medium.md.
- Applied: reviews/s806a-fill-medium.md #1 and #2 in `395b0438f` (no fixer report file; no further review pass).
- Skipped #2 (`reviews/s806a-fill-high.md`): "countsWith relaxes a book that has editions" - triage rule: only important findings go to a fixer.
- Skipped #3 (`reviews/s806a-fill-high.md`): "could pair that package with sounds from another build" - triage rule: only important findings go to a fixer.
- Skipped #4 (`reviews/s806a-fill-high.md`): "Today's own commit can stay in the candidate list" - triage rule: only important findings go to a fixer.
- Skipped #5 (`reviews/s806a-fill-high.md`): "A cursor on the last page repeats a page or hangs a hand run" - triage rule: only important findings go to a fixer.
- Skipped #6 (`reviews/s806a-fill-high.md`): "starts one wrangler process per edition file" - triage rule: only important findings go to a fixer.
- Skipped #7 (`reviews/s806a-fill-high.md`): "is a string compare on the list item" - triage rule: only important findings go to a fixer.
- Skipped #8 (`reviews/s806a-fill-high.md`): "rebuilds readers from the committed record only" - triage rule: only important findings go to a fixer.
- Skipped #3 (`reviews/s806a-fill-medium.md`): "This is what the brief asked for" - triage rule: only important findings go to a fixer.
- Skipped #4 (`reviews/s806a-fill-medium.md`): "Test gap only" - triage rule: only important findings go to a fixer.

Part D (PR #3071).

- review read: reviews/s806d-high.md findings 11/11 "A free preview kept on the phone no longer opens offline after an update"
- review read: reviews/s806d-medium.md findings 2/2 "A preview opened from the kept copy fetches no sound until it is closed"
- review read: reviews/s806d-device-medium.md findings 0/0 "The dark BoxView is added before the update words, so the words draw over it."
- Suite run: `reviews/s806d-tests.md` (head 780f65e14, before the review and device fixes): the four groups it lists were recorded from GitHub as success.
- Applied: reviews/s806d-high.md #1, #4, #7 and #11 in `f8b0bbcde` (no fixer report file was read), checked by reviews/s806d-medium.md (0 important).
- Device fix: the Windows dark layer in `75b539cfd`, checked by reviews/s806d-device-medium.md (0 important).
- Skipped #2 (`reviews/s806d-high.md`): "Buy is held still for a lapsed or unbought book" - triage rule: only important findings go to a fixer.
- Skipped #3 (`reviews/s806d-high.md`): "The Dino Plus button stays live on a book only a newer app reads" - owner question, under Waiting on the user.
- Skipped #5 (`reviews/s806d-high.md`): "A Store search result shows the cover with no update words" - triage rule: only important findings go to a fixer.
- Skipped #6 (`reviews/s806d-high.md`): "A card counts as shown when it is loaded" - triage rule: only important findings go to a fixer.
- Skipped #8 (`reviews/s806d-high.md`): "Only the first caller after an update drops what it planned from the old list" - triage rule: only important findings go to a fixer.
- Skipped #9 (`reviews/s806d-high.md`): "Restore purchases can end with no message" - triage rule: only important findings go to a fixer.
- Skipped #10 (`reviews/s806d-high.md`): "The tappable words are a" - triage rule: only important findings go to a fixer.
- Skipped #1 (`reviews/s806d-medium.md`): "A preview opened from the kept copy fetches no sound until it is closed" - triage rule: only important findings go to a fixer.
- Skipped #2 (`reviews/s806d-medium.md`): "A kept preview can open silent offline" - triage rule: only important findings go to a fixer.
