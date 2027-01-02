---
name: reader-schema-bump
description: Raise ReaderSchema.Version for any change to how a Dino book is read - how a story splits into pieces, how a piece finds its sound clip, how the package or a manifest is parsed. Load before changing such a file, and when check-reader-schema.mjs fails a pull request.
---

# Bumping the Dino reader schema version

A book's text package and its sound packs download on their own. `ReaderSchema.Version`
(`src/Dino/DinoReader.Core/ReaderSchema.cs`) is the number that keeps them together: every book language says which
version made it (`Schema-version`) and which older versions still find every clip (`Compatibility-Schema-Versions`,
every proven older number from 1, at most the newest 10; Slice 806), and an app takes an update only when its own number is one of them. No fields means version 1
with an empty list. (Slice 641)

## When to bump

Any change that can alter which pieces a story splits into, the text of a piece, a piece's position, how a clip is
looked up, or how a package or manifest is read. The files are the `READER_SET` list in
`.github/scripts/check-reader-schema.mjs`; a new file on that path goes into the list in the same pull request.

A change that cannot alter reading (a comment, a rename) needs no bump: put this line in the message of every commit
that changes a file of the list. The line excuses only its own commit; an uncommitted change is never excused, and a
commit without the line is reworded before it is pushed, or the number goes up. Only a saved `wip:` or `wip(...):` commit is
excused by a later commit's line, when that commit changes the same file or its line names the file (`git commit --allow-empty` will do).

```
reader-schema-ok: <why reading cannot differ>
```

## Steps

1. Note the commit of the reader being left: the last commit on `origin/main` before your change
   (`git rev-parse origin/main`).
