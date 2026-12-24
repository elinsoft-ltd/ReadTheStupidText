# Slice 728 — A second place to run Mac jobs when GitHub's fail
**Product:** Dino

*Planned (new 2026-12-24).* Owner, 2026-12-24: "we are not the first ones facing this issue with mac and versioning ... look up what the others are doing. tell me if we need a slice for it", then "get the full data, check the current plan, update the slices accordingly and add if you need new slice".

**Goal.** Long iPhone simulator runs (Maestro flows, first the iPhone Duo store screenshots of [Slice 444](444-dino-iphone-duo-store-screenshots-and-preview.md)) can run somewhere other than GitHub's hosted Macs.

**Drop this slice** if GitHub's image is fixed and the Duo runs pass there first.

Not this slice: the automatic retry ([Slice 633](633-small-tooling-and-cleanup-followups.md) item 18) and the TestFlight upload without a Mac ([Slice 710](710-dino-testflight-upload-without-a-mac.md)).

**Untried:** a MAUI Debug build, an iPhone Duo simulator and a Maestro flow on a Codemagic Mac; nothing here has run outside GitHub.

**Analytics:** none: CI tooling only, nothing a user sees changes.

**Touches:** `codemagic.yaml` (new) (over 20 lines), `.github/scripts/codemagic-duo-probe.sh` (new) (over 20 lines), `.github/workflows/codemagic-duo.yml` (new) (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

**Waits for:** nothing to build on. Work item 1 needs the owner step below.

**Migrations:** none

split-ok: two unrelated asks (a second Mac service; an Xcode version move), each useful alone.

## What was read (2026-12-24)

GitHub:
- No Mac: GitHub wrote on 20 November that it is "a capacity issue with the macOS hosted runners" and that re-running "doesn't reliably help" ([comment](https://github.com/actions/runner-images/issues/15291#issuecomment-7035028373)). The issue [#15291](https://github.com/actions/runner-images/issues/15291) is still open. One project counted 13% of its Mac jobs lost in December ([comment](https://github.com/actions/runner-images/issues/15291#issuecomment-7950715033)).
- Our own jobs on 24 December: `xcode-27` and `macos-26` both got none at times ([numbers and limits](../notes/2026-12-24-mac-runners.md)).
- Overload: on image `xcode-27-arm64` 20261216.0451.1 a runner with a booted simulator stays at load 400 and more ([#15553](https://github.com/actions/runner-images/issues/15553); measured there on the 27.0 and the 27.2 runtime). On 17 December GitHub suspected the added Xcode 27.3 RC and suggested the 27.2 runtime and step timeouts until a fix ([comment](https://github.com/actions/runner-images/issues/15374#issuecomment-7806374344)). We already use 27.2, and #15553 saw the load on 27.2 too. Whether it slows our runs is not testable from our data.
- The label cannot pin an older image, and there is no `macos-27` label ([larger runners list](https://docs.github.com/en/actions/reference/runners/larger-runners)).
- Larger runners (`xcode-27-xlarge`) are billed for public repos too ([prices](https://docs.github.com/en/billing/reference/actions-runner-pricing): 5-core M2 Pro $0.102 a minute) and need the Team or Enterprise plan; the org is on Free.
- Nobody in the GitHub threads that were read reports having moved elsewhere.

## Choice of service

| | Codemagic (probe first) | Namespace | Xcode Cloud |
| --- | --- | --- | --- |
| Price | 250 free Mac mini M2 minutes a month, then $0.095 ([pricing](https://codemagic.io/pricing/)) | smallest Mac $0.04 a minute prepaid, $0.06 above the plan; 6 vCPU $0.06 / $0.09; no free Mac tier, a 30-day trial ([pricing](https://namespace.so/pricing)) | 25 compute hours a month with the Developer Program we pay; 100 h $49.99, 250 h $99.99 ([page](https://developer.apple.com/xcode-cloud/)) |
| iPhone Duo simulator | listed, iOS 27.2 on the default Xcode 27.2 image ([spec](https://docs.codemagic.io/specs-macos/xcode-27-2/)) | no page says | yes: Xcode 27.1, 27.2 and 27.3 each list Duo runtimes (`ciXcodeVersions`, read live) |
| Start from GitHub | own `codemagic.yaml`, started through its API | one `runs-on` line; a GitHub App on the org | its own workflows; `POST` through the App Store Connect API |
| .NET MAUI | [documented](https://docs.codemagic.io/yaml-quick-start/building-a-dotnet-maui-app/) | our own workflow steps | no page says it works |
| Our scripts and Maestro | own script steps | unchanged | only `ci_scripts` next to an Xcode project, no `sudo` ([Apple](https://developer.apple.com/documentation/xcode/writing-custom-build-scripts)); test actions are Xcode's own; a flow could only run inside a script, untried |
| Pictures back | artifacts or an upload from the script | the draft release, as today | an upload from the script |

- **Codemagic wins the probe**: it costs nothing and lists the Duo.
- **Xcode Cloud** is not simpler for us. The first workflow has to be set up in Xcode, on a Mac ([Apple](https://developer.apple.com/documentation/xcode/configuring-your-first-xcode-cloud-workflow): "You need to configure your first Xcode Cloud workflow in Xcode"), we have none, and the account has no Xcode Cloud product (`ciProducts`: empty). A MAUI app also has no Xcode project for it to open. Its 25 hours cannot hold all our Mac work (122 hours from 2 to 24 December) but would hold the Duo runs; all of it would be about the 250-hour plan. Look again only if a Mac is ever borrowed or bought.
- **Namespace** is the fallback: the smallest change to our workflows, but paid after the trial (the page does not say the trial covers Macs), so it needs the owner's yes. A Duo run of about 35 minutes would be about $2 to $3 at the pay-as-you-go rates, if its Mac is as fast as GitHub's.
- Cirrus Runners takes no new customers ([cirruslabs.org](https://cirruslabs.org/)).

**Not confirmed about Codemagic:** that a company may use the free plan. Its [pricing doc](https://docs.codemagic.io/billing/pricing/) calls it "suitable for individuals working on hobby or indie projects" and for a proof of concept, with free minutes only on a personal account, not a team.

## Owner step (one)

Create a Codemagic account at https://codemagic.io/signup with GitHub, on a personal account, and give it `elinsoft-ltd/ReadTheStupidText`. Enter no payment details. The account is yours and the app is the company's: going ahead is your answer to whether that is fine for a free trial run. Then create an API token (in the account settings) and hand it over to be stored with `manage-secrets`.

## Work

1. [ ] The probe, on free minutes only: boot an iPhone Duo simulator (outer, then unfolded), log the load average, install our Debug app, run one existing Duo flow (`store-shot-ios-duo-1-picture`), record the minutes used and the flow's time next to GitHub's (about 8 minutes on 24 December). **If it fails, stop and record why here.**
2. [ ] Only if 1 passes: run the whole Duo set there by hand trigger, secrets handled by the `manage-secrets` rules (only those the flows need), a spending cap (free minutes only unless the owner says yes to paid use), results to the same draft release as the GitHub run.
3. [ ] Keep the runner evidence: raise the repo's run and log retention from 1 day back to 90. It was set to 1 on 2026-09-27 ([Slice 42](42-retention-safety-net.md), Decision 58) to protect the 500 MB storage quota shared with Lets-Call-Mom, before GitHub made the setting delete runs too; this repo is public now, and GitHub's [billing page](https://docs.github.com/en/billing/concepts/product-billing/github-actions) says public-repo usage stays free. First check that every `upload-artifact` step sets its own `retention-days`, then read the setting back with the API.

**Verification.** Item 1: the Codemagic build log with the load lines, the flow's exit code, the PNG at 1398 x 2034 and the minutes used, written here. Item 2: a draft release with 6 PNGs per display from a Codemagic build. Item 3: the retention API answer quoted.
