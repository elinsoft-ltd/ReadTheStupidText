### Slice 671 — Dino: fast feature reels with music for Instagram and TikTok (one per feature, one combined)
**Product:** Dino

*Planned 2026-12-17. Part A started 2026-12-17 on the owner's go ("add a new skill then ... build the first one. I will then review and we fix the skill together"). Parts B and C wait for the owner's review of the first video.*

**Touches:** `.claude/skills/dino-reel/` (new), `tools/dino/promo/reels/` (new), `tools/dino/promo/linkedin/README.md`, `.claude/skills/ad-builder/SKILL.md`, `CLAUDE.md`, `docs/marketing/campaigns.md`, `docs/marketing/packs/reel-parents-en-2612*/` (new), `docs/marketing/packs/tt-parents-en-2612-*/`, `.maestro/dino/reel-*.yaml` (new), `tools/emulator/screenshot-frames.json`

## Why

The owner rejected the six book teasers of Slice 669 on 2026-12-17. Their words:

- "the font at the end is aweful! and it does not have the dino's icon!"
- "the bottom 30% of the pages are for the text. why the fuck did you put extra space for that?"
- "why the page is slowly zooming in? it makes people dizzy."
- "I am looking for something more shiny. this is very boaring. like the ones we made for linkedin, but without the building part."
- "1 video per feature, and 1 video combining the good one! with shiny and action transition between pages and with high beat music! 'dam dam dararam dam dam dararam' kinda music. It should focus on the feature with proper screenshots!"

What Slice 669 did wrong (read from `.claude/skills/ad-builder/make-video.mjs` line 182): it shrank each page to 1080 x 1440, added a cream band under it for a caption, and ran a slow zoom on the picture. A book page already keeps its own bottom 30% free for the words (`create-dino-story/SKILL.md`, Slice 122), so the band was extra empty space.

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
   4. Caption "Switch between +20 languages" (number: Decision 16). Under it the flag of every language the app supports, each with its two-letter code in or beside it, whichever looks better (the owner may change it). The Persian flag has no emblem. Then the Lion and the Mouse page where Lion says "I'm the king of all the animals", in the picture-and-text view; the language switches to German and the page is read. Keep only the reading: at most 5 s for this scene.
   5. Caption "Learning a new language? Follow every line as it is read." (accepted by the owner, 2026-12-17: "Learner caption ok"), then Jack and the Beanstalk in text-only view where Giant says "Fee, fi, fo, fum!", the line highlighted as it is read (2 s).
   6. Caption "Play lists for bed time and long journeys", then the playlist page with 3 books in a playlist; one more is added.
   7. Caption "Need background music? Select from the list, or use your own", then the music list; one track is reordered and another deselected.
   8. End card: "Dino: kids books & stories! Available on Android, iOS and Windows" with each store's icon, "Link in the description", and a QR code.
