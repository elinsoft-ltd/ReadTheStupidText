"""Per-sentence clip manifest (Slice 246 A2), version 3.

`manifest.json` of one book and language = {"version": 3, "book", "language", "entries": [{"index", "sentence", "hash", "voice", "direction", "variant", "clip", "text"}]},
one entry per spoken sentence index (clip N is highlight N). `hash` is the SHA-256 of the NFC sentence text. `variant` is "<service>-<settings tag>", the tag being the hash
of the request built for a probe text with this voice and delivery (Adapter.settings_tag), so another model, voice, style or direction never reuses a clip.
The clip file name is derived from hash + voice + variant, so a cache hit is "that file exists": an edited sentence has a new hash and renders one clip; an unchanged
one (or the same words spoken again in the same voice and delivery) keeps its file. Entries of indexes past the end of the book are dropped on save.
Slice 485: a book that has them also carries a "spoken" section, {"title", "ending", "nowStory"} each {hash, voice, direction, variant, clip, text}. The manifest stays version 3 with it (an extra key),
so apps already shipped, which accept only version 3 and ignore unknown keys, keep reading a re-rendered pack. The section is not part of `entries`, so `check-audio`'s position-by-position comparison never sees it.
"""
import hashlib
import json
import os
import re
import sys
import unicodedata

MANIFEST_VERSION = 3
SPOKEN_KEY = "spoken"
SPOKEN_KINDS = ("title", "ending", "nowStory")  # the book's name, "And that was the story of ...", "Now, the story of ..."
MANIFEST_NAME = "manifest.json"
UNSAFE_FILE_CHARS = re.compile(r"[^A-Za-z0-9_.-]")
HASH_CHARS_IN_NAME = 16
SHARED_FOLDER = "dino-content-shared"  # the shared books linked into worktrees (Slice 727); SHARED_FOLDER in tools/dino/content/shared.mjs


def refuse_shared_books(folder):
    """Slice 727: a linked worktree's books are one copy for every worktree on that version, and its deny-write permission does not stop a delete, so a `folder` that
    resolves (links followed) into the shared books is refused before anything is deleted or written."""
    if SHARED_FOLDER in os.path.normcase(os.path.realpath(folder)).split(os.sep):
        raise RuntimeError(f"{folder}: the books in this worktree are the shared read-only copy, so nothing was deleted or written; "
                           "first run: node tools/dino/content/content.mjs pull --own --dir content/dino")


def text_hash(text):
    return hashlib.sha256(unicodedata.normalize("NFC", text).encode("utf8")).hexdigest()


def file_safe(value):
    """A voice or service name as a file-name part: anything but letters, digits, '_', '.' and '-' becomes '_'."""
    return UNSAFE_FILE_CHARS.sub("_", value)


def clip_stem(text, voice, variant):
    return f"{text_hash(text)[:HASH_CHARS_IN_NAME]}-{file_safe(voice)}-{file_safe(variant)}"


