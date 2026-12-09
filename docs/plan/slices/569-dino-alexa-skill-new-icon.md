# Slice 569 — Dino: the new icon on the Alexa skill and its subscription products
**Product:** Dino

**Touches:** `tools/dino/icon/make-icons.mjs`, `tools/dino/icon/icon-files.json`, `tools/dino/icon/expected-sizes.txt`, `tools/dino/icon/README.md`, `alexa/skill-package/assets/*Icon.png`, `tests/Dino/DinoReader.Tests/DinoIconFilesTests.cs`, `tools/dino/icon/old-icon-hashes.txt`, `.github/workflows/dinoreader.yml`, `.github/workflows/release-dino.yml`

The owner, 2026-12-09: "on ReadTheStupidText 415, why it is still the old logo?" Slice 498 replaced the Dino icon everywhere
except the Alexa skill: `alexa/skill-package/assets/en-GB_smallIcon.png`, `en-GB_largeIcon.png`, `en-US_smallIcon.png`,
`en-US_largeIcon.png` were last changed 2026-11-07 (Slice 282) and still show the old "Book hug" icon. `skill.json` and both
ISP files (`alexa/skill-package/isps/subscription/*.json`) point at those four files.

## Work items

1. [x] `make-icons.mjs` writes the four Alexa icons from `src/Dino/Branding/dino-icon-full.png`: the full picture, square,
   no rounding, `smallIcon` 108 x 108 and `largeIcon` 512 x 512 (Alexa's published skill icon sizes), PNG. The en-GB and
   en-US files are the same bytes.
2. [x] `icon-files.json` is regenerated; `expected-sizes.txt` gets the four new rows (75 becomes 79 files, the count in
   the README and in `DinoIconFilesTests` follows); `old-icon-hashes.txt` gets the hashes of the four old Alexa files so
   the test fails if they ever come back.
3. [x] README `## Outputs` table gets one row for the Alexa icons.
4. [x] `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter DinoIconFilesTests` passes; a second
   `make-icons.mjs` run changes nothing.

## After merge (the session's step, not the owner's)

- Claude uploads the skill package to the Alexa development stage with the ASK CLI (`ask smapi` import) after the merge, so
  the console shows the new icon; the ISP products read the same files when they are created (Slice 415).
  Done 2026-12-09 after PR #1771 merged (d1e5a56a5): `ask deploy --target skill-metadata` built all models; the dev-stage
  manifest's large icon, downloaded back, is the new Dino icon (Amazon re-encodes it, so it is checked by eye, not by hash).

#### From review

- Skipped #3 (`reviews/s566-medium.md`): "tools/dino/icon/make-icons.mjs:203, nit. The Alexa icons are the full square picture with no margin." - the full-square art is what the owner's icon is; the look is checked in the Alexa console after the upload.
