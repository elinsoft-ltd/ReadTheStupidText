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

## Work

1. [ ] Probe first: find the route of the iOS rows (which signal separates App Review from a store install; read Apple's docs through context7), then make the app or the Worker drop them.
2. [ ] Find the route of the 1.199.0 rows, then make that route write the marker or make the app skip it.
3. [ ] Tests for both rules.
