### Slice 711 — Dino: the store book job finishes, and keeps what it has done
**Product:** Dino

*In progress 2026-12-23: part A built, not merged, its run not done; part B not started.*

**Unparked 2026-12-23** (owner: "unpark 710 and 711"). It was parked the same day for the freeze on new work in the night run.

**Owner go (2026-12-23, about 17:03Z).** Asked "should I start 711 now and run its job, so the rebuilt sounds go live in the book store?", the owner answered "yes": build the slice now despite the freeze, merge it through the normal gate and run `dino-store.yml`. No Play, App Store or Microsoft Store write, no `release-dino.yml` rerun, not Slice 710.

**Untried:** none

**Touches:** `.github/workflows/dino-store.yml`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/CLAUDE.md`

**Waits for:** nothing.

**Migrations:** none

**Evidence (measured, read 2026-12-23).** `publish-store` in `dino-store.yml` has `timeout-minutes: 60`.

| Run | Fetch of clips | Audio packs built when cancelled (of 483) |
| --- | --- | --- |
| 51311100553 (scheduled, 10:36Z) | 25.6 min, 41269 files, 2.6 GB | 329 |
| 51345304143 (hand-started, 13:35Z; cancelled 14:35Z) | 30.6 min, the same files | 162 |

- All 483 packs count as behind: 23 books in 21 languages.
- **Nothing is uploaded before the job ends.** The upload is a later step than the pack build, so both runs saved nothing and every run starts from zero.
- The 03:54Z run took 7 minutes; it ran on `main` before Slice 695 merged.

**Cause (measured).** Slice 695 (PR #2398, merged 04:31Z; dino-content PR #17) raised `ReaderSchema.Version` from 1 to 2. A pack's recorded hash ends in the schema (`+2-1`, `AudioPacks.PackHash`), so every pack got the next version number, with the same clips (seen in `ali-baba/audio-cast.json`).

**What users get until it is published.** The live store (`/api/stories`, read 2026-12-23 about 14:30Z) lists 23 books and 483 packs, all for reader 1 with no compatibility list.
- App on reader 1 (1.149.10 and older): books and sound as before. It lacks only the new Farsi and Arabic speaker-line order.
- App on reader 2 (1.149.11, published 13:50Z): from the code, no book sound is offered for download (`StoreItem.AudioIn` returns nothing for a reader 1 pack), no preview sound, and a book with sound already on the device gets no update (`ReaderGate`). Sound already installed probably still plays. Not seen on a device.
- 1.149.11 went to Play internal and closed testing and was submitted to the Microsoft Store (13:52Z; certification state not read). It is not in TestFlight (Slice 710).
- The new packs list reader 1 as compatible, so publishing them does not break older apps.

**Options.**

| Option | For | Against |
| --- | --- | --- |
| Raise the limit to 240 minutes (part A, recommended first) | a few lines; one run finishes | a failure late in the run still loses everything |
| Publish book by book (part B, recommended) | every finished book is live and stays; a next run does only the rest | more work; see the trap below |
| Several jobs side by side | fastest | shared delist, listing and preview steps; each job needs its own fetch |
| Fetch only the books behind | shorter normal runs | no help now, all 23 are behind; part B does it per book |
| One run from the PC | today | not allowed: production changes only through the pipeline |

**Time needed (likely, not measured).** Fetch 26-31 min, checks about 5, building 483 packs 46-75 (5.7 to 9.4 s each in the two runs), uploading about 966 zips and tracks 30-40. About 2 to 2.5 hours; GitHub's hosted limit is 6.

**Trap for part B (from the code).** `pruneUnbuiltAudio` drops a language from a book's `meta.json` when the live pack is older than the record and its zip is not in the built folder. A book that is built but whose packs were not all built in this run would lose its sound in the store. So a book is built and uploaded only with all its packs.

**A. A longer limit**
**Touches, part A:** `.github/workflows/dino-store.yml`
**Waits for:** none
- [ ] **A1.** `timeout-minutes: 240`, then one run of `dino-store.yml` after the merge (the merge starts one by the workflow's path filter; hand-start it if it did not).
- [ ] **A2.** Read that run: `/api/stories` lists all 483 packs for reader 2. Write the run's real times here. Previews follow at most 6 books a run, so hand-start or wait for the daily run until none is behind.

*Part A, built 2026-12-23:* `publish-store` has `timeout-minutes: 240` (was 60), and the previews comment in `dino-store.yml` no longer says "the 60-minute limit". A1 and A2 stay open: the run happens after the merge. Checks: the test map run `scripts-node` passed, 812 test cases.

*From review:* no findings skipped. 0 important; the 2 small ones are not fixed and are to be fixed with part B (listed at the end of this file).
- review read: `D:/ReadTheStupidText-worktrees/reviews/s711a-medium.md` findings 2/2 "still gives the publish-store job a"

**B. Publish book by book**
**Touches, part B:** `.github/workflows/dino-store.yml`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/CLAUDE.md`
**Waits for:** A
- [ ] **B1.** For each book that is behind: fetch its clips, build all its packs, build that book (`build <stem> --live`), upload it, then the next. A book that fails is named at the end; the others stay live.
- [ ] **B2.** A book not built in this run is never written: test the trap above. Delisting and `--verify` still look at all books.
- [ ] **B3.** A run stops starting new books before the time limit and ends naming what is left, so no upload is cut off in the middle.

**Verification**
- Part A: the run ends `success` or fails only on a named book; `/api/stories` shows 23 books whose packs carry `Schema-version` 2.
- Part B: `node --test ".github/scripts/*.test.mjs"` passes; a hand-started run with nothing behind uploads nothing; on the next change that makes packs behind, the log shows each book uploaded before the next is built.

#### Not yet verified
- [session] Part A: the run of `dino-store.yml` after the merge finishes within 240 minutes, and `/api/stories` shows 23 books whose packs carry `Schema-version` 2 (A1, A2).

#### Small review findings (not fixed)
- .github/CLAUDE.md:173 still says the `publish-store` job has a "30-minute timeout" (reviews/s711a-medium.md #1)
- .github/scripts/publish-store-books.mjs:711 comment still says "inside its 60 minutes" (reviews/s711a-medium.md #2)
