# Analytics events, Slice 806 part D

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `needs_app_update_shown` | detail the place (`store_card`, `book_page`, `shelf`), book, language (the language the book would open in) | a book is said to need a newer app. `store_card`: once per book and shop visit for a Store card with the words (a card counts once it is loaded, also one off screen, so this reads higher than what was seen); `book_page`: once per opening of the book page and language it would open in, never on a redraw; `shelf`: beside `book_closed` `newer_app.shown`, when the shelf first draws the book closed for that reason | how often is a book met that needs a newer app, where and for which book | 806 |
| `needs_app_update_tapped` | detail the place (`book_page`, `shelf`), book, language (the language the book would open in) | the words on the book page are tapped, or a dark shelf cover of such a book is tapped (or its Read now); counted before the grown-ups' gate | how often do people go on to update | 806 |
