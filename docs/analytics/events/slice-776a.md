# Analytics events, Slice 776

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `store_search_opened` | detail `home` or `all_books` (which search field), language `und`, no book | the store's search page opens | do people find search, and from where | 776 |
| `store_search` | detail `found` or `nothing`, language `und`, no book, never the words | 500 ms after typing stops, once per new settled words (each pause with new words counts again); nothing typed, or an author's books open, counts nothing | do searches work | 776 |
| `store_search_tapped` | detail `author` (language `und`, no book) or `story` (its book, source and language) | an author or a story is tapped in the results | what a search leads to | 776 |
