# Slice 547 — Dino: spoken and YouTube copies of the new Dino name (fa, ar)
**Product:** Dino

*Plan-cleanup 2026-12-09: verdict close. Items 2 and 3 done (2026-12-08 live read). Item 1 is Slice 439 C3's upload (fa.m4a and ar.m4a still 404 on 2026-12-09, `curl -I`; 439 still planned; the upload allow line exists, nothing waits on the owner); it is outside this slice, so it became a Watch line and 439 owns the render. No new slice needed.*

*Planned 2026-12-08 from Slice 537's session report (PR #1714, merged): 537 respelled Dino's name to داینو (fa), داينو (ar), ダイノ (ja) in strings and listing text. Two copies of the old name live outside the repo's text and were left out.*

**Touches:** `tools/dino/sonos-subscribe/subscribe_clips.py` (run, not edited), `tools/dino/promo/youtube/lib/youtube.mjs`, `tools/dino/promo/youtube/lib/strings.mjs`, `tools/dino/promo/youtube/upload.mjs`, `tools/dino/promo/youtube/channel.mjs`

**Depends on:** Slice 439 (its C3 upload of the Sonos subscribe clips to R2 is the upload route; its auto-mode allow line "Dino Sonos clips upload" exists since 2026-12-05, so nothing waits on the owner).

*Watch:* Slice 439's C3 upload. When 439's clips are live (`curl -I https://dinoreader.app/sonos/subscribe/fa.m4a` answers 200), item 1 re-renders and re-uploads fa and ar. If 439 has not uploaded yet, item 1 folds into 439's own run (render after 537's text is on main, which it is) and only needs the read-back.

## Why

The owner says the name "Dai-no" (داینو). The spoken Sonos subscribe clips for fa and ar were rendered from the old text and are kept in R2 as audio, so they still say دینو / دينو. Already published YouTube playlists (and any video titles and descriptions) for fa, ar and ja keep the old spelling too.

## Work

1. [x] (2026-12-09 plan-cleanup: moved out, not this slice's wait. Slice 439 C3 renders all 15 subscribe clips, fa and ar included, from `worker/sonos-labels.ts`, which already holds the new name on main, so 439's run produces the new-name clips; 547 keeps only a read-back as a *Watch* line in the plan. Old note follows.) (2026-12-08: still waiting on Slice 439 C3: `https://dinoreader.app/sonos/subscribe/fa.m4a` answers 404, no clip is uploaded at all, and the upload needs the owner's allow line; the next night retries once 439 has uploaded) Sonos clips: re-render `subscribe-fa` and `subscribe-ar` from the current `worker/sonos-labels.ts` text with the repo's own voice packs (`python tools/dino/sonos-subscribe/subscribe_clips.py render --lang fa`, then `--lang ar`), listen to a 3-sample check of each, and upload with the same script's `upload --lang <code>` step (key `dinoreader/sonos/subscribe-<lang>.m4a`). Read back: the live URL answers 200 and the file's size/hash differs from the old clip. Not an owner step; if the upload waits on Slice 439, follow its *Watch*.
2. [x] YouTube (checked 2026-12-08, live `playlists.list mine=true` and `videos.list`, read-only, nothing written: the channel has 10 playlists (no, zh-CN, sv, ru, pt, ja, es, fr, de, en) and 12 videos; **no fa or ar playlist or video exists**, and no playlist or video (title, description, tags) holds دینو, دينو, ディノ, داینو, داينو or ダイノ; the ja playlist `PLDVk0VTfM3WA` is "日本語のDino Readerおはなし" with Latin "Dino". Nothing to rename; `lib/strings.mjs` already carries the new داینو text for a later fa or ar upload). Original text: list the channel's playlists with `playlists.list` (`mine=true`), and for each fa, ar and ja playlist (and any video title or description) that still holds دینو / دينو / ディノ, update the title with `playlists.update` (and `videos.update` for videos) through `tools/dino/promo/youtube/lib/youtube.mjs`, using the new text from `lib/strings.mjs`. Quota: 50 units per update. Read back each new title with a second `list` call and write the ids and titles into this file. Not an owner step.
3. [x] (not needed 2026-12-08: item 2 found nothing to rename, and `ensurePlaylist` already updates an existing playlist found by title) If the existing tooling cannot rename an existing playlist by id (today `ensurePlaylist` finds by title), add that one small function with a test (`youtube.test.mjs`), run `npm test` there.

## Not yet verified

Nothing yet.
