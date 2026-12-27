#!/usr/bin/env bash
# Slice 750 A7: copies the newest package of every book into <app data container>/Library/full-shelf/<id>.dino of one simulator (FullShelfPlan.PackageFolder).
# One piece of code for the step "Put the book packages on the simulator (Duo store shots)" and for a replacement simulator (ios-sim-duo-replace.sh): a replacement starts with a clean app state.
# The container exists after the app's first start, so a launch and a terminate come first when it does not yet (the same as copy_full_shelf_packages in ios-sim-store-shots.sh).
# Usage: ios-sim-shelf-packages.sh <udid> <bundle id> <shelf root>   (shelf root: <book id>/story-v<n>.dino files, as fetch-shelf-packages.mjs writes them)
# Exit 0 when at least one package was copied, 1 when none was or the container cannot be found. macOS bash 3.2.
set -uo pipefail

[ "$#" -eq 3 ] || { echo "usage: $0 <udid> <bundle id> <shelf root>" >&2; exit 2; }
udid="$1"
bundle="$2"
shelf_root="$3"

container="$(xcrun simctl get_app_container "$udid" "$bundle" data 2>/dev/null < /dev/null || true)"
if [ -z "$container" ]; then
  xcrun simctl launch "$udid" "$bundle" > /dev/null 2>&1 < /dev/null || true
  sleep "${SHELF_LAUNCH_WAIT_SECONDS:-3}"
  xcrun simctl terminate "$udid" "$bundle" > /dev/null 2>&1 < /dev/null || true
  container="$(xcrun simctl get_app_container "$udid" "$bundle" data < /dev/null)" || { echo "::warning::no app data container on $udid" >&2; exit 1; }
fi
folder="$container/Library/full-shelf"
mkdir -p "$folder" || exit 1
count=0
for dir in "$shelf_root"/*/; do
  [ -d "$dir" ] || continue
  id="$(basename "$dir")"
  newest="$(find "$dir" -maxdepth 1 -name 'story-v*.dino' 2>/dev/null | sed -n 's/.*story-v\([0-9][0-9]*\)\.dino$/\1 &/p' | sort -n | tail -n 1 | cut -d' ' -f2- || true)"
  [ -n "$newest" ] || continue
  cp "$newest" "$folder/$id.dino" || exit 1
  count=$((count + 1))
done
echo "copied $count book package(s) to $folder"
[ "$count" -gt 0 ]
