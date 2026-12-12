### Slice 607 — Dino: a cover skill for front and back covers (series design, or 5 ideas to pick from)
**Product:** Dino

*Built 2026-12-11, merged as PR #1864 (3d48ee2c3); no real cover run done with the skill yet.*

*Changed while building:* `.claude/skills/dino-cover/SKILL.md` has series mode (the Seagull design) and ideas mode (5 ideas, an owner page with Accept/Change per idea), and the back-cover rules moved in. The cover text is removed from `create-dino-story` (`SKILL.md`, `prompts.md`) and from `.claude/agents/dino-story-illustrator.md`; those now point to the new skill. `CLAUDE.md` has one line under *Where the rules live*.

*From review:* none; Markdown-only change, and the gate gives Markdown files no review.

**Touches:** `.claude/skills/dino-cover/**` (new), `.claude/skills/create-dino-story/SKILL.md`, `.claude/skills/create-dino-story/prompts.md` (*Cover*, *Back cover* and the cover lines of *Draw with ChatGPT* move to the new skill), `.claude/agents/dino-story-illustrator.md` (covers no longer drawn in `pages` groups), `CLAUDE.md` (one line under *Where the rules live*)

**Why.** The owner, 2026-12-11: "the illustration skill is about making the internals work, should I have a new skill for the front and back cover? the front cover should be elegant and it is fine to have an text in it, there is no need for it to have 30% empty in the bottom. It matters that it has the main characters of the story in it and a good way to present the name of the book and the authors name." Examples the owner gave: the Harry Potter (Bloomsbury) covers (a scene from the story, the title lettering carries the mood, colours easy on the eye), *Project Hail Mary* (the title's A drawn as a triangle for the alien and the mystery), *Guardians of the New Moon* and *Where the Dragon Waits* (main characters large, hand-lettered title). "in the case of the seagull series, we should keep the same design, so reuse the same as happy birthday, but for the others when I ask you to generate a cover for me, come up with 5 different ideas and show them to me, ask to pick 1 or refine it."

**Decisions** (the owner's words above):
- A front cover may carry text: the title and the author's name, laid out as part of the design. The pages' 32%/27% bottom-strip rule never applies (already true since 2026-12-10).
- It shows the story's main characters, large, in a scene from the story; the lettering (font, colour) fits the story's mood and reads well on its background.
- **Series books reuse the series design.** Captain Kathryn and Seagull: the Happy Birthday Seagull cover (navy ribbon banner with the title in gold serif capitals, a small white seagull above it, the author between two thin lines at the bottom). No ideas round for a series book.
- **Any other book: 5 different cover ideas first**, shown to the owner on one page (a small picture each, with a one-line idea: scene, lettering, colours), the owner picks one or asks for a change; only the picked idea is drawn at full size and finished.
- The back cover moves into the same skill with its existing rules (whole scene, no words, open middle for the credits).

**Work:**
- [x] 1. Write `.claude/skills/dino-cover/SKILL.md`: series mode and ideas mode as above, the lettering guidance (the owner's examples), the ChatGPT prompt for a titled cover, the check list (characters match the sheets, text spelled exactly, finish matches the book's pages), the high-res copy, installing `cover.jpg`, `cover-thumb.jpg`, `high-res/cover.jpg` and the back cover, and the owner page with Accept/Change per idea.
- [x] 2. Record each series' design in the skill (Seagull series: the Happy Birthday Seagull cover, which elements and words).
- [x] 3. Move the cover and back cover text out of `create-dino-story` (SKILL.md, prompts.md) and the illustrator's `pages` groups; `create-dino-story` points to the new skill for covers.
- [x] 4. Add the skill line to `CLAUDE.md` *Where the rules live*.

#### For CLAUDE.md
- `.claude/skills/dino-cover/SKILL.md` — front and back covers of Dino books: the Seagull series reuses the Happy Birthday Seagull design; any other book gets 5 cover ideas on one owner page (Accept/Change), and only the picked idea is drawn at full size. `create-dino-story` and the illustrator no longer draw covers. (Slice 607: docs/plan/slices/607-dino-cover-skill.md)

#### Not yet verified
- [owner] No real cover run has been done with the skill yet: the 5-ideas page and the series cover have not been drawn from it.
- [owner] The 5-ideas Artifact page has no builder script; it is described in prose and reuses the existing click rules, so it has not been built or clicked.
