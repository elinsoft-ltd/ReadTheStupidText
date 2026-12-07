### Slice 534 — Dino: ChatGPT vs Gemini for book pictures (quality, cost, resolution)
**Product:** Dino Reader

*Done 2026-12-07.* Page (private): https://claude.ai/artifact/SjMuZCmDtFszjna7t4KJb7. Findings: `docs/plan/notes/2026-12-07-chatgpt-vs-gemini.md`.

**Touches:** `docs/plan/slices/534-dino-chatgpt-vs-gemini-pictures.md`, `docs/plan/notes/2026-12-07-chatgpt-vs-gemini.md` (new)

## Why

The owner drew a cover for *Happy Birthday Seagull* in ChatGPT and found it much better than Gemini. Gemini is the only model the illustrator uses today (`.claude/agents/gemini-draw.md`). Page 1's redraw on 2026-12-06 took 4 tries and was accepted with the Seagull still too big for the door (`content/dino/happy-birthday-seagull/art.md`, *Check results*). The owner wants evidence before switching: picture quality and prompt following, cost per usable picture, and print resolution.

## Decisions (owner, RefineScope 2026-12-07)

1. ChatGPT is driven in the owner's signed-in Chrome, on the **free** account at chatgpt.com, in a new tab, one new chat per picture. (Owner: "1,2,3, ok".)
2. Test set: page 1 (scale), pages 13 and 17 (cast count; 5 tries each in Gemini), the cover and the Seagull character sheet. Each gets the same prompt text and reference sheets Gemini got (from `art.md` and `characters/`), up to 4 tries, and the same acceptance rules (cast count, 73% feet line, scale, props). Tries and mistakes are counted the way `art.md` counts them.
3. The free daily limit is measured live: draw until ChatGPT stops, record the count and the reset time. The cheaper "10x" plan and Plus are taken from OpenAI's published numbers, read on the day, with the source link.
4. **No OpenAI API key** (owner: "for 4 no, you simply check the information online and do a research"). API price per picture and the largest API picture size come from online research only, with links.

## Work

- [x] 1. Collect the Gemini side: the accepted pictures for pages 1, 13, 17, the cover and `characters/seagull.jpg`, their tries and mistakes from `art.md`, and their pixel sizes.
- [x] 2. Draw the five in ChatGPT (free, owner's Chrome, new tab), up to 4 tries each; save every try to the scratchpad; record per try what was wrong, judged against the same rules.
- [x] 3. Keep drawing (extra pages from `story.md`) until the free limit hits; record pictures made, the message ChatGPT shows and when it resets.
- [x] 4. Research (web-research): ChatGPT free, Go and Plus picture limits; OpenAI API image price per picture at each size and quality; the largest size the app and the API return. Every number with its link and the date read.
- [x] 5. Score each picture 1-10 on prompt following, scale, character match to the sheet, and art quality; work out cost per usable picture (counting reruns) for Gemini Ultra (~£5 for 3 months), ChatGPT free, Go, Plus and the API; compare native pixel size against 1792×2400 and KDP's 300 dpi.
- [x] 6. Publish one private artifact page: side-by-side pictures, scores, tries and mistakes, cost table, resolution table, a recommendation. Write the findings and the page link into `docs/plan/notes/2026-12-07-chatgpt-vs-gemini.md`.

## Verification

- The page shows all five pairs, each ChatGPT try, and every number links its source or names the run that measured it.
- The free-limit count comes from a real run that ended on ChatGPT's limit message (quoted in the note).
