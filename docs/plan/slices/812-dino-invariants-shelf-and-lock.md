### Slice 812 — Dino: the shelf and lock invariants, written down and checked against the app
**Product:** Dino

*Cleanup check 2027-01-02: keep open, not started. ClaudeSkills Slice 631 part A is not built (no merged PR; no `skills/read-invariants` on its `origin/main`), so the wait stays. Slice 805 merged (#2977), so four rows of the 2027-01-01 table are out of date (see the note under it). Checked work items 2 and 4; items 1 and 3 not re-read against the app.*

*Planned 2027-01-01.*

**Starts after:** ClaudeSkills Slice 631 part A. It writes the file in that part's format and checks it with that part's script.

**Untried:** none

**Analytics:** none: a document and tests, nothing a user sees changes.

**Touches:** `docs/invariants/dino-reader.md` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/InvariantTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)

#### The owner's words (2027-01-01)

"I am thinking of adding some business rules and invariants to my projects. ... The ones I have in mind for the dino reader so far are:
1- The shelf:
 A- it is for kids!
 B- only books that are selected by the parents go there. nothing else
 C- the actions on the shelf (other than reading) is only accessible after parents gate
2- The lock:
 A- the aim is for it to be easy to unlock for parents, while imposible for small kids
 B- multiplying, deviding and anything above 50 is hard for people
 C- we should differentiate between parents device, vs childs device. as such, or parents device, a simple biometric should let them pass. on childs device, we need something that is not kids biometric, but still usable.
 D- When a parent is unlocking the device, it should remain unlocked while they are working with it, but should be easily locked for the kids."

Later the same day, on being shown that a child can today change the shelf language, open the Playlists tab, preview a store book and download an owned one:

"Shelf C: only reading without the gate: changing shelfs lauguage is expected, so add it to the available ones. downloading an owned book or previewing shit is not allowed for kids. Playlist is a part that I am uncertail about. but that is not shelf, so I am not why it is there. 1 thing about the playlist is that they should not be able to do any actions other than listening to them there. the kids should not be able to change the playlists.
I will figure out the biometric one"

On how they are kept (one file per product, only the owner changes one, three kinds, each checked against the app when written, a break stops the work): "agree with all of them" (ClaudeSkills Slice 631, decisions 1 to 7).

#### Read on 2027-01-01 (origin/main 0194f3f2c; code on `main`, not the released builds)

