### Slice 652 — Dino iOS: the sideways shelf check passes

**Product:** Dino

*Status: planned (Slice 561 batch 12, item 10 of its new-slices list; flow or app bug, not yet known).*

`ios-landscape-shelf` failed in runs 49440974697 and 49450801677 (133 s; in the second, the tap on the "Open" dialog found no element, a flow fault because the flow still uses `openLink`).

## Work items

- [ ] 1. Replace `openLink` by launch arguments in the shelf, Record and reorder-pan flows. Verify: each flow's hooks run with no "Open" dialog.
- [ ] 2. Rerun the shelf flow; fix what it then shows. Verify: PASS with the markers book sheet `card=False` and `card=True width=580`.

**Touches:** `.maestro/dino/ios-landscape-shelf.yaml`, `ios-landscape-record.yaml`, `ios-shelf-reorder-pan.yaml`
