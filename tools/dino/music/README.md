# Dino background music (Slice 483)

The candidate tracks (40 entries) are listed, with source, author, licence and date, in `tools/dino/music/licences.json`.
The audio is never committed: `tools/dino/music/fetch-tracks.mjs` downloads it (sha256-pinned), `encode-tracks.mjs`
makes AAC `.m4a` at one loudness with 2 s fades, and the packs workflow builds the `dino-music` pack from
`picks.json` in this folder.

## One file per track (Slice 656a)

`build-pack.mjs <encoded> <packDir> <version> <outDir>` also writes, into `outDir`, each picked track as its own file,
`dino-music-<id>-<first 8 hex of sha256>.m4a` (the encoder's `.m4a`; a changed track gets a new name), and the track list
`dino-music-tracks-<version>.json`: per track id, title, author, file, seconds, sha256, sizeBytes and order, plus the
default loudness, the credit lines and `licences` (the picked entries of `licences.json`).

`packs.yml` uploads these next to the old `dino-music-<v>.zip` and adds a catalog entry `dino-music-tracks` (the track
list's url, sha256 and version, kind `music`). The old `dino-music` zip entry is unchanged, so old apps keep working
and ignore the new id. `music_pack` = `<version>@<tag>` carries the zip, the track list and every track file over from
that release, each checked against GitHub's recorded asset digest and the track list's sha256. A rebuild (`music_pack`
= `<version>`) makes every track fresh; the encoder is not byte-for-byte repeatable, so a new name means a new sha.

GitHub's limits for one release (docs.github.com, About releases): up to 1,000 release assets per release, each file
under 2 GiB, no limit on total size or bandwidth. This pack adds 10 assets (9 tracks and the list), far inside both.

`picks.json` is written from the owner's listening answers (Slice 483 item 3) and holds the owner's 9 tracks in play order (Slice 655: "Esta tarde vi llover" was dropped, Dunes plays first):

```json
{ "defaultLoudness": 0.45, "order": ["<9 track ids from licences.json, in play order>"] }
```
