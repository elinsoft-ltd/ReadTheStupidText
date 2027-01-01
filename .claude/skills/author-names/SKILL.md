---
name: author-names
description: Show, add or change an original writer's name in every Dino Reader language, in the live database. Use when the owner says "add the writer's names", "change the Farsi name of <writer>", "show the author names", or when the publish job says a book's writer has no names. Slice 776 part A.
---

# Author names

A writer's name in each of the 22 app languages lives only in the table `author_names` (`worker/schema/books.sql`); never write the names into a file of the repo. The Worker's list carries them as `authorNames` (writer to language to name) and the app searches them. This skill's script is the only writer, and it writes only that table.

Run from the repo root:

```
node tools/dino/authors/author-names.mjs show
node tools/dino/authors/author-names.mjs add "<writer>" --file <names.json>
node tools/dino/authors/author-names.mjs change "<writer>" --stdin
```

- Always quote the writer's name.
- The names are JSON, `{"en": "...", "fa": "...", ...}`. `add` needs all 22 languages and a writer with no names yet; `change` takes any of them and replaces those rows.
- The writer must be one the live list knows (a book of theirs is live, or they are in its `writerNames`). The list's own spelling is used; an unknown writer is refused, so a spelling difference never makes a second writer. "Traditional" is not a writer.
- A new writer's first book is not live yet, so the publish job asks for the names first: `add "<writer>" --new-writer --file <names.json>` creates the writer's row and the names. Check the spelling against the book's metadata, and use the flag for that case only.
- Well-known writers use the name printed on books in that language. The owner checks the Farsi names.
- `--dry-run` prints each change and writes nothing. After a write the live list is read until it shows the names (exit 2: written, not shown yet; run `show` later).
- The database is reached with the repo's wrangler and the owner's login (`d1 execute dino-stats --remote`). Never run it from a cloud session or a test: the tests use fakes.
- The publish job fails a book whose writer has no names, naming the writer and the missing languages.
