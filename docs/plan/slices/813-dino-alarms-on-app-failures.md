### Slice 813 — Dino: an alarm when people get no sound, a fallback or a crash
**Product:** Dino

*In progress (claimed).*

**Untried:** how a Ninjalog alert reaches the owner (where the three existing `api-health` alerts are delivered, and whether they arrive on the phone), and whether an alert can compare one hour with a usual level

**Analytics:** none: no new app event; alarms read events the apps already send, and crash reports gain one server row with no personal data.

**Touches:** `docs/analytics/ninjalog-queries.md` (over 20 lines), `worker/crashes.ts` (under 20 lines), `worker/crashes.test.mjs` (under 20 lines), `worker/ninjalog.ts` (under 20 lines), `worker/index.ts` (under 20 lines), `worker/CLAUDE.md` (under 20 lines)

#### The owner's words (2027-01-01)

- "The audios were being published, so we failed in teh production with actual users. ... there should be a ... alarm if people are getting no audio error or any type of unexpected errors like this! why ... I dont see them in my alarms?"
- "anything that fails should end up with a warning or metric in my telemetry so I can trace it"
- On the plan for it (alarms read the apps' error events and reach the phone when unexpected errors pass a limit; the first work item reads what each app sends today): "yes. ok with me."

#### Read on 2027-01-01 (origin/main 0194f3f2c)

- **Why there is no alarm today.** The only alerts are for the server, on the Ninjalog dashboard `api-health`: `api-server-5xx-24h`, `api-list-p95-24h`, `book-sync-quiet-3h` (`docs/analytics/ninjalog-queries.md`, Slice 786 part D). None reads an app event. Where they are delivered cannot be told from the repo.
- **The apps already send what is needed.** `audio_pack_download` with `failed:<reason>`; `read_voice` with `device:no_pack`, `pack_failed`, `text_mismatch`, `clip_missing`, `newer_app`, `delisted`; `fallback` with `<area>:<reason>` from closed lists (`src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs`), including `premade_audio:*` and `preview_no_sound_*` (`docs/analytics/events.md`). Every production count is also posted to Ninjalog (`worker/ninjalog.ts`, Slice 419).
- **Crashes are not in reach of an alert.** They are posted to `POST /api/crash` and kept in R2 (`worker/crashes.ts`), read by hand with `tools/crashes/report.mjs`.
- **The incident** is Slice 801: a German phone on 1.150.18 got silent German books, because new audio packs were hidden from older reader versions. The events above were sent; nothing watched them.

#### Decisions (by the planning session)

1. Alarms are Ninjalog alerts beside the three that exist, not a new service.
2. They count only real production use: `build=release`, as the existing alerts do.
3. Each alarm is split by app version and platform in its query, so an alarm says which version is hurt.
4. A crash report writes one row to Ninjalog (app, platform, version, kind from a closed list; no message text, no stack, no id), so crashes can be counted by an alert. The whole report stays in R2 as today.
5. Limits start from the last 30 days of real numbers, read in work item 1, and are written beside each alert with the date.
6. Android, iOS and Windows are all covered by the same alerts, because all send the same events.

#### Work

- [ ] **1.** Probe, results written here before the rest: (a) where the three existing alerts are delivered and whether one reaches the owner's phone, shown by making `book-sync-quiet-3h` fire in a test window or by its delivery history; (b) the last 30 days, per day and per app version, of each event in *Read* above, from Ninjalog with `build=release`; (c) whether an alert can compare with a usual level or only with a fixed number.
- [ ] **2.** `worker/crashes.ts` and `worker/ninjalog.ts`: the crash row of decision 4, after the answer, never throwing, production only. Tests in `worker/crashes.test.mjs`: the row's fields, nothing else in it, none for a Debug build.
- [ ] **3.** The alerts, saved to the dashboard the way Slice 786 part D did (fetch, add, send all back): no sound (`read_voice` failures and `fallback premade_audio:*` together), audio pack download failed, any other fallback above its usual level, crashes. Each with the limit from item 1.
- [ ] **4.** Delivery to the phone, by the way item 1 showed to work; if none reaches the phone today, the alert's delivery is set to one that does and proven by one test alert the owner's phone shows.
- [ ] **5.** `docs/analytics/ninjalog-queries.md` and `worker/CLAUDE.md`: each alert with its query, limit, date and what to do when it fires.

**Verification:** a read of the live dashboard lists the new alerts; one test alert arrives on the phone; the numbers of Slice 801's days (from item 1b) are run through the no-sound alert's query and shown to pass its limit.
