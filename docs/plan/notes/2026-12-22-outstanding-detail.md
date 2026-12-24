# Outstanding work, full text (2026-12-22)

Moved out of plan.md to keep it within its size budget.

- **Slice 444, iPhone Duo screenshots and preview (store push only on the owner's ask that turn):** read 2026-12-21: still no Duo run on record. Newest 8 `dinoreader-ios-sim.yml` runs (2026-12-20 22:35Z to 2026-12-21 07:11Z) are 4 success, 4 failure; newest, 50749100031 on main (07:11Z), succeeded but ran the ordinary "Run the flow" step (no Duo steps), so it is not `duo_store_shots`. Check: `gh run list --workflow dinoreader-ios-sim.yml -L 8`. Duo shots go to a draft release (by design, item 2). Next builder: `gh workflow run dinoreader-ios-sim.yml -f duo_store_shots=true -f device_patterns="iPhone Duo" -f duo_display=outer`, then `inner`; take the PNGs from the draft release, caption (`store-captions.ps1 -Form iphone-duo-outer|inner`); push only on the owner's ask that turn. Full text: [note](../../../docs/plan/notes/2026-12-13-outstanding-detail.md).
