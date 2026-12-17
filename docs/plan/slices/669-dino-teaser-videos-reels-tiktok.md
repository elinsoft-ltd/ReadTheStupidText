### Slice 669 — Dino: six book teaser videos for Instagram Reels and TikTok
**Product:** Dino

*Built 2026-12-17 (PR #2163).*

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

- [x] 1. `make-video.mjs`: a teaser mode. Takes a target length (20 to 30 s) and picks the number of opening
  sentences that fits, cutting only at a sentence end. Captions use Andika Bold from the repo. Each caption is shown
  from the start to the end of its own narration clip, with the lengths read by `ffprobe`. The end card follows
  Decisions 5 and 8. The old call (`<book-stem> <pages> <packFolder>`) keeps working. Unit tests for the sentence
  pick, the caption times and the end-line choice in `make-video.test.mjs` (`node --test`).
- [x] 2. One `web-research` lookup refreshes the UNVERIFIED TikTok and Reels rows of `channels.md` (length, caption
  length, hashtag count, file size), with the date.
- [x] 3. Build the six packs `docs/marketing/packs/tt-parents-en-2612-2` to `-7`: `video.mp4` (1080 x 1920) and
  `post.md` with the caption, 3 to 5 hashtags, the bio link for each platform, the pack's own link, the book and pages
  used, and known flaws. Each caption follows the skill's angle rules (Dino tells stories; never "reads aloud").
- [x] 4. Check every video: a `media-review` pass (pages change, captions inside the frame, end card), the length
  from `ffprobe` (20 to 30 s), and the caption timing: `ffmpeg silencedetect` on the sound track gives where each
  spoken line starts, and every caption start must be within 0.3 s of one. A video that fails is rebuilt, never
  handed over.
- [x] 5. Six rows in `docs/marketing/campaigns.md` (append only, "not posted yet, pack ready"), `SKILL.md` step 6b
  updated (teaser mode, font, the timing check, no QR on a teaser end card), and a posting list for the owner in the
  pull request: six dates two days apart, the file path of each video, and its caption.

## Built (2026-12-17, implement-slice)

Item 4: length (`ffprobe`) and caption timing (`silencedetect`) done for all six and recorded in each `post.md`. The `media-review` pass (2026-12-17) passed all six on pages changing, captions in frame and in Andika, text order, end card, no QR and length; it did not listen to the sound. Its two soft points, not fixed: in packs -4 to -7 one page carries about 20 s with only the zoom and captions moving, and pack -3's picture is a small inset with an empty gap above the caption.

Review (medium, `s669-medium.md`): two important findings, both fixed (a teaser at the book's last page no longer asks ffmpeg for a missing picture; the caption check now matches each caption to its own clip's speech start and fails on an ffmpeg error). Check pass on the fixes (`s669-check.md`): clean. The corrected check passes all six without a rebuild; the offset of about 0.049 s is each narration clip's own lead-in silence (measured on the m4a files), and the check does fail on a wrong timeline (pack -3's video against pack -2's timeline: 1 of 5, exit 1). `make-video.test.mjs`: 16 of 16 pass.

What the caption check does not prove: it compares the sound with the same planned times that drive the caption windows, so an error that moves both together is not seen, and the first caption is never measured (it always matches time 0).

Not confirmed (in `channels.md`, UNVERIFIED with the date): caption length limits for TikTok and Instagram, TikTok's hashtag cap and file size limit, Instagram's file size limit and its 30 fps minimum. Free or sold was read from each book's `book.json` in the repo, not from the live store.

Design choices made while building: a teaser holds the next page's picture unspoken for 2 s before the end card (a cliff-hanger beat; without it four of the six would show one picture for 20+ s because the narration is slow), it is built at 30 fps (Instagram spec snippet names 30 fps as the minimum, UNVERIFIED), captions are 48 px Andika Bold, at most 4 lines.

## Posting list

Owner posts; the same file on TikTok and Instagram Reels; bio links in each `post.md`. Files in the primary checkout form (they exist there once the PR merges).

| Date | Book (sale) | File | Caption |
| --- | --- | --- | --- |
| 2026-12-18 | The Three Little Pigs (free) | `D:\ReadTheStupidText\docs\marketing\packs\tt-parents-en-2612-2\video.mp4` | Pip is in a big hurry to build his house... Dino tells classic stories to children aged 1 to 9! Read the rest free. Link in bio. #BedtimeStories #KidsBooks #ReadingWithKids #ThreeLittlePigs |
| 2026-12-20 | The Gingerbread Man (free) | `D:\ReadTheStupidText\docs\marketing\packs\tt-parents-en-2612-3\video.mp4` | Granny made a little gingerbread man... and then he jumped up! Dino tells classic stories to children aged 1 to 9. Read the rest free. Link in bio. #BedtimeStories #KidsBooks #ReadingWithKids #GingerbreadMan |
| 2026-12-22 | The Lion and the Mouse (free) | `D:\ReadTheStupidText\docs\marketing\packs\tt-parents-en-2612-4\video.mp4` | Uh-oh, a teeny-tiny Mouse is tiptoeing past a sleeping Lion... Dino tells classic stories to children aged 1 to 9! Read the rest free. Link in bio. #BedtimeStories #KidsBooks #ReadingWithKids #AesopFables |
| 2026-12-24 | X Marks the Treasure! (free) | `D:\ReadTheStupidText\docs\marketing\packs\tt-parents-en-2612-5\video.mp4` | Seagull spots Captain Kathryn running with a mysterious paper! Dino tells stories to children aged 1 to 9. Read the rest free. Link in bio. #KidsBooks #ReadingWithKids #PirateStories #BedtimeStories |
| 2026-12-26 | Goldilocks and the Three Bears (sold) | `D:\ReadTheStupidText\docs\marketing\packs\tt-parents-en-2612-6\video.mp4` | Three bears go for a walk while their porridge cools... Dino tells classic stories to children aged 1 to 9! 4 books free. Link in bio. #BedtimeStories #KidsBooks #ReadingWithKids #Goldilocks |
| 2026-12-28 | Jack and the Beanstalk (sold) | `D:\ReadTheStupidText\docs\marketing\packs\tt-parents-en-2612-7\video.mp4` | Jack has one last coin. What will he find at the market? Dino tells classic stories to children aged 1 to 9! 4 books free. Link in bio. #BedtimeStories #KidsBooks #ReadingWithKids #JackAndTheBeanstalk |

## Verification

- `node --test .claude/skills/ad-builder/make-video.test.mjs` passes.
- For each of the six files: `ffprobe` shows 1080 x 1920 and 20 to 30 s; the `silencedetect` check of item 4 passes;
  the `media-review` verdict is pass.
- `curl -s -o /dev/null -w "%{http_code}" https://go.elinsoft.co.uk/dino/test-check-en-2612` prints 302 (the link
  host answers; a real campaign link is never opened).
- One medium review of the script change (Slice 540 rule); the packs are content and get none.

## Review leftovers (small, not fixed)

- `.claude/skills/ad-builder/make-video.mjs:88` a teaser probes every clip of the whole book (an unfetched LFS clip on a later page makes ffprobe throw although the teaser never uses it); probe sentence by sentence, stop past the target, cache.
- `.claude/skills/ad-builder/make-video.mjs:181` `-r 30` only duplicates frames: pictures are made at 25 fps (zoompan fps=25, end card r=25), so the file is labelled 30 fps without 30 distinct frames a second.
- `.claude/skills/ad-builder/make-video.mjs:211` a missing `--target` or `--sale` flag reads `rest[0]` (the pack folder) as its value; check `indexOf(name) !== -1` and name the missing flag.
- From the check pass: `make-video.mjs:109` the first caption always matches the synthetic speech start 0, so it is never measured; `:257` an unmatched caption prints as "max offset 99.000 s"; `:20` the 0.3 s tolerance against a measured 0.05 s only catches gross drift; `:62` `pickSentenceCount` always budgets the 2 s tail although `timelineOf` drops it when the next picture is missing (the pick can end under 20 s and the build then fails with a clear message); `:231` `--check-only` on the pages form is read as the language.

## Out of scope

- Posting or scheduling on any platform, and creating accounts.
- Any language but English; music; videos that show the app's screens.
- Telling the six videos apart by link clicks (Decision 7).
