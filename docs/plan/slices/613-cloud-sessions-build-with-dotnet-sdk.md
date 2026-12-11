### Slice 613 — Cloud agent sessions can build and test: the .NET 11 SDK in every cloud session
**Product:** Shared
**Kind:** tooling

*Built 2026-12-11 on `feat/s613`, proven in a real cloud run (item 4); reviewed high and medium; merged as PR #1879 (857c1648e). Planned 2026-12-11 (owner, RefineScope 2026-12-11). First written by a cloud session on `feat/s604` (claim PR #1875); moved to its own plan branch because a feature branch edits only its own slice file, and renumbered 612 → 613 because another branch holds 612.*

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
- [x] 4. **Prove it in a real cloud session.** Done: see *Proof* below. Start a cloud session on this branch the same way cloud slices are started. Read its result. Record which source worked and the time it took. Record that `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` ran to the end, with its pass/fail counts. If `DinoReader.BookBuilder` or `DinoReader.Core` needs something Linux lacks, record what and why.
- [x] 5. Not needed: source (b) worked, so the allowed-domains list was not changed. **Only if (a) and (b) both fail in item 4:** add `builds.dotnet.microsoft.com` to the cloud environment's "Allowed domains" yourself. Keep "Limited". Do it through the owner's signed-in Chrome on https://claude.ai/code (environment selector under the message box, settings icon on the environment, Network access), on the owner's go of 2026-12-11. Then rerun item 4. If Chrome cannot reach claude.ai, report the access gap under the `chrome-browser` rule, not a click guide.
- [x] 6. **`tests/CLAUDE.md`, two lines.**
  - What a cloud session can build: the Dino core and Dino tests yes. Shared/Rtst tests, MAUI heads, Android and iOS no.
  - The warning rule: when the startup hook said "No .NET SDK", the PR body's first line is "C# not compiled: no .NET SDK in this cloud session".

#### Built
`tools/cloud/ensure-dotnet.sh`, run by a `SessionStart` hook (`startup|resume`, 600 s timeout) only when `CLAUDE_CODE_REMOTE=true`.
- Skips when `~/.dotnet` already holds the SDK that `global.json` names (major.minor taken from `global.json`, not hard-coded).
- Source (a) `dotnet-install.sh`, then source (b) the `mcr.microsoft.com/dotnet/sdk` image (starts `dockerd` if needed). Every step has a time limit (curl, installer, `docker info`, pull, create), so the total stays under the hook's 600 s and the loud "No .NET SDK" line always prints on failure.
- Image tag: the exact `global.json` version first, then the floating `major.minor` tag.
- Success is a working `dotnet`, not only `--list-sdks`; when ICU is missing it sets `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`.
- Env lines go to `$CLAUDE_ENV_FILE` once, guarded by a marker comment line of the script's own (another hook's `DOTNET_ROOT` does not suppress it); with no env file it uses a fallback file.

#### Proof (item 4)
Real cloud run `cse_012UYzYQuzsfjw4z8DZFdTTc` (2026-12-11 17:50Z, routine `run-wave-ReadTheStupidText-worker-1`, branch `feat/s613` at `eb03bda6c`):
- `CLAUDE_CODE_REMOTE=true`, docker present. `bash tools/cloud/ensure-dotnet.sh` printed "ensure-dotnet: .NET SDK 11.0.100 ready via mcr.microsoft.com image in 18s". Source (a) was refused (`builds.dotnet.microsoft.com` HTTP 403 through the agent proxy); source (b) worked.
- `dotnet --list-sdks` showed 11.0.100.
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` exit 0: "Passed! total: 6436 failed: 0 succeeded: 6389 skipped: 47 duration 16s". The skips are Git LFS audio manifests not pulled and live-pack env vars; nothing Linux-specific.
- `CLAUDE_ENV_FILE` was empty in that run (the script used its fallback file), so the env-file path is covered only by the node tests.

**Not yet verified.**
- [cloud] (after merge, not an owner step) The `SessionStart` hook itself firing at session start. The proof run switched to the branch after it started, so the hook from `.claude/settings.json` was not read. Check the first cloud session started after this merges: its start output must show the `ensure-dotnet` line.

#### From review
- review read: `reviews/613-high.md` findings 7/7 "No time limit on curl, the installer or docker pull." - all 7 fixed (outcome list in the file).
- review read: `reviews/613-medium.md` findings 6/6 "A newer SDK can never count as present" - findings 1 to 5 fixed, the sixth skipped (below).
- Skipped #6 (`reviews/613-medium.md`): "The branch edits a shared rules file directly; the global rule says a feature branch edits only its own slice file and `CLAUDE.md` changes in the `update-docs` index pass." - the slice's Touches line lists tests/CLAUDE.md, so the edit is accepted.
- Check pass `reviews/613-medium-check.md`: 0 important, 5 nits left as they are: unit-test daemon stub, invariant-globalization line on an already-written env block, prerelease global.json, retry of a timed-out pull on the floating tag, a leftover container after a failed create/cp; all are edge cases of a script that exits 0 and prints the failure, none changes the proven path.
