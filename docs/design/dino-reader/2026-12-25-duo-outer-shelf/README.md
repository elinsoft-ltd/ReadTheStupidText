# Closed iPhone Duo shelf: six options, F chosen (Slice 714)

- **Source:** <https://claude.ai/artifact/UPVaFqrpcp8awDNLjqy4om#artboard-OptF>, artifact `ddcab73a-09ad-4f46-a2ee-0382beb59144`, version `1798188526-a839`.
- **Copied:** 2026-12-25, byte for byte. `support.js` is not copied, so read the boards in a text editor.
- **Chosen by the owner, 2026-12-25: F.** The other boards are kept only as the options not taken.
- **Pictures:** the boards point at `/_blob/...` addresses that exist only in the artifact.

| Board | File | Title |
|---|---|---|
| A | `project/Main.dc.html` | Top right, as now (26 dp, 4 in) |
| B | `project/OptB.dc.html` | Bottom right of the cover |
| C | `project/OptC.dc.html` | Off the cover, beside the title |
| D | `project/OptD.dc.html` | On the corner, half off the cover |
| E | `project/OptE.dc.html` | Full width, 26 dp circle top right |
| **F** | `project/OptF.dc.html` | Full width, 34 dp circle top right (as every other shelf) |

`project/canvas.json` holds the boards' places.

**The boards do not draw the clock or the camera ring.** In the real stills those stand beside the first row of covers, not beside the header. Slice 714 Decision 6 says what the build does about it.

## The owner's prompt (2026-12-25)

> Slice 714 — owner decision on the open point (2026-12-25), mock F.
>
> The real problem on the closed (outer) iPhone Duo is the empty right-hand strip, not the menu circle's corner. The shelf keeps the ~84 pt clock/island column free for the whole height, so the covers shrink to ~104 pt and the circle lands on the printed titles.
>
> 1. On the outer Duo, only the header row (icon, "My stories", flag button) keeps clear of the clock/island column. The cover grid and the tab bar use the full width, with 16 pt padding on both sides. 3 columns stay (Decision 1).
> 2. The menu circle stays top-right at the Slice 618 values: 34 dp, 8 in, 18 dp glyph, 48 dp tap area. Titles go back to the normal shelf size and 2 lines.
> 3. So the "narrow covers" values from Decision 3 (13 pt, 3 lines, 26/4/14) no longer apply to the outer Duo. Check whether any other screen still hits Decision 3's rule (ChromeFamily.Phone with 3+ columns). If none does, remove the rule and its tests rather than leave dead values. Say which in the slice.
>
> First, before building: find the real right-hand safe area on the outer Duo from the retaken stills (draft release store-shots-dino-iphone-duo-outer-51641105745-1) or from the simulator's safeAreaInsets. Is it a full-height column or only beside the clock/island? Write down the numbers. If iOS reports the inset for the full height, apply it only to the header and let the grid ignore it below. Prove from a shot that nothing system-drawn sits under the covers there.
>
> Then retake the outer Duo stills and view them: every title whole, the circle at top right not hiding words a child needs (some overlap with printed cover art is accepted, as on every other shelf), nothing under the clock/island. Update the slice (Decisions, Work, Open point → resolved) and plan.md. Note in Slice 444 that its outer retake must use this layout.
