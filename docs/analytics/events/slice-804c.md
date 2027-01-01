# Analytics events, Slice 804 part C

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `fallback` `premade_audio:preview_no_sound_unlisted` | book, language | a free preview opens in, or switches to, a language with no preview sound this app can read in the store list; once per preview open and language, and not while a language switch is still fetching its sound or when the sound is on the phone | how often is a preview silent because no sound is listed, for which book and language | 804 |
| `fallback` `premade_audio:preview_no_sound_failed` | book, language | the preview sound is listed for the language but is not on the phone because its download failed; once per preview open and language, and not while a language switch is still fetching its sound | how often is a preview silent because its sound did not download, for which book and language | 804 |
