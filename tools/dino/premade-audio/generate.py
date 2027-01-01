"""Per-sentence Gemini clip generator for a Dino book (Slice 246 A2-A4). Runs on the user's PC; one clip per spoken sentence, always through the Batch API at half the price (Slice 787).

    dotnet run --project tools/dino/DinoReader.BookBuilder -- dump-sentences three-little-pigs --lang fa --out tmp/pigs-fa.json
    python tools/dino/premade-audio/generate.py --sentences tmp/pigs-fa.json --out artifacts/premade-audio [--max-requests N] [--dry-run]
    python tools/dino/premade-audio/generate.py --sentences tmp/pigs-fa.json --out artifacts/premade-audio --variants 17 --say "<spelling 1>" --say "<spelling 2>"   (A6 listening test)

Clips land in <out>/<book>/<language>/ with manifest.json (version 3); a rerun renders only sentences without a clip (a changed text, voice, style or direction
makes a new one) and polls a batch that is still pending instead of sending it again. The key is GEMINI_API_KEY.
"""
import argparse
import collections
import json
import os
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import audio_cast  # noqa: E402
import batch  # noqa: E402
import encode  # noqa: E402
import kept_words  # noqa: E402
import run_lock  # noqa: E402
from adapter_base import STATUS_OK  # noqa: E402
from adapter_gemini import Gemini  # noqa: E402
from clip_manifest import HASH_CHARS_IN_NAME, SPOKEN_KINDS, Manifest, clip_stem, text_hash  # noqa: E402
from run_common import EXIT_ENCODE, EXIT_ERRORS, EXIT_LOCKED, EXIT_NO_FFMPEG, EXIT_NO_KEY, EXIT_OK, FORMAT_WAV, OUTCOME_SILENT, Summary  # noqa: E402,F401

REPO_ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
DEFAULT_OUT = os.path.join(REPO_ROOT, "artifacts", "premade-audio")
CONTENT_ROOT = os.path.join(REPO_ROOT, "content", "dino")
AUDIO_FOLDER = "audio"  # content/dino/<book>/audio/<language>/: the clip cache, files of the private content store (Slice 675)
LFS_POINTER_PREFIX = b"version https://git-lfs"
CAST_NAME = "audio-cast.json"
FORMAT_M4A = "m4a"
VARIANTS_FOLDER = "variants"
LOOSE_PREFIX = "new-"  # a clip of no manifest is rendered under this name and copied over its own file only on success


def spoken_text(sentence, delivery):
    """What Gemini is asked to read: the delivery's `say` (the cast's own, else the one from say-words.json), else the book text."""
    return delivery.say or sentence["text"]