| Name | Kind | Today | What shows it |
| --- | --- | --- | --- |
| Shelf A | goal | holds by design | locked at every start, no price on the child's side (`src/Dino/DinoReader.Core/ShelfBooks.cs`, `ShelfCover`) |
| Shelf B | rule | not yet true | the child's shelf adds every store book (`src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `ChildShelfTiles`); Slice 805 fixes it (PR #2977 open) |
| Shelf C | rule | partly | while locked, Store and Settings only hint (`CornerTabs.cs:9,30`) and reorder needs an unlock (`GalleryPage.xaml.cs:1753`); a child can change the shelf language (`:184`; allowed, by the owner's later words); a child can still preview a store book and download an owned one (`ShelfBooks.cs`, `ShelfTap`; both not allowed) |
| Playlists A | rule | not read yet | a child can open the Playlists tab while locked (`CornerTabs.cs:17`); what a child can change there was not read |
| Lock A | goal | cannot tell from code | the gate is a 1 second hold (`HoldTracker.cs:9`), then an addition in digits with an answer of at most 50 (`GateChallenge.cs:13-23`) |
| Lock B | fact | the gate follows it on `main`, not released | addition only, at most 50 (Slices 803 and 807, merged, not released); installed apps still ask a multiplication in words (Decision 182) |
| Lock C | rule | not yet true | no biometric or device-role code in `src`; Slice 826 (planned 2027-01-01) plans the parent's choice of ways (face or fingerprint, passcode, hold and a sum); telling a child's device from a parent's is still not planned |
| Lock D | rule | holds | no timer; it locks on a lock tap, on opening a story, after buying, or when the app goes to the background (`LockVisit.cs`, `LockCloseDetail`; Slice 774) |

*2027-01-02 (origin/main f0cbb201c), out of date in the table above:*
- *Shelf B: Slice 805 merged as #2977, in `dino-v1.152.11`. The child's shelf is `ShelfBooks.Own`, the family's books only.*
- *Shelf C: its two named gaps are gone with Slice 805 (no tap on the shelf previews or downloads; `ShelfTap` is removed; previews start from a Store book page). Whether the whole rule holds is item 1's read.*
- *Lock B: Slices 803 and 807 are now in release tags (`dino-v1.152.11`); what each store serves in production was not checked.*
- *Lock C: Slice 826 part A merged (#3058), so `src` has the phone's face, fingerprint or code box. Telling a child's device from a parent's is still not planned. Part D merged as #3080 (f5b644979, not released from that merge).*
- *Lock A: the lock opens by the ways that are on (face or fingerprint, passcode, hold and a sum; Slice 826 part D). Nothing saved means the hold and the sum, and until part E a family cannot choose, so the row now describes that default only.*

The same rules are spread today over `docs/plan/decisions.md` (182 the lock, 183 the shelf) and `src/Dino/DinoReader.App/CLAUDE.md:93`.

#### Decisions (by the planning session)

1. The file holds the owner's sentences exactly as written above, spelling included. Nothing is added to them.
2. Kinds as in the table. Lock C is one entry with both halves (parent's device, child's device).
3. A rule that holds gets a test in `InvariantTests.cs` that fails the build when it breaks; where an existing test already proves it, the entry names that test and no second one is written. A rule that is not yet true gets `Test: none yet: <slice or reason>`.
4. Shelf C is written with the owner's two sentences, the first and the later one: reading and changing the shelf language need no gate; downloading an owned book and previewing do.
5. Playlists get their own section with one entry, Playlists A, in the owner's words: "they should not be able to do any actions other than listening to them there. the kids should not be able to change the playlists." Whether the Playlists tab belongs where it is stays open (owner: "a part that I am uncertail about"); nothing is written about its place.
6. What needs building is not planned here. Shelf C (no download, no preview for a child) and Playlists A (if a child can change one today) become one *Outstanding work* line asking for one planning pass, which must settle what a child sees when the tap does nothing. Lock C waits for the owner (owner: "I will figure out the biometric one") and gets a line saying so. (2027-01-02: the owner's Slice 826 now plans the unlock ways; the line says only the child's-device half is open.)
7. Android and iOS: the shelf and gate rules live in shared code (`DinoReader.Core`), so one test covers both; Verification runs it once and names both platforms' builds.

#### Work

- [ ] **1.** `docs/invariants/dino-reader.md` with the sections "Shelf", "Lock" and "Playlists" and the eight entries (Shelf C with both of the owner's sentences; for Playlists A, read first what a child can change in the Playlists tab while locked), in the format of ClaudeSkills Slice 631 decision 8: name, `Kind:`, `Owner's words:` (quoted, dated 2027-01-01), `Why:`, `Today:` (re-read on the day it is written, not copied from the table above), `Test:`.
- [ ] **2.** Tests for the rules that hold on that day. Lock D: name the existing `LockVisitTests.cs` cases, add only what is missing. Lock B as the gate follows it: no multiplication or division and no number above 50 in any generated question (beside `GateQuestionTests.cs`). Shelf B: nothing but the family's books on the child's shelf. Slice 805 merged (#2977, read 2027-01-02), so no `none yet`; `ShelfBooksTests.cs` already has `A_family_of_two_books_gets_two_tiles_whatever_the_store_lists` and `The_shelf_never_reads_the_stores_list_to_add_tiles`, so name them (decision 3) and add only what is missing.
- [ ] **3.** `src/Dino/DinoReader.App/CLAUDE.md`: one line pointing to the file, so a session working on the shelf or the lock reads it.
- [ ] **4.** For the index pass, two lines for *Outstanding work*: "Shelf C and Playlists A are not yet true: plan one slice (a child can download an owned book and preview a store book; and whatever item 1 found a child can change in a playlist)" and "Lock C is not yet true: the owner is working out the unlock for a parent's device and a child's device (owner, 2027-01-01: 'I will figure out the biometric one'); no slice until then". Since 2027-01-02 the second line reads instead: "Lock C is not yet true: Slice 826 plans how a parent unlocks (face or fingerprint, passcode, hold and a sum); what differs on a child's device is not planned". Since 2027-01-02 (Slice 805 merged) the first line names no preview or download gap: it lists only what item 1 finds still untrue in Shelf C or Playlists A, and is left out when both hold.

**Verification:** `node ~/.claude/skills/read-invariants/invariants.mjs check docs/invariants/dino-reader.md` passes; `list` prints eight entries with their kind and today's state; the new tests pass, and one of them is shown to fail when its rule is broken on purpose in a scratch change.
