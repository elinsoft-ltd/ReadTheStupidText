# Analytics events, Slice 776 part B

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `author_opened` | detail `search` (an author result), `book_page` (the writer's name on a book page) or `more_by` ("See all" of "More by …"), language `und`, no book, never the author's name | an author's page opens (also when another writer's page opens on top, from a book of two writers) | are author pages used, and from where | 776 |
| `author_sorted` | detail `popular`, `newest` or `a_z`, language `und`, no book, never the author's name | another sort is tapped on an author's page; opening the page counts no sort, and tapping the sort already chosen counts nothing | which sort people want | 776 |
| `shop_language_pick` (a new `where`) | detail `author:<outcome>`: the story-language button in the author page's header | a grown-up picks there, as on the search page | is the language switched while looking at a writer | 776 |
