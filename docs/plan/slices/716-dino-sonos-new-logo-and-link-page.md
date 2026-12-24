# Slice 716 — Dino: the new logo on Sonos, and Sonos opens the link page by itself

**Product:** Dino

*Planned (new 2026-12-23, plan cleanup); not started.*

**Touches:** `docs/design/dino-reader/sonos/*.{svg,png}`, `worker/sonos-link.ts` (over 20 lines), `worker/sonos*.test.mjs`

**Untried:** Sonos opening the link page by itself

## Why
Moved out of Slice 479 (items C1 logos and C2). Owner, 2026-12-18: "it has still the old name and old logo! it should be fixed!". The name is fixed; the portal logos still show the dinosaur on flat pink, not the Slice 498 icon.
A link completed on 2026-12-22 (`sonos_link` `app_link`, `confirm_ok` from Dino 1.147.0, `token_ok`) with the Worker unchanged; it is not known whether Sonos opened the page by itself (on 2026-12-18 it opened nothing).

## Work
1. [ ] probe: `[phone]` S21, Sonos app, add the service: record whether the Dino Link screen or the browser opens with no help, plus the `sonos_link` rows.
2. [ ] Make the Sonos logo files from the Slice 498 app icon (`docs/design/dino-reader/sonos/`), upload them in the portal and Send to the sandbox ([portal editor](https://developer.sonos.com/s/new-sandbox-content-integration?applicationId=a6BPs000000qWNBMA2&page=brandAssets); a session does it in the owner's signed-in Chrome).
3. [ ] Only if nothing opens in item 1: Slice 479 item C2 as written there (custom scheme as `appUrl`, else no `appUrl`), with Worker tests, then repeat item 1.
