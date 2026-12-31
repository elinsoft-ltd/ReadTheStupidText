"""The cast of a book's audio (Slice 246 A2): `content/dino/<book>/audio-cast.json`.

{
  "version": 1,
  "narrator": {"voice": "Hali", "style": "<delivery for narration>"},
  "characters": {"<speaker name as in the sentence dump>": {"voice": "Cleo", "style": "<delivery>", "direction": "<optional, applies to all their lines>"}},
  "directions": {"<sha-256 text hash>": "<direction>"},        // optional, follows the spoken text
  "lines": [                                                    // optional, one entry per line
    {"speaker": "<speaker as in the dump, null for the narrator>", "source": "<the line's English source text>",
     "occurrence": 2,                                           // 1-based; only when that speaker says that source more than once in the book
     "as": "<character name>",                                  // optional, only when speaker is null: speak the narration piece in that character's voice, style and direction (a chorus the dump tags as narration)
     "direction": "<direction, applies in every language>",
     "sing": {"style": "<song style and singer>", "seconds": 10},   // optional (Slice 770): a sung line, in every language; seconds 3 to 30, default 10
     "say": "<text Gemini reads instead>", "lang": "fa"}       // say is language-specific, so it needs lang
  ],
  "spoken": [                                                   // optional (Slice 688): the book's spoken title, ending and "now, the story" lines, which are not sentences
    {"kind": "title", "lang": "fa", "say": "<text Gemini reads instead>"}   // kind: title, ending or nowStory; a say is the whole sentence, one per kind and language
  ]
}

A line entry finds its line by the dump piece's `speaker` and English `source`, which are the same in every language, never by position (each language's dump orders its
pieces differently: Farsi puts tags first and moves animal sounds). `check` fails the run before any request when an entry matches no piece, matches several without an
`occurrence`, names an occurrence past the last, or sets one field of a piece twice. A `direction` entry applies to every language; a `say` entry only to the language in
its `lang` (other languages still match it against the dump, so a stale entry fails, but do not apply it). An entry may not target an animal-sound piece (`"sound": true` in the dump):
its source is localized and the count differs by language, so only spoken lines and narration can be keyed. A direction for one line beats the character's own. A hash key follows the spoken text when sentences move.
The delivery sent to the voice is `<style>; <direction>` (or just the style). The style holds no accent: `ACCENTS` adds the language's accent line (`<style>, <accent>`,
Slice 246 A8; only `fa` has one) once `check` knows the language. `audioPacks` (language to {version, hash, bytes}) is written by `BookBuilder build-audio` (Slice 246 B2) and ignored here.

A `say` (Slice 246 A6) is the text Gemini reads for that line instead of the book text (a pronunciation fix, e.g. one word with a vowel mark). The book text, the manifest
`hash` and the on-device voice are untouched; the clip is keyed by the spoken text. A line without its own `say` gets one from `say-words.json` when a word of that list is in it (Slice 784).

A `sing` (Slice 770) marks a line a character sings. It only names the song that may be used (`song_for`): the line stays an ordinary Gemini line until songs.py put that song's clip in the
folder, so adding `sing` re-renders nothing and a missing song never blocks a book.
"""
import hashlib
import json
import re
import unicodedata

import say_words
from clip_manifest import SPOKEN_KINDS, text_hash

CAST_VERSION = 1
HASH_KEY = re.compile(r"^[0-9a-f]{64}$")
STYLE_JOINER = "; "
ACCENT_JOINER = ", "
# Per-language accent line (Slice 246 A8), appended to the style when the delivery is built. Farsi's text is what every cast's style used to end with, so
# its delivery (and every Farsi clip cache key) is unchanged. A language without an entry gets no accent line.
ACCENTS = {"fa": "standard Tehrani accent"}
LINE_TEXT_FIELDS = ("direction", "say")  # each optional; an entry needs at least one of these, an `as` or a `sing`
SING_FIELD = "sing"
LINE_FIELDS = LINE_TEXT_FIELDS + ("as", SING_FIELD)
LANGUAGE_CODE = re.compile(r"^[a-z]{2,3}$")  # the dump's language, as BookBuilder writes it (fa, nb, en); "FA" or "fa-IR" would silently skip a say
SONG_MODEL = "eleven_music_v2_5"
SONG_VARIANT = "elevenlabs-song"
SONG_PROMPT = "{style} singing in {language}, light acoustic guitar and hand claps, simple catchy melody, mid tempo. Starts singing immediately, no intro."  # approved by the owner on 2026-12-30
SONG_TAG_CHARS = 8
DEFAULT_SONG_SECONDS = 10
MIN_SONG_SECONDS = 3
MAX_SONG_SECONDS = 30
LANGUAGE_NAMES = {"ar": "Arabic", "da": "Danish", "de": "German", "en": "English", "es": "Spanish", "fa": "Farsi", "fi": "Finnish", "fr": "French", "hi": "Hindi", "it": "Italian", "ja": "Japanese",
                  "ko": "Korean", "nb": "Norwegian", "nl": "Dutch", "pl": "Polish", "pt": "Portuguese", "ro": "Romanian", "ru": "Russian", "sv": "Swedish", "tr": "Turkish", "uk": "Ukrainian",
                  "zh": "Chinese"}  # how a song's prompt names the language it is sung in


