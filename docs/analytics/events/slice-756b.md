# Analytics events, Slice 756 part B

No new event name: `install_source` and the field `installCampaign` (both in `docs/analytics/events.md`, rows from Slice 756 part A) now also come from iPhone and iPad.

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `install_source` (iOS) | detail `apple-ads` (Apple's AdServices says the install came from an Apple ad) or `organic` (it did not), language `und`, no book; `unavailable` after three reads that failed | once per install, in the background, when the one-day AdServices token was read and our Worker's answer arrived; a failed read is tried again at the next launch, three times at most | how many iPhone installs come from an Apple ad | 756 |
| field `installCampaign` (iOS) | the same value, on every later count (Ninjalog only) | with every other count once it is known | do people from an Apple ad finish setup, finish a book, start a trial, buy | 756 |

What `docs/analytics/events.md` says about Android only (its two `install_source` and `installCampaign` rows) is to be read as "Android and iOS"; the file is being changed by another pull request, so its rows are updated after that merge.

The token and Apple's reply are never stored, logged or sent: only the word leaves the Worker's answer. Counts switched off send nothing, the token included.
