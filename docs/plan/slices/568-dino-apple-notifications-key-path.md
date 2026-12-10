# Slice 568 — Dino: apple-notifications.mjs finds the Apple key file the secrets store names
**Product:** Dino

*Plan-cleanup check 2026-12-09: keep open. Both items are the slice's own work and unbuilt: `origin/main` `apple-notifications.mjs` line 80 still does `resolve(root, "dinoreader", value)`; no commit since 240d9f61e. No waits, no outside events.*

*Planned 2026-12-09 while running Slice 458's live steps.*

**Touches:** `tools/dino/store-notifications/apple-notifications.mjs`, `tools/dino/store-notifications/*.test.mjs`

**Why:** line 80 resolves `APPLE_IAP_KEY_P8_FILE` against `D:/secrets/dinoreader/`, but the stored value already starts with `dinoreader/` (`dinoreader/SubscriptionKey_...p8`), so the script says the key is missing. The 2026-12-09 run needed `APPLE_IAP_KEY_P8_FILE` set to the absolute path by hand. The script also printed a Node `Assertion failed: !(handle->flags & UV_HANDLE_CLOSING)` line after each run.

## Work items
1. [ ] Resolve the key path relative to the secrets store root (`D:/secrets/`), and accept an absolute path; a test covers both forms.
2. [ ] The script exits without the libuv assertion line (close open handles before exit).