2. Raise `ReaderSchema.Version` by one.
3. Add `{ "version": <the old number>, "commit": "<that sha>" }` to `tools/dino/reader-schema/versions.json`.
4. Keep every older row (never drop one to save time): the publisher lists a reader that finds every story sentence (only the spoken title and
   ending lines may be missed), however old, so apps still allowed by `app-config` keep getting sound. (Slice 801)
   `.github/scripts/check-hidden-packs.mjs` enforces it: `dino-store.yml` (before any upload) and a pull request that changes books
   or the reader schema (`tools-selftests.yml`, job `hidden-packs`) fail when a sound language would not be listed for a reader the
   live `app-config` minimum still allows. A language that must stay hidden on purpose goes into
   `tools/dino/reader-schema/hidden-packs.json` with its reason. (Slice 801 part C)
   The builder tests every row, version 1 included. `node .github/scripts/check-hidden-packs.mjs --print-allowed` (read-only) prints the
   older numbers the live minimums still allow, e.g. `1,2,3`: each of them must have its row. (Slice 806 A2)
   **Editions (Slice 806 A6).** Every publish writes an `edition-<UTC time>.json` beside `meta.json`; the Worker gives each app the
   newest edition its number reads that loses no language, so a raised number no longer hides a language from an older app that an
   earlier edition had for it. Books published before editions get theirs from `node .github/scripts/fill-editions.mjs` (read-only without
   `--apply`; the live write is the owner's go, never a workflow): today's edition from the live list and, with `--content-repo <dir>` and
   `--held-file <json>` or `--held-from-bucket`, an older edition rebuilt from the committed pack records in the content repo's history and
   the files the bucket still holds (every file of an older state must be held, its preview too for a paid book). Its report names every
   book, language and number that no edition reads, and why. `check-hidden-packs` then counts a language for a book that HAS an edition
   only when the number reads it in its own edition; a book with no edition, or whose bucket or edition file cannot be read, is checked as
   strictly as in step 4. It reads the bucket only when `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID` are in its environment (or
   `--held-file` is given): `dino-store.yml` blanks them on that step on purpose, so the relaxed rule is off there until a step gives it
   a saved listing.
5. Update the listing fields of the store books, on the PC in the worktree's own copy of the books
   (`node tools/dino/content/content.mjs pull --own --dir content/dino`; the plain pull links to read-only books).
   **A pack's version follows its sound only (Slice 800):** a raised number changes a pack's listed reader fields, never its
   version, zip or listening track.
   - Languages whose clips did **not** change (every language, when only the number went up): run
     `dotnet run --project tools/dino/DinoReader.BookBuilder -c Release -- reader-fields` (all books, or `reader-fields <stem>...`). It
     writes the two fields into each pack record and `book.json` from the manifests alone: no clip is fetched and no zip or track is built,
     and no new pack version is expected for them. It refuses, and names, a language whose manifest lacks a clip for a sentence or
     spoken line of today's code, or whose sound no longer matches its record.
   - Languages whose clips **did** change (a re-recorded line): `... -- build-audio <stem> --lang <language>`; the pack gets its next
     version. Never `build-audio` or `--force` over the whole library for a raised number.
   Then `... -- check-schema` (it must end `check-schema passed.`). (Slice 795: docs/plan/slices/795-dino-ru-uk-story-of-line.md)
6. Raise each changed book's version (`... -- stamp <stem>`), build the listening tracks of the languages whose clips changed and
   only those (`build-listen-all <stem>`; it skips a language whose track still matches its pack record
   (`ListenTrackFiles.IsUpToDate`), so no `--force` is needed or wanted), and push `book.json`, `audio-cast.json` and the new tracks with
   `node tools/dino/content/content.mjs push --dir content/dino` (the books are in the private content store; the public pull request
   then holds the new `content.lock`).

An app on the new number refuses an update whose files have older or no fields, unless the old number is in their
compatibility list. The store listing (each book's `meta.json`) carries those fields: after the merge, `dino-store.yml`'s
`--refresh-readers` step lists the new number for every unchanged pack that is live (`meta.json` alone, no zip, no track), and only the
packs whose clips changed are built and uploaded. Until a changed language's new zip is up, its old listing stays, so an updated app
keeps the copy it has. A later full run leaves the refreshed listing as it is.

**A release that raises the number waits for the sound packs (Slice 718).** `release-dino.yml`'s `schema-packs-gate` job
(`.github/scripts/check-schema-packs.mjs`) reads the live `https://dinoreader.sirous.uk/api/stories` and fails unless every pack
under every story's `audio` is published for the new number (its `Schema-version`, or the number in its
`Compatibility-Schema-Versions`; no fields mean 1). Play, TestFlight and the Store jobs need it, so no tester gets a build whose
app finds no book sound (Dino 1.149.11 did, for about 6 hours). Since Slice 800 B2 it asks the live list again once a minute for up to
30 minutes (job limit 40 minutes) before it fails, so the few minutes of `--refresh-readers` never fail a release; it still fails while a
pack whose sound changed is not up, and names those packs. It reads `?schema=latest`, the newest books: an older edition kept for an older
number never satisfies it, and never has to (Slice 806 A6). If it failed anyway, publish the books (`dino-store.yml`), then rerun the
failed jobs of the same run.

**After raising the number, run one flow with a made-up pack (Slice 723):** `reading-sound-getting` on an emulator or phone, dev app only.
The made-up sound packs take the app's reader from `FixturePackSchema` (`src/Dino/DinoReader.App/Testing/`), so a raise needs no edit there; if the flow
cannot find a sound, a pack was made without it. Flows say `schema=newer` and `compatible=current`, never a number.

To see what one older reader finds of one book:

```
dotnet run --project tools/dino/DinoReader.BookBuilder -c Release -- check-schema <stem> --lang fa --reader <tag or sha>
```

## What the guard prints

`node .github/scripts/check-reader-schema.mjs` (in `tests.yml` and the `reader-schema` job of `pr-gate.yml`):

- `The way books are read may have changed and ReaderSchema.Version is still N: <files>` - bump, or put the
  `reader-schema-ok:` line on every commit that changes those files (a saved wip commit: on a later commit that changes or names the file).
- `ReaderSchema.Version went up to N but ... has no row {version: N-1, commit}` - step 3 is missing.
- `ReaderSchema.Version went down` - the number only goes up.
- `Reader schema: nothing to raise.` - passed.
