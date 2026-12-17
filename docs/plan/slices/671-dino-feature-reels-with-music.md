### Slice 671 — Dino: fast feature reels with music for Instagram and TikTok (one per feature, one combined)
**Product:** Dino

*Planned 2026-12-17. Not started: waits for the owner's "build it" and the answers under Open points.*

**Touches:** `tools/dino/promo/reels/` (new), `tools/dino/promo/linkedin/README.md`, `.claude/skills/ad-builder/SKILL.md`, `.claude/skills/ad-builder/channels.md`, `docs/marketing/campaigns.md`, `docs/marketing/packs/reel-parents-en-2612*/` (new), `.maestro/dino/reel-*.yaml` (new), `tools/emulator/screenshot-frames.json`

## Why

The owner rejected the six book teasers of Slice 669 on 2026-12-17. Their words:

- "the font at the end is aweful! and it does not have the dino's icon!"
- "the bottom 30% of the pages are for the text. why the fuck did you put extra space for that?"
- "why the page is slowly zooming in? it makes people dizzy."
- "I am looking for something more shiny. this is very boaring. like the ones we made for linkedin, but without the building part."
- "1 video per feature, and 1 video combining the good one! with shiny and action transition between pages and with high beat music! 'dam dam dararam dam dam dararam' kinda music. It should focus on the feature with proper screenshots!"

What Slice 669 did wrong (read from `.claude/skills/ad-builder/make-video.mjs` line 182): it shrank each page to 1080 x 1440, added a cream band under it for a caption, and ran a slow zoom on the picture. A book page already keeps its own bottom 30% free for the words (`create-dino-story/SKILL.md`, Slice 122), so the band was extra empty space.

The six Slice 669 videos stay in the repo, unposted (see Open points, 4).

## Decisions

Owner, 2026-12-17 (their storyboard, kept word for word where quoted):

1. One video per feature and one combined video. Fast, "shiny and action" transitions between scenes. High-beat music.
2. Style: like the LinkedIn films (`tools/dino/promo/linkedin/`, made with HyperFrames), without the "how it was built" part.
3. Real app screens ("proper screenshots"), focused on the feature.
4. A book page is shown whole, with the words in the page's own bottom 30%. No extra band. No slow zoom.
5. The end card has Dino's icon, a good font, the store icons, "Link in the description" and a QR code.
6. The combined video's scenes, in order:
   1. Caption "Why watching cartoon when you can listen to stories?!" (2 s).
   2. The book shelf, scrolling down through all the books (2-4 s).
   3. Caption "Traditional stories tailored for young kids!", then the wolf in the tub (Three Little Pigs) with the caption "No one gets harmed!" on it.
   4. Caption "Switch between +20 languages" (number: Open points, 1). Under it the flag of every language the app supports, each with its two-letter code in or beside it, whichever looks better (the owner may change it). The Persian flag has no emblem. Then the Lion and the Mouse page where Lion says "I'm the king of all the animals", in the picture-and-text view; the language switches to German and the page is read. Keep only the reading: at most 5 s for this scene.
   5. Caption for learners (wording: Open points, 2), then Jack and the Beanstalk in text-only view where Giant says "Fee, fi, fo, fum!", the line highlighted as it is read (2 s).
   6. Caption "Play lists for bed time and long journeys", then the playlist page with 3 books in a playlist; one more is added.
   7. Caption "Need background music? Select from the list, or use your own", then the music list; one track is reordered and another deselected.
   8. End card: "Dino: kids books & stories! Available on Android, iOS and Windows" with each store's icon, "Link in the description", and a QR code.