class Manifest:
    def __init__(self, folder, book, language, readonly=False):
        """`readonly` (a dry run, which holds no folder lock) never renames an unreadable manifest: it warns and starts empty."""
        self.folder = folder
        self.book = book
        self.language = language
        self.readonly = readonly
        self.entries = {}
        self.spoken = {}
        self.wanted_stems = []  # the clip stems this run's dump wants, set by drop_stale
        path =os.path.join(folder, MANIFEST_NAME)
        if os.path.isfile(path):
            self.load(path)

    def load(self, path):
        """Reads the manifest; an unreadable or other-version file is an empty list, kept as manifest.json.bak and warned about, never silently overwritten."""
        try:
            with open(path, encoding="utf8") as f:
                data = json.load(f)
            if data["version"] != MANIFEST_VERSION:
                raise ValueError(f"version {data['version']}, expected {MANIFEST_VERSION}")
            loaded = {e["index"]: e for e in data["entries"] if e["clip"]}
            section = data.get(SPOKEN_KEY, {})
            if not isinstance(section, dict) or not all(isinstance(v, dict) for v in section.values()):
                raise ValueError(f"the {SPOKEN_KEY!r} section is not an object of objects")
            loaded_spoken = {k: v for k, v in section.items() if k in SPOKEN_KINDS and v.get("clip")}
        except (OSError, ValueError, KeyError, TypeError) as error:
            backup = path + ".bak"
            if self.readonly:
                print(f"WARNING: {path} is unreadable or old ({type(error).__name__}: {error}); counting from empty, the file is left as it is", file=sys.stderr)
                return
            refuse_shared_books(self.folder)
            os.replace(path, backup)
            print(f"WARNING: {path} is unreadable or old ({type(error).__name__}: {error}); starting empty, the old file is kept as {backup}", file=sys.stderr)
            return
        self.entries = loaded
        self.spoken = loaded_spoken

    def has_clip(self, clip):
        return os.path.isfile(os.path.join(self.folder, clip))

    def delete_clip(self, clip):
        """A dropped entry's old clip file goes with it (best effort: delete_unwanted keeps a stale clip whose stem a current sentence still wants, even with another
        extension). A clip name that is not a plain file name in the folder (`../x`, an absolute path) is skipped, never deleted."""
        refuse_shared_books(self.folder)
        if clip and os.path.basename(clip) == clip and self.has_clip(clip):
            os.remove(os.path.join(self.folder, clip))

    def set(self, sentence, delivery, variant, clip):
        if sentence.get("kind"):  # Slice 485: a title, ending or now-story line the dump lists after the sentences goes to the `spoken` section, never to the entries
            self.set_spoken(sentence["kind"], sentence["text"], delivery, variant, clip)
            return
        self.entries[sentence["index"]] = {
            "index": sentence["index"], "sentence": sentence.get("sentence"), "hash": text_hash(sentence["text"]), "voice": delivery.voice,
            "direction": delivery.direction, "variant": variant, "clip": clip, "text": sentence["text"]}
        if delivery.say:
            self.entries[sentence["index"]]["say"] = delivery.say  # the text Gemini read instead of `text` (Slice 246 A6); the clip name is keyed by it

    def set_spoken(self, kind, text, delivery, variant, clip):
        """Slice 485: the title, ending or now-story clip of the book. Not an entry: entries are keyed by sentence position, which check-audio compares one by one."""
        if kind not in SPOKEN_KINDS:
            raise ValueError(f"unknown spoken line {kind!r}, expected one of {SPOKEN_KINDS}")
        old = self.spoken.get(kind, {}).get("clip", "")
        self.spoken[kind] = {"hash": text_hash(text), "voice": delivery.voice, "direction": delivery.direction, "variant": variant, "clip": clip, "text": text}
        if delivery.say:
            self.spoken[kind]["say"] = delivery.say  # Slice 688: the reading-only spelling Gemini read instead of `text`; the app keys by the hash of `text` and ignores this
        if old and old != clip and not self.readonly and not self.names_clip(old) and not any(old.startswith(stem) for stem in self.wanted_stems):
            self.delete_clip(old)  # the replaced title or ending clip is orphaned unless an entry names the file or a sentence of this run still wants its stem

    def names_clip(self, clip):
        return any(e.get("clip") == clip for e in self.entries.values()) or any(e.get("clip") == clip for e in self.spoken.values())

    def drop_stale(self, current, spoken_current=None):
        """Forgets every entry that does not match the current dump: `current` maps a sentence index to its (delivery, variant, clip stem). An entry whose text, voice or
        variant changed (or whose index left the book) must never reach the packager under the new words, even when the run ends before reaching that sentence.
        Slice 485: `spoken_current` does the same for the `spoken` section (kind to (delivery, variant, clip stem)); a kind the dump no longer lists is dropped too."""
        if not self.readonly:
            refuse_shared_books(self.folder)
        dropped_clips = []
        for index in list(self.entries):
            entry = self.entries[index]
            if index not in current or not self.matches(entry, current[index]):
                dropped_clips.append(entry.get("clip", ""))
                del self.entries[index]
        # None means the dump carries no spoken list at all (an older dump): the spoken clips are left alone, never judged stale
        wanted = {**current, **{-1 - n: v for n, v in enumerate((spoken_current or {}).values())}}
        for kind in list(self.spoken) if spoken_current is not None else []:
            entry = self.spoken[kind]
            if kind not in spoken_current or not self.matches(entry, spoken_current[kind]):
                dropped_clips.append(entry.get("clip", ""))
                del self.spoken[kind]
        self.wanted_stems = [stem + "." for _, _, stem in wanted.values()]
        if not self.readonly:
            self.delete_unwanted(dropped_clips, wanted)
        return len(dropped_clips)

    def delete_unwanted(self, clips, current):
        """Deletes a dropped entry's clip file unless a surviving entry (or spoken line) names it or a current sentence's clip stem still wants it (identical text, or a line that moved index)."""
        if not self.readonly:
            refuse_shared_books(self.folder)
        kept = {entry.get("clip", "") for entry in self.entries.values()} | {entry.get("clip", "") for entry in self.spoken.values()}
        stems = [stem + "." for _, _, stem in current.values()]
        for clip in set(clips):
            if clip not in kept and not any(clip.startswith(stem) for stem in stems):
                self.delete_clip(clip)

    def matches(self, entry, identity):
        """The entry is for this sentence's voice, variant and text AND its clip file is still on disk (a deleted clip must never reach the packager)."""
        delivery, variant, stem = identity
        clip = entry.get("clip", "")
        return entry.get("voice") == delivery.voice and entry.get("variant") == variant and clip.startswith(stem + ".") and self.has_clip(clip)

    def save(self, keep_indexes):
        refuse_shared_books(self.folder)
        os.makedirs(self.folder, exist_ok=True)
        entries = [self.entries[i] for i in sorted(self.entries) if i in keep_indexes]
        data = {"version": MANIFEST_VERSION, "book": self.book, "language": self.language, "entries": entries}
        if self.spoken:
            data[SPOKEN_KEY] = {k: self.spoken[k] for k in SPOKEN_KINDS if k in self.spoken}
        path = os.path.join(self.folder, MANIFEST_NAME)
        temp = path + ".tmp"
        with open(temp, "w", encoding="utf8") as f:
            json.dump(data, f, ensure_ascii=False, indent=1)
        os.replace(temp, path)  # atomic: a kill mid-save leaves the old manifest, never a truncated one
