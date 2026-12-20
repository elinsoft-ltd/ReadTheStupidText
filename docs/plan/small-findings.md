# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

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
