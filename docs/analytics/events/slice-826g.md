# Analytics events, Slice 826 part G

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `lock_ways_page` | detail `update:<end>`: end `shown`, `continue` or `left`; no book | the page after the update is shown (`update:shown`, once per time it opens); Continue saved the ways (`update:continue`); it was left with nothing saved by Back, Esc or because the lock closed (`update:left`). Each end counts once | how many people who already have the app see the page, and how many finish it or leave it | 826 |
| `lock_method_set` | detail `<ways>:<default>:update`; the words are those of part E; no book | Continue on the page saved the ways (after the phone's box and Make a passcode, a switch turned off because the box was cancelled or the passcode skipped is not counted as on); never because the page was only shown or left | which ways families that already had the app allow, and which one they make the default | 826 |
| `tap` | screen `grown_up_lock` (the page shares Settings' screen name), controls `toggle`, `pick` (Make default) and `continue` | a switch, a "Make default" or Continue is pressed on the page | which switches and buttons people use there | 826 |
| `passcode_shown`, `passcode_set` | unchanged; the place `update` already exists | Make a passcode opened from Continue with the passcode on (no step bar); `passcode_set` ends `made`, `skipped` or left | how many make or skip the passcode there | 826 |

Worker note: no change. `worker/events/dino.ts` already holds `update` in `LOCK_WAYS_WHERES` and `PASSCODE_WHERES`, and `continue` in the ends and in the control list (`LockWaysUpdateTests` reads them). No event carries the passcode, a number typed or anything about a face or a finger. The test hook `seed-old-install` and the page's suppress switch send nothing.