class Generator:
    """The clip folder of one book-language: which clip each sentence uses, which exist, and how a WAV becomes one. batch.BatchRunner asks Google for the missing ones."""

    def __init__(self, adapter, cast, folder, book, language, fmt=FORMAT_M4A, ffmpeg=None, log=print, readonly=False):
        self.adapter = adapter
        self.cast = cast
        self.folder = folder
        self.fmt = fmt
        self.ffmpeg = ffmpeg
        self.log = log
        self.manifest = Manifest(folder, book, language, readonly)
        self.kept = kept_words.KeptLines(self)

    def current_identities(self, sentences):
        """(identity by sentence index, identity by spoken kind) for Manifest.drop_stale: the Slice 485 title and ending lines belong to the `spoken` section, not the entries."""
        current = {s["index"]: self.identity(s) for s in sentences if not s.get("kind")}
        spoken = {s["kind"]: self.identity(s) for s in sentences if s.get("kind")}
        return current, spoken or None  # None: an older dump with no spoken list, whose spoken clips must stay

    def identity(self, sentence):
        """(delivery, variant, clip stem) of one sentence: everything that decides which clip file it uses. A sung line whose song clip is in the folder uses the song (Slice 770), else it is a Gemini line like any other."""
        song = self.song_identity(sentence)
        return song if song and self.has_clip(song[2]) else self.kept.identity(sentence) or self.speech_identity(sentence)  # Slice 809: a listed word with a kept recording is joined in

    def speech_identity(self, sentence):
        """The Gemini clip of a sentence, also for a line that is sung."""
        delivery = self.cast.delivery(sentence)
        variant = f"{self.adapter.name}-{self.adapter.settings_tag(delivery.voice, delivery.prompt)}"
        return delivery, variant, clip_stem(spoken_text(sentence, delivery), delivery.voice, variant)

    def song_identity(self, sentence):
        """The same three for the song of a line marked `sing`, whether its clip exists or not; None for a line that is not sung."""
        song = self.cast.song_for(sentence)
        if song is None:
            return None
        delivery = self.cast.delivery(sentence, listed_words=False)  # Slice 784: the word list is for the Gemini voice, so a song keeps its lyrics and its clip name
        return delivery, song.variant, clip_stem(spoken_text(sentence, delivery), delivery.voice, song.variant)

    def clip_file(self, stem):
        """The file name of a stem's clip. A song is a downloaded .m4a whatever --format is (Slice 770), so a wav run never misses it."""
        extension = encode.EXTENSION if audio_cast.SONG_VARIANT in stem else self.fmt
        return f"{stem}.{extension}"

    def has_clip(self, stem):
        return os.path.isfile(os.path.join(self.folder, self.clip_file(stem)))

    def has_wav(self, stem):
        """A paid vendor WAV from an earlier run whose encode did not finish: it is encoded, never requested again."""
        path = os.path.join(self.folder, f"{stem}.{FORMAT_WAV}")
        return self.fmt != FORMAT_WAV and os.path.isfile(path) and os.path.getsize(path) > 0

    def adopt_wav(self, sentence, stem, summary):
        self.log(f"encoding the WAV left by an earlier run ({stem}), no request")
        return self.finish_clip(os.path.join(self.folder, f"{stem}.{FORMAT_WAV}"), sentence, stem, summary)

    def finish_clip(self, wav_path, sentence, stem, summary):
        """STATUS_OK, OUTCOME_SILENT for a silent clip (its WAV is dropped), or the reason the run ends (encode failure).
        A sound-word sentence ("Oink!") passes at a shorter length than speech."""
        if self.fmt == FORMAT_WAV:
            return STATUS_OK
        out_path = os.path.join(self.folder, f"{stem}.{encode.EXTENSION}")
        try:
            encode.to_m4a(self.ffmpeg, wav_path, out_path, encode.MIN_SOUND_CLIP_SECONDS if sentence.get("sound") else encode.MIN_CLIP_SECONDS)
        except encode.SilentClipError as error:
            summary.errors.append(f"sentence {sentence['index']} ({stem}): {error}")
            self.log(f"silent clip for sentence {sentence['index']} ({stem}): {error}")
            self.drop_wav(wav_path)
            return OUTCOME_SILENT
        except (encode.EncodeError, OSError, subprocess.SubprocessError) as error:
            reason = f"encoding failed: {error}"
            summary.stop(reason, EXIT_ENCODE)
            return reason
        os.remove(wav_path)
        return STATUS_OK

    def drop_wav(self, wav_path):
        """Removes a silent clip's WAV; a locked file (Windows) is logged, never a crash before the manifest is saved."""
        try:
            os.remove(wav_path)
        except OSError as error:
            self.log(f"could not remove {wav_path}: {error}")


class LooseRunner(batch.BatchRunner):
    """Renders clips that belong to no manifest (the candidates of a listening test, the Sonos texts). Each is rendered under a temporary name and copied over its own file once it is
    good, so a failed request never costs the old file. The temporary files stay until every clip of the run is there, so a rerun after a failure asks only for the missing ones."""

    def encode_all(self, wavs, groups, keep, summary):
        """A pending clip this run did not ask for is paid for: its WAV stays under its own key, where the run that asks for it again finds it."""
        for stem in [stem for stem in wavs if stem not in groups]:
            with open(os.path.join(self.generator.folder, f"{stem}.{FORMAT_WAV}"), "wb") as f:
                f.write(wavs.pop(stem))
            self.log(f"{stem}: not asked for in this run, kept")
        super().encode_all(wavs, groups, keep, summary)

    def record(self, stem, members):
        for piece, _, _ in members:
            target = os.path.join(self.generator.folder, f"{piece['index']}.{self.generator.fmt}")
            shutil.copyfile(os.path.join(self.generator.folder, self.generator.clip_file(stem)), target + ".tmp")
            os.replace(target + ".tmp", target)
            self.log(f"{piece['index']}: {target}")

    def save_manifest(self, keep):
        """There is none; the generator's own belongs to a book and must not be written."""


