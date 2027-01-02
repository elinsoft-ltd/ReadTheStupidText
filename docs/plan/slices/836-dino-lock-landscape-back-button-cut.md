# Slice 836 — Dino: the grown-up lock cuts "Back to my books" on a phone held sideways
**Product:** Dino

*Plan cleanup 2027-01-02: keep open, item 1 not built (no `GatePage*` change on `main` since 557e7c4ff). No wait; no open claim PR. From code, not run: the sum step already scrolls inside the card (`GatePage.xaml.cs` line 111 sets `CardScroll` to Vertical), so the button is likely reachable by scrolling; the Verification line still asks for it whole. Draft PR #3080 (Slice 826 part D) edits the same `GatePage*` files, so build on top of it or check the sum screen again after it merges.*

*Planned 2027-01-02 from the night's live checks.*

**Order:** built together with Slice 830 part B, after Slice 826 part D, because all three edit the same lock screen.

**Untried:** none

**Analytics:** none: only the layout of an existing screen changes

**Touches:** the grown-up lock page's layout (`src/Dino/DinoReader.App/GatePage*`)

**Seen:** S21, debug build of 557e7c4ff, phone in landscape, the sum screen: only the top edge of the button under the keypad ("Back to my books") shows at the card's bottom. Portrait is whole. Whether the card scrolls was not tried.

## Work items

- [ ] **1.** Make the button whole (or clearly reachable) on the sum screen in landscape on a phone, with a layout check. Android and iOS.

*Built in cloud batch s830b-batch1 (no device run, item 1 stays open):* on the short card the pad's rows take the room left after the bars, the chrome and the text size (`GateLayout.ShortKeyHeightFor`, floor 40 dp) so "Back to my books" sits under the pad; the card also has a height bound and scrolls. Not yet verified: the S21 in landscape, and iPhone.

**Verification:** the lock on the S21 in landscape shows the whole button.
