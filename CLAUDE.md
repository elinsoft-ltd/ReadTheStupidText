# CLAUDE.md — ReadTheStupidText

Project guidance, on top of the user's global instructions. Area rules live in folder-scoped
`CLAUDE.md` files (see **Where the rules live**), loaded only when you work in that folder.

## What this is

**ReadTheStupidText** (RTST) is a Windows 11 tray utility that reads selected/copied text aloud; its description, naming and tray build/run are in `src/Rtst/ReadTheStupidText.App/CLAUDE.md`.

**Two more products share this repo.** The same RTST app ships on **Android** (and iOS) via
**.NET MAUI**, reusing `Domain`/`Application` unchanged. **Dino Reader** is a second MAUI app (a
kids' book reader with a voice per character) sharing the Mobile.Shared platform code. Each product has
its own version, tag and GitHub Release: `rtst-v<x.y.z>` and `dino-v<x.y.z>` (Decision 137; the old shared
`v<x.y.z>` tags are history).

Read [`plan.md`](plan.md) before starting work — it indexes the open slices (status, PR, slice file); finished rows
live in `docs/plan/notes/slices-done.md`. Tick a slice's work items off in its own slice file; `plan.md` rows change only
in the `update-docs` index pass. The numbered **Decisions** live in `docs/plan/decisions.md` (1-99 archived in `docs/plan/notes/decisions-001-099.md`; "Decision NN" anywhere in these files refers to it); each slice's full record is under `docs/plan/slices/`. Every slice file carries one `**Product:** RTST | Dino | Shared` line under its title, and its status row goes in the matching `plan.md` table (`### Read The Stupid Text`, `### Dino Reader`, `### Shared`). (Slice 366: docs/plan/slices/366-plan-split-by-product.md)

**Books are not in `plan.md`.** Making a Dino book (text, translations, pictures, shipping) is planned only in
[`book-plan.md`](book-plan.md), by state (`planned` → `draft-review` → `story-approved` → `listening-review` → `text-approved` → `translated` → `illustrating` /
`illustration-paused` → `waiting-for-final-approval` → shipped and removed). A book never gets a `plan.md` slice, and
`run-wave`, `run-all-waves`, `implement-slice`, `plan-cleanup`, `parallel-check` and `update-docs` never read or edit
`book-plan.md`; only the `create-dino-story` coordinator does (owner, 2026-11-29). Code a book needs (a builder or app
change) is still a normal `plan.md` slice.

## Where the rules live

- `src/Rtst/ReadTheStupidText.App/CLAUDE.md` — RTST Windows tray, read paths, Release build.
- `src/Rtst/ReadTheStupidText.Mobile/CLAUDE.md` — RTST MAUI Android/iOS.
- `src/Rtst/ReadTheStupidText.Windows.Tray/CLAUDE.md` — tray-only Win32/UIA code.
- `src/Dino/DinoReader.App/CLAUDE.md` — Dino Reader app; `Platforms/Windows/CLAUDE.md` its Windows head; `Testing/CLAUDE.md` its test hooks.
- `src/Dino/DinoReader.Core/CLAUDE.md` — the pure dialogue library.
- `src/Shared/Sirous.Reading.{Domain,Application,Documents,Infrastructure,Mobile.Shared}/CLAUDE.md` — one file per shared project.
- `tools/CLAUDE.md`, `tools/desktop-vm/CLAUDE.md` — device-test tooling and the Hyper-V VM tests.
- `tests/CLAUDE.md` — the three test projects, what they cover, the release gate.
- `.github/CLAUDE.md` — CI quota rules, release workflows, versioning, licence detail, signing, iOS, packs, APK downloads.
- `worker/CLAUDE.md` — the Cloudflare Worker, `site/`, usage counts, the Dino story store.
- `.claude/skills/create-dino-story/SKILL.md` — making or illustrating a Dino book: repo agents `dino-story-writer` (Opus), `dino-story-illustrator` (Sonnet, **at most two running at once**, JS-only input, one `gemini-lock` from the global `~/.claude/skills/picture-draw/`) and `dino-story-reviewer` (Opus, after each; its pass is required to ship).
- `.claude/skills/add-dino-language/SKILL.md` — adding a Dino Reader language; a translation needs no speaker or name parser.
- `.claude/skills/dino-cover/SKILL.md` — a Dino book's front cover (title and author on it) and back cover: the Captain Kathryn and Seagull series reuses the Happy Birthday Seagull design, any other book gets 5 front and 1-2 back ideas drawn as sketches at `story-approved`, shown on the review page for the owner to pick a number (never a text list; Slice 607: docs/plan/slices/607-dino-cover-skill.md).
- `.claude/skills/reader-schema-bump/SKILL.md` — any change to how a Dino book is read raises `ReaderSchema.Version`; `check-reader-schema.mjs` fails the pull request otherwise. (Slice 641: docs/plan/slices/641-dino-reader-schema-version.md)
- `.claude/skills/offer-codes-fetch/SKILL.md`, `offer-codes-create` — free subscription codes via repo agent `offer-codes` (Haiku); codes live only in `D:\secrets\dinoreader\offer-codes\`.
- `.claude/skills/farsi-review-book/SKILL.md` — Farsi pronunciation review via repo agent `farsi-review` (Sonnet).
- **Marketing lives in the private repo `elinsoft-ltd/dino-marketing`, checked out at `D:\DinoMarketing`** (Slice 694: docs/plan/slices/694-marketing-out-of-public-repo.md): the ad packs and `campaigns.md` (`docs/marketing/`), the marketing design mocks, `unused/` store art, the reel kit with its music and recordings and the LinkedIn films (`tools/dino/promo/{reels,recordings,linkedin}`), and the skills `ad-builder` (flyers, posts, short videos with a tracked `go.elinsoft.co.uk` link; Slice 509), `dino-reel` (feature reels with music; Slice 671) and `summary-of-the-day`. They are not in this repo; work in that folder, which reads the store listing text here and runs `tools/emulator/record-reel.ps1` from here. `check-no-tracked-books.mjs` fails a pull request that adds one of the moved paths back. Three `tools/dino/promo/linkedin/*/assets/images/dino-icon.png` files stay here because the icon tools write them; `tools/dino/promo/store/` stays (its scripts; the store screenshot pictures and `store-landscape/` moved with part B); `youtube/` is retired and deleted (owner, 2026-12-21; a copy is in the marketing repo; `check-no-tracked-books` guards it). Book picture logs, `original.md` files and notes live in `content/dino/<stem>/` (private store, pushed with `content.mjs push`); `docs/books/` is gone and guarded, and the two Farsi rule files `fa-glossary.md` and `fa-squawk-rule.md` are in `.claude/skills/create-dino-story/` (Slice 694 part C).
- **Drawing a picture is a global tool** (ClaudeSkills Slice 557; Slice 694 part D): the `chatgpt-picture` skill (any one picture that is not a book page: ad or flyer picture, store image), the agents `chatgpt-draw` and `gemini-draw` and their scripts and Chrome helper (`~/.claude/skills/picture-draw/`, source `D:\ClaudeSkills\skills\picture-draw`) are not in this repo any more. The illustrator briefs `chatgpt-draw` with a staging `out` path plus `log folder: content/dino/<stem>` (and `stem`, `page`, `group`), then runs the book-only `.claude/skills/create-dino-story/after-save.ps1` (accepted-page guard, small copy, line-70 overlay, the log row's `kept` copy; its `-LogFolder` must be absolute and outside the primary checkout); `ad-builder` (in the marketing repo) and `store-listing` draw through the global skill (Slice 536: docs/plan/slices/536-chatgpt-draw-any-picture.md).
- `.claude/skills/paperback-links/SKILL.md` — add, change, remove or show a Dino book's Amazon paperback link per language (the table `paperbacks`; `tools/dino/paperbacks/paperbacks.mjs` checks the page, shortens the link, writes only that table; Slice 775 part E: docs/plan/slices/775-dino-shelf-preview-book-page.md).
- `.claude/skills/author-names/SKILL.md` — show, add or change a writer's name in all 22 languages (the table `author_names`, only in the database; `tools/dino/authors/author-names.mjs`; Slice 776 part A).
- `.claude/skills/voice-pick/SKILL.md` — listening page for any choice made by ear, via repo agent `voice-pick` (Sonnet).
- `.claude/skills/crash-logs/SKILL.md` — on any crash or "it does not open" report, repo agent `crash-logs` (Haiku, read-only) reads the phone's crash and hang reports, the installed version, the server crash summary and the TestFlight builds and groups; it runs next to `analytics-query`, the main thread only diagnoses (Slice 644: docs/plan/slices/644-crash-logs-agent.md).
- `.claude/skills/picture-lessons/SKILL.md` — every two weeks (scheduled task `DinoPictureLessons`, `tools/dino/picture-lessons/install-task.ps1`) repo agent `picture-lessons` (Opus) reads the picture logs, rewrites `.claude/skills/create-dino-story/gemini-lessons.md` and fixes the illustrator's prompts; its docs PR merges on its own, the note goes on a board card (Slice 497: docs/plan/slices/497-dino-picture-lessons-skill.md).
- Store listing text and screenshots go through the global `store-listing` agent: written and checked against `.claude/skills/store-listing/SKILL.md` (never shown to the user for a yes, 2026-11-15), but pushed to a store only when the owner's own message that turn asks for it; a slice, plan line or night run stops at the draft with the console link. No Play edit commit, review submission or promotion otherwise: a 2026-11-28 night commit cancelled a Dino review that had waited 3 days (ClaudeSkills `home/rules/store-publishing.md`).

## RTST is dropped (owner, 2026-12-18: "w the fuck the lines are parked?! the fucking project is dead! I might even delete it! drop any work relevant to RTST part! I only care about dino!"; in maintenance mode since 2026-12-05, Slice 507)

All work is on Dino Reader. No RTST work of any kind is planned, parked, listed, counted or offered: no slices, no plan lines, no checks, no owner steps, no store work. A check, finding or review comment that concerns only RTST is not written down. The RTST code stays in the repo as it is; deleting it is the owner's call.

- Dino and shared work never builds, tests, reviews or fixes RTST. A change that breaks RTST is fine, and reviews never flag RTST breakage.
- No device test runs RTST.
- Shared code is tested only through Dino (`Shared.Tests`, the Dino suites and device checks).
- The RTST workflows (`windows.yml`, `android.yml`, `ios.yml`, `release-rtst.yml`, the `rtst` job of `tests.yml`) are hand-run only: no pull-request or push trigger. `testflight-external.yml` and `store-screenshots.yml` default to Dino.

## Stack & conventions

- **.NET 11** (SDK 11.0.101, MAUI 11; Slices 379, 729), **C#**, **WinUI 3 / Windows App SDK 2.x** (the exact version is the `Microsoft.WindowsAppSDK` reference in `src/Rtst/ReadTheStupidText.App/ReadTheStupidText.App.csproj`).
- Solution files are in the XML `slnx` format, not `.sln`: `ReadTheStupidText.slnx` holds the shared and Dino projects only; `ReadTheStupidText.Rtst.slnx` holds RTST (app, tray, phone app, `ReadTheStupidText.Tests`). (Slice 616: docs/plan/slices/616-rtst-out-of-dino-checks.md)
- Always confirm Windows App SDK / WinUI / `H.NotifyIcon` APIs and versions via
  **context7** before writing code against them — versions move fast.
- **sherpa-onnx and onnxruntime are one version on Android, iOS and Windows**, written only in
  `src/Shared/SherpaOnnxVersion.props`; never pin either anywhere else (`check-sherpa-pins.mjs`
  and `SherpaVersionPinTests` fail on a stray pin). 2.x stays out until a non-GPL phonemizer exists. (Slice 245)

## Layered structure (one-direction dependencies)

Shared projects are `Sirous.Reading.{Domain,Application,Documents,Infrastructure,Mobile.Shared}` under `src/Shared/` (the diagram uses short names). Folders are grouped by product (Slice 371): `src/{Shared,Rtst,Dino}/`, the same under `tests/`, per-product tooling in `tools/dino/` and `tools/rtst/`, shared harnesses (`emulator`, `phone`, `desktop-vm`, `crashes`) in `tools/`.

```
App  →  Application  →  Domain
Infrastructure  →  Application / Domain
Windows.Tray    →  Application / Domain   (referenced only by App)
Mobile  →  Application / Domain / Documents
Mobile.Shared (Windows target only)  →  Infrastructure
Documents  →  Application
DinoReader.Core → Application, Domain
```

- **Domain**, **Application**, **Documents** are `net11.0`; **Infrastructure**, **Windows.Tray** and **App** (WinUI single-project MSIX) are `net11.0-windows`. **Mobile** (.NET MAUI, Decision 37) and `src/Dino/DinoReader.App` are the MAUI apps sharing `Mobile.Shared`.

## Build & run

**.NET 11 SDK on this PC:** installed system-wide in `C:\Program Files\dotnet` (11.0.101, workload set 11.0.101.2, with the MAUI workloads), so a plain `dotnet` resolves `global.json`'s 11.0.101. Never set `DOTNET_ROOT` to a worktree copy or install another copy into a slice worktree. (Slice 406 item 1.)

Build and run commands: RTST tray in `src/Rtst/ReadTheStupidText.App/CLAUDE.md`, RTST Android/iOS in `src/Rtst/ReadTheStupidText.Mobile/CLAUDE.md`, Dino Reader in `src/Dino/DinoReader.App/CLAUDE.md`. The Dino and shared solution is `ReadTheStupidText.slnx`; RTST's is `ReadTheStupidText.Rtst.slnx`. The Cloudflare Worker, `site/` and usage counts: read `worker/CLAUDE.md` first.

## Tests

xUnit v3, three projects (details in `tests/CLAUDE.md`). A test whose subject only the RTST App, `Windows.Tray` or RTST `Mobile` reaches stays in `ReadTheStupidText.Tests`; anything Dino can reach goes in `Shared.Tests`. (Slice 368)

Run `node .github/scripts/test-map.mjs run`; it picks the tests, skips what already passed and writes the record the merge check reads.

- Capture `PackDownloadLog` through `PackDownloadLog.CaptureScope`, never by setting the static `Sink` (process-wide; parallel tests leak into it). (Slice 388)
- A `catch` in `src/` either reports a fallback (a call with a `FallbackArea.` argument) or has `// no-fallback: <reason>` as the first line inside its brace. `FallbackGuardTests` enforces it with a per-file baseline, `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`, that may only go down: lower a file's number when you mark or instrument a catch. (Slice 273)

## Licence, versions and signing (detail in `.github/CLAUDE.md`)

- **MIT.** No GPL/LGPL components. Only exception: espeak-ng data (GPL-3.0) inside the downloaded RTST `piper-fa` and `piper-nb` packs, never in the repo or a package. CC-BY-SA only for downloaded packs (`translation-en-ja`). Supertonic-3 weights are OpenRAIL-M: keep the pack's `LICENSE-OpenRAIL-M` + `NOTICE`.
- **Every merge to `main` that touches app code ships a version** (GitVersion from tags; docs-only merges cut none). `main` defaults to a patch bump; add `+semver: minor`, `+semver: major` or `+semver: none` in a commit message to change it.
- **CI stays unsigned;** the Microsoft Store re-signs on publish.
- **The history was rewritten on 2026-12-19.** Never push, merge or rebase onto a commit from before it (old local branches and worktrees still hold them): that brings the erased book files back. A branch is safe when `git log --oneline <branch> -- content/dino` prints nothing; move old work over with `git cherry-pick` onto a branch from `origin/main`. Commit ids written in docs before that date are old ids: look them up in the private archive repo. (Slice 675: docs/plan/slices/675-dino-book-content-private-store.md)

## Code quality (project-specific reminders)

- Genuinely closed sets are `enum`s (reading speed is the exception: `PlaybackRate`, see the Domain file); stringify only at the UI boundary.
- No magic strings for settings keys / manifest names — use named constants.
- The backend/infrastructure returns structured data; the UI composes any user-facing copy.
- Every method does one thing; 3–30 lines.
- On Windows a growing list never goes in one `Preferences` value (one `LocalSettings` value, at most 8K bytes per setting); it goes in a file, as `UsageQueueFile.cs` does. (Slice 788: docs/plan/slices/788-dino-windows-reorder-books-disappear.md)
