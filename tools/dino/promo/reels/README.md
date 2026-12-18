# Dino feature reels (Slice 671)

HyperFrames kit for the 9:16 reels for Instagram, TikTok and Shorts. The skill that drives it is `.claude/skills/dino-reel/SKILL.md`; the layout follows the LinkedIn films (`../linkedin/`).

| File | What |
| --- | --- |
| `index.html` | root: scene hosts back to back (cuts on the 0.5 s beat), light sweeps on the cuts, music, voices, effects |
| `compositions/` | one scene per file; `langs.html` and the six real-recording scenes are generated |
| `scenes.json`, `build-scenes.mjs` | the six scenes made of real app recordings (captions, clips, speed); `node build-scenes.mjs` |
| `assets/video/` | the trimmed 720x1600, 30 fps clips of the Maestro recordings (`.maestro/dino/reel-*.yaml`, run through `tools/emulator/run-flows.ps1` under the recording lock); trim: `ffmpeg -ss <from> -t <len> -i <cfr copy> -vf scale=720:1600 -r 30 -c:v libx264 -crf 19 -pix_fmt yuv420p -an <clip>`, the cfr copy is `ffmpeg -i <recording> -r 30 -fps_mode cfr -c:v libx264 -crf 16 -an` |
| `languages.json`, `build-langs.mjs` | the one data file for the flag strip and the number in "Switch between N languages"; `node build-langs.mjs` |
| `cues.json`, `music.mjs` | voice windows; `placeholder`, `tempo <track>`, `duck <track>`, `measure` (ducking, at least 8 dB) |
| `assets/` | fonts (Fredoka, Andika Bold, OFL), covers, book pictures, the app's voice clips, effects, `bgm/` (see `bgm/LICENCE.md`) |
| `*.test.mjs` | `node --test "*.test.mjs"` |

Commands (inside this folder): `node "<SKILLS>/hyperframes/scripts/plugin-cli.mjs" check --json`, then `... render -f 30 -q delivery -o <pack>/video.mp4`. `raw/` and `renders/` are git-ignored.
