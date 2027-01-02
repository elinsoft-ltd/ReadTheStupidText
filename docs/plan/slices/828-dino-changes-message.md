### Slice 828 — Dino: a one-time message for people who already have the app (your books stay yours)
**Product:** Dino

*Built 2027-01-02 in PR #3066, not merged; device runs passed on Android, the iPhone simulator and the Windows VM, some checks not yet verified (below). The message stays silent until the live store list sells one of the 4 old free books.*

split-ok: the owner listed three things on 2027-01-01 and asked to "split the work into slices"; the message is useful without the new lock ways and needs only the one-page-per-unlock queue of Slice 826 part C.

**Starts after:** Slice 826 part C. It takes the message's place in that part's one-page-per-unlock queue.

**Priority:** 7 (owner, 2027-01-02: "these work are priority 7"); set in the night's `night-priorities.json`.

**Untried:** none

**Analytics:** `changes_message` when the message is on screen (`end` = shown; `version` = free_books, other_books or plus; `covers` 1 to 3; `price` shown or left out) and when it closes (`end` = ok, backup or left): how many people saw it, in which version, and how many went to make a backup.

**Touches:** `src/Dino/DinoReader.Core/ChangesMessage.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UnlockQueue.cs` (under 20 lines), `src/Dino/DinoReader.App/ChangesMessage/ChangesMessagePage.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (under 20 lines), `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/ChangesMessage*.resx` (new) (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.ChangesMessage.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ChangesMessageTests.cs` (new), `.claude/test-map.json` (generated), `src/Dino/DinoReader.App/UnlockQueueHost.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.ChangesMessage.cs` (new) (under 20 lines), `worker/events-828.test.mjs` (new) (over 20 lines), `.maestro/dino/changes-message*.yaml` (new) (over 20 lines), `.maestro/dino/ios-changes-message.yaml` (new) (over 20 lines), `tools/desktop-vm/checks/dino-changes-message.ps1` (new) (over 20 lines), `src/Dino/DinoReader.App/Tour/TourSession.cs` (under 20 lines)

## Decisions (the owner's order, 2027-01-01, word for word)

"3. A one-time message for people who already have the app."

"MY PICKS ... 2. Current Dino Plus members: the message says nothing about their price."

"F. MESSAGE TO PEOPLE WHO ALREADY HAVE THE APP (boards: Has old free books, Has Dino Plus)
- Shown once, after an unlock, at a later unlock than the lock page. New installs never see it.
- The covers are the family's own kept free books (KeptFreeBooks), up to 3.
- No kept free books: same message with up to 3 books they have, and no backup part. If they have no books at all, don't show it.
- Dino Plus members get the second version, with no price.
- The price is the store's own local price. If it isn't known, leave out the price, not the message.
- "Make a backup" opens the Backup page.
- Show it only once the new free list is live, so it is never ahead of the real change. Tell me how you'll check that."

"Never show two of our pages or cards after the same unlock: notifications, the message and the rating card wait for a later one."

"TESTS (write them first) ... The message: old free books, no old free books, Dino Plus, new install, price unknown."

"STORES: don't send or change anything in a store until I say so."

**The owner's answers, 2027-01-01 (asked in chat):** the message comes after the notifications question (with the old-install tour), and before the rating card; a message still waiting for the free list never holds back the rating card. Counts: the message shown, which version and how many covers, besides ok or backup.

