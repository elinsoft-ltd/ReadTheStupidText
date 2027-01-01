#!/usr/bin/env bash
# Slice 613: make the .NET 11 SDK available in a Claude cloud session (SessionStart hook in .claude/settings.json).
# Does nothing outside a cloud session (CLAUDE_CODE_REMOTE != true), so DOTNET_ROOT is never set on the owner's PC.
# Sources, first that works wins: (a) dotnet-install.sh from dot.net, (b) the SDK image on mcr.microsoft.com copied out with docker.
# Always exits 0 so the session starts; on failure it prints a loud line (a SessionStart hook's stdout reaches the session).
# Test seams: HOME, CLAUDE_ENV_FILE, REPO_ROOT, DOTNET_INSTALL_URL, DOTNET_SDK_IMAGE_REPO (tools/cloud/ensure-dotnet.test.mjs).

[ "$CLAUDE_CODE_REMOTE" = "true" ] || exit 0

REPO_ROOT="${REPO_ROOT:-$(cd "$(dirname "$0")/../.." && pwd)}"
DOTNET_DIR="$HOME/.dotnet"
INSTALL_URL="${DOTNET_INSTALL_URL:-https://dot.net/v1/dotnet-install.sh}"
IMAGE_REPO="${DOTNET_SDK_IMAGE_REPO:-mcr.microsoft.com/dotnet/sdk}"
START=$SECONDS
ERRORS=""
INVARIANT=0
# Time limits (seconds) so the whole script stays well under the hook's 600 s and the warning always prints:
# worst case is 60 + 200 for source (a), then for source (b) 5 (first docker info) + 35 (docker wait: 30 s budget plus
# one last 5 s docker info) + 2 x 90 (two tag pulls) + 30 (create) + 45 (copy) + 10 (rm): 565 s if every step hits
# its limit. Each limit can be changed by env.
CURL_MAX="${DOTNET_CURL_MAX_TIME:-60}"
INSTALL_MAX="${DOTNET_INSTALL_MAX_TIME:-200}"
PULL_MAX="${DOTNET_PULL_MAX_TIME:-90}"
CP_MAX="${DOTNET_CP_MAX_TIME:-45}"
CREATE_MAX="${DOTNET_CREATE_MAX_TIME:-30}"
INFO_MAX="${DOTNET_DOCKER_INFO_MAX_TIME:-5}"
DOCKER_WAIT="${DOTNET_DOCKER_WAIT_TIME:-30}"
ENV_MARKER="# ensure-dotnet (Slice 613)"

# Runs an external command under `timeout` when it exists (else unlimited).
limited() {
  local secs="$1"; shift
  if command -v timeout >/dev/null 2>&1; then timeout "$secs" "$@"; else "$@"; fi
}

# The SDK global.json asks for with rollForward latestPatch: same major.minor and feature band (11.0.101 -> 11.0.1xx).
sdk_band_regex() {
  local v major minor patch
  v="$(grep -E '"version"' "$REPO_ROOT/global.json" 2>/dev/null | head -n 1 | sed -E 's/.*"version"[^"]*"([^"-]+).*/\1/')"
  IFS=. read -r major minor patch <<< "${v:-11.0.100}"
  echo "^${major:-11}\\.${minor:-0}\\.${patch:0:1}[0-9][0-9]( |\$)"
}

# The version global.json asks for: the floor (11.0.101 does not accept an installed 11.0.100, while 11.0.1xx at or above it counts).
sdk_floor() {
  local v
  v="$(grep -E '"version"' "$REPO_ROOT/global.json" 2>/dev/null | head -n 1 | sed -E 's/.*"version"[^"]*"([^"-]+).*/\1/')"
  echo "${v:-11.0.100}"
}

# Newest installed SDK in the band that is at or above the floor (sort -V orders the dotted versions, so the order of --list-sdks is not relied on).
sdk_version() {
  local floor v best=""
  floor="$(sdk_floor)"
  while read -r v _; do
    [ -n "$v" ] || continue
    [ "$(printf '%s\n%s\n' "$floor" "$v" | sort -V | head -n 1)" = "$floor" ] && best="$v"
  done < <("$DOTNET_DIR/dotnet" --list-sdks 2>/dev/null | grep -E "$(sdk_band_regex)" | sort -V)
  echo "$best"
}

add_error() { ERRORS="$ERRORS [$1: $2]"; }

last_lines() { echo "$1" | tail -n 3 | tr '\n' ' '; }

# The SDK must really start: `--list-sdks` works without libicu, `--version` does not. When it only starts with
# invariant globalization, the env lines carry that (DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1; culture-sensitive code differs).
sdk_runs() {
  [ -n "$(sdk_version)" ] || return 1
  "$DOTNET_DIR/dotnet" --version >/dev/null 2>&1 && return 0
  if DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 "$DOTNET_DIR/dotnet" --version >/dev/null 2>&1; then
    INVARIANT=1; return 0
  fi
  return 1
}

