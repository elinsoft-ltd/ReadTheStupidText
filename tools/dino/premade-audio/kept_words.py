"""Slice 809: a listed sound word is never asked of the voice where a kept recording of it exists. say-words.json names the recordings per voice; a line holding the word is
split around it, only the text around the word goes to Gemini (batch.py, each piece its own clip), and the Generator joins the pieces and the kept file into the line's clip.

A line that is only the word sends nothing. The joined clip's variant is `<service>-<settings tag>-kept-<tag>`, the tag made from the recordings used and the join recipe, so swapping a
recording file makes the next render build the line again under a new name. `accepted-clips.json` lists the clips the owner accepted before this: such a plain clip is kept as it is.
SayWords.cs (check-audio) fails a clip of a voice that has a recording for a word its text holds, unless its variant holds `-kept-` or the clip is in that record.
"""
import collections
import functools
import hashlib
import json
import os
import re
import subprocess

import audio_cast
import encode
import say_words
from clip_manifest import clip_stem, text_hash
from run_common import FORMAT_WAV

HERE = os.path.dirname(os.path.abspath(__file__))
ACCEPTED_PATH = os.path.join(HERE, "accepted-clips.json")
KEPT_MARK = "-kept-"
RECIPE = "join1"  # change it and every joined line is built again
TEXT, WORD = "text", "word"
BUILT, WAIT, FAILED = "built", "wait", "failed"
SAMPLE_RATE = 24000
FORMAT = f"aformat=sample_fmts=fltp:sample_rates={SAMPLE_RATE}:channel_layouts=mono"
FADE_IN, FADE_OUT = 0.01, 0.03
PAUSE_STRONG, PAUSE_WEAK, PAUSE_NONE = 0.35, 0.2, 0.06
STRONG, WEAK = ".!?\u061f\u2026", ",\u060c;\u061b:\u2013\u2014-"
MAX_GAIN_DB = 12.0
REFERENCE_CLIPS = 8
MEAN_VOLUME = re.compile(r"mean_volume: (-?[\d.]+) dB")
SOURCE_KEPT, SOURCE_ACCEPTED, SOURCE_VOICE = "a kept recording", "a clip the owner accepted earlier", "the voice itself: the owner has to hear this one"


class KeptWordError(ValueError):
    """The record, a recording or a line cannot be used: nothing is sent before it is fixed."""


@functools.lru_cache(maxsize=None)
def read_accepted(path):
    try:
        with open(path, encoding="utf8") as f:
            data = json.load(f)
        if not all(isinstance(names, list) and all(isinstance(name, str) for name in names) for names in data.values()):
            raise ValueError("every entry must be a list of clip file names")
        return {key: frozenset(names) for key, names in data.items()}
    except (OSError, ValueError, AttributeError) as error:
        raise KeptWordError(f"{path} cannot be read ({type(error).__name__}: {error})") from error


def accepted_clips(book, language, path=None):
    """The clip files of `<book>/<language>` the owner accepted before Slice 809; a missing or malformed record is an error, never an empty one."""
    return read_accepted(path or ACCEPTED_PATH).get(f"{book}/{language}", frozenset())


@functools.lru_cache(maxsize=None)
def digest_at(path, mtime, size):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()[:16]


def file_digest(path):
    info = os.stat(path)
    return digest_at(path, info.st_mtime_ns, info.st_size)


class Item:
    def __init__(self, kind, text="", file="", tail=""):
        self.kind, self.text, self.file, self.tail = kind, text, file, tail  # `tail`: the punctuation after it in the line, which sets the pause


def pause_of(tail):
    last = tail.strip(" \u200c\"'\u00bb\u00ab)\u201d\u2019")[-1:]
    return PAUSE_STRONG if last and last in STRONG else PAUSE_WEAK if last and last in WEAK else PAUSE_NONE


class Plan:
    def __init__(self, items):
        self.items = items
        self.pieces = [i.text for i in items if i.kind == TEXT]
        recipe = [RECIPE, [[i.kind, i.text, file_digest(i.file) if i.file else "", pause_of(i.tail)] for i in items]]
        self.tag = hashlib.sha256(json.dumps(recipe, ensure_ascii=False).encode("utf8")).hexdigest()[:8]


def recording_for(word, voice, number, total):
    """The file of the number-th occurrence of a word among `total` in the line: `one` for a lone one, else the `many` files in turn."""
    recording = word.recordings[voice]
    return recording.many[number % len(recording.many)] if total > 1 and recording.many else recording.one


