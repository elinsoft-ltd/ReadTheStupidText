# Analytics events

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `audio_pack_download` | detail (`queued`, `started`, `done`, `failed:<reason>`, `cancelled`, `not_fitting`), book, language, count (the pack version) | each download step of a store book's sound pack; `queued` when the download has to wait behind another; `not_fitting` when the pack came down whole but was made for another text than the phone's and was thrown away | did the app ever ask for the pack, and how did the download go | 267, 720 |
| `pack_wait` | detail (`installed`, `cancelled`, `left`, `gave_up`), book, language, count (whole seconds waited) | a read that waited for its sound pack stops waiting | how many reads waited, how each wait ended and how long it took | 720 |
| `purchase` | detail `<what>.<outcome>[.<offer>]`, outcomes now including `abandoned`; `seconds` on a settled outcome; `deviceCount` = store code on `failed` | A started buy settles, by the store's answer or by a later store read | How does every started purchase end, and why did the failed ones fail? | 721 |
| `intro_step` | detail `<step>:<tried or skipped>`; steps `language`, `story_languages`, `listen`, `voice`, `notifications` (`books` and `corner` are retired: only apps released before their removal send them) | a setup step is left | how far do people get in the setup, and which step do they skip | 362, 629, 701 |
| `story_languages_set` | language (the app language), detail `<how many>:<intro or settings>` | Continue on the setup's story languages step, and leaving the Settings page after a change (each added language also counts one `story_language_added`) | how many families read in more than one language | 173, 701 |
| `fallback` `store:acknowledge_failed` | `deviceCount` = Play's response code | Google Play refuses to acknowledge a paid purchase (Android) | Are paid purchases at risk of being refunded? | 721 |