class CastError(ValueError):
    """The cast file is invalid, or a speaker in the book has no voice."""


class Delivery:
    """What one sentence is spoken with."""

    def __init__(self, voice, style, direction, say=""):
        self.voice = voice
        self.style = style
        self.direction = direction
        self.say = say  # the text to read instead of the book text; "" = the book text

    @property
    def prompt(self):
        return f"{self.style}{STYLE_JOINER}{self.direction}" if self.direction else self.style


class Song:
    """The song a sung line may use (Slice 770): what ElevenLabs Music is asked for, besides the lyrics."""

    def __init__(self, style, seconds, language):
        self.prompt = SONG_PROMPT.format(style=style, language=LANGUAGE_NAMES[language])
        self.seconds = seconds

    @property
    def variant(self):
        """`elevenlabs-song-<tag>`: another model, prompt or length is another clip."""
        tag = hashlib.sha256(json.dumps([SONG_MODEL, self.prompt, self.seconds]).encode("utf8")).hexdigest()[:SONG_TAG_CHARS]
        return f"{SONG_VARIANT}-{tag}"


def load(path):
    with open(path, encoding="utf8") as f:
        return AudioCast(json.load(f), path)


def voice_entry(entry, label, path):
    if not isinstance(entry, dict) or not entry.get("voice") or not entry.get("style"):
        raise CastError(f"{path}: {label} needs a non-empty voice and style")
    return entry


def normalize_say(text):
    """The text a `say` is validated, sent and hashed as: NFC, trimmed."""
    return unicodedata.normalize("NFC", text).strip()


