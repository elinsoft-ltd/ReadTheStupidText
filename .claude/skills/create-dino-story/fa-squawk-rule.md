# Farsi: Seagull's "Squawk" is always «اِسکواک»

Owner, 2026-12-15 (Destination Seagull Island read): "I dont like it that we translated Squawk to ghaagh! why not squawk like in english", then, asked whether to change the earlier books: "yes. Add a rule in your translation to call it squack allways."

## Work

1. `.claude/skills/create-dino-story/fa-glossary.md`: one row in the words table: English `Squawk! (Seagull's call)`, Farsi `اِسکواک!`, wrong form `قاق` (never, in any book), sounds like "Eskwāk", the owner's words and date. If a sound-word rules row fits better, put it there; one rule, no duplicate.
2. Replace every Farsi «قاق» that stands for "Squawk" with «اِسکواک», keeping the punctuation style the line has (`قاق قاق قاق!` → `اِسکواک! اِسکواک! اِسکواک!`; `قاق!` → `اِسکواک!`; `قاق قاق قاق.` → `اِسکواک، اِسکواک، اِسکواک.`), in:
   - `content/dino/happy-birthday-seagull/translations/fa.json`
   - `content/dino/love-from-seagull-island/translations/fa.json`
   - `content/dino/x-marks-the-treasure/translations/fa.json`
   Both the bare line and its `‖ said Seagull` tagged line. Change nothing else. Other languages (Arabic «قاق» etc.) are out of scope.
3. Re-render only the changed Farsi clips of those three books (`tools/dino/premade-audio`, Farsi only, batch mode that honours `batch-state.json`, never `render_all.py` for one language), then `build-listen-all` for each, `check-audio` with no gap, `check <stem> --stage text`.
4. Store books: no stamp. The merge uploads them (standing approval).