def loose_groups(pieces):
    """The batch groups of [(file name, text, delivery)]. The key holds everything that shapes the audio and which take of it this is, never the file name, so a pending job
    answers for the same text in any order and never for another; the name travels with the piece."""
    groups, takes = {}, collections.Counter()
    for name, text, delivery in pieces:
        tag = text_hash("\n".join((text, delivery.voice, delivery.prompt)))[:HASH_CHARS_IN_NAME]
        takes[tag] += 1
        groups[f"{LOOSE_PREFIX}{tag}-{takes[tag]}"] = [({"index": name, "text": text}, delivery, "")]
    return groups


def render_loose(runner, pieces):
    """Renders [(file name, text, delivery)] to <folder>/<file name>.<fmt> in one round; returns its Summary (`rendered + cached` = files in place)."""
    generator = runner.generator
    os.makedirs(generator.folder, exist_ok=True)
    groups = loose_groups(pieces)
    summary = runner.run_groups(groups)
    if summary.rendered + summary.cached == len(pieces):
        remove_loose_files(generator, groups)
    return summary


def remove_loose_files(generator, stems):
    """This run's temporary clips, each copied to its own file when it was made. One kept for a later run is left (it was paid for)."""
    for stem in stems:
        os.remove(os.path.join(generator.folder, generator.clip_file(stem)))


def render_variants(runner, sentence, says):
    """Listening test (A6): renders each candidate `say` for one line to <folder>/<n>.m4a (n from 1) in the line's voice and delivery. The manifest is never touched."""
    line = runner.generator.cast.delivery(sentence)
    delivery = audio_cast.Delivery(line.voice, line.style, line.direction)  # without the line's own `say`: the candidate is what is read
    summary = render_loose(runner, [(str(n), say, delivery) for n, say in enumerate(says, start=1)])
    if summary.rendered + summary.cached == len(says):
        remove_stale_variants(runner.generator, len(says))
    return summary


def remove_stale_variants(generator, keep_count):
    """After a complete run, deletes numbered files beyond the candidates just rendered, so the folder holds only the latest run."""
    for name in os.listdir(generator.folder):
        stem, _, extension = name.rpartition(".")
        if stem.isdigit() and int(stem) > keep_count and extension in (generator.fmt, FORMAT_WAV):
            os.remove(os.path.join(generator.folder, name))


def load_sentences(path):
    with open(path, encoding="utf8") as f:
        data = json.load(f)
    # Slice 255: an animal sound is a bundled real recording in the app, never a rendered clip. The dump no longer lists them; an older dump still might.
    sentences = [s for s in data["sentences"] if not s.get("sound")]
    return data["book"], data["language"], sentences + spoken_lines(data.get("spoken") or [])


def spoken_lines(lines):
    """Slice 485: the dump's title, ending and now-story lines as pieces for the same render path (narrator voice, same encoding). They carry a `kind` and a negative
    index (never a sentence position), so the manifest records them in its `spoken` section and `check-audio`'s entry-by-entry comparison never sees them. An older dump has none."""
    broken = [line for line in lines if not isinstance(line, dict) or not isinstance(line.get("text"), str) or not line["text"]]
    if broken:
        raise ValueError(f"the dump lists a spoken line without text: {broken[0]!r}; nothing was rendered")
    unknown = [line.get("kind") for line in lines if line.get("kind") not in SPOKEN_KINDS]
    if unknown:
        raise ValueError(f"the dump lists an unknown spoken line {unknown[0]!r}, expected one of {SPOKEN_KINDS}; nothing was rendered")  # before any clip is paid for
    return [{"index": -(n + 1), "sentence": None, "text": line["text"], "source": "", "speaker": None, "narrator": True, "kind": line["kind"]} for n, line in enumerate(lines)]


