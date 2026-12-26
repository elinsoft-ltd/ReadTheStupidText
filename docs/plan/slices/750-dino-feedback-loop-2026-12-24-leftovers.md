### Slice 750 — Dino: leftovers of the 2026-12-24-0033 night
**Product:** Dino

*Planned (2026-12-25, from the feedback loop of that night). No outside waits.*

**Untried:** none

**Analytics:** none: record keeping, a picture fit and a text check; no new screen, button or choice.

**Touches:** `docs/plan/small-findings.md` (over 20 lines), `docs/plan/unverified.md` (under 20 lines), `docs/plan/slices/444-dino-iphone-duo-store-screenshots-and-preview.md` (under 20 lines), `src/Dino/DinoReader.App` (under 20 lines), `tools/dino/promo/store` (under 20 lines)

**Why.** Four audit agents and one verifier read the night's sessions; these items had no record. Note: `docs/plan/notes/2026-12-24-0033-feedback-loop.md`.

**Work items**

1. [ ] iPhone Duo shelf: the second row of covers loses about 11 px of 346 under the tab bar (seen in the Slice 444 session). Reproduce on the simulator and fix, or record that it is gone.
2. [ ] Slice 444 store pictures: the text on the outer-screen picture 3 is English in every language. Make it follow the language; no store push.
3. [ ] Slice 444: the VoiceOver, TalkBack and Android record-flow checks left open in the slice file get lines in `docs/plan/unverified.md`, or are run.
4. [ ] Slice 714: small, Korean and Chinese captions under the covers are only in its follow-up list. Check them on a phone and fix what is unreadable or breaks badly.
5. [ ] `docs/plan/small-findings.md` has about 280 bullet lines. Take the open Dino lines that Slices 704, 719 and 746 do not hold (the sections added after 2026-12-23 first), fix them here or move them into lettered parts, and delete the RTST-only ones.