7. A new skill makes these videos (owner: "add a new skill then"). It records how the owner described the scenes and the intent above ("read how I explained the pages and the intent as I did here"), so the next reel can be made from a storyboard written the same way.
8. Music: one of three Pixabay tracks the owner short-listed ("here are the potential ones it can use: 3, 5,7"): Fun Funk Upbeat (kornevmusic, https://pixabay.com/music/funk-fun-funk-upbeat-615464/), Funk Retro Disco Summer (kornevmusic, https://pixabay.com/music/disco-funk-retro-disco-summer-569041/), Percussion Fresh Cheerful Salsa Celebratory Party Music (REDproductions, https://pixabay.com/music/happy-childrens-tunes-percussion-fresh-cheerful-salsa-celebratory-party-music-183160/). The builder picks among them.
9. While one of the app's voices is heard, the music gets quieter so the voice is clear, then comes back ("when the apps voices is being played, it should reduce the musics volume so the apps voice is clear").
10. The six Slice 669 teasers are discarded ("yeah!they were crap! discard them").
11. "everything else including texts, pages, tools and stuff should be decided by you for now. build the first one. I will then review and we fix the skill together."

Decided by this session (not the owner's words):

12. "The first one" is the combined video, because it is the only one the owner storyboarded scene by scene; it is 25-35 s. The six feature videos (8-15 s each, each one scene of the combined video made a little longer, same end card) come after the owner's review.
13. The skill is `.claude/skills/dino-reel/` (a repo skill, named in the root `CLAUDE.md` list). It holds: how to write a storyboard (caption line, then the screen that proves it, seconds per scene), the fixed rules (page whole, no band, no zoom, music ducks under voices, end card contents, cuts on the beat), the kit's commands, and the hand-over format. `ad-builder`'s video step points to it for reels; `make-video.mjs` is not changed.
14. Tool: HyperFrames, in `tools/dino/promo/reels/`, same folder layout as the LinkedIn films. Fonts: Fredoka for captions and the end card, Andika Bold only where the app itself shows it (both in `tools/dino/promo/linkedin/b-bedtime/assets/fonts/` with their licences).
15. App screens are recorded from the Debug app on the emulator in English, with scripted flows, alone on the machine (`tools/CLAUDE.md`, recording rule). Book voices are the app's own clips. Music ducking: the track drops by about 12 dB with a short fade whenever a voice clip plays.
16. The languages caption says "Switch between 15 languages" and the strip shows 15 flags, because the app has 15 today (Slice 664, seven more, is planned and not started). The number and the flag list are one data file, so they change in one place when Slice 664 ships.
17. The QR code and "Link in the description" use one new tracked link, `go.elinsoft.co.uk/dino/reel-parents-en-2612`.
18. Pixabay's terms allow commercial use without credit but say promoting a product "is likely" to need a licence or consent (https://pixabay.com/service/terms/, read 2026-12-17). The owner picked from the list after being told; the track's page address and the licence text read that day are saved beside the file.
19. English only. The owner posts; nothing is uploaded by Claude.

## Work

**A. The skill, the kit, the recordings and the combined video**
**Touches, part A:** `.claude/skills/dino-reel/` (new), `tools/dino/promo/reels/` (new), `.maestro/dino/reel-*.yaml` (new), `tools/emulator/screenshot-frames.json`, `tools/dino/promo/linkedin/README.md`, `.claude/skills/ad-builder/SKILL.md`, `CLAUDE.md`, `docs/marketing/campaigns.md`, `docs/marketing/packs/reel-parents-en-2612/` (new), `docs/marketing/packs/tt-parents-en-2612-*/`
**Waits for:** none

- [ ] **A1.** `tools/dino/promo/reels/`: shared styles, caption scene, transition set, the end card (icon from `src/Dino/Branding/`, three store icons, QR from `campaign-link.mjs`, "Link in the description"), fonts, the chosen music track with its licence note, and the music-ducking mix.
- [ ] **A2.** Scripted emulator flows that record each screen, one at a time, nothing else running: shelf scroll; Lion and the Mouse page switching to German and reading; Jack text-only view with the Giant's line highlighted; a playlist of 3 books gaining a 4th; the music list with one reorder and one deselect. Check each clip for repeated frames.
- [ ] **A3.** The flag strip from one data file: one flag per supported language with its code; Persian flag without emblem.
- [ ] **A4.** The combined video, scenes in the order of Decision 6, cuts on the beat, 1080 x 1920, 30 frames a second, in `docs/marketing/packs/reel-parents-en-2612/` with `post.md` (caption, hashtags, link) and a row in `campaigns.md`.
- [ ] **A5.** The skill `.claude/skills/dino-reel/SKILL.md` (Decision 13), its line in the root `CLAUDE.md`, and the pointer in `ad-builder`.
- [ ] **A6.** Discard the Slice 669 teasers: delete `docs/marketing/packs/tt-parents-en-2612-2` to `-7` and mark their `campaigns.md` rows "withdrawn 2026-12-17, never posted".

**B. The six feature videos**
**Touches, part B:** `tools/dino/promo/reels/` (new), `docs/marketing/packs/reel-parents-en-2612*/` (new), `docs/marketing/campaigns.md`
**Waits for:** A

- [ ] **B1.** Shelf, gentle stories (wolf in the tub, "No one gets harmed!"), languages, read-along highlight, playlists, background music: one video each with the same kit and end card, each with its pack and `campaigns.md` row. Starts after the owner's review of the combined video.

**C. Skill fixes from the owner's review**
**Touches, part C:** `.claude/skills/dino-reel/` (new), `tools/dino/promo/reels/` (new)
**Waits for:** A

- [ ] **C1.** Apply what the owner changes in the review to the skill and the kit, and render the combined video again.

## Verification

- `media-review` on the video: every scene of Decision 6 is present in order, no added band under a page, no zoom drift on a still page, icon and QR on the end card, captions inside the frame.
- The QR code is decoded from a frame and equals the tracked link (read the code's text; never open the campaign link itself).
- Each recorded clip passes the repeated-frame check.
- Ducking: the music level measured during a voice clip is at least 8 dB lower than just before it.
- Nobody but the owner can judge how it sounds; the hand-over says the sound was not listened to.
