# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

### Slice 688: Dino: a book's spoken title, ending and "now, the story" line reading-only spelling

- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:191` cast path rebuilt as `<audio folder>/../../audio-cast.json` (reviews/s688-high.md #2)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:206` `SpokenSaysIn` throws on a non-string `say` (reviews/s688-high.md #3)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:191` magic strings where constants exist (reviews/s688-high.md #4)
- `tools/dino/premade-audio/test_premade_audio.py:289` the variants test does not test its name (reviews/s688-high.md #5)
- `docs/plan/slices/688-dino-spoken-piece-reading-spelling.md:30` the "fail on main" line was unchecked; now confirmed on `origin/main` by the implement agent (reviews/s688-high.md #6)
- `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs:102` an empty-string manifest `say` is reported stale (reviews/s688-medium.md #1)

### Slice 691: Dino: every touch keeps the grown-up lock open, and the Store gets 2 minutes

- src/Dino/DinoReader.Core/LockClock.cs:254 a second finger or button overwrites the remembered time (every Down replaces `_beforeTouch`) (reviews/s691-high.md #4)
- src/Dino/DinoReader.App/GrownUpMode.cs:104 `_previewOnTop` is cleared only through `ForgetPreviewPage`; Enter, Leave and Lock do not reset it (reviews/s691-high.md #5)
- src/Dino/DinoReader.App/GrownUpTouch.cs:47 the text-change mapper counts every `Text` mapping, not only typing (reviews/s691-high.md #6)
- src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs:92 the iOS touch watcher fails on the first finger lifted and is attached once to the window found at WillConnect (reviews/s691-high.md #7)
- src/Dino/DinoReader.App/GrownUpTouch.cs:28 `Log` builds its string in Release before the `#if DEBUG` inside it drops it (reviews/s691-high.md #8)
- src/Dino/DinoReader.App/GrownUpMode.cs:107 a reading page shown before the old preview leaves would keep the Store's time on a story; no flow reaches it (reviews/s691-medium-2.md #1)
- src/Dino/DinoReader.Core/LockClock.cs:232 coming back to the Store from UpdatePage or CloseQuestion keeps at most 30 s until the next touch (reviews/s691-medium-2.md #2)
- src/Dino/DinoReader.Core/LockClock.cs:256 a finger-up that never arrives leaves `_fingerDown` set; the worst outcome is an early lock (reviews/s691-medium-2.md #3)
- src/Dino/DinoReader.Core/LockClock.cs:229 `SetArea` clears the remembered touch even when the area is unchanged (reviews/s691-medium-2.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:82 `PointerCaptureLost` in the middle of a hold counts as an Up (reviews/s691-medium-2.md #5)
- .maestro/dino/lock-store.yaml:176 nothing proves the Part 4 tap loop lasts longer than the 20 s short time (reviews/s691-medium-3.md #1)
- .maestro/dino/lock-store.yaml:97 the scroll loops are sized by guess against 20 s (reviews/s691-medium-3.md #2)
- .maestro/dino/helpers/locks-by-itself.yaml:28 the helper cannot tell an early lock from an on-time one (reviews/s691-medium-3.md #3)
- .maestro/dino/lock-store.yaml:10 the marker `HOOK lock-seconds` also matches the `real` line (reviews/s691-medium-3.md #4)
- .maestro/dino/lock-store.yaml:213 a retry after a failure inside the reader fails with a misleading error (reviews/s691-medium-3.md #5)
- .maestro/dino/lock-store.yaml:270 on iOS a missing `left=120` marker only warns (reviews/s691-medium-3.md #6)
- .maestro/dino/lock-store.yaml:222 no wait or retry in the new flow is bounded against the 20 s short time on a very slow device (reviews/s691-medium-3.md #7)

### Slice 692: Dino: no phone notification pop-up when a story starts

- tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:65 guard scan for the notification permission has holes (four markers, only `src/Dino`, controller file skipped whole) (reviews/dino-no-play-notification-popup-high.md #3)
- src/Dino/DinoReader.App/OnboardingNotifyPage.cs:166 no test pins one `notify_ask` per answer and none for a closed page (reviews/dino-no-play-notification-popup-high.md #4)
- site/dino/privacy.html:89 "counted the same whatever the answer" then an answer-dependent count reads as a contradiction (reviews/dino-no-play-notification-popup-medium.md #1)
- .maestro/dino/ios-notify-ask-unlock.yaml (reviews/dino-no-play-notification-popup-flows-medium.md, 0 important, 5 small):
  - :107 the "no system dialog" check can't fail on iOS, which never had the play-time pop-up; `notify-ask-onboarding.yaml` on Android is the real guard.
  - :96 nothing shows that the second unlock reached the first-unlock code, so "not back at a second unlock" is weak proof.
  - :57 the menu tip after Not now is optional, and nothing asserts it stays away while the page is up.
  - :24 no clean-up when the flow fails.
  - :100 the 8 s wait isn't tied to the page's own retry loop.