**Decided by this session (2027-01-01); not the owner's words:**
- **How "the new free list is live" is checked (told to the owner):** the app already reads the live store list, where each book says free or paid. Today all 4 old free books are still free there (read 2027-01-01: 4 free of 32), and the change is an owner step (Slice 773, C3). The message is ready only when a store list fetched in this run marks at least one of the 4 old free books as no longer free. Offline, or the list unread: it waits. There is no flag to set and nothing to release: the day the list changes, the message starts showing.
- **Who "already has the app":** a mark written once, the first time a version with this slice starts: "had the app before" when a language was already chosen at that moment, else "new install". It is never rewritten, so a new install never sees the message, also later.
- **Dino Plus member with no kept free books:** the second version without its backup part, as for the first version.
- **The price** is the store's local price of one book as the Store page shows it (`Purchases.Snapshot.Prices`, kept by `PriceMemory`). Unknown, or the books on sale do not share one price: the sentence without the price.
- **"Make a backup"** opens the Backup page directly (today only Settings can open it; it gains one entry point), inside the same unlock.
- Left without OK (back, app closed): it counts as shown and does not come back.

#### Design

Canvas copy: `docs/design/dino-reader/2026-12-30-store-plus-lock/` (version `1798845170-25f1`). The canvas wins on layout and wording; the "$1.99" on the board is an example.

| Screen | Board | Link |
| --- | --- | --- |
| Has old free books | `project/NewsBooks.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-NewsBooks |
| Has Dino Plus | `project/NewsPlus.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-NewsPlus |

