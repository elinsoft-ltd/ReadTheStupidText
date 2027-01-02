### Slice 823 — Dino: Back on the Sonos link screen does not go back to the Sonos app
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** `screen` `sonos_link:result_cancelled` (new action beside `result_returned`): the person left the link screen and went back to the Sonos app without connecting. With a test that it fires, and its line in the event catalogue.

**Touches:** `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/SonosResult.android.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkWiringTests.cs` (over 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines)

**Kind:** bug

#### Where it was found

Slice 766, Android emulator x86_64, e228a417b, 2026-12-29, twice. Board card `readthestupidtext/slice-766/bug-back-twice-no-result`.

#### Evidence

- `D:/ReadTheStupidText-worktrees/run-all-waves/2026-12-28-1931/s766/item4-emulator/` (`D2.log`, `D2-back1.png`, `D2-back2.png`): after Back, Dino stays open and the calling app gets no answer that the person cancelled.
- Likely cause (read from the code): `SonosLinkPage.xaml.cs` returns an answer (`ReturnResultAsync`) only after a finished Connect.

#### How to see it

Start the link with the test caller in `tools/emulator/sonos-caller` and press Back on Dino's Sonos screen.

#### Work

- [ ] **1.** When a Sonos app opened Dino for an answer, Back on the Sonos link screen answers "cancelled" and closes that window, so the person is in the Sonos app again. Dino opened from its own icon is unchanged: Back never closes it by surprise (Decision 169).
- [ ] **2.** iPhone: read what Back (or the close button) on the same screen does when Sonos opened it, and make it go back to Sonos the same way, or write here why the system already does it.

**Verification:** on the emulator with `tools/emulator/sonos-caller`, one Back gives the caller a cancelled answer; a finished Connect still gives its normal answer; Dino opened from its icon keeps its Back behaviour. iPhone: the simulator or the line goes on `docs/plan/unverified.md`.