def make_plan(text, language, voice, path=None):
    """The line split around every listed word that has a recording in this voice; None when it holds none."""
    text, found = say_words.find_words(text, language, path)
    totals = collections.Counter(id(word) for _, _, word in found)
    seen = collections.Counter()
    items, position, recorded = [], 0, False
    for start, end, word in found:
        number, seen[id(word)] = seen[id(word)], seen[id(word)] + 1
        if voice not in word.recordings:
            continue
        recorded = True
        add_between(items, text[position:start], language)
        items.append(Item(WORD, file=recording_for(word, voice, number, totals[id(word)])))
        position = end
    if not recorded:
        return None
    add_between(items, text[position:], language)
    return Plan(items)


def add_between(items, raw, language):
    """The text between two words: punctuation only is the pause after the word before it; else its leading punctuation goes there too and the rest is a piece for Gemini."""
    first = next((n for n, char in enumerate(raw) if char.isalnum()), None)
    lead = raw if first is None else raw[:first]
    if items and items[-1].kind == WORD:
        items[-1].tail += lead
    if first is not None and raw[first:].strip():
        items.append(Item(TEXT, text=say_words.apply(raw[first:].strip(), language)))


def mean_volume(ffmpeg, path):
    done = encode.run_tool([ffmpeg, "-hide_banner", "-nostats", "-i", path, "-af", "volumedetect", "-f", "null", "-"], path)
    found = MEAN_VOLUME.findall(done.stderr)
    if not found:
        raise encode.EncodeError(f"{path} has no sound to measure")
    return float(found[-1])


def join_wav(ffmpeg, items, path_of, reference, out_wav):
    """The items one after the other as one WAV: the word's volume moved to the pieces' (else to `reference()`), short fades, a pause by the punctuation after each item."""
    paths = [path_of(item) for item in items]
    levels = [mean_volume(ffmpeg, path) for path in paths]
    spoken = [level for item, level in zip(items, levels) if item.kind == TEXT]
    target = sum(spoken) / len(spoken) if spoken else reference()
    chains, labels = [], []
    for number, (item, path, level) in enumerate(zip(items, paths, levels)):
        seconds = encode.duration_seconds(ffmpeg, path)
        gain = f",volume={max(-MAX_GAIN_DB, min(MAX_GAIN_DB, target - level)):.2f}dB,{encode.LIMIT_FILTER}" if item.kind == WORD and target is not None else ""
        fades = f"afade=t=in:st=0:d={FADE_IN},afade=t=out:st={max(0.0, seconds - FADE_OUT):.3f}:d={FADE_OUT}"
        chains.append(f"[{number}:a]aresample={SAMPLE_RATE},{encode.MONO_FILTER}{gain},{fades},{FORMAT}[a{number}]")
        labels.append(f"[a{number}]")
        if number < len(items) - 1:
            chains.append(f"anullsrc=r={SAMPLE_RATE}:cl=mono,atrim=duration={pause_of(item.tail)},{FORMAT}[s{number}]")
            labels.append(f"[s{number}]")
    graph = ";".join(chains + [f"{''.join(labels)}concat=n={len(labels)}:v=0:a=1[out]"])
    inputs = [part for path in paths for part in ("-i", path)]
    encode.run_tool([ffmpeg, "-hide_banner", "-loglevel", "error", "-y", *inputs, "-filter_complex", graph, "-map", "[out]", "-ar", str(SAMPLE_RATE), "-ac", "1", out_wav], out_wav)


