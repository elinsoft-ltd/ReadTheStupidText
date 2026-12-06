# Campaigns

One row per ad (Slice 508). The `ad-builder` skill appends rows; never rename a slug once it is printed or posted, because the counter and the stores' reports are keyed by it.

Short link: `https://go.elinsoft.co.uk/<target>/<campaign>` (QR codes add `?q=1`). Targets: `dino`, `play`, `ios`, `windows`, `books` (product) and `cv` (career). Slug: `<channel>-<audience>-<lang>-<yymm>[-<n>]`, lower-case `a-z0-9`. A slug starting `test-` is a test link (counted in the Ninjalog index `campaigns_test`, never in `campaigns`). Counts: Ninjalog dashboard `campaigns`, see `docs/analytics/ninjalog-queries.md`.

| Slug | Short link | Target | Purpose | Channel | Audience | Language | Posted or handed out | Date | Pack folder |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `test-check-en-2612` | `https://go.elinsoft.co.uk/dino/test-check-en-2612` | dino | product | test | check | en | live check of the counter, not an ad | 2026-12 | none |
