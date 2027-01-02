# Analytics events, Slice 828

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `changes_message` | detail `end:version:covers:price`: end (`shown`, `ok`, `backup`, `left`), version (`free_books`, `other_books`, `plus`), covers (1 to 3), price shown or left out (`price`, `no_price`); about no book | `shown` when the one-time message for people who already have the app is on screen; `ok`, `backup` or `left` when it closes (`left`: closed without an answer, by back, a lock or the page being taken away) | how many people saw it, in which version, and how many went to make a backup | 828 |
