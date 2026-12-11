### Slice 612 — Cloud agent sessions can build and test: the .NET 11 SDK on the cloud environment
**Product:** Shared
**Kind:** tooling

**Touches:** the cloud environment's settings (network policy, setup script; not in the repo), `.github/CLAUDE.md` or `tests/CLAUDE.md` (one line on how a cloud session gets the SDK)

**Why.** Slice 604's cloud build (2026-12-11, claim PR #1875) could not compile or run any C# test: the session has no .NET SDK, and `global.json` needs 11.0.100. The official installer (`dot.net/v1/dotnet-install.sh`) redirects to `builds.dotnet.microsoft.com`, which the environment's network policy refuses (HTTP 403 through the agent proxy; `dotnetcli.azureedge.net` and `dotnetcli.blob.core.windows.net` too). `packages.microsoft.com` and `api.nuget.org` are reachable, but the Microsoft apt repo for Ubuntu 24.04 has no .NET SDK 11. Result: every cloud slice ships its C# unbuilt and its tests unrun, and the local coordinator finds the compile errors.

**Decisions.**
- Open (owner): allow `builds.dotnet.microsoft.com` on the cloud environment's network policy, or provide the SDK another way (a setup script that installs it, or a cached image).

**Work.**
- [ ] 1. The owner allows the host (or picks the other way) in the cloud environment's settings; an agent cannot change this.
- [ ] 2. A setup step installs SDK 11.0.100 into the session (`dotnet-install.sh --version 11.0.100 --install-dir ~/.dotnet`, then `PATH` and `DOTNET_ROOT`), so a plain `dotnet` resolves `global.json`. Never set `DOTNET_ROOT` to a worktree copy on the owner's PC; this is the cloud container only.
- [ ] 3. In a cloud session, `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` run to the end and pass. Record the run and its time here. If the Dino test project needs the MAUI workloads and they do not install on Linux, record which tests could not run and why.
- [ ] 4. One line in `tests/CLAUDE.md` saying what a cloud session can and cannot build (Core and Shared tests yes; MAUI app heads, Android and iOS code no, unless item 3 shows otherwise).
- [ ] 5. Slice 604's C# (`ReorderUsage.cs`, `ReorderFrameProbe`, the view wiring, `ReorderUsageTests`) is compiled and its tests run, once item 3 works; fix what fails.

**Not yet verified.**
- Everything in *Work*.
