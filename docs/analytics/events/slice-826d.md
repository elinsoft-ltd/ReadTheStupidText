# Analytics events, Slice 826 part D

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `gate_passed` (changed) | detail `<origin>:<method>`: the origins of Slice 774; method `face`, `passcode`, `sum` or `phone_code`; no book | the lock is opened, once per showing. Apps before this version send the origin alone | which way opens the lock | 826 |
| `gate_wrong_answer` (changed) | detail as `gate_passed`, method `passcode` or `sum`; never the numbers | a sum or a passcode is sent and it is wrong, each time. A try made during the 30-second wait is not looked at and not counted | which way fails | 826 |
| `gate_face_failed` | detail `<next>`: `retry`, `passcode`, `sum`, `phone_code` or `left`; no book | face or fingerprint failed or was cancelled and the grown-up then did something: tried again, chose another way, or left. One per failure, sent when they do it; not when the app closes the lock itself | what people do when face or fingerprint fails | 826 |
| `passcode_forgot` | detail `<end>`: `phone_code`, `sum` or `cancelled`; no book | "Forgot the passcode?" ended: proven by the phone's code or by the hold and the sum, or given up. Once per press; not when the app closes the lock itself | how often the passcode is forgotten, and how people get back in | 826 |
| `passcode_shown`, `passcode_set` (changed) | the place gains `lock` | the Make a passcode page opened from "Forgot the passcode?" on the lock | how many make a new one, skip or leave there | 826 |

Worker note: the names and words are in `worker/events/dino.ts`, with a test in `worker/events-ui.test.mjs`; they match `LockDoors.Names`, `LockWayCounts.FaceNexts`, `LockWayCounts.ForgotEnds` and `PasscodeUsage.Wheres` in the app. The Worker must be deployed with these words before an app that sends them is released. `gate_left` keeps the origin alone. `tap` counts `back`, `continue` and `gate_key` on the lock as before, and now `pick` (a button for another way) and `retry` (the round button and "Try ... again"); a key of the passcode is never counted. Until part E lets a family save its ways, only `gate_passed` and `gate_wrong_answer` with `sum` are sent.