Decided by this session (not the owner's words):

7. Six feature videos, 8-15 s each, each one scene of the combined video made a little longer, with the same end card: shelf ("listen to stories"), gentle stories, languages, read-along highlight, playlists, background music. The combined video is 25-35 s.
8. Tool: HyperFrames, in `tools/dino/promo/reels/`, same folder layout as the LinkedIn films. `make-video.mjs` is not used for these and is not changed.
9. Fonts: Fredoka for captions and the end card, Andika Bold only where the app itself shows it (both already in `tools/dino/promo/linkedin/b-bedtime/assets/fonts/` with their licences).
10. App screens are recorded from the Debug app on the emulator in English, with scripted flows, alone on the machine (`tools/CLAUDE.md`, recording rule). Book voices are the app's own clips.
11. Music is one upbeat royalty-free track whose licence allows commercial use and needs no credit, found with the HyperFrames `media-use` skill, mixed into the file; its licence text is saved beside it. Scene cuts land on the beat. The owner can still replace it with platform music when posting.
12. The QR code and "Link in the description" use one new tracked link, `go.elinsoft.co.uk/dino/reel-parents-en-2612`. The bio links of Slice 669 stay as they are.
13. English only. The owner posts; nothing is uploaded by Claude.

## Open points (owner)

1. **Language count.** The books are in 15 languages (English and 14 translations, read from `content/dino/*/translations/`). "+20 languages" would be untrue. Suggested: "Switch between 15 languages".
2. **Learner caption** (the owner wrote "dont know what to say"). Suggested: "Learning a new language? Follow every line as it is read."
3. **Music.** Suggested: Decision 11 (a free-licence track baked in). Alternative: no music in the file and the owner adds a trending sound in the app.
4. **The six Slice 669 teasers.** Suggested: never post them; mark their rows in `docs/marketing/campaigns.md` "withdrawn".

## Work

**A. Kit, recordings and the first feature video (languages)**
**Touches, part A:** `tools/dino/promo/reels/` (new), `.maestro/dino/reel-*.yaml` (new), `tools/emulator/screenshot-frames.json`, `tools/dino/promo/linkedin/README.md`
**Waits for:** none

- [ ] **A1.** `tools/dino/promo/reels/`: shared styles, caption scene, transition set, the end card (icon from `src/Dino/Branding/`, three store icons, QR from `campaign-link.mjs`, "Link in the description"), fonts, the music track with its licence file.
- [ ] **A2.** Scripted emulator flows that record each screen, one at a time, nothing else running: shelf scroll; Lion and the Mouse page switching to German and reading; Jack text-only view with the Giant's line highlighted; a playlist of 3 books gaining a 4th; the music list with one reorder and one deselect. Check each clip for repeated frames.
- [ ] **A3.** The flag strip: one flag per supported language with its code; Persian flag without emblem.
- [ ] **A4.** The languages feature video, rendered at 1080 x 1920, 30 frames a second, with music.

**B. The other five feature videos**
**Touches, part B:** `tools/dino/promo/reels/` (new)
**Waits for:** A

- [ ] **B1.** Shelf, gentle stories (wolf in the tub, "No one gets harmed!"), read-along highlight, playlists, background music: one video each, same kit, same end card.

**C. The combined video, packs and hand-over**
**Touches, part C:** `tools/dino/promo/reels/` (new), `docs/marketing/packs/reel-parents-en-2612*/` (new), `docs/marketing/campaigns.md`, `.claude/skills/ad-builder/SKILL.md`, `.claude/skills/ad-builder/channels.md`
**Waits for:** B

- [ ] **C1.** The combined video, scenes in the order of Decision 6, cuts on the beat.
- [ ] **C2.** Seven packs (`video.mp4` and `post.md` with caption, hashtags and link), rows in `campaigns.md`, the Slice 669 rows marked per Open point 4.
- [ ] **C3.** `ad-builder` skill: a "feature reel" section naming this kit, and the rule "a page is shown whole, no added band, no slow zoom".

## Verification

- `media-review` on all seven files: every scene of Decision 6 is present in order, no added band under a page, no zoom drift on a still page, icon and QR on the end card, captions inside the frame.
- The QR code is decoded from a frame and equals the tracked link; the link answers with a redirect to the app's landing page (test link only, never the campaign link itself: read the code's text).
- Each recorded clip passes the repeated-frame check.
- A person listens: nobody but the owner can judge the music, so the hand-over names it as not checked.