write_env() {
  [ -n "$CLAUDE_ENV_FILE" ] || return 0
  # Resume runs reuse the env file: write the block once (our marker and our PATH line, not another hook's DOTNET_ROOT).
  if grep -qFx "$ENV_MARKER" "$CLAUDE_ENV_FILE" 2>/dev/null \
    && grep -qFx "export PATH=\"$DOTNET_DIR:$DOTNET_DIR/tools:\$PATH\"" "$CLAUDE_ENV_FILE" 2>/dev/null; then
    return 0
  fi
  {
    echo "$ENV_MARKER"
    echo "export DOTNET_ROOT=\"$DOTNET_DIR\""
    echo "export PATH=\"$DOTNET_DIR:$DOTNET_DIR/tools:\$PATH\""
    echo "export DOTNET_CLI_TELEMETRY_OPTOUT=1"
    echo "export DOTNET_NOLOGO=1"
    [ "$INVARIANT" = "1" ] && echo "export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1"
  } >> "$CLAUDE_ENV_FILE"
}

report_ok() {
  write_env
  echo "ensure-dotnet: .NET SDK $(sdk_version) ready via $1 in $((SECONDS - START))s"
  exit 0
}

try_install_script() {
  local script out rc
  script="$(mktemp)"
  out="$(curl -fsSL --connect-timeout 15 --max-time "$CURL_MAX" "$INSTALL_URL" -o "$script" 2>&1)"; rc=$?
  if [ $rc -ne 0 ]; then
    add_error "dotnet-install.sh" "download failed: curl exit $rc $(last_lines "$out")"; rm -f "$script"; return 1
  fi
  out="$(limited "$INSTALL_MAX" bash "$script" --jsonfile "$REPO_ROOT/global.json" --install-dir "$DOTNET_DIR" 2>&1)"; rc=$?
  rm -f "$script"
  if [ $rc -ne 0 ]; then
    add_error "dotnet-install.sh" "install failed (exit $rc, 124 = timed out): $(last_lines "$out")"; return 1
  fi
  sdk_runs || { add_error "dotnet-install.sh" "no working 11.0.1xx SDK after install (dotnet --version failed)"; return 1; }
}

ensure_docker() {
  limited "$INFO_MAX" docker info >/dev/null 2>&1 && return 0
  (dockerd >/tmp/ensure-dotnet-dockerd.log 2>&1 &)
  local t0=$SECONDS
  while [ $((SECONDS - t0)) -lt "$DOCKER_WAIT" ]; do
    limited "$INFO_MAX" docker info >/dev/null 2>&1 && return 0
    sleep 2
  done
  return 1
}

sdk_image_tag() {
  local v
  v="$(grep -E '"version"' "$REPO_ROOT/global.json" | head -n 1 | sed -E 's/.*"version"[^"]*"([^"]+)".*/\1/')"
  echo "${v:-11.0}"
}

# Pulls the exact tag (11.0.101), else the floating major.minor tag (11.0); sets PULLED_IMAGE to the one that worked.
pull_sdk_image() {
  local exact minor tag out
  exact="$(sdk_image_tag)"; minor="${exact%.*}"
  for tag in "$exact" "$minor"; do
    out="$(limited "$PULL_MAX" docker pull "$IMAGE_REPO:$tag" 2>&1)" && { PULLED_IMAGE="$IMAGE_REPO:$tag"; return 0; }
    add_error "mcr image" "pull $IMAGE_REPO:$tag failed: $(last_lines "$out")"
    [ "$minor" = "$exact" ] && break
  done
  return 1
}

try_mcr_image() {
  local image cid out rc errf
  command -v docker >/dev/null 2>&1 || { add_error "mcr image" "docker not found"; return 1; }
  ensure_docker || { add_error "mcr image" "docker daemon not running"; return 1; }
  pull_sdk_image || return 1
  image="$PULLED_IMAGE"
  errf="$(mktemp)"
  # stdout only is the container id: a platform warning on stderr must not become part of it.
  cid="$(limited "$CREATE_MAX" docker create "$image" 2>"$errf" | tail -n 1)"
  if [ -z "$cid" ]; then
    add_error "mcr image" "create failed: $(last_lines "$(cat "$errf")")"; rm -f "$errf"; return 1
  fi
  rm -f "$errf"
  mkdir -p "$DOTNET_DIR"
  out="$(limited "$CP_MAX" docker cp "$cid:/usr/share/dotnet/." "$DOTNET_DIR" 2>&1)"; rc=$?
  limited 10 docker rm "$cid" >/dev/null 2>&1
  [ $rc -eq 0 ] || { add_error "mcr image" "copy failed (exit $rc): $(last_lines "$out")"; return 1; }
  sdk_runs || { add_error "mcr image" "no working 11.0.1xx SDK after copy (dotnet --version failed)"; return 1; }
}

sdk_runs && { echo "ensure-dotnet: .NET SDK $(sdk_version) already in $DOTNET_DIR, skipped"; write_env; exit 0; }

try_install_script && report_ok "dotnet-install.sh (dot.net)"
try_mcr_image && report_ok "mcr.microsoft.com image"

echo "No .NET SDK in this cloud session: C# will not compile; put 'C# not compiled' at the top of the PR body.$ERRORS"
exit 0