class KeptLines:
    """What a Generator knows about the lines that hold a listed word."""

    def __init__(self, generator):
        self.generator = generator
        self.plans = {}  # joined clip stem -> Plan, for the lines identity() gave a kept variant

    def sentence_text(self, sentence, delivery):
        return delivery.say or sentence["text"]

    def identity(self, sentence):
        """(delivery, variant, stem) of a line holding a listed word, or None (an ordinary line, or a word the voice has no recording of). An accepted plain clip is kept as it is."""
        g = self.generator
        delivery = g.cast.delivery(sentence)
        text, language = self.sentence_text(sentence, delivery), g.manifest.language
        if not say_words.find_words(text, language)[1] and not say_words.find_words(sentence["text"], language)[1]:
            return None
        plain = g.speech_identity(sentence)
        kept = self.accepted_identity(sentence, delivery, plain)
        plan = None if kept else self.plan(sentence, delivery)
        if kept or plan is None:
            return kept
        variant = f"{plain[1]}{KEPT_MARK}{plan.tag}"
        stem = clip_stem(text, delivery.voice, variant)
        self.plans[stem] = plan
        return delivery, variant, stem

    def plan(self, sentence, delivery):
        language, voice = self.generator.manifest.language, delivery.voice
        plan = make_plan(self.sentence_text(sentence, delivery), language, voice)
        if plan is None and delivery.say and make_plan(sentence["text"], language, voice) is not None:
            raise KeptWordError(f"position {sentence['index']}: the cast's say hides a word that has a kept recording in {voice}; write the word in its book spelling or in the list's say spelling")
        return plan

    def accepted_identity(self, sentence, delivery, plain):
        g = self.generator
        names = accepted_clips(g.manifest.book, g.manifest.language)
        if not names:
            return None
        if g.clip_file(plain[2]) in names and g.has_clip(plain[2]):
            return plain
        entry = g.manifest.spoken.get(sentence["kind"]) if sentence.get("kind") else g.manifest.entries.get(sentence["index"])
        if entry and entry.get("clip") in names and g.manifest.has_clip(entry["clip"]) and entry.get("voice") == delivery.voice and entry.get("hash") == text_hash(sentence["text"]):
            return delivery, entry.get("variant", ""), entry["clip"].rpartition(".")[0]
        return None

    def fragment_variant(self, delivery):
        adapter = self.generator.adapter
        return f"{adapter.name}-{adapter.settings_tag(delivery.voice, delivery.prompt)}"

    def fragment_stems(self, plan, delivery):
        variant = self.fragment_variant(delivery)
        return {piece: clip_stem(piece, delivery.voice, variant) for piece in plan.pieces}

    def fragment_groups(self, plan, delivery):
        """stem -> [(pseudo piece, delivery, variant)] for the pieces Gemini is asked for; a pseudo piece is never recorded in a manifest."""
        plain = audio_cast.Delivery(delivery.voice, delivery.style, delivery.direction)
        return {stem: [({"index": f"fragment:{stem}", "text": piece, "fragment": True, "sentence": None, "narrator": True}, plain, self.fragment_variant(delivery))]
                for piece, stem in self.fragment_stems(plan, delivery).items()}

    def assemble(self, stem, plan, delivery, summary):
        """Builds the joined clip once every piece has its clip: BUILT, WAIT (a piece is missing) or FAILED (why is in summary.errors)."""
        g, pieces = self.generator, self.fragment_stems(plan, delivery)
        if not all(g.has_clip(piece) for piece in pieces.values()):
            return WAIT
        ffmpeg = g.ffmpeg or encode.find_ffmpeg()
        wav = os.path.join(g.folder, f"{stem}.{FORMAT_WAV}")
        try:
            if not ffmpeg:
                raise encode.EncodeError("ffmpeg was not found")
            join_wav(ffmpeg, plan.items, lambda item: item.file or os.path.join(g.folder, g.clip_file(pieces[item.text])), lambda: self.reference_db(ffmpeg, delivery.voice), wav)
            if g.fmt != FORMAT_WAV:
                encode.to_m4a(ffmpeg, wav, os.path.join(g.folder, g.clip_file(stem)))
                os.remove(wav)
        except (encode.EncodeError, OSError, subprocess.SubprocessError) as error:
            summary.errors.append(f"{stem}: the line with a kept word could not be joined: {error}")
            encode.remove_quietly(wav)
            return FAILED
        return BUILT

    def reference_db(self, ffmpeg, voice):
        """The level of this voice's other clips in the folder, for a line that is only the word; None when there are none."""
        g = self.generator
        clips = [os.path.join(g.folder, e["clip"]) for _, e in sorted(g.manifest.entries.items())
                 if e.get("voice") == voice and KEPT_MARK not in e.get("variant", "") and os.path.isfile(os.path.join(g.folder, e["clip"]))][:REFERENCE_CLIPS]
        levels = [mean_volume(ffmpeg, path) for path in clips]
        return sum(levels) / len(levels) if levels else None

    def report(self, sentences):
        """One line for every line holding a listed word: where its sound comes from. Also stops the run when a line cannot be planned."""
        g, lines = self.generator, []
        for sentence in sentences:
            delivery = g.cast.delivery(sentence)
            found = say_words.find_words(self.sentence_text(sentence, delivery), g.manifest.language)[1] + say_words.find_words(sentence["text"], g.manifest.language)[1]
            if not found:
                continue
            identity = self.identity(sentence)
            source = SOURCE_VOICE if identity is None else SOURCE_KEPT if KEPT_MARK in identity[1] else SOURCE_ACCEPTED
            words = ", ".join(sorted({word.word for _, _, word in found}))
            lines.append(f"{g.manifest.book} [{g.manifest.language}] {sentence.get('kind') or 'position ' + str(sentence['index'])}: {words}: {source}")
        return lines
