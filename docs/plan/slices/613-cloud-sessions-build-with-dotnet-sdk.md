### Slice 613 — Cloud agent sessions can build and test: the .NET 11 SDK in every cloud session
**Product:** Shared
**Kind:** tooling

*Planned 2026-12-11 (owner, RefineScope 2026-12-11). First written by a cloud session on `feat/s604` (claim PR #1875); moved to its own plan branch because a feature branch edits only its own slice file, and renumbered 612 → 613 because another branch holds 612.*

**Touches:** `.claude/settings.json` (one more `SessionStart` hook), `tools/cloud/ensure-dotnet.sh` (new), `tools/cloud/ensure-dotnet.test.mjs` (new), `.github/workflows/tools-selftests.yml` (runs the test), `tests/CLAUDE.md` (two lines). Optionally the claude.ai cloud environment's settings (item 5 only).

**Why.** Slice 604's cloud build (2026-12-11, PR #1875) could not compile or run any C# test: the cloud session has no .NET SDK, and `global.json` needs 11.0.100 (`rollForward: latestPatch`). The official installer (`dot.net/v1/dotnet-install.sh`) downloads from `builds.dotnet.microsoft.com`, which the environment's network refuses (HTTP 403 through the agent proxy; `dotnetcli.azureedge.net` and `dotnetcli.blob.core.windows.net` too). The cloud docs (https://code.claude.com/docs/en/cloud-environments, read 2026-12-11) say .NET is not on the image, and the default allowlist has `dot.net`, `dotnet.microsoft.com`, `mcr.microsoft.com`, `packages.microsoft.com` and `nuget.org`, but not `builds.dotnet.microsoft.com`. Today every cloud slice ships its C# unbuilt and the local coordinator finds the compile errors.

**Decisions.**
1. **No owner steps (owner, 2026-12-11: "I dont do shit for you! do whatever you want yourself").** The owner pastes nothing and clicks nothing. The SDK comes from a repo hook that works under the cloud environment's current network settings. If a settings change is needed after all, the agent makes it itself (item 5).
2. **The repo's startup hook installs the SDK.** A `SessionStart` hook in `.claude/settings.json` (matcher `startup|resume`), gated on `CLAUDE_CODE_REMOTE=true` like the existing `usage-tick` hook, runs `tools/cloud/ensure-dotnet.sh`. It does nothing on the owner's PC.
3. **Network stays "Limited".** If a domain must be added, it is only `builds.dotnet.microsoft.com`, never "Full" (owner, 2026-12-11: OK).
4. **Scope of a cloud build: Dino only (owner, 2026-12-11: OK).** `tests/Dino/DinoReader.Tests` (`net11.0`, refs `DinoReader.Core` and `DinoReader.BookBuilder`) builds and runs in the cloud. `Shared.Tests` and `ReadTheStupidText.Tests` target `net11.0-windows10.0.19041.0` and stay on the owner's PC, along with the MAUI app heads, Android and iOS code. Making the Shared tests run on Linux is not this slice.
5. **When the SDK is still missing, push with a warning (owner, 2026-12-11: OK).** The cloud session still pushes its work. The PR body's first line says "C# not compiled: no .NET SDK in this cloud session", and the local review run builds it as today. It never refuses to push.
6. Slice 604's own C# compile is Slice 604's work, not this slice's.

**Work.**
- [x] 1. **`tools/cloud/ensure-dotnet.sh`.** Query context7 first for `dotnet-install.sh` flags and the `mcr.microsoft.com/dotnet/sdk` image tags and layout.
  - Exit 0 at once when `CLAUDE_CODE_REMOTE` is not `true`, or when `dotnet --list-sdks` under `~/.dotnet` already lists an `11.0.1xx` SDK.
  - Otherwise try the sources in order and stop at the first that works:
    - (a) `dotnet-install.sh` from `dot.net` with `--jsonfile global.json --install-dir ~/.dotnet`.
    - (b) Pull the SDK image from `mcr.microsoft.com` (on the default allowlist; Docker is on the image). Copy its `/usr/share/dotnet` into `~/.dotnet` with `docker create` and `docker cp`, then remove the container. Start `dockerd` first if it is not running.
  - On success, append `export DOTNET_ROOT=$HOME/.dotnet`, `PATH` (with `~/.dotnet` and `~/.dotnet/tools`), `DOTNET_CLI_TELEMETRY_OPTOUT=1` and `DOTNET_NOLOGO=1` to `$CLAUDE_ENV_FILE`. Print one line naming the source used, the SDK version and the seconds taken.
  - On failure, print a loud stdout line ("No .NET SDK in this cloud session: C# will not compile; put 'C# not compiled' at the top of the PR body"). The line also names each source's error. Exit 0 so the session still starts (stdout of a `SessionStart` hook reaches the session's context).
  - Never set `DOTNET_ROOT` on the owner's PC.
- [x] 2. **Register the hook** in `.claude/settings.json` next to the `usage-tick` hook, with a timeout of 600 s (the SDK is about 200 MB). Keep the existing hook unchanged.
- [x] 3. **A test for the script's branching.** Cover: not remote, so it exits without touching anything. SDK already there, so it skips. Source (a) fails and (b) works, so the right env lines are written. Both fail, so the warning line is printed and it exits 0. Stub `curl` and `docker` on `PATH`; no network. Wire the test into the repo's existing script-test runner.
- [ ] 4. **Prove it in a real cloud session.** Start a cloud session on this branch the same way cloud slices are started. Read its result. Record which source worked and the time it took. Record that `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` ran to the end, with its pass/fail counts. If `DinoReader.BookBuilder` or `DinoReader.Core` needs something Linux lacks, record what and why.
- [ ] 5. **Only if (a) and (b) both fail in item 4:** add `builds.dotnet.microsoft.com` to the cloud environment's "Allowed domains" yourself. Keep "Limited". Do it through the owner's signed-in Chrome on https://claude.ai/code (environment selector under the message box, settings icon on the environment, Network access), on the owner's go of 2026-12-11. Then rerun item 4. If Chrome cannot reach claude.ai, report the access gap under the `chrome-browser` rule, not a click guide.
- [x] 6. **`tests/CLAUDE.md`, two lines.**
  - What a cloud session can build: the Dino core and Dino tests yes. Shared/Rtst tests, MAUI heads, Android and iOS no.
  - The warning rule: when the startup hook said "No .NET SDK", the PR body's first line is "C# not compiled: no .NET SDK in this cloud session".

**Not yet verified.**
- Everything in *Work*.
- Unchecked: whether `mcr.microsoft.com` image layers (served from `*.data.mcr.microsoft.com`) pass the default allowlist, and whether Docker's daemon runs in a cloud session. Item 4 settles both.

#### From review
- Skipped #6 (`reviews/613-medium.md`): "The branch edits a shared rules file directly; the global rule says a feature branch edits only its own slice file and `CLAUDE.md` changes in the `update-docs` index pass." - the slice's Touches line lists tests/CLAUDE.md, so the edit is accepted.
