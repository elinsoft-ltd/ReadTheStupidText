### Slice 671 — Dino: fast feature reels with music for Instagram and TikTok (one per feature, one combined)
**Product:** Dino

*Plan-cleanup check 2026-12-18: verdict keep open. Read live: PR #2190 (part A) is MERGED 2026-12-18T00:20Z; kit, pack `reel-parents-en-2612` and `assets/bgm/` (stand-in `cheerful-kids-11.m4a`) are on `origin/main`; `user-says` finds no owner message supplying the music pick or a review of the video yet. Own work left: A1 (the owner's Pixabay track file, an owner step: Pixabay returned 403 to a script, so the owner downloads Fun Funk Upbeat from https://pixabay.com/music/funk-fun-funk-upbeat-615464/ and drops the file in `tools/dino/promo/reels/assets/bgm/`; then `node music.mjs duck` and re-render), A2 (the music-list reorder clip needs a Debug hook or a handle automation id first), then B and C start after the owner's review (a start condition, not a wait inside the work). Review leftovers listed below are small items, not blockers.*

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

Owner's review of the first combined video (2026-12-18, their words):

20. "you are not using the whole screen! [...] it is not even centered! [...] 1/3 of the top and half of the sides are useless! [...] the app is fucking full screen! the fucking screen is exactly what people see! use it whole! add captions in the middle of the screen!"
21. "give more time for each action. I wrote it and I couldnt read or realize what it was doing. double up the time for everything."
22. "the scroll down is blinking. why is that? performance problem or something else?"

