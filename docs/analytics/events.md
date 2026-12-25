# Analytics events

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `audio_pack_download` | detail (`queued`, `started`, `done`, `failed:<reason>`, `cancelled`, `not_fitting`), book, language, count (the pack version) | each download step of a store book's sound pack; `queued` when the download has to wait behind another; `not_fitting` when the pack came down whole but was made for another text than the phone's and was thrown away | did the app ever ask for the pack, and how did the download go | 267, 720 |
| `pack_wait` | detail (`installed`, `cancelled`, `left`, `gave_up`), book, language, count (whole seconds waited) | a read that waited for its sound pack stops waiting | how many reads waited, how each wait ended and how long it took | 720 |
| `purchase` | detail `<what>.<outcome>[.<offer>]`, outcomes now including `abandoned`; `seconds` on a settled outcome; `deviceCount` = store code on `failed` | A started buy settles, by the store's answer or by a later store read | How does every started purchase end, and why did the failed ones fail? | 721 |
| `fallback` `store:acknowledge_failed` | `deviceCount` = Play's response code | Google Play refuses to acknowledge a paid purchase (Android) | Are paid purchases at risk of being refunded? | 721 |
| `screen` `rate_popup` | detail `rate_popup:shown` | the rate popup opens | How often is the popup shown? | 724 |
| `tap` `rate_popup` | detail `rate_popup:rate`, `rate_popup:not_now`, `rate_popup:never` | a choice on the rate popup; a tap outside, Android Back and Esc count as `not_now` (also a Back or Esc the popup ignores) | What do people choose? | 724 |
