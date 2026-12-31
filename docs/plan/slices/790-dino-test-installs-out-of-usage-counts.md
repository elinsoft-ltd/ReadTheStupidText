### Slice 790: Dino: unreleased iOS builds and unstamped test builds stay out of the production usage counts

**Product:** Dino

*In progress (claimed).*

**Touches:** `src/Shared/Sirous.Reading.Application/Usage/UsageEligibility.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs`, `src/Shared/Sirous.Reading.Application/Crashes/InstallChannel.cs`, `worker/events.ts`, `worker/events/**`, `worker/events.test.mjs`, `tests/Shared/Shared.Tests/**`

**Untried:** that a signal separates App Review from a store install; work item 1 probes it.

**Analytics:** none: no new event; this only stops test traffic being counted.

## Why

Usage counts must hold only real store users. Rows from installs that are not store users still reach the production dataset `dino_usage`.

## What is known (read 2026-12-31, Analytics Engine SQL API, `dino_usage`)

- iOS rows from versions that were never public on the App Store (public: 1.150.6 since 2026-12-29 05:52Z), all country US, iOS 27, each on one day: 1.150.11 (92 rows, 2026-12-27), 1.150.14 (31, 12-28), 1.150.15 (6, 12-29), 1.150.18 (56, 12-30). Likely Apple's review devices; not proven. `UsageGate.IsNonStoreInstall` treats only a receipt named `sandboxReceipt` as a non-store install.
- Android: 117 rows of 1.199.0 (no `dino-v1.199*` tag), GB, Android 15 arm64, 2026-12-25 13:51-14:43; none since. Likely a locally stamped test build without the `no-usage` marker; not proven.
- Earlier record: `docs/plan/notes/2026-12-27-outstanding-detail.md`.

## Probe results (2026-12-31)

- **iOS, documented:** Apple says the receipt is always present in production, and absent in the sandbox on iOS until a first purchase; TestFlight uses the sandbox. So a missing receipt, which `InstallChannels.IsIosSandboxReceipt` counts as a store install, is a possible gap. What an App Review install looks like is not documented, and `AppTransaction` is not bound in .NET for iOS. No app-side signal is proven to separate App Review from a store install.
- **iOS, data:** 1.150.11, 1.150.14, 1.150.15 and 1.150.18 each sent rows for a few minutes on one day, all US, iOS 27, no purchase events. That fits App Review; not proven. 1.150.6 also has rows from before it was public.
- **A fact that does separate them:** Apple's public lookup `https://itunes.apple.com/lookup?id=6825053435` answers `version` 1.150.6, `currentVersionReleaseDate` 2026-12-29T05:52:44Z (read live 2026-12-31). A build above the public version cannot be a store install, whatever its receipt.
- **Android 1.199.0:** the route was not found. No script stamps 1.199, no tag has it, and a search of the sessions of 2026-12-25 to 27 found no build of it. Debug builds are already dropped, so it was a Release build stamped by hand (likely). The harnesses write the `no-usage` marker in a separate step after the install, which a hand install skips.

## Decisions

1. **Worker (item 1):** an iOS Dino count that would go to `dino_usage` goes to `dino_usage_beta` when its version is higher than the version public on the App Store. The public version comes from Apple's lookup, never from inference, so Slice 462's "do not drop them by inference" still stands. Lower or equal versions count as before.
   - Compare versions number by number, never as text (1.150.10 is above 1.150.9).
   - Cache the version (the KV binding `STORE_DEDUP` is already in the events environment) for at most 15 minutes, so a new release counts soon after Apple shows it. Ask Apple only when a batch holds an iOS Dino count that would go to production, at most once per batch, with a short timeout.
   - **When the version cannot be read** (timeout, error status, bad answer, no KV), the count goes to production as today: losing a real user is worse than one extra test row. Log the failure on the Worker the way its other failures are logged.
   - The request carries only the app id: nothing about the user or the count.
   - Accepted cost: counts in the short time between a release and Apple's lookup showing it land in the beta dataset.
2. **App (item 2):** a Dino or RTST install whose package id ends in `.dbg` (the only packages device checks may drive) is a test install, with or without the marker. A pure rule in `UsageEligibility`, read in `UsageGate.IsTestInstall`. The marker and the environment variable keep working.
3. **Left out:** counting a missing iOS receipt as a test install (it could hide real users, and decision 1 covers the rows seen), and dropping sideloaded Android installs (Android counts every install on purpose, Slice 179).

## Work

1. [x] iOS: the probe is done (above). Build decision 1 in the Worker.
2. [x] Android: the search is done (above). Build decision 2 in the app.
3. [x] Tests for both rules: Worker (above, equal and below the public version; 1.150.10 against 1.150.9; lookup failing, timing out and answering nonsense; cached version used, expired one asked again; Android, Windows and beta counts never ask Apple; no lookup for a batch without iOS counts) and `Shared.Tests` (the `.dbg` rule, the store package, an unreadable package id).
4. [x] Put the rule in `worker/CLAUDE.md` (the Robot-exclusion paragraph) through *Rules to lift* in this file; do not edit `worker/CLAUDE.md` on this branch.

