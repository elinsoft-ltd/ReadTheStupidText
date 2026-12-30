### Slice 783: Dino: the Microsoft Store takes the listing texts, and a refused update says why

**Product:** Dino

*In progress (2026-12-30): claimed on `fix/s783`, draft PR.*

**Touches:** `.github/workflows/store-submit.yml` (under 80 lines), `.github/workflows/release-dino.yml` (under 30 lines), `.github/scripts/store-listings.mjs` (under 40 lines), `.github/scripts/store-listings.test.mjs` (under 80 lines), `docs/store-listings/dino/microsoft.md` (under 10 lines), `.github/scripts/msstore-output.mjs` (new, under 80 lines), `.github/scripts/msstore-output.test.mjs` (new, under 80 lines)

**Untried:** none

**Analytics:** none: release pipeline only; no screen, button or choice in the app.

## Why

The owner said yes on 2026-12-30 to sending Dino's Microsoft Store texts in all languages ([Slice 732](732-dino-stores-22-languages.md), PRs #2727 and #2827). The first release that carried them did not deliver them. English and German are not part of that yes or of this slice.

## What happened (read 2026-12-30)

- release-dino run [52748132566](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52748132566) attempt 2, job `store-submit-dino / submit` 163277750892, `dino-v1.151.0`: "Built 20 dino listings", "Updating submission product", "Error!", then the warning "Store listing text was not updated for this release: msstore submission update failed (-1)". The draft was committed (`CommitStarted`), so the app version went in with the old texts. The job is green.
- The releases before it (runs 52664401812 and 52659196613, `dino-v1.150.18` and `.17`) built 13 listings and logged "Listing text merged into the draft."
- The reason is not in the log. In msstore-cli v0.4.4, `Commands/Submission/UpdateCommand.cs` prints "Error!" and hands the exception to the logger only; the workflow runs `submission update` without `-v`.

## Cause: not known

Known, between the last good release (`dino-v1.150.18`) and `dino-v1.151.0`, in what builds the payload: the seven listings it, pl, uk, ko, tr, ro, hi were added (`29a400674`), and the descriptions of the other 13 changed to the 22-language text (`aa3d6839c`). The title pass (Slice 762) ran in the good releases too. Every built text passes the script's own length limits (run 2026-12-30).

Suspects, none shown:

1. A new listing is made with a copy of the English listing's `Images`, which carry the English entries' `Id` and `Uploaded` status (`listingTarget`). The API may refuse reused image ids in another language. No log read here shows this code path creating a listing that the API accepted.
2. The bare codes `it`, `pl`, `uk`, `ko`, `tr`, `ro`, `hi` may not be the codes Partner Center takes (the comment on `DINO_ONLY_LANGUAGES` says they were never checked).
3. Something in the 13 changed texts that the script's limits do not cover.

## Work items

- [x] 1. (built 2026-12-30, workflows not run here) Show the reason: run `submission update` with `-v`, capture its output to a file and print only the lines that name the error, as an `::error::` annotation. **Nothing printed may hold a secret, a token or an address with a query string.** The CLI's verbose output holds the package upload address, wrapped over several lines, so a per-line filter is not enough: strip it from the whole text, or print only chosen fields. The same holds for the output of `msstore publish -v` and for the submission JSON that a successful `update` prints (its `FileUploadUrl`): neither may reach the log. A test per case with a made-up address.
- [x] 2. (built, `--mode full|existing|titles` in `store-listings.mjs`) When the full update is refused, send what can be sent: a second `update` without the newly created listings (the existing languages and the titles), and if that is refused too, the titles alone. The log says which of the three went in and which languages were left out. The commit of the package stays as it is.
- [x] 3. (built: job `store-listing-text-check`, outputs `listing_text_ok` and `listing_text_note`; no other job needs the submit job except `store-submit-dino-mark`) A text update that was refused or cut down is visible after the release: `store-submit.yml` gives an output, and a separate job in `release-dino.yml` fails on it, naming the languages left out. The submit job stays green, the draft is still committed and `store-submit-dino-mark` still tags.
- [ ] 4. (not done: learn.microsoft.com did not resolve from the cloud session, and the only source read, msstore-cli v0.4.4 `UpdateCommand.cs` and `PublishCommand.cs` on github.com, says nothing on images or language codes; so neither suspect is settled and nothing was changed for them. Item 1 now prints the reason at the next release.) Find and fix the cause. Read the API's rules for adding a listing (images, language codes) from current documentation, and fix suspects 1 and 2 where the documentation settles them. A refusal reason that only a real release can print is read from the *Watch* line; a fix that needs it is a follow-up on this slice. No write to any store, no submission made or changed by hand, no workflow dispatched or rerun to test this.
- [x] 5. (built) Say in `docs/store-listings/dino/microsoft.md` how the fallback works and which languages were last read back.

## Watch (outside events, after the merge)

- The next Dino release that submits to Microsoft: read its `store-submit-dino / submit` log for the reason, and for which languages went in. Then, after certification, read `https://displaycatalog.mp.microsoft.com/v7.0/products/9N9VHRLCZXN5?market=US&languages=it-it` (read 2026-12-30: still the English text) and the same for the other new languages.