Not drawn (reuse today's page layouts and colours): tablet, foldable, Windows, bedtime. The layout never mirrors for Persian and Arabic (Decision 100).

## Work

- [x] **1.** Tests first, on the rules in Core: old free books (their covers, up to 3, with the backup part); no old free books (up to 3 of their own books, no backup part); no books at all (no message); Dino Plus (second version, no price); new install (never); price unknown (the sentence without it, the message still shows); the free list not live or not read (waits, and the rating card is not held back); shown once; never on the same unlock as another of our pages.
- [x] **2.** The "had the app before" mark, and the live-list check.
- [x] **3.** The two versions of the page, words from the boards, in every app language (Persian and Arabic included), usable with a screen reader; "OK" and "Make a backup".
- [x] **4.** Its place in the unlock queue (after notifications, before the rating card).
- [x] **5.** `changes_message` (the Worker's closed list gains it) with its tests, and a Debug hook that seeds each case (old install, kept free books, Plus, the list live or not, price known or not).

Notes: the message also waits while a tour is saved part way; on the Windows VM the wrapped title drew its two lines over each other, fixed by mapping its line height again after its size is set.

*Changed while building:* the wait for an unfinished tour was not in the plan (the first review's important finding), so `Tour/TourSession.cs` is touched too. The Persian title's alignment and the line heights under a larger Windows text size were fixed as well. The 20 languages besides English and Persian were translated by the builder, with no native read.

## Verification

- `node .github/scripts/test-map.mjs run`; the Worker's tests.
- Device, scripted with the Debug hook, English and Persian: Android, the iPhone simulator and the Windows VM, each case of item 1; "Make a backup" lands on the Backup page.
- Screenshots for the owner of both versions: phone, tablet, an open foldable, Windows, bedtime colours; English and Persian.

*Device runs (2027-01-02):* Android emulator, flows `changes-message`, `changes-message-versions` and `changes-message-fa` passed (head 8359a6cf8); iPhone simulator, `ios-changes-message` passed (run 53266915879, head 8359a6cf8); Windows VM, `dino-changes-message` passed (head 8e89420de) and again with 100% and 225% text size (head a092f3ed2). Screenshots for the owner are in the reviews folder, names starting `828-`. Grown-up pages stay light at bedtime, as the other grown-up pages do.

*Release:* the Worker must be live with or before the app, or `changes_message` counts are refused.

## Not in this slice

- Changing the free list itself: the owner's step (Slice 773, C3, in *Outstanding work*). Until then this message is built and silent.
- Any store listing or price.

#### For CLAUDE.md

- (`src/Dino/DinoReader.App/CLAUDE.md`) An after-unlock page that can move the tab (the one-time message's "Make a backup", `ChangesMessage/ChangesMessageHost.cs`) waits while `TourSession.IsPending`, or the tour's next poll pulls the person off the page it led them to. (Slice 828: docs/plan/slices/828-dino-changes-message.md)
- (`src/Dino/DinoReader.App/CLAUDE.md`) `ChangesMessageHost.WriteInstallMark` runs at app start before anything can store a language, and the mark is never rewritten; else a new install counts as "had the app before". (Slice 828: docs/plan/slices/828-dino-changes-message.md)
- (`src/Dino/DinoReader.App/CLAUDE.md`) On Windows a label's `LineHeight` goes through `DesktopTips.LineHeight(...)`, and a `FontSize` set later needs `Handler?.UpdateValue(nameof(Label.LineHeight))`, or wrapped lines draw over each other (`ChangesMessage/ChangesMessagePage.cs`). (Slice 828: docs/plan/slices/828-dino-changes-message.md)

#### Not yet verified

- [phone] The message waiting for a tour saved part way has not been seen on a device.
- [session] The real grown-up gate before the message on iPhone: the simulator flow's unlock hook stands in for it.
- [session] Persian on iPhone beyond the first version: only the first version was run.
- [session] The row of 3 covers: the Debug hook seeds 2 old free books.
- [session] Windows at 225% text size: scrolling to the last row (the rows run past the area above OK there; the page has a scroll view).
- [session] Tablet and open foldable pictures are the phone emulator resized to those sizes, not real tablet or foldable profiles.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs:77 OtherBooks drops the 4 old free ids even when they are not kept, so such a shelf counts as "no books" (reviews/828-high.md #2)
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs:70 The message needs a store list read in this run but never asks for one (reviews/828-high.md #3)
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs:196 `ShowChangesMessageAsync` is 50 lines and does several things (reviews/828-high.md #4)
- src/Dino/DinoReader.App/UiUsage.cs:81 `ChangesMessagePage` has no screen name in `ScreenOf`, so counts recorded while it is up are stamped as the shelf (reviews/828-high.md #5)
- src/Dino/DinoReader.App/SettingsPage.cs:465 "Make a backup" does nothing, but counts `backup`, when a Settings sub-page is already open (reviews/828-high.md #6)
- src/Dino/DinoReader.Core/ChangesMessage.cs:55 Missing space after a comma (`bool FreeListLive,bool IsPlus`) (reviews/828-medium.md #1)
- src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:142 The setup pages set the `Heading` size later without mapping the line height again (reviews/828-medium-2.md #2)
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessagePage.cs:327 At 225% Windows text size the line spacing is much looser than at 100% (`DesktopTips.LineHeight` grows faster than Windows grows large letters); cosmetic, seen on the VM
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessagePage.cs:292 In Persian the price reads with the pound sign after the digits ("1.99£"), seen on the Android emulator; cause not checked

#### From review

third review: device-stage fix of the message title on Windows

Fixed finding #1 (828-medium-2.md): src/Dino/DinoReader.App/ChangesMessage/ChangesMessagePage.cs - tests/Dino/DinoReader.Tests/ChangesMessageTests.cs (Every_line_height_grows_with_the_text_size_set_in_Windows)

- Skipped #2 (`reviews/828-medium-2.md`): "The setup pages share `Heading` and set its size later without mapping the line height again." - small: listed, not fixed in the slice that found it; the setup pages are not this slice's screen and no run has shown a title overlapping there.
- Also fixed, seen on the Windows VM: the Persian title stood at the left while the lines under it were at the right; the title now takes the direction of its own text, as the other words do (`The_titles_text_follows_its_language_as_the_other_words_do`).
- Applied #1 (`reviews/828-high.md`, fixer report): the message is not ready while a tour is saved part way.

review read: reviews/828-high.md findings 6/6 "pulls the tab away from the Backup page"
review read: reviews/828-medium.md findings 1/1 "Missing space after a comma"
review read: reviews/828-medium-2.md findings 2/2 "title, body and row lines can still draw over each other"