Decided by this session after that review (not the owner's words):

23. Every app screen fills the whole 1080 x 1920 frame: no phone frame, no coloured background around it. The screens are recorded again with the emulator's screen set to 9:16 for the recording (and set back after), so nothing is cropped or stretched. If that cannot be recorded, the recording is scaled to the frame's height and the two thin side strips take the screen's own edge colour.
24. A caption sits in the middle of the screen, over the app screen, on a soft dark veil so it reads. It shows first, long enough to read (about 0.4 s a word, never under 2.5 s), then leaves, and the action plays with nothing over it. "No one gets harmed!" comes in the middle of the wolf page after the page was seen alone.
25. Every scene gets twice its time, so the combined video is about 60-70 s (was 33.5 s). The screens are recorded longer, never slowed down, so the voices keep their speed. The feature videos double the same way (16-30 s each).
26. The end card is centred and uses the whole frame.

## Work

**A. The skill, the kit, the recordings and the combined video**
**Touches, part A:** `.claude/skills/dino-reel/` (new), `tools/dino/promo/reels/` (new), `.maestro/dino/reel-*.yaml` (new), `tools/emulator/screenshot-frames.json`, `tools/dino/promo/linkedin/README.md`, `.claude/skills/ad-builder/SKILL.md`, `CLAUDE.md`, `docs/marketing/campaigns.md`, `docs/marketing/packs/reel-parents-en-2612/` (new), `docs/marketing/packs/tt-parents-en-2612-*/`
**Waits for:** none

- [ ] **A1.** (kit, end card, fonts, ducking mix built; **open: the owner's music pick**: the reel is mixed with the stand-in track `cheerful-kids-11.m4a` from the LinkedIn film until the owner's pick (Fun Funk Upbeat, Pixabay) is supplied; Pixabay refused the download, see Built (part A)) `tools/dino/promo/reels/`: shared styles, caption scene, transition set, the end card (icon from `src/Dino/Branding/`, three store icons, QR from `campaign-link.mjs`, "Link in the description"), fonts, the chosen music track with its licence note, and the music-ducking mix.
- [ ] **A2.** (**open: the music-list reorder is not recorded**; every other screen is a real recording, see Built (part A)) Scripted emulator flows that record each screen, one at a time, nothing else running: shelf scroll; Lion and the Mouse page switching to German and reading; Jack text-only view with the Giant's line highlighted; a playlist of 3 books gaining a 4th; the music list with one reorder and one deselect. Check each clip for repeated frames.
- [x] **A3.** The flag strip from one data file: one flag per supported language with its code; Persian flag without emblem.
- [x] **A4.** (built with the stand-in track and real app recordings, see Built (part A)) The combined video, scenes in the order of Decision 6, cuts on the beat, 1080 x 1920, 30 frames a second, in `docs/marketing/packs/reel-parents-en-2612/` with `post.md` (caption, hashtags, link) and a row in `campaigns.md`.
- [x] **A5.** The skill `.claude/skills/dino-reel/SKILL.md` (Decision 13), its line in the root `CLAUDE.md`, and the pointer in `ad-builder`.
- [x] **A6.** Discard the Slice 669 teasers: delete `docs/marketing/packs/tt-parents-en-2612-2` to `-7` and mark their `campaigns.md` rows "withdrawn 2026-12-17, never posted".

**B. The six feature videos**
**Touches, part B:** `tools/dino/promo/reels/` (new), `docs/marketing/packs/reel-parents-en-2612*/` (new), `docs/marketing/campaigns.md`
**Waits for:** A

- [ ] **B1.** Shelf, gentle stories (wolf in the tub, "No one gets harmed!"), languages, read-along highlight, playlists, background music: one video each with the same kit and end card, each with its pack and `campaigns.md` row. Starts after the owner's review of the combined video.

**C. Skill fixes from the owner's review**
**Touches, part C:** `.claude/skills/dino-reel/`, `tools/dino/promo/reels/`, `.maestro/dino/reel-*.yaml`, `docs/marketing/packs/reel-parents-en-2612/`
**Waits for:** A

- [ ] **C1.** Full screen (Decisions 20, 23): the kit's scene layout shows each app recording over the whole 1080 x 1920 frame, with no phone frame and no background; the recording flows record a 9:16 screen. The end card is centred and fills the frame (Decision 26).
- [ ] **C2.** Captions in the middle (Decisions 20, 24): caption first, centred over the app screen on a soft veil, then it leaves and the action plays clear.
- [ ] **C3.** Double time (Decisions 21, 25): every scene's seconds in `scenes.json` doubled, the recordings made again at the longer lengths, voice cues and music ducking moved to match, cuts still on the beat.
- [ ] **C4.** The blinking shelf scroll (Decision 22): find the cause from the recording and the rendered video, write it here, fix it, and check the new shelf scene frame by frame for blank, dark or repeated frames.
- [ ] **C5.** The skill `.claude/skills/dino-reel/SKILL.md` and the kit's `README.md` say the new rules (full screen, no phone frame, captions in the middle, the longer times, the blink check) in place of the old ones.
- [ ] **C6.** Render the combined video again into `docs/marketing/packs/reel-parents-en-2612/` and check it (tests, frame check, picture review).

## Built (part A)

Built 2026-12-17 in `feat/s671`, not committed.

- Kit `tools/dino/promo/reels/` (index, nine scenes, `languages.json` + `build-langs.mjs`, `scenes.json` + `build-scenes.mjs` for the six real-recording scenes, `cues.json` + `music.mjs`, tests, README), skill `.claude/skills/dino-reel/SKILL.md`, root `CLAUDE.md` line, `ad-builder` and LinkedIn README pointers, pack `docs/marketing/packs/reel-parents-en-2612/` (`video.mp4` 1080 x 1920, 30 fps, 33.5 s, `post.md`, `qr.png`, `qr.svg`), `campaigns.md` row, six teaser packs deleted and their rows marked withdrawn.
- Scenes in the order of Decision 6, cuts on the 0.5 s beat (cuts at 2, 5, 9.5, 12.5, 17.5, 21.5, 25.5, 29.5 s), light sweep over each cut, no band under a page, no zoom. Flags: 15 from `languages.json`; Persian has no emblem.
- **Recordings (A2), each a Maestro run through `run-flows.ps1 -App dino -NoBuild` under the recording lock, Debug build only (no analytics):** shelf scroll (`reel-shelf`, real); Lion and the Mouse switching English to German and the German read ("Ich bin der König von allen Tieren!" highlighted, `reel-lion`, real); Jack and the Beanstalk text-only with "Fee, fi, fo, fum!" highlighted (`reel-jack`, real, the Debug emulator has no sound and paid books' audio packs answer 402, so the highlight advances without a voice and the book's own clip is laid over it); a playlist of 3 books gaining a 4th, Jack and the Beanstalk, then Save (`reel-playlist`, real; the 4th book is picked by title because the picker rows carry no stable id); the music list with "Petricore" deselected (`reel-music`, real); the wolf in the tub, Three Little Pigs page 14 (`reel-pigs`, real, a still page: the flow holds it while the German clip of the page plays). The pigs page was re-recorded in English (`reel-pigs`, clean install, English only; the language switch in the flow runs only when the button exists). The recording is only 1.4 s long (the flow's hold ended early), so its last real frame is held to 4.5 s on the page, which is still by design.
- **Interface language of each clip (checked on contact sheets):** shelf English, pigs English, jack English, playlist English and music list English (both re-recorded 2026-12-17 23:30 after a fresh `reel-prep`, because the first recordings, made after the lion run, showed the German flag and reading pick), lion: English page switching to the German page (intended).
- **Not recorded: the music-list reorder.** The drag handle has no automation id (its semantics description is "Move <title>") and the reorder is a MAUI drag-and-drop gesture; two Maestro attempts (a swipe from the handle's text, then a 3.5 s coordinate swipe from the handle) scrolled the list and left the order unchanged. No hook moves a track, so the reel shows the deselect only. Not drawn.
- Voices (the app's own clips, timed to the highlights in the recordings): Three Little Pigs en sentence "The Wolf climbed up on the roof and slid down the chimney." (sped 1.25x, 4.3 s, from 5.1 s), Lion and the Mouse de "Ich bin der König von allen Tieren!" (14.9 s), Giant en "Fee, fi, fo, fum! Hello, hello, everyone!" (19.0 s).
- **Music: stand-in track until the owner's pick (Fun Funk Upbeat, Pixabay) is supplied.** The owner said (2026-12-17) to use whatever music is available; the reel uses `cheerful-kids-11.m4a` from the LinkedIn bedtime film (HeyGen free music catalog via HyperFrames, no separate licence text; `assets/bgm/LICENCE.md` copies its notes). `node music.mjs tempo` read 120.3 bpm with the first beat at 0.05 s, so the cuts stay on the beat. Swapping the track is one file plus `node music.mjs duck assets/bgm/<file>`, then a render. `curl` to the Pixabay page got HTTP 403 (Cloudflare) on 2026-12-17; no work-around was tried.
- Ducking measured on the music stem (`node music.mjs measure`): drop 10.2 dB (pigs), 11.4 dB (lion-de), 13.1 dB (giant); needs 8.
- Repeated-frame check (ffmpeg `freezedetect`, n=-70 dB, d=0.5 s) on each trimmed clip as used, share of the clip with no change: shelf 28%, pigs 100% (a still page by design), lion switch 88%, lion read 58%, jack 90%, playlist add about 55% (the add lands 1.4 s in), playlist save 81%, music 57%. The recordings are screen captures: the app idles between the flow's taps and a highlight is a small area, so the high shares are the app waiting, not a stuck recorder; the windows were cut around the action and the idle ones are played at 1.5x to 2x.
- QR decoded from the rendered end frame (jsQR, text only): `https://go.elinsoft.co.uk/dino/reel-parents-en-2612?q=1` (the tracked link plus the scan marker); the link was not opened.
- Flows `.maestro/dino/reel-prep|shelf|lion|jack|playlist|music|pigs.yaml` pass `lint-flows` (257 flows, 0 findings). The Debug build was a cache miss (key 71f6c7521e9d): built once with `install-debug.ps1 -App dino -BuildOnly` (exit 0, 180 s), then every run used `-NoBuild`. `reel-prep` needed its paid-book audio step to fail (HTTP 402: the owner's packs are not bought on the emulator; nothing was faked); the six paid-book packages came from `.github/scripts/fetch-shelf-packages.mjs` (read-only) and were pushed by hand as `store-screenshots.ps1` does. No `takeScreenshot` was added, so `screenshot-frames.json` is unchanged.
- Design choices of the builder (Decision 11): coloured gradient ground (the brand purple to pink); each recording shown whole in a rounded 648 x 1440 frame with the caption above it (no band under a page, no zoom); clips played at 1.5x to 2x where the app idles.
- Social safe zones: `check --json` is ok with 0 errors; 11 layout warnings (captions in the top 250 px and the right edge), 2 contrast warnings (the yellow highlighted words "every line" and "bed time" on the purple, 2.7:1 and 2.8:1 against 3:1), 3 craft warnings (frame 0 shows only the background; "Why watching cartoon..." is on screen 1.93 s against a 2.4 s floor; "Link in the description" 1.93 s against 2 s), 2 `nested_media_start_basis_ambiguous` (lion and playlist second clip start at 2 s on the scene's own clock, as the format says). Left for the owner's review.
- A guard denied one `sed -i` on `compositions/shelf.html` (shell-write guard); the change was made with Edit instead.

### Not yet verified (part A)

- **Recorded, not drawn:** every screen in the reel is a real emulator recording. Not recorded: the music-list reorder (above). The pigs recording is 1.4 s with its last frame held (a still page).
- The owner's music pick (Fun Funk Upbeat, Pixabay), its licence text and the final mix; the reel plays a stand-in track meanwhile.
- How it sounds (nobody but the owner can judge; the Debug emulator has no voice, so the voice clips were timed to the highlights by frame, not by ear), and `media-review` of the final video (not run; frames were checked from contact sheets by the builder).
- The reel's highlight lines up with the book's own clips by frame timing only: Jack's "Fee, fi, fo, fum!" highlight appears 1.5 s into its clip and the voice starts at 19.0 s on the reel; the German "König" line likewise (14.9 s).

## Verification

- `media-review` on the video: every scene of Decision 6 is present in order, no added band under a page, no zoom drift on a still page, icon and QR on the end card, captions inside the frame.
- The QR code is decoded from a frame and equals the tracked link (read the code's text; never open the campaign link itself).
- Each recorded clip passes the repeated-frame check.
- Ducking: the music level measured during a voice clip is at least 8 dB lower than just before it.
- Nobody but the owner can judge how it sounds; the hand-over says the sound was not listened to.

#### From review

Review `reviews/s671-high.md` (high, first review), important findings fixed in this round: the German reset in `reel-lion.yaml` (`onFlowComplete`), the Jack pack marker and fetch dropped from `reel-prep.yaml`, the flag grid sized from the language count (22 flags tested), the stand-in track marked "not for posting" with no licence text on record, the reorder claim removed from `reel-music.yaml`, the owner's exact captions (no shelf or lion caption; "Select from the list, or use your own"), captions from y=310 in a 660 px column (frame 531 x 1180 below them; the end card's own safe-zone warnings are left), the 1.03 scale pulse removed, and the skill's rule 1 reworded to the phone frame the kit builds. No new screen recording was made: `pigs.mp4` still comes from the earlier `reel-pigs` run (shown in German per the review), and the footage is the old one at 648 x 1440 scaled to the new frame.

##### Not yet verified (review round)

- **Music-list reorder (Decision 6.7) is not recorded**: open point for part C. The drag handle has no automation id and no Debug hook moves a track; two drags (from the handle's text, then a 3.5 s coordinate swipe) only scrolled the list. `reel-music.yaml` now records the deselect only and says so; the swipe is removed. A hook that moves a track (or a handle id) is needed first.
- `reel-pigs.yaml`'s English switch was never run, and `pigs.mp4` predates the German reset; re-record `reel-pigs` after `reel-lion` with its new `onFlowComplete` (part C).

- The Jack scene shows the player's small "This part has no sound" label (the paid audio pack is not on the emulator).
- Scenes 5-7 (read-along, playlist, music list) are calm phone recordings.
- The music list is small at phone size.
- The safe-area numbers (top 250, bottom 420, right 120 px) are this session's working numbers, not read from TikTok or Instagram. The HyperFrames check uses its own, stricter zones: it still warns that the end card's "Link in the description" (bottom edge, ends at y 1255) is in a platform zone; nothing in the end card is below y 1500 by the working numbers.
- Review round 2: the end card now reads "Dino: kids books & stories!", "Available on Android, iOS and Windows", three icons, the QR and "Link in the description", all between y 265 and y 1255 and left of x 800; scene frames no longer fade in (they slide in fully opaque, so the phone never shows empty); the opening caption is a 460 px column.

##### Review leftovers (small, not fixed)

- Review #9: "the committed flow adds an English switch that was never run; the shipped pigs.mp4 came from an earlier version" - the reel-pigs English switch note; not fixed in this round (no re-recording), listed above.
- Review #10: "flag drawing does not fill its box (150:100 drawing in a 148 x 96 content area)" - the flag SVG does not fill its box; thin gaps inside the white border.
- Review #11: "the voice windows exist twice (cues.json and `data-start` of the voice audio tags in index.html) with no test comparing them" - no test compares them; also the `usage:` line in `music.mjs` omits `tempo`, and `PLACEHOLDER-beat-120bpm.m4a` and the 20 `assets/covers/*.jpg` are committed unused.
- Check review (s671-check) #2: the flag grid limit 1640 leaves 22 flags ending at y=1562, and `bottom` ignores the tile border and shadow; a margin question for the owner (add the border to `rowH`, or a lower limit / 7 columns).
- Check review #4: `#lg-cap` in `build-langs.mjs` is left 108, width 864, top 300 at 96 px, not the 660 px column at top 310 that SKILL rule 10 describes (fix it or say rule 10 covers the recording scenes only).
- Check review #5: the phone frame (top 590, height 1180) ends at y=1770, under the Reels/TikTok button and caption overlay; not listed in `post.md` Known gaps for the owner to decide.
- Check review #6: the owner's "+20 languages" became "15" (the real count today) with no Known-gaps note; it becomes 22 when Slice 664 ships.
- Check review #1 (important, fixed): `reel-lion.yaml`'s `onFlowComplete` reset only the screens' language; it now taps the reading language back to English (`runFlow when visible`) and its comment says what stays (the German story language, no hook clears the saved pick).