class AudioCast:
    def __init__(self, data, path="audio-cast.json"):
        self.path = path
        if data.get("version") != CAST_VERSION:
            raise CastError(f"{path}: version must be {CAST_VERSION}")
        self.narrator = voice_entry(data.get("narrator"), "narrator", path)
        self.characters = {name: voice_entry(e, f"character {name!r}", path) for name, e in (data.get("characters") or {}).items()}
        self.directions = data.get("directions") or {}
        for key, value in self.directions.items():
            self.check_hash_direction(key, value)
        self.lines = data.get("lines") or []
        for position, entry in enumerate(self.lines):
            self.check_line_entry(position, entry)
        self.spoken = data.get("spoken") or []
        self.check_spoken_entries()
        self.language = None  # set by check(); decides the accent line
        self.bound = None  # dump piece index -> {"direction": ..., "say": ...}; None until check() binds the entries to a dump

    def check_hash_direction(self, key, value):
        if not HASH_KEY.match(key):
            raise CastError(f"{self.path}: direction key {key!r} must be a SHA-256 text hash (per-line entries go in `lines`, keyed by speaker and source, not by index)")
        if not isinstance(value, str) or not value:
            raise CastError(f"{self.path}: direction for hash {key} must be a non-empty string")

    def check_line_entry(self, position, entry):
        problem = (f"{self.path}: lines[{position}] must be an object with a non-empty source, a speaker (null for the narrator), an optional occurrence (1 or more), "
                   "at least one of a non-empty direction, say, as or sing, and a lang when it has a say")
        if not isinstance(entry, dict) or not isinstance(entry.get("source"), str) or not entry["source"] or "speaker" not in entry:
            raise CastError(problem)
        if entry["speaker"] is not None and (not isinstance(entry["speaker"], str) or not entry["speaker"]):
            raise CastError(problem)
        occurrence = entry.get("occurrence")
        if "occurrence" in entry and (not isinstance(occurrence, int) or isinstance(occurrence, bool) or occurrence < 1):
            raise CastError(problem)
        if "as" in entry and (not isinstance(entry["as"], str) or entry["as"] not in self.characters):
            raise CastError(f"{self.path}: lines[{position}] `as` must name one of the cast's characters")
        if "as" in entry and entry["speaker"] is not None:
            raise CastError(f"{self.path}: lines[{position}] `as` applies only to narration pieces (speaker null); a spoken line already has its own character")
        texts = [normalize_say(entry[f]) if f == "say" and isinstance(entry[f], str) else entry.get(f) for f in LINE_TEXT_FIELDS if f in entry]
        if SING_FIELD in entry:
            self.check_sing(position, entry[SING_FIELD])
        if (not texts and "as" not in entry and SING_FIELD not in entry) or any(not isinstance(t, str) or not t.strip() for t in texts):
            raise CastError(problem)
        if "say" in entry and (not isinstance(entry.get("lang"), str) or not LANGUAGE_CODE.match(entry["lang"])):
            raise CastError(problem + " (lang is a lower-case code such as fa)")

    def check_sing(self, position, sing):
        """Slice 770: `sing` is {"style": non-empty text, "seconds"?: whole number from 3 to 30} and nothing else."""
        problem = (f"{self.path}: lines[{position}] `sing` must be an object with a non-empty style and an optional seconds "
                   f"(a whole number from {MIN_SONG_SECONDS} to {MAX_SONG_SECONDS})")
        if not isinstance(sing, dict) or not set(sing) <= {"style", "seconds"} or not isinstance(sing.get("style"), str) or not sing["style"].strip():
            raise CastError(problem)
        seconds = sing.get("seconds", DEFAULT_SONG_SECONDS)
        if not isinstance(seconds, int) or isinstance(seconds, bool) or not MIN_SONG_SECONDS <= seconds <= MAX_SONG_SECONDS:
            raise CastError(problem)

    def check_spoken_entries(self):
        """Slice 688: each `spoken` entry is {kind, lang, say} with a known kind, a lower-case lang and a non-empty say; a kind may be set once per language."""
        if not isinstance(self.spoken, list):
            raise CastError(f"{self.path}: spoken must be a list of {{kind, lang, say}} objects")
        seen = set()
        for position, entry in enumerate(self.spoken):
            problem = f"{self.path}: spoken[{position}] must be an object with a kind (one of {', '.join(SPOKEN_KINDS)}), a lower-case lang such as fa and a non-empty say"
            if not isinstance(entry, dict) or entry.get("kind") not in SPOKEN_KINDS or not isinstance(entry.get("lang"), str) or not LANGUAGE_CODE.match(entry["lang"]):
                raise CastError(problem)
            if not isinstance(entry.get("say"), str) or not normalize_say(entry["say"]):
                raise CastError(problem)
            key = (entry["kind"], entry["lang"])
            if key in seen:
                raise CastError(f"{self.path}: spoken[{position}] sets {entry['kind']} for {entry['lang']} a second time")
            seen.add(key)

    def direction_for(self, sentence):
        by_hash = self.directions.get(text_hash(sentence["text"]))
        if by_hash:
            return by_hash
        return self.bound_slot(sentence).get("direction", "")

    def say_for(self, sentence):
        return normalize_say(self.bound_slot(sentence).get("say", ""))  # NFC and trimmed, so the same spelling typed two ways sends and hashes alike

    def song_for(self, sentence):
        """The Song of a line marked `sing`, else None. The clip choice is the generator's: the song is used only when its clip file exists."""
        sing = self.bound_slot(sentence).get(SING_FIELD)
        return Song(sing["style"].strip(), sing.get("seconds", DEFAULT_SONG_SECONDS), self.language) if sing else None

    def bound_slot(self, sentence):
        if self.bound is None:
            if self.lines:
                raise CastError(f"{self.path}: check(sentences, language) must run before delivery(), or the line entries are silently dropped")
            return {}
        return self.bound.get(sentence["index"], {})

    def delivery(self, sentence, listed_words=True):
        """The Delivery for one dumped sentence ({"index", "text", "speaker", "narrator"}); raises CastError for a speaker with no entry.
        `listed_words=False` leaves say-words.json out: a song's lyrics take only the cast's own `say` (Slice 784)."""
        entry = self.narrator if sentence["narrator"] or not sentence.get("speaker") else self.characters.get(sentence["speaker"])
        if entry is None:
            raise CastError(f"{self.path}: no character entry for speaker {sentence['speaker']!r} (sentence {sentence['index']})")
        entry = self.characters[self.bound_slot(sentence)["as"]] if "as" in self.bound_slot(sentence) else entry  # a line spoken as another character (a chorus the dump tags as narration)
        direction = self.direction_for(sentence) or entry.get("direction") or ""
        style = self.styled(entry["style"])
        say = self.say_for(sentence) or (normalize_say(say_words.say_of(sentence["text"], self.language)) if listed_words else "")
        return Delivery(entry["voice"], style, direction, say)

    def styled(self, style):
        if self.language is None:
            raise CastError(f"{self.path}: check(sentences, language) must run before delivery(), or the language's accent line is silently dropped")
        accent = ACCENTS.get(self.language)
        return f"{style}{ACCENT_JOINER}{accent}" if accent else style

    def check(self, sentences, language):
        """Fails before any request when a speaker has no voice, or a line entry matches no piece, is ambiguous, targets a sound or sets one field of a piece twice. Binds the entries to this dump."""
        if not isinstance(language, str) or not LANGUAGE_CODE.match(language):
            raise CastError(f"{self.path}: language {language!r} must be a lower-case code such as fa")
        self.language = language
        self.bound = {}
        for sentence in sentences:
            self.delivery(sentence)
        for position, entry in enumerate(self.lines):
            if SING_FIELD in entry and language not in LANGUAGE_NAMES:
                raise CastError(f"{self.path}: lines[{position}] is sung, but LANGUAGE_NAMES in audio_cast.py has no name for {language!r}")
            fields = [f for f in LINE_FIELDS if f in entry and (f != "say" or entry["lang"] == language)]  # a say belongs to one language, the rest to all
            self.bind(position, entry, self.find_piece(position, entry, sentences), fields)
        self.bind_spoken(sentences, language)

    def bind_spoken(self, sentences, language):
        """Slice 688: a `spoken` entry of this language gives the dump's spoken piece of the same `kind` its `say`; an entry whose piece is not in the dump fails (a stale entry),
        and an entry of another language is not applied (it cannot be matched: the dump is one language's)."""
        pieces = {s["kind"]: s for s in sentences if s.get("kind")}
        for position, entry in enumerate(self.spoken):
            if entry["lang"] != language:
                continue
            piece = pieces.get(entry["kind"])
            if piece is None:
                raise CastError(f"{self.path}: spoken[{position}] ({entry['kind']} in {language}) matches no spoken line of the dump; regenerate the dump or remove the entry")
            self.bound.setdefault(piece["index"], {})["say"] = entry["say"]

    def find_piece(self, position, entry, sentences):
        source = unicodedata.normalize("NFC", entry["source"])
        matches = [s for s in sentences if s.get("speaker") == entry["speaker"] and unicodedata.normalize("NFC", s.get("source") or "") == source]
        found = [s for s in matches if not s.get("sound")]  # sound pieces never count: a spoken line sharing speaker and source with one stays selectable
        label = f"{self.path}: lines[{position}] ({entry['speaker']!r} saying {entry['source']!r})"
        if not matches:
            raise CastError(f"{label} matches no line of the book; the speaker or the English source changed")
        if not found:
            raise CastError(f"{label} targets an animal sound; sounds cannot be keyed by a line entry (their source differs by language)")
        occurrence = entry.get("occurrence")
        if occurrence is None and len(found) > 1:
            raise CastError(f"{label} matches {len(found)} lines; add an occurrence from 1 to {len(found)}")
        if occurrence is not None and occurrence > len(found):
            raise CastError(f"{label} names occurrence {occurrence} but the book has only {len(found)}")
        return found[(occurrence or 1) - 1]

    def bind(self, position, entry, piece, fields):
        slot = self.bound.setdefault(piece["index"], {})
        for field in fields:
            if field == "direction" and text_hash(piece["text"]) in self.directions:
                raise CastError(f"{self.path}: lines[{position}] sets a direction for a line that already has a hash-keyed direction; keep only one of them")
            if field in slot:
                raise CastError(f"{self.path}: lines[{position}] sets {field} for a line that another entry already set")
            slot[field] = entry[field]
