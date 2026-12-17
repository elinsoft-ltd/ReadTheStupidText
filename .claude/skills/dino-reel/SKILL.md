---
name: dino-reel
description: Make a fast Dino Reader feature reel for Instagram Reels, TikTok and YouTube Shorts - 9:16, shiny cuts on the beat, high-beat music that gets quieter under the app's voices, real app screens, an end card with Dino's icon, store icons and a tracked QR code - from a storyboard the owner writes as caption lines plus the screen that proves each one. Use on "make a reel", "feature video", "ad video with music", "one video per feature", "combine the videos". Never posts; hands the owner a pack in docs/marketing/packs/. Slice 671.
---

# dino-reel

The owner posts; this skill never uploads. Tool: HyperFrames (`/hyperframes`, HTML rendered to video), kit in `tools/dino/promo/reels/` (same layout as the LinkedIn films, `tools/dino/promo/linkedin/`). Run its CLI through the plugin launcher: `node "<SKILLS>/hyperframes/scripts/plugin-cli.mjs" check --json` and `render ...` inside the kit folder.

## How the owner writes a storyboard (keep this shape)

The owner describes a reel as a list of scenes. Each scene is a **caption line** (their words, kept word for word, even odd grammar, unless they accept a change) and the **screen that proves it**, with seconds:

- "Why watching cartoon when you can listen to stories?! (2s)", then "show list of books in shelf and scroll down, have all the books there (2-4 s)".
- A caption, then the page that shows it: "the wolf in the tub, caption 'No one gets harmed!'", "the page in lion and the mouse where the lion says '...', in the text and image view, switch the language to German and let it read; keep only the reading, max 5 s".
- A read-along scene: "the text only mode of Jack where the giant says 'Fee, fi, fo, fum!', the text is being read and that line is selected (2 s)".
- Feature scenes end on an action: "show the playlist page with 3 books, add 1 more", "show the list, reorder 1, deselect another".
- End card: product line, store icons, "Link in the description", QR.
- Intent: one reel per feature plus one combining the good ones; "shiny and action" transitions; high-beat music ("dam dam dararam"); the focus is the feature, with proper screens.

Everything the owner leaves open (words not quoted, pages, tools) is decided by the builder and listed in the hand-over.

## Fixed rules (the owner rejected the first teasers for breaking them, 2026-12-17)

1. **A book page is shown whole**, with the words in the page's **own bottom 30%** (the book keeps it free, `create-dino-story`). No band, no extra space under the page for a caption. What the kit really does: each app recording (720 x 1600) is shown whole in a rounded phone frame, 531 x 1180 px, centred under the caption (never cropped, never scaled over time); a still book page shown on its own is also shown whole, never cropped. Captions go above the frame, from y=310, 660 px wide and centred (rule 10).
2. **No slow zoom or drift** on a still. Motion is cuts, slams, wipes and slides that settle in under 0.5 s.
3. **Shiny and action**: gradient ground with a moving highlight, a light sweep over every cut, springy entrances, sparkles. Cuts land on the beat: the music is 120 bpm, so every scene boundary is a multiple of 0.5 s.
4. **Music ducks under every app voice**: `cues.json` lists each voice window; `music.mjs duck` lowers the track by 12 dB (0.15 s attack, 0.35 s release). `music.mjs measure` must show at least 8 dB drop at every voice (Verification of Slice 671).
5. **Voices are the app's own clips** (`content/dino/<book>/audio/<lang>/`, Git LFS: `git lfs smudge`; the clip for a sentence is in that folder's `manifest.json`), cut with ffmpeg to the spoken part.
6. **Real screens only (Decision 3: drawn screens never ship).** Use a Debug-app recording from the emulator (scripted Maestro flow, `.maestro/dino/reel-*.yaml`, run through `tools/emulator/run-flows.ps1` only, alone on the machine under `tools/recording-lock.ps1`, 10 minutes per run; Debug build only so analytics never count it). A scene without a recording uses a real store screenshot (`docs/store-listings/screenshots/dino/`); a scene with neither is left out and reported (which hook or id is missing and why), never drawn. **Every gap is listed in the slice file under "Not yet verified" and in the hand-over.** Check each recorded clip for repeated frames (`freezedetect`; idle UI reads as frozen, so report the share and the window chosen). If another session holds the recording lock past its deadline, report it; do not wait it out.
7. **End card**: Dino icon (`src/Dino/Branding/dino-icon-full.png`), "Dino: kids books & stories!", "Available on Android, iOS and Windows" with one icon each (plain drawn glyphs, never vendor logo files), "Link in the description" and the QR of the tracked link.
8. **Fonts**: Fredoka for captions and the end card; Andika Bold only where the app itself shows it (book text). Both with their OFL licences in `assets/fonts/`.
9. **Languages scene**: the number and the flag strip come from `languages.json` (`node build-langs.mjs` writes `compositions/langs.html`); Persian is the plain tricolour with no emblem. Slice 664 (seven more languages) changes only that file.
10. **Social safe zones**: captions start at y=310 and stay in a 660 px column inside the side zones (Reels and TikTok cover the top 250 px with their own interface); `check` warns about text in the top 250 px and right edge, so a caption warning there is a fault to fix. Say what is left in the hand-over; the owner decides.

