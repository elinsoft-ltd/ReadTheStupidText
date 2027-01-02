# Analytics events, Slice 826 part F

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `lock_method_set` | detail `<ways>:<default>:setup` (the words of part E; where is `setup` here); no book | once, when Continue on the setup lock step has asked the phone's box and Make a passcode and saved the ways; never for a Continue that stayed on the page (a box that did not match, Make a passcode left) and never because the page was only shown | which ways new families allow and which one they make the default | 826 |
| `lock_ways_page` | detail `setup:shown` or `setup:continue`; no book | `setup:shown` when the setup lock step is first shown; `setup:continue` when Continue has saved and setup goes on. There is no `setup:left`: the step has no Back, so nothing leaves it but Continue | how many new installs reach the step and how many finish it | 826 |
| `intro_step` | detail `lock:tried` (the step's name `lock` is new on the Worker's list); no book | when the lock step is done, right after `lock_method_set` | where in the first run people stop, with the lock step between voice and notifications | 826 |
| `tap` | screen `grown_up_lock`, controls `continue` (Continue, also Enter on Windows), `toggle` (the three switches) and `pick` ("Make default") | each press on the step | which switches and buttons are used in setup | 826 |
| `screen` | `grown_up_lock:shown` | the setup lock step appears (the Settings page uses the same screen name; `lock_ways_page` carries `setup` or `settings`) | how many see the step | 826 |
| `gate_passed`, `gate_wrong_answer` | unchanged; origin `other` and method `sum` | iPhone only: the hold and the sum asked at Continue while Face ID is on, before Apple's box | how many iPhone setups pass the sum | 826 |
| `passcode_shown`, `passcode_set` | unchanged; the place `setup` already exists | Make a passcode opened from Continue on the setup step | how many make or skip a passcode in setup | 826 |

Worker note: `lock` is added to `INTRO_STEPS` in `worker/events/lists.ts` and to `IntroSteps.Onboarding` in the app (`UsageEventTests` keeps them equal), with a test in `worker/events.test.mjs`; `setup:shown` and `setup:continue` were already accepted by part E's words. The Worker must be deployed with the new step name before an app that sends it is released, through the release pipeline only. No event carries the passcode, a number typed or anything about a face or a finger.
