### Slice 685 — Dino: no file of the old icon artwork left in the repo
**Product:** Dino

*Built 2026-12-18, merged as PR #2219 (6d5a8e506).*

**Touches:** `docs/design/dino-reader/icons/**`, `docs/design/dino-reader/dino_reader_icons/**`, `docs/design/rtst-phone/dino_reader_icons/**`, `tools/dino/icon/old-icon-hashes.txt`, `tests/Dino/DinoReader.Tests/DinoIconFilesTests.cs`

**Source.** Owner, 2026-12-18: "what the fuck?! this is the fucking old one! why do we have it?!" and "clean the project, we should not have the old shit in the repo!"

## Built
- Deleted the old Book hug design-handoff copies under `docs/design/dino-reader/icons/` (android, ios dark/tinted/legacy/Contents.json, tray, windows): 94 files. Their hashes went into `old-icon-hashes.txt` first.
- Replaced with the current icon (the app's `AppIcon-1024-light.png`, same size and format) the three copies design pages load: `docs/design/dino-reader/icons/ios/AppIcon-1024-light.png`, `docs/design/dino-reader/dino_reader_icons/ios/AppIcon-1024-light.png`, `docs/design/rtst-phone/dino_reader_icons/ios/AppIcon-1024-light.png`.
- Notes in the three design READMEs. Guard: `DinoIconFilesTests.NoPictureInTheRepo_IsAnOldBookHugPicture` hashes every picture under docs, src, site, tools, alexa and unused against the old-hash list.
- Left: `grownups-lock.svg` (a UI glyph). Dino Windows app has no tray, so no tray icons were replaced. Nothing sent to any store or Alexa.
