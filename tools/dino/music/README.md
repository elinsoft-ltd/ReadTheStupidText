# Dino background music (Slice 483)

The 20 candidate tracks are listed, with source, author, licence and date, in `tools/dino/music/licences.json`.
The audio is never committed: `tools/dino/music/fetch-tracks.mjs` downloads it (sha256-pinned), `encode-tracks.mjs`
makes AAC `.m4a` at one loudness with 2 s fades, and the packs workflow builds the `dino-music` pack from
`picks.json` in this folder.

`picks.json` is written from the owner's listening answers (Slice 483 item 3) and does not exist until then:

```json
{ "defaultLoudness": 0.5, "order": ["<10 track ids from licences.json, in play order>"] }
```
