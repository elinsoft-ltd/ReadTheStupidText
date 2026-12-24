# Analytics events

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `audio_pack_download` | detail (`queued`, `started`, `done`, `failed:<reason>`, `cancelled`, `not_fitting`), book, language, count (the pack version) | each download step of a store book's sound pack; `queued` when the download has to wait behind another; `not_fitting` when the pack came down whole but was made for another text than the phone's and was thrown away | did the app ever ask for the pack, and how did the download go | 267, 720 |
| `pack_wait` | detail (`installed`, `cancelled`, `left`, `gave_up`), book, language, count (whole seconds waited) | a read that waited for its sound pack stops waiting | how many reads waited, how each wait ended and how long it took | 720 |
