### Slice 669 — Dino: six book teaser videos for Instagram Reels and TikTok
**Product:** Dino

*In progress (claimed).*

**Touches:** `.claude/skills/ad-builder/make-video.mjs`, `.claude/skills/ad-builder/make-video.test.mjs` (new), `.claude/skills/ad-builder/SKILL.md`, `.claude/skills/ad-builder/channels.md`, `docs/marketing/campaigns.md`, `docs/marketing/packs/tt-parents-en-2612-*/` (new)

## Why

The owner wants to run short teasers on Instagram Reels and TikTok (2026-12-17: "I want to run some rails/teasors on
instagram and ticktok. I need the short videos and content"). The `ad-builder` skill (Slice 509) can already cut a
vertical video from a book's pages and its own narration, but only one exists (`docs/marketing/packs/tt-parents-en-2612`,
42.3 s), and its `post.md` lists flaws: the caption font is Arial, not the app's font, and the caption timing was never
checked against the speech.

## Decisions

Owner, 2026-12-17 (answers to four questions):

1. **The owner posts.** "I post myself. give me the video". The skill keeps its rule: it never posts (Slice 509
   Decision 6). The hand-over is the video file with its caption, hashtags and link.
2. **Six teasers of 20 to 30 seconds**, each from the opening pages of a different shipped book, ending on a
   cliff-hanger. Suggested rhythm: one every two days, the same video on both platforms (owner: "ok").
3. **English only** for this batch (owner: "ok").
4. **Fix the two flaws first:** captions timed to the speech, and the app's own font. No music file is added; the
   owner may pick the platform's own music when posting (owner: "agreed").

Decided by the planning session (not the owner's words):

5. **The end line never promises a paid book for free.** A free book's teaser ends "Read the rest free in Dino
   Reader"; a sold book's teaser ends "Hear the rest in Dino Reader" with "4 books free" under it. Which books are free
   is read from the store catalogue on `main` that day, never from memory.
6. **Books:** the free books first, then shipped sold books until there are six. A book still in `book-plan.md` is not
   shipped and is never used. Three Little Pigs may be one of the six (a new 20 to 30 second cut; the old 42 second
   pack stays as it is).
7. **Links.** A profile has one bio link, so the bio links are the two existing ones: Instagram
   `go.elinsoft.co.uk/dino/ig-parents-en-2612`, TikTok `go.elinsoft.co.uk/dino/tt-parents-en-2612`. Each new pack
   still gets its own slug (`tt-parents-en-2612-2` to `-7`) as the skill requires, for places where a link in the
   description can be tapped (YouTube Shorts, Facebook). Clicks then tell the platforms apart, not the six videos;
   the platforms' own view counts do that.
8. **No QR on the end card.** A viewer cannot scan their own screen; the end card shows the app name, the end line and
   "link in bio".
9. **Caption font:** `src/Dino/DinoReader.App/Resources/Fonts/Andika-Bold.ttf`, the app's reading font, read from the
   repo (no hard-coded Windows font path).

## Work

- [ ] 1. `make-video.mjs`: a teaser mode. Takes a target length (20 to 30 s) and picks the number of opening
  sentences that fits, cutting only at a sentence end. Captions use Andika Bold from the repo. Each caption is shown
  from the start to the end of its own narration clip, with the lengths read by `ffprobe`. The end card follows
  Decisions 5 and 8. The old call (`<book-stem> <pages> <packFolder>`) keeps working. Unit tests for the sentence
  pick, the caption times and the end-line choice in `make-video.test.mjs` (`node --test`).
- [ ] 2. One `web-research` lookup refreshes the UNVERIFIED TikTok and Reels rows of `channels.md` (length, caption
  length, hashtag count, file size), with the date.
- [ ] 3. Build the six packs `docs/marketing/packs/tt-parents-en-2612-2` to `-7`: `video.mp4` (1080 x 1920) and
  `post.md` with the caption, 3 to 5 hashtags, the bio link for each platform, the pack's own link, the book and pages
  used, and known flaws. Each caption follows the skill's angle rules (Dino tells stories; never "reads aloud").
- [ ] 4. Check every video: a `media-review` pass (pages change, captions inside the frame, end card), the length
  from `ffprobe` (20 to 30 s), and the caption timing: `ffmpeg silencedetect` on the sound track gives where each
  spoken line starts, and every caption start must be within 0.3 s of one. A video that fails is rebuilt, never
  handed over.
- [ ] 5. Six rows in `docs/marketing/campaigns.md` (append only, "not posted yet, pack ready"), `SKILL.md` step 6b
  updated (teaser mode, font, the timing check, no QR on a teaser end card), and a posting list for the owner in the
  pull request: six dates two days apart, the file path of each video, and its caption.

## Verification

- `node --test .claude/skills/ad-builder/make-video.test.mjs` passes.
- For each of the six files: `ffprobe` shows 1080 x 1920 and 20 to 30 s; the `silencedetect` check of item 4 passes;
  the `media-review` verdict is pass.
- `curl -s -o /dev/null -w "%{http_code}" https://go.elinsoft.co.uk/dino/test-check-en-2612` prints 302 (the link
  host answers; a real campaign link is never opened).
- One medium review of the script change (Slice 540 rule); the packs are content and get none.

## Out of scope

- Posting or scheduling on any platform, and creating accounts.
- Any language but English; music; videos that show the app's screens.
- Telling the six videos apart by link clicks (Decision 7).
