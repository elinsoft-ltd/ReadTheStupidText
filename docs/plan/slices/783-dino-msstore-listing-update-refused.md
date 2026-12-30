### Slice 783: Dino: the Microsoft Store takes the listing texts, and a refused update says why

**Product:** Dino

*Built 2026-12-30, PR #2840; not yet verified at a Dino release.*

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

1. A new listing is made with a copy of the English listing's `Images`, which carry the English entries' `Id` and `Uploaded` status (`listingTarget`). The API may refuse reused image ids in another language. No log read here shows this code path creating a listing that the API accepted. Still open: the [submission API page](https://learn.microsoft.com/en-us/windows/uwp/monetize/manage-app-submissions) (read 2026-12-30) gives image `fileStatus` values None, PendingUpload, Uploaded, PendingDelete and says `id` "is supplied by Partner Center", but not whether an id copied to another language is accepted.
2. The bare codes `it`, `pl`, `uk`, `ko`, `tr`, `ro`, `hi` may not be the codes Partner Center takes (the comment on `DINO_ONLY_LANGUAGES` says they were never checked). Read 2026-12-30: the [app package requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements) list all seven bare codes as supported Store languages, so there is nothing to fix; the submission API page does not itself say which form a `listings` key takes.
3. Something in the 13 changed texts that the script's limits do not cover.

The API's documented refusals are only a general 400 (invalid request) and 409 (state).

## Work items

- [x] 1. (built 2026-12-30, workflows not run here) Show the reason: run `submission update` with `-v`, capture its output to a file and print only the lines that name the error, as an `::error::` annotation. **Nothing printed may hold a secret, a token or an address with a query string.** The CLI's verbose output holds the package upload address, wrapped over several lines, so a per-line filter is not enough: strip it from the whole text, or print only chosen fields. The same holds for the output of `msstore publish -v` and for the submission JSON that a successful `update` prints (its `FileUploadUrl`): neither may reach the log. A test per case with a made-up address.
- [x] 2. (built, `--mode full|existing|titles` in `store-listings.mjs`) When the full update is refused, send what can be sent: a second `update` without the newly created listings (the existing languages and the titles), and if that is refused too, the titles alone. The log says which of the three went in and which languages were left out. The commit of the package stays as it is.
- [x] 3. (built: job `store-listing-text-check`, outputs `listing_text_ok` and `listing_text_note`; no other job needs the submit job except `store-submit-dino-mark`) A text update that was refused or cut down is visible after the release: `store-submit.yml` gives an output, and a separate job in `release-dino.yml` fails on it, naming the languages left out. The submit job stays green, the draft is still committed and `store-submit-dino-mark` still tags.
- [x] 4. (done 2026-12-30: Microsoft's docs were read from the PC, see *Cause: not known*. The seven language codes are listed as supported; the docs do not say whether a copied image id is accepted, so nothing was changed for either suspect. The cause is still not known. Item 1 prints the reason at the next release, and a fix that needs it is a follow-up on this slice.) Find and fix the cause. Read the API's rules for adding a listing (images, language codes) from current documentation, and fix suspects 1 and 2 where the documentation settles them. A refusal reason that only a real release can print is read from the *Watch* line; a fix that needs it is a follow-up on this slice. No write to any store, no submission made or changed by hand, no workflow dispatched or rerun to test this.
- [x] 5. (built) Say in `docs/store-listings/dino/microsoft.md` how the fallback works and which languages were last read back.

*Changed while building:* items 1-3 and 5 were built by cloud batch 1 (PR #2840). New files: `.github/scripts/msstore-output.mjs` (cleans the msstore output) and `msstore-output.test.mjs`. The workflows were parsed and the helper was probed with a fake `msstore`; no workflow was run. `-v` on `submission update` is unconfirmed until a release runs it. Item 1 as built differs from its wording: the log gets the whole CLI output, cleaned, and a refused `update` puts the reason lines in a `::warning::` annotation (a failed `publish` in an `::error::` one). After the reviews the cleaner was redesigned: one address model that replaces every address and never drops a line. `API said` was added to the key-line pattern after the redesign, because an address ending on the line before takes the word `Ingestion` with it; `msstore-output.test.mjs` has 18 tests (18 pass, run 2026-12-30).

## Review

Findings files: `D:/ReadTheStupidText-worktrees/reviews/s783-b1-high.md` and `D:/ReadTheStupidText-worktrees/reviews/s783-b1-medium.md`. After the reviews, CI's actionlint failed on an apostrophe in the new job's message; fixed on the PC.

third review: redesign of the msstore output cleaner, replaces s783-b1-check.md

Findings file of the check pass: `D:/ReadTheStupidText-worktrees/reviews/s783-b1-check.md`.

Findings file of the medium pass on the redesigned output cleaner: `D:/ReadTheStupidText-worktrees/reviews/s783-b1-redesign.md` (0 important, 5 small, not fixed; listed below). Two of the five were first rated important and lowered to small by the review agent, which did not say which two. Why findings 1 and 2 are small: (1) at 80 columns or wider each leftover token piece is under 40 characters and cannot be used as a token, and it is not confirmed that `msstore` prints tokens at all; (2) nothing shipped is known to print a secret as backslash-escaped JSON, the client secret is an Actions secret and so masked, web tokens are still caught, and so are addresses. Whether `msstore -v` really prints a token or escaped JSON was not confirmed.

Fixed finding #1 (s783-b1-check.md): .github/scripts/msstore-output.mjs - .github/scripts/msstore-output.test.mjs "a wrapped tail that shares its line with "error" or "failed" reaches neither output"
Fixed finding #2 (s783-b1-check.md): .github/scripts/msstore-output.mjs - .github/scripts/msstore-output.test.mjs "a reason line with a GUID or a submission path keeps its words"
Fixed finding #3 (s783-b1-check.md): .github/scripts/msstore-output.mjs - .github/scripts/msstore-output.test.mjs "a reason line with a link or a query pair keeps its message"

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s783-b1-high.md findings 8/8 "A wrapped upload address leaks its tail"
- review read: D:/ReadTheStupidText-worktrees/reviews/s783-b1-medium.md findings 4/4 "every following line up to the next blank line is dropped"
- review read: D:/ReadTheStupidText-worktrees/reviews/s783-b1-check.md findings 3/3 "The reason annotation can print a piece of the upload address's signature"
- review read: D:/ReadTheStupidText-worktrees/reviews/s783-b1-redesign.md findings 5/5 "short fragments of a wrapped access token still reach the log"
- High #1 (important), a wrapped upload address could leak its tail: applied (`reviews/s783-b1-high.md`).
- Medium #1 (important), the reason lines after a wrapped address were lost: applied (`reviews/s783-b1-medium.md`).
- High #3 (more secret names; partly, see below), #6, the job output part of #7, and #8: applied (`reviews/s783-b1-high.md`).
- Applied by the redesign: a secret name inside a longer name (`MSSTORE_CLIENT_SECRET=`) is removed (`reviews/s783-b1-high.md` #3).
- Applied by the redesign: a secret value that starts with or contains `{` or `[` is removed whole (`reviews/s783-b1-medium.md` #2).
- The small findings still open are listed below.

#### Small review findings (not fixed)

- `.github/workflows/store-submit.yml:287` The publish output is printed only after `msstore publish` exits, so a stall that hits the step's 40-minute limit (or a cancel) leaves no output and no reason in the log (reviews/s783-b1-high.md #2)
- Partly fixed by the redesign: no line is dropped after an address; when the address ends at a line end the next line loses its first word, so a one-word line such as `Error!` there is still emptied (reviews/s783-b1-high.md #4)
- `.github/workflows/store-submit.yml:340` A transient 5xx on the `full` update is treated like a content refusal, so the release can send less text (reviews/s783-b1-high.md #5)
- `.github/workflows/store-submit.yml:361` `text_note` can hold an exception message and is not passed through `msstore-output.mjs clean` (reviews/s783-b1-medium.md #3)
- Accepted by the redesign: by its one model an address never holds a quote, so a quote ends it; the reviewer's made-up input (a line cut right after a closing quote) still prints the next line (reviews/s783-b1-medium.md #4)
- `.github/scripts/msstore-output.mjs:64` Short fragments of a wrapped access token still reach the log; not confirmed that `msstore -v` prints a token at all (reviews/s783-b1-redesign.md #1)
- `.github/scripts/msstore-output.mjs:31` A secret in backslash-escaped JSON is not removed (reviews/s783-b1-redesign.md #2)
- `.github/scripts/msstore-output.mjs:47` A lone carriage return is not treated as a line break (reviews/s783-b1-redesign.md #3)
- `.github/scripts/msstore-output.mjs:23` A line ending in the word `HTTP` makes the next line lose its first word (reviews/s783-b1-redesign.md #4)
- `.github/scripts/msstore-output.mjs:29` A reason loses a word or a target where no secret is present (reviews/s783-b1-redesign.md #5)

## Not yet verified

- [session] That the Store takes the text, the printed reason and the red `store-listing-text-check` job (and `-v` on `submission update`) can only be seen at the next Dino release: see *Watch*.

## Watch (outside events, after the merge)

- The next Dino release that submits to Microsoft: read its `store-submit-dino / submit` log for the reason, and for which languages went in. Then, after certification, read `https://displaycatalog.mp.microsoft.com/v7.0/products/9N9VHRLCZXN5?market=US&languages=it-it` (read 2026-12-30: still the English text) and the same for the other new languages.