## Built (batch 1, 2026-12-31)

- **Worker (item 1):** `worker/events/public-version.ts` holds the lookup (Apple's `lookup?id=6825053435`, 2 s `AbortSignal.timeout`, `resultCount` 1 and `results[0].version` checked against `VERSION_PATTERN`), the KV cache (key `applookup:6825053435`, value `<read at ms>|<version>`, `expirationTtl` 900 s, also expired by the passed-in clock) and the number-by-number compare. `handleEvents` (`worker/events/batch.ts`) takes the fetch and clock as an optional fifth argument (default: the real ones) and the KV store from `env.STORE_DEDUP`. A count that would go to production and is iOS is asked about once per batch; above the public version it goes to `DINO_USAGE_BETA` only, never teed. No KV store, a failure, a timeout, a bad answer or a KV error means production as before, and a failure is never cached. No existing test sends an iOS count together with a KV store, and no KV store means no lookup, so none reaches the network.
- **App (item 2):** `UsageEligibility.IsTestPackage` (ends in `.dbg`, ordinal) read in `UsageGate.IsTestInstall` on Android; an unreadable id is not a test install. The cloud session could not compile `UsageGate.cs`; the PC did on 2026-12-31: the Dino Android head (Debug, android-x64) and the Dino Windows Release package both built.
- **Harness search:** every device harness drives only `uk.sirous.dinoreader.dbg` and already writes the marker (`tools/emulator/install-debug.ps1`, `tools/CLAUDE.md` on `Assert-DevPackage`), so none relies on a `.dbg` install being counted. Crash reports share `CheckBuild`, so a `.dbg` install now reports `TestInstall` there too; a sideloaded install already has the `Dev` channel and sends no crash report, so nothing changes. `fold-follow.sh`, `record-reel.ps1` and `pull-app-records.ps1` only name the package.
- **Cloudflare docs read 2026-12-31:** KV `expirationTtl` minimum is 60 s (https://developers.cloudflare.com/kv/api/write-key-value-pairs/), so 900 s is valid; `AbortSignal.timeout()` is supported in Workers and needs an active request context (https://developers.cloudflare.com/changelog/post/2026-08-19-abort-signal-global-scope/), which is how it is used here.
- Comments made untrue were updated: `UsageFacts.IsTestInstall`, the `UsageGate.IsNonStoreInstall` note and `InstallChannels.IsIosSandboxReceipt`.

**Going live:** the Worker part is deployed by Cloudflare Workers Builds, which skips a merge whose subject carries the skip marker, so it is not live until a Workers Builds run of `main` succeeds. The app part goes out with the next scheduled Dino release.

## Review

*From review:* findings file `D:\ReadTheStupidText-worktrees\reviews\s790-high.md` (level high, sha dea953540): 0 important, 4 small, not fixed. No important finding, so no fix round and no second review.

review read: D:\ReadTheStupidText-worktrees\reviews\s790-high.md findings 4/4 "a failed Apple lookup is not cached, so each iOS batch retries it"

#### Small review findings (not fixed)

- worker/events/public-version.ts:108 a failed Apple lookup is not cached, so each iOS batch that needs it asks again, up to 2 s each time (reviews/s790-high.md #1)
- worker/events/public-version.ts:8 the lookup URL names no `country`, and Apple's lookup can lag a release, so real users of a just-released version count in beta until it catches up (accepted cost in decision 1) (reviews/s790-high.md #2)
- worker/events/batch.ts:205 an App Review or TestFlight install whose version is equal to or below the public one still counts in production (reviews/s790-high.md #3)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs:174 the `.dbg` read sits in the Android `#if` branch, which the cloud session could not compile (reviews/s790-high.md #4)

## Rules to lift

For `worker/CLAUDE.md`, in the Robot-exclusion paragraph ("Robot and own-machine exclusion lives in ..."), add this sentence after "...do not drop them by inference":

> One exception, read from a fact and never inferred (Slice 790): an iOS count whose version is higher than the version public on the App Store (Apple's `lookup?id=6825053435`, cached in `STORE_DEDUP` for 15 minutes, `worker/events/public-version.ts`) is written to `dino_usage_beta` only and not teed; when the version cannot be read the count stays in production. An Android install whose package id ends in `.dbg` is a test install in the app (`UsageEligibility.IsTestPackage`).

## Not yet verified

- Live check after release: a build above the public version lands in `dino_usage_beta` and none of its rows in `dino_usage`.
- No device check was run: the `.dbg` rule shows nothing on screen, its pure rule is covered in `UsageEligibilityTests`; the read of the real package id on a phone is not exercised.
