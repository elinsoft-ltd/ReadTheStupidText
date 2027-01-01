# Analytics events, Slice 776 part C

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `store_row_opened` | detail `free`, `on_offer` or `paperbacks`, language `und`, no book | "See all" is tapped on the Free books, On offer or Paperbacks row of the store home (it opens All books with that row's filter on) | which of the top rows do people use | 776 |
| `filter_applied` (new values) | detail `on_offer`, `paperback`, `author`, `age_1_5` or `age_6_9` (and the older values as before), language `und`, no book, never a writer's name | a filter is switched on in All books, the filter sheet or the panel, or opened by "See all" (never one switched off). The Author filter is one word, whichever writer is picked | are the new filters used, and which | 776 |
| `store_row_shown` | detail `free`, `on_offer` or `paperbacks`, language `und`, no book | a top row of the store home is drawn with no page over the home, once per row per store visit | how many people saw each top row: the base of `store_row_opened` | 776 |
| `author_pick_shown` | detail `sheet` or `panel` (which filter surface opened it), language `und`, no book | the filter's list of writers opens | do people look for a writer in the filters | 776 |
| `author_pick_left` | detail `button`, `back` or `closed` (the sheet or All books under it closed), language `und`, no book, never a writer's name or typed text | the list of writers is left without a pick | how often the list is opened and nothing is picked | 776 |
| `shop_language_pick` (a new `where`) | detail `author_pick:<outcome>`: as on the other shop pages | a story language is picked with the button in the writers list's header | is the button used there | 776 |

The Worker keeps accepting the age ranges that installed apps still send (`age_<min>_<max>`, ages 0 to 18), so `age_3_5`, `age_6_8` and `age_8_10` from an older app are still counted.