def parse_args(argv):
    p = argparse.ArgumentParser(description="Render one Gemini clip per spoken sentence of a Dino book.")
    p.add_argument("--sentences", required=True, help="JSON from BookBuilder dump-sentences")
    p.add_argument("--cast", help=f"audio cast file (default content/dino/<book>/{CAST_NAME})")
    p.add_argument("--out", help="scratch output root, <out>/<book>/<language>/ (default: the clips go to content/dino/<book>/audio/<language>/, a pull of the content store, Slice 675)")
    p.add_argument("--max-requests", type=int, default=batch.DEFAULT_MAX_REQUESTS,
                   help=f"most requests to send in this run (default {batch.DEFAULT_MAX_REQUESTS}; 0 = no limit)")
    p.add_argument("--format", choices=(FORMAT_M4A, FORMAT_WAV), default=FORMAT_M4A, help="m4a needs ffmpeg; wav keeps the raw vendor clips")
    p.add_argument("--dry-run", action="store_true", help="check the cast and list what would be rendered; sends nothing")
    p.add_argument("--batch", action="store_true", help="changes nothing: every run goes by batch (Slice 787); accepted so old commands work")
    p.add_argument("--batch-chunk", type=int, default=batch.DEFAULT_CHUNK_REQUESTS, metavar="N", help=f"most requests per batch job (default {batch.DEFAULT_CHUNK_REQUESTS})")
    p.add_argument("--poll-seconds", type=float, default=batch.DEFAULT_POLL_SECONDS, help=f"seconds between batch polls (default {batch.DEFAULT_POLL_SECONDS:g})")
    p.add_argument("--wait-minutes", type=float, default=batch.DEFAULT_WAIT_MINUTES, help=f"most minutes to wait for batches (default {batch.DEFAULT_WAIT_MINUTES:g}); then exit {batch.EXIT_BATCH_PENDING}, state kept")
    p.add_argument("--variants", type=int, metavar="INDEX", help="listening test: render the --say candidates for this sentence index to <out>/<book>/<language>/variants/<INDEX>/<n>.m4a; "
                   "the manifest is not touched")
    p.add_argument("--say", action="append", default=[], metavar="TEXT", help="a candidate spoken text for --variants (repeat for each)")
    args = p.parse_args(argv)
    args.say = [audio_cast.normalize_say(s) for s in args.say]
    if not all(args.say):
        p.error("--say TEXT must not be empty or whitespace only")
    if (args.variants is None) != (not args.say):
        p.error("--variants INDEX and at least one --say TEXT go together")
    return args


def dry_run_line(args, generator, sentences, max_bytes=batch.MAX_CHUNK_BYTES):
    """What the real run would submit: the misses not already in a pending batch (batch-state.json), within --max-requests, in the jobs the runner would cut (by count and by size)."""
    chunk = max(1, args.batch_chunk)
    runner = batch.BatchRunner(generator, os.path.join(generator.folder, batch.STATE_NAME), chunk, args.max_requests, max_bytes=max_bytes)
    try:
        state = runner.read_state()
    except batch.BatchStopped as stop:
        return f"stopped: {stop}"
    covered = {key for pending in state["batches"] for key in pending["keys"]} | set((state["intent"] or {}).get("keys", []))
    groups = runner.groups(sentences)  # Slice 809: the pieces around a kept word are groups of their own, the joined line is not a request
    misses = sorted(stem for stem in groups if not generator.has_clip(stem) and not generator.has_wav(stem))
    fresh = runner.fresh_stems(misses, covered, state["silent"], state["failures"])
    need = len(fresh)
    jobs = len(batch.chunk_entries(runner.entries_for(fresh, groups), chunk, max_bytes))
    in_flight = len(covered & set(misses))
    return (f"{len(sentences)} sentences, {need} need a batch request in {jobs} job(s) of up to {chunk}"
            + (f"; {in_flight} already in pending batches" if in_flight else ""))


def main(argv=None):
    args = parse_args(argv)
    try:
        book, language, sentences = load_sentences(args.sentences)
    except ValueError as error:  # a malformed spoken line: stop before the first request, with the normal error code
        print(f"ERROR: {args.sentences}: {error}", file=sys.stderr)
        return EXIT_ERRORS
    cast = audio_cast.load(args.cast or os.path.join(REPO_ROOT, "content", "dino", book, CAST_NAME))
    cast.check(sentences, language)
    pointer = lfs_pointer_in(clips_folder(args.out, book, language))
    if pointer:
        print(f"{pointer} is a pointer, not the real file (the clips are not part of a checkout); run: node tools/dino/content/content.mjs pull --dir content/dino --include \"content/dino/{book}/audio/{language}/**\"", file=sys.stderr)
        return EXIT_ERRORS
    ffmpeg = encode.find_ffmpeg() if args.format == FORMAT_M4A else None
    if args.dry_run:
        return run_locked(args, book, language, sentences, cast, ffmpeg)  # sends nothing, so it needs neither ffmpeg nor the folder lock
    if args.format == FORMAT_M4A and not ffmpeg:
        print("ffmpeg was not found on PATH (set $FFMPEG to its path); rerun with --format wav to keep raw WAV clips", file=sys.stderr)
        return EXIT_NO_FFMPEG
    try:
        with run_lock.RunLock(args.out or DEFAULT_OUT):
            return run_locked(args, book, language, sentences, cast, ffmpeg)
    except run_lock.RunLocked as error:
        print(str(error), file=sys.stderr)
        return EXIT_LOCKED


