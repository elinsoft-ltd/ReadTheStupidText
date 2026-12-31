---
name: paperback-links
description: Add, change, remove or show the Amazon paperback link of a Dino Reader book, per language, in the live database. Use when the owner says "add the paperback of <book>", "change the paperback link", "remove the paperback", "show the paperbacks", or gives an Amazon link for a book. Slice 775 part E.
---

# Paperback links

The links live only in the table `paperbacks` (`worker/schema/books.sql`); the Worker's list carries them as `paperbacks` (language to link) and the book page shows "Buy the paperback" from them. This skill's script is the only writer, and it writes only that table.

Run from the repo root:

```
node tools/dino/paperbacks/paperbacks.mjs add <book name or id> <language> <amazon link>
node tools/dino/paperbacks/paperbacks.mjs change <book name or id> <language> <amazon link>
node tools/dino/paperbacks/paperbacks.mjs remove <book name or id> <language>
node tools/dino/paperbacks/paperbacks.mjs show
```

- The book is found in the live list (`/api/stories`) by id or exact title. The language must be one of the book's.
- The link must be an https Amazon product page. It is shortened to `https://<amazon shop>/dp/<product number>`; tracking parts are dropped. No partner code is added, ever.
- The page is fetched. Amazon says "no such page": nothing is written. A robot check or an unclear answer is reported as **"could not confirm the page"** (never as dead or good) and nothing is written; open the page in a browser, then repeat with `--unchecked`.
- The change is printed, the one row is written, and the live list is read until the change shows (the list is kept for a few minutes: exit 2 says "written, not shown yet"; run `show` later).
- `--dry-run` prints the change and writes nothing. `show` prints every link of the live list (book id, title, language, link), for a copy.
- The database is reached with the repo's own installed wrangler (`d1 execute dino-stats --remote`; run `npm ci` at the repo root first when `node_modules` is missing) and the owner's wrangler login (needs d1 write). No secret is read or printed. Never run it against the database from a cloud session or a test: the tests use fakes.
- The product number of each book's Amazon page is read from the page; the owner's four known ASINs are in Slice 775 item E7.
