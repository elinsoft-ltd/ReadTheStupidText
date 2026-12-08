# ChatGPT vs Gemini for Dino book pictures (2026-12-07)

Slice 534. Comparison page (private): https://claude.ai/artifact/SjMuZCmDtFszjna7t4KJb7

## Result

- **Prompt following:** ChatGPT (Free plan, Elinsoft account, "ChatGPT Images 2.6") drew the cover, pages 1, 13, 17 of *Happy Birthday Seagull* and the Seagull sheet in **7 tries, 4 of them right** (cover 2, page 1 1, page 13 2, page 17 1 not right, sheet 1). Gemini's tries for the cover and pages 1, 13, 17 in `art.md` total about **21 for 4**, and two accepted pictures kept faults (cover lit flames, page 1 Seagull scale, page 13 mixed outfits).
- ChatGPT's only repeated fault: feet below the 73% line on a first try (cover, page 13); one retry line fixed it. Page 1 drew the sail open, not furled.
- **Faults the owner found that I missed (2026-12-07):** page 17, Seagull holds her plate with a hand under her wing (so page 17 is not right; it needs a retry); page 16 (an extra page, one try), Seagull drawn as big as Kathryn and Polly. Page 1 and the book's Gemini page 1 differ in layout and look: each picture was a new chat given only the character sheets, never the book's finished pages, so ChatGPT picks its own framing and painting style each time.
- **Back cover (extra page, one try):** an orange-red lump on Seagull's face above the beak, found by the owner; I had zoomed on it and missed it. My checks miss small anatomy faults in these pictures, so the ChatGPT scores above are too generous.
- **Style (owner, 2026-12-07):** the owner likes ChatGPT's page 1 layout, but it looks like an oil painting (thick, opaque paint, strong texture) while the book's Gemini pages look like light watercolour. The house style line asks for "soft watercolour and coloured pencil". Next test: redraw or restyle page 1 with a finished Gemini page attached as the style to copy.
- **Scores (mine, average of prompt / scale / sheet match / art, 1-10):** cover Gemini 7.0, ChatGPT 8.8; page 1 6.3 vs 8.5; page 13 6.3 vs 8.8; page 17 7.0 vs 7.3 (lowered after the owner's catch); Seagull sheet 8.3 vs 8.3 (Gemini's 8 poses beat ChatGPT's 3 for a reference sheet).
- Prompts were rebuilt from `art.md` and `prompts.md`; the exact Gemini prompts were not recorded.

## Limits and cost

- **ChatGPT Free, measured:** 25 pictures (12:05:17 to 12:42:44), the 26th refused: "You're out of images. Upgrade to Plus to ... up to 300 advanced images per day, or try again tomorrow at 12:05 PM." The window is 24 h from the first picture.
- **Go:** $8/month (https://openai.com/index/introducing-chatgpt-go); "higher limits ... image generation" (https://help.openai.com/en/articles/11989085-what-is-chatgpt-go). "10x Free" seen only in a search snippet, not on a page.
- **Plus:** 300 advanced pictures a day per ChatGPT's own limit message; price not read this run.
- **OpenAI API:** gpt-image-1 (shut down 2026-10-23) high portrait $0.25, max 1024×1536 (https://developers.openai.com/api/docs/models/gpt-image-1). Current GPT-Image-2.5 is $30 per 1M image output tokens, no per-picture price (https://developers.openai.com/api/docs/models/gpt-image-2.5-sunburst).
- **Gemini API Nano Banana Pro:** $0.134 at 1K/2K, $0.24 at 4K (https://aistudio.google.com/docs/pricing).
- **Gemini Ultra:** compute-based limits, 5-hour refresh, weekly cap (https://support.google.com/gemini/answer/16275805); no picture count published.
- A 20-picture book: about 28 ChatGPT tries (2 free days) against about 105 Gemini tries.

## Resolution

ChatGPT returns 1086×1448 (sheet 1774×887) against Gemini HD 1792×2400. At the book's page size that is about 126 dpi against 208; reaching KDP's 300 dpi needs a 2.4× upscale instead of 1.44×.

## Recommendation

Draw with ChatGPT, keep Gemini Ultra for now. Before switching the pipeline, print one upscaled ChatGPT page in a KDP proof to check the 2.4× upscale.
