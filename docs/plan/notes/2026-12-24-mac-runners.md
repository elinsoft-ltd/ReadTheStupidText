# Mac runners: what our jobs show (read 2026-12-24 about 15:15Z)

Used by [Slice 728](../slices/728-mac-jobs-second-place.md), [Slice 729](../slices/729-dino-ios-xcode-27-3.md) and [Slice 710](../slices/710-dino-testflight-upload-without-a-mac.md).

## Sample size, first

The jobs API holds almost nothing before today: 738 runs since 2026-12-01 (1 on 12-07, 94 on 12-23, 643 on 12-24), with 67 Mac job records, **all on 2026-12-24, 00:43Z to 14:58Z**.
One day says nothing about days or quiet hours. GitHub has applied the retention setting to workflow runs as well since 1 October 2026
([changelog](https://github.blog/changelog/2026-10-01-actions-retention-now-covers-checks-runs-and-statuses)), and this repo's setting is **1 day**
(`gh api repos/elinsoft-ltd/ReadTheStupidText/actions/permissions/artifact-and-log-retention` gives `days: 1`, set on 2026-09-27 by [Slice 42](../slices/42-retention-safety-net.md), Decision 58, to protect the 500 MB Actions storage quota; raising it is item 3 of Slice 728).
Some older runs are still listed (22-30 October, one on 7 December); why those survived was not found.

## Got a Mac or not

"Got no Mac" = cancelled with 0 steps after about 15 minutes. "Superseded" = cancelled with 0 steps sooner (a newer push). One job queued at read time and the skipped jobs are left out. Every attempt is counted.

| Workflow | ran | got no Mac | superseded |
| --- | --- | --- | --- |
| dinoreader-ios-sim.yml | 5 | 6 | 0 |
| dinoreader-ios.yml | 26 | 9 | 3 |
| release-dino.yml | 5 | 2 | 0 |

| Label | ran | got no Mac | superseded |
| --- | --- | --- | --- |
| macos-26 | 2 | 1 | 0 |
| xcode-27 | 34 | 16 | 3 |

| Hour (UTC), 2026-12-24 | ran | got no Mac | superseded |
| --- | --- | --- | --- |
| 00 | 1 | 2 | 1 |
| 01 | 4 | 0 | 0 |
| 02 | 4 | 0 | 0 |
| 03 | 1 | 0 | 0 |
| 04 | 1 | 1 | 0 |
| 05 | 1 | 1 | 0 |
| 07 | 4 | 0 | 0 |
| 08 | 0 | 2 | 0 |
| 09 | 3 | 0 | 0 |
| 10 | 4 | 1 | 0 |
| 11 | 1 | 2 | 1 |
| 12 | 4 | 0 | 1 |
| 13 | 4 | 3 | 0 |
| 14 | 4 | 5 | 0 |

Wait for a Mac, jobs that ran: 5 about 10 min, 13 about 5 min, 17 under 1 min (the steps of about 5 and 10 minutes look like GitHub's re-queue).

Retries: run 51569788624 got no Mac on attempts 1, 2 and 3 and got one on attempt 4. Run 51506790716 got one on attempt 2.

## Did the simulator overload slow our runs?

**Not testable from our data.** Every log that still exists is from image `xcode-27-arm64` 20261216.0451.1; no log from before it survives, and no script logs the load average.

| Job (all 2026-12-24) | Boot the simulator | Warm Maestro | Flow step | Result |
| --- | --- | --- | --- | --- |
| 159087343746 (iPhone) | 3.6 min | 5.6 min | 7.5 min | failed (`ios-onboarding-phone`, 376 s) |
| 159471389862 (Duo outer) | 4.3 min | 1.4 min | 18.2 min | shots 1 and 2 taken (about 8 and 4 min each), shot 3 failed |
| 159452262650 (Duo probe) | 3.1 min | - | probe 12.2 min | passed |
| 159471146763 (Duo probe) | 3.3 min | - | probe 3.5 min | passed |
| 159484158101 (Duo probe) | 3.6 min | - | probe 4.8 min | passed; unfolded inner display 2853 x 2007 |

## Mac minutes (billing, survives the retention)

`Actions macOS 3-core`, this repo (public, so free): 2 to 24 December **7,346 minutes = 122 hours**; 9 to 22 December 6,605 minutes, about 7.9 hours a day.
Per day, December: 2:123, 3:111, 4:19, 5:113, 6:48, 7:34, 8:43, 9:471, 10:409, 11:481, 12:653, 13:308, 14:366, 15:566, 16:374, 17:336, 18:118, 19:720, 20:759, 21:364, 22:680, 23:29, 24:221 (partial). Billing does not split by workflow.

## Flows per simulator run (draft releases, read 2026-12-24)

109 draft releases `ios-sim-shots-dino-<run>-<attempt>` (107 runs, 11 to 22 December); the flows are the part of each asset name before `--`. Flows per run with pictures: one flow 93 runs, two 7, three 3, four 2, five 1, six 1 (135 in all, mean 1.26). A flow that saved no picture is not seen. 36 different flows; `screenshots` ran in 19 runs, `ios-subscription-flip` in 14.

Minutes per run, an estimate: billed minutes of 12 to 22 December fitted against these runs per day give about 24 minutes a run plus about 250 minutes a day of other Mac work (correlation 0.77), so about 42 hours for the simulator.

Setup steps before the first flow, jobs of runs 51595593002 and 51479202348: about 14 minutes each; app build 1.9 and 1.6, boot 4.3 and 3.6, Maestro warm-up 1.4 and 5.6.

## Queries

- `gh api "repos/elinsoft-ltd/ReadTheStupidText/actions/workflows/<id>/runs?per_page=100&created=%3E%3D2026-12-01" --paginate` for every workflow.
- `gh api "repos/elinsoft-ltd/ReadTheStupidText/actions/runs/<run>/jobs?per_page=100&filter=all" --paginate`, jobs with an `xcode*` or `macos*` label.
- `gh api repos/elinsoft-ltd/ReadTheStupidText/actions/jobs/<job>/logs` for the simulator jobs.
- `gh api "orgs/elinsoft-ltd/settings/billing/usage?year=2026&month=12"`.
- Xcode Cloud: `GET /v1/ciXcodeVersions` and `GET /v1/ciProducts` (App Store Connect API, team key, read only).
