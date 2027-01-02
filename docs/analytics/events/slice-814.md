# Analytics events, Slice 814

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `cover_shown` | detail (`title` the title is said over the cover, `silent`), book, source, language | the first time in an opening of a book that its front cover is on screen; not sent for a demo read (a free preview or the intro's) | how many openings start on the cover, and with a title sound | 814 |
| `cover_left` | detail (`itself`, `next`, `swipe`, `closed`), book, source, language | once per opening, when the front cover first goes: the reading turned the page, Next, a swipe, or the book was closed on it; not sent for a demo read | do children wait for the title | 814 |
| `back_cover_shown` | detail (`itself`, `next`, `swipe`), book, source, language | each time the back cover comes on screen; not sent for a demo read | how many reach the back cover, and how | 814 |
| `ending_done` | detail (`whole`, `left`), book, source, language | the ending line stops, said to its end or left; nothing when it was never heard (its clip did not open); not sent for a demo read | is the ending heard to its end | 814 |
| `read_again` | book, source, language | "Read again" is pressed (the button, Play on a finished book, or the key); not sent for a demo read | how many books are read twice in a row | 814 |