def run_variants(args, generator, sentences):
    sentence = next((s for s in sentences if s["index"] == args.variants), None)
    if sentence is None:
        print(f"the book has no sentence {args.variants}", file=sys.stderr)
        return EXIT_ERRORS
    generator.folder = os.path.join(generator.folder, VARIANTS_FOLDER, str(args.variants))
    summary = render_variants(runner_for(args, generator, LooseRunner), sentence, args.say)
    done = summary.rendered + summary.cached
    print(f"{generator.manifest.book} [{generator.manifest.language}] sentence {args.variants}: {done} of {len(args.say)} variants in {generator.folder}"
          + (f"; stopped: {summary.stopped}" if summary.stopped else ""))
    print_notes(summary)
    return summary.exit_code or (EXIT_OK if done == len(args.say) else EXIT_ERRORS)


def runner_for(args, generator, kind=batch.BatchRunner):
    return kind(generator, os.path.join(generator.folder, batch.STATE_NAME), args.batch_chunk, args.max_requests, args.poll_seconds, args.wait_minutes)


def print_notes(summary):
    for note in summary.notes:
        print(f"note: {note}")


def clips_folder(out, book, language):
    """Where one book-language's clips and manifest live: the book's own LFS folder, or <out>/<book>/<language> when --out names a scratch root."""
    if out:
        return os.path.join(out, book, language)
    return os.path.join(CONTENT_ROOT, book, AUDIO_FOLDER, language)


def lfs_pointer_in(folder):
    """The first file in the clip folder that is a Git LFS pointer (a text stub, not the clip), else None: a pointer manifest would be parsed as empty and every sentence re-requested."""
    if not os.path.isdir(folder):
        return None
    for name in sorted(os.listdir(folder)):
        path = os.path.join(folder, name)
        if os.path.isfile(path):
            with open(path, "rb") as handle:
                if handle.read(len(LFS_POINTER_PREFIX)) == LFS_POINTER_PREFIX:
                    return path
    return None


def run_locked(args, book, language, sentences, cast, ffmpeg):
    generator = Generator(Gemini(), cast, clips_folder(args.out, book, language), book, language, args.format, ffmpeg,
                          readonly=args.dry_run or args.variants is not None)
    try:
        for line in generator.kept.report(sentences):  # Slice 809: where the sound of each listed word comes from
            print(line)
    except kept_words.KeptWordError as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return EXIT_ERRORS
    if args.dry_run:
        plan = dry_run_line(args, generator, sentences) if args.variants is None else f"sentence {args.variants}, up to {len(args.say)} batch requests in 1 job"
        print(f"{book} [{language}]: {plan}")
        return EXIT_OK
    if generator.adapter.missing():
        print("skipped: no key (" + ", ".join(generator.adapter.missing()) + ")", file=sys.stderr)
        return EXIT_NO_KEY
    if args.variants is not None:
        return run_variants(args, generator, sentences)
    summary = runner_for(args, generator).run(sentences)
    print(f"{book} [{language}]: {summary.line(len(sentences))}")
    print_notes(summary)
    return exit_code_for(generator, sentences, summary)


def missing_clips(generator, sentences, summary):
    """The stems of the book that have no clip and are not on the held-back list (clips an earlier run held back: silent, or failed in several batch results)."""
    stems = {generator.identity(s)[2] for s in sentences}
    return sorted(stem for stem in stems if not generator.has_clip(stem) and not generator.has_wav(stem) and stem not in summary.held)


def exit_code_for(generator, sentences, summary):
    """One rule: a stop's own code wins; otherwise 0 only when the run had no errors and every expected clip exists or is held back, else 1."""
    if summary.exit_code:
        return summary.exit_code
    return EXIT_ERRORS if summary.errors or missing_clips(generator, sentences, summary) else EXIT_OK


if __name__ == "__main__":
    sys.exit(main())
