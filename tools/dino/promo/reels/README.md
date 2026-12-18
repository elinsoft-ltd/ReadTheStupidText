# Dino feature reels (Slice 671)

HyperFrames kit for the 9:16 reels for Instagram, TikTok and Shorts. The skill that drives it is `.claude/skills/dino-reel/SKILL.md`; the layout follows the LinkedIn films (`../linkedin/`).

The rules the owner set on 2026-12-18 (part C, Decisions 20-26): every app screen fills the whole 1080x1920 frame (no phone frame, no background), a caption comes first in the middle of the screen on a dark veil and then leaves so the action plays clear, every scene has twice the seconds of the first version (the combined reel is 80.8 s, `timeline.json` `duration`; the music is 150 bpm, a beat every 0.4 s), no clip plays at any speed but 1, and the frame check runs on every recording and on the render.

| File | What |
| --- | --- |
| `timeline.json` | the one data file for the reel's times: each scene's start and length (on a beat of the music, 0.4 s apart), what each scene's picture does (`moving` scroll windows held to smooth frames, `action` windows that must not freeze, `hold: true` a page held on purpose; a scene that says none of them is refused), the `joins` (cuts inside a scene, each with a light sweep and a whoosh), the action sounds |
| `build-index.mjs` | writes `index.html` (scene hosts back to back, light sweeps and whooshes on the cuts, music, voices) from `timeline.json` and `cues.json`; `node build-index.mjs` |
| `compositions/` | one scene per file; `langs.html` and the six real-recording scenes are generated, `why.html` and `end.html` are hand-written |
| `scenes.json`, `build-scenes.mjs` | the six scenes made of real app recordings (captions with `at`/`until`, clips); `node build-scenes.mjs` |
| `assets/video/` | the scene clips, cut from the saved recordings by `build-clips.mjs`, 1080x1920 at 30 fps (see Recording and trimming) |
| `clips.json`, `build-clips.mjs` | how each clip is cut from `../recordings/` (segments by second, a hold on the last frame, the Debug countdown chip painted over in the page's colour); `node build-clips.mjs [id ...]` writes `assets/video/<id>.mp4`, never records |
| `stitch-scroll.mjs` | the shelf's scroll: finds how far the list moved between the recorded frames, paints them on one tall picture (the fixed bars stay an overlay), moves a window over it at one steady speed, 30 fps, no frame invented, no ghosting (`minterpolate` is not used: it ghosts every cover as a double exposure) |
| `languages.json`, `build-langs.mjs` | the one data file for the flag strip and the number in "Switch between N languages"; `node build-langs.mjs` |
| `cues.json`, `music.mjs` | voice windows with their clip; `tempo <track>`, `duck <track>` (the track sped to the reel's tempo and cut to the reel's length), `measure` (ducking, at least 8 dB) |
| `frame-check.mjs` | the frame check: `recording <mp4> [--moving a-b] [--action a-b]` and `video <mp4>` report blank frames, blinks of one or two frames, in moving windows repeated frames (at most 15%, no run over 0.35 s) and in action windows a picture frozen over 1.6 s; a window past the end of the file, or a file shorter than the timeline, fails; exit 1 on a fault |
| `assets/` | fonts (Fredoka, Andika Bold, OFL), covers, book pictures, the app's voice clips, effects, `bgm/` (see `bgm/LICENCE.md`) |
| `*.test.mjs` | `node --test "*.test.mjs"` |

## Recording and trimming

**Saved recordings first** (owner, 2026-12-18): every app recording is saved whole in `../recordings/` with its index (`recordings.mjs check <id>`, `add`); the 24-hour reuse rule is in `tools/CLAUDE.md`, *Saved app recordings*. This reel's six 9:16 recordings (`shelf-916`, `pigs-916`, `lion-916`, `jack-916`, `playlist-916`, `music-916`) are there, with the seconds of each action in `../recordings/index.json`; cut scenes from them without recording again while they are under 24 hours old. They are the recorder's own variable-rate files (a still page is one frame, a fast scroll is encoded coarsely at about 10 frames a second), so `build-clips.mjs` turns each into a constant 30 fps copy first (`raw/`, git-ignored), and the shelf's scroll is stitched, never smoothed with `minterpolate`.

Recordings are Maestro runs of `.maestro/dino/reel-*.yaml` through `tools/emulator/record-reel.ps1 -Flows <flow>` (a committed wrapper: the recording lock, the emulator's screen set to 9:16 with `wm size 1080x1920` and `wm density 480`, `run-flows.ps1 -App dino -NoBuild`, and `wm size reset` and `wm density reset` in `finally`, so the shared emulator is put back also when a flow fails), Debug build only, alone on the machine. Never set the screen by hand. The recording is the whole screen, status and navigation bars included. A flow starts with a hold as long as the caption that goes over it (`ReelHold` waits), then does the action.

Cut the clips with `node build-clips.mjs` (speed 1, never `setpts`; a held page is repeated, not stretched; the Debug build's `Unlocked ...s` chip, not in the released app, is painted over in the page's colour). Then `node frame-check.mjs recording assets/video/<scene>.mp4 [--moving a-b] [--action a-b]` on each clip, and `node frame-check.mjs video <render>` on the render (it reads the windows from `timeline.json`).

Commands (inside this folder): `node build-index.mjs && node build-scenes.mjs && node build-langs.mjs`, `node "<SKILLS>/hyperframes/scripts/plugin-cli.mjs" check --json`, then `... render --no-browser-gpu -w 2 -f 30 -q delivery -o <pack>/video.mp4` and `node frame-check.mjs video <pack>/video.mp4`. The render always uses `--no-browser-gpu -w 2` (software capture): on this machine the default host-GPU capture drops or blanks frames at random (three renders on 2026-12-18, even with every clip at rate 1), while the same files in software capture had 0 frame-check problems. The frame check runs after every render, and a render with any problem is not handed over. `raw/` and `renders/` are git-ignored.
