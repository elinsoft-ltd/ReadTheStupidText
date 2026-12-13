"""Compare a book's shipped text with a pack manifest, piece by piece (Slice 572 item 1). Read-only: it reads two local files and never calls R2 or the Worker.

    python compare_pack_hashes.py --sentences tmp/book-ar.json --manifest tmp/ar-manifest.json

`--sentences` is the BookBuilder `dump-sentences` output of the shipped book (what the app hashes, in the app's piece order); `--manifest` is the pack's `manifest.json`
(download it by hand). A piece differs when the manifest has no entry for its index (`no_entry`) or the entry's hash is not the SHA-256 of the piece's NFC text, the way
`PremadeAudio.HashOf` in the app and `clip_manifest.text_hash` in the builder hash it. Each difference gets a likely cause from the entry's own `text`, and the report names positions,
languages and short hashes, never the text. Exit code 0 when every piece matches, 1 when any differs, 2 for an unreadable input.
"""
import argparse
import json
import sys
import unicodedata

from clip_manifest import text_hash

SHORT = 12


def is_spoken(text):
    """The app's PremadeAudio.IsSpoken: a piece with a letter or digit."""
    return any(c.isalnum() for c in text)


def squash(text):
    return " ".join(text.split())


def cause(shipped, entry_text):
    """Why a hash differs, judged from the text the pack was built from (None when the entry kept no text)."""
    if entry_text is None:
        return "pack entry has no text to compare"
    if entry_text == shipped:
        return "pack hash is not the hash of its own text"
    if unicodedata.normalize("NFC", entry_text) == unicodedata.normalize("NFC", shipped):
        return "unicode normalisation"
    if squash(entry_text) == squash(shipped):
        return "whitespace"
    return "text edited after the pack was built"


def compare(sentences, manifest):
    """Returns the differing pieces as dicts {index, kind, cause, shipped, pack}; the hashes are full, `report` shortens them."""
    entries = {}
    for e in manifest.get("entries", []):
        if e.get("clip"):
            entries.setdefault(e["index"], e)  # the app keeps the first entry of a duplicate index (PremadeAudio.ClipsOf: clips.TryAdd)
    shipped = {s["index"]: s["text"] for s in sentences if is_spoken(s["text"]) and not s.get("sound")}
    found = []
    for index in sorted(shipped):
        text = shipped[index]
        entry = entries.get(index)
        if entry is None:
            found.append({"index": index, "kind": "no_entry", "cause": "the pack has no clip for this position (a new or untranslated line)", "shipped": text_hash(text), "pack": None})
        elif entry.get("hash", "").lower() != text_hash(text):
            found.append({"index": index, "kind": "text_mismatch", "cause": cause(text, entry.get("text")), "shipped": text_hash(text), "pack": entry.get("hash", "").lower()})
    for index in sorted(set(entries) - set(shipped)):
        found.append({"index": index, "kind": "extra_entry", "cause": "the pack has a clip past the end of the shipped text", "shipped": None, "pack": entries[index].get("hash", "").lower()})
    return found


def report(language, found, total):
    lines = [f"{language}: {len(found)} of {total} pieces differ" if found else f"{language}: all {total} pieces match"]
    for d in found:
        lines.append(f"  piece {d['index']}: {d['kind']}, {d['cause']} (shipped {(d['shipped'] or '-')[:SHORT]}, pack {(d['pack'] or '-')[:SHORT]})")
    return "\n".join(lines)


def load(path):
    with open(path, encoding="utf8") as f:
        return json.load(f)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--sentences", required=True, help="dump-sentences JSON of the shipped book")
    parser.add_argument("--manifest", required=True, help="the pack's manifest.json")
    args = parser.parse_args(argv)
    try:
        dump, manifest = load(args.sentences), load(args.manifest)
        sentences = dump["sentences"]
    except (OSError, ValueError, KeyError, TypeError) as error:
        print(f"cannot read the inputs: {type(error).__name__}: {error}", file=sys.stderr)
        return 2
    found = compare(sentences, manifest)
    total = sum(1 for s in sentences if is_spoken(s["text"]) and not s.get("sound"))
    print(report(manifest.get("language") or dump.get("language") or "?", found, total))
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main())
