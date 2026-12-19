---
name: reader-schema-bump
description: Raise ReaderSchema.Version for any change to how a Dino book is read - how a story splits into pieces, how a piece finds its sound clip, how the package or a manifest is parsed. Load before changing such a file, and when check-reader-schema.mjs fails a pull request.
---

# Bumping the Dino reader schema version

A book's text package and its sound packs download on their own. `ReaderSchema.Version`
(`src/Dino/DinoReader.Core/ReaderSchema.cs`) is the number that keeps them together: every book language says which
version made it (`Schema-version`) and which older versions still find every clip (`Compatibility-Schema-Versions`,
at most two back), and an app takes an update only when its own number is one of them. No fields means version 1
with an empty list. (Slice 641)

## When to bump

Any change that can alter which pieces a story splits into, the text of a piece, a piece's position, how a clip is
looked up, or how a package or manifest is read. The files are the `READER_SET` list in
`.github/scripts/check-reader-schema.mjs`; a new file on that path goes into the list in the same pull request.

A change that cannot alter reading (a comment, a rename) needs no bump: put this line in the message of every commit
that changes a file of the list. The line excuses only its own commit; an uncommitted change is never excused, and a
commit without the line is reworded before it is pushed, or the number goes up.

```
reader-schema-ok: <why reading cannot differ>
```

## Steps

1. Note the commit of the reader being left: the last commit on `origin/main` before your change
   (`git rev-parse origin/main`).
2. Raise `ReaderSchema.Version` by one.
3. Add `{ "version": <the old number>, "commit": "<that sha>" }` to `tools/dino/reader-schema/versions.json`.
4. Drop the rows older than two versions back.
5. Rebuild the compatibility lists of the store books, on the PC with the clips pulled
   (`node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/*/audio/**"`): run
   `dotnet run --project tools/dino/DinoReader.BookBuilder -c Release -- build-audio <stem> --lang <language>` for
   every book language with a sound pack, then `... -- check-schema` (it must end `check-schema passed.`).
6. Raise each changed book's version (`... -- stamp <stem>`; a changed sound pack gets its new version from
   `build-audio`), build the listening tracks of changed packs (`build-listen-all <stem>`), and commit `book.json`,
   `audio-cast.json` and the tracks (once `content/dino` is a pull of the private content store, `push` them with
   `node tools/dino/content/content.mjs push --dir content/dino`; the public pull request then holds the new `content.lock`).

An app on the new number refuses an update whose files have older or no fields, unless the old number is in their
compatibility list. So every store book must be rebuilt and published with the new fields; until then an updated
app keeps the copy it has.

To see what one older reader finds of one book:

```
dotnet run --project tools/dino/DinoReader.BookBuilder -c Release -- check-schema <stem> --lang fa --reader <tag or sha>
```

## What the guard prints

`node .github/scripts/check-reader-schema.mjs` (in `tests.yml` and the `reader-schema` job of `pr-gate.yml`):

- `The way books are read may have changed and ReaderSchema.Version is still N: <files>` - bump, or put the
  `reader-schema-ok:` line on every commit that changes those files.
- `ReaderSchema.Version went up to N but ... has no row {version: N-1, commit}` - step 3 is missing.
- `ReaderSchema.Version went down` - the number only goes up.
- `Reader schema: nothing to raise.` - passed.