## Steps

1. Write the storyboard as scenes (caption, proof screen, seconds on the 0.5 s grid; 25-35 s for the combined reel, 8-15 s for a single feature).
2. Link: `node .claude/skills/ad-builder/campaign-link.mjs link dino reel <audience> <lang> <yymm>` (channel `reel`) and `... qr ... <pack folder>` (needs `npm ci` in `tools/dino/promo/youtube`). Never open or fetch a real campaign link. Copy `qr.png` to `assets/images/`.
3. Screens: record them (rule 6); a screen no hook can reach is left out and reported, never drawn. Trim each recording to 720x1600 at 30 fps (`README.md` in the kit), list the clips in `scenes.json` and run `node build-scenes.mjs`. Put pictures (LFS `high-res/`), covers and clips into `assets/`.
4. Music: one of the owner's short-listed Pixabay tracks (the slice names the page addresses). Download it into `assets/bgm/` with a plain download; **if Pixabay refuses (Cloudflare 403), do not work around it**: say so and use a real track already in the repo (the LinkedIn film's `cheerful-kids-11.m4a`, see `assets/bgm/LICENCE.md`; `node music.mjs tempo <file>` gives its beat) as a stand-in until the owner supplies the pick; `node music.mjs placeholder` (a synthetic 120 bpm beat) is the last resort when no track is readable. Swapping the track is one file plus `node music.mjs duck assets/bgm/<file>`. Save the track page and the licence wording beside the file (`assets/bgm/LICENCE.md`).
5. Voice windows into `cues.json`, then `node music.mjs duck <track>` and `node music.mjs measure` (exit 0).
6. Scenes in `compositions/`, root `index.html` (scene hosts back to back, 8 light sweeps on the cuts, music on a track, voices on another, whoosh on each cut).
7. `check --json` (errors fixed, warnings weighed), `render -f 30 -q delivery -o <pack>/video.mp4`; `ffprobe` (1080 x 1920, 30 fps, length in range).
8. Review frames (contact sheet at each scene's start, middle, end): every scene present in order, no band, no zoom, captions inside the frame. Decode the QR from a rendered frame (jsQR, text only) and compare with the link plus `?q=1` (the QR adds the scan marker).
9. Pack: `post.md` (caption, hashtags, link, what is a stand-in, that the sound was not listened to), a row in `docs/marketing/campaigns.md` (`campaign-link.mjs row`).

## Not decided yet / owner review

The owner reviews the first reel and the skill is then fixed together with them (Slice 671 part C). Nobody but the owner can judge how it sounds: the hand-over says the sound was not listened to.
