"""The songs of a book's sung lines (Slice 770): which ones are missing, and a downloaded song made into a clip.

    python tools/dino/premade-audio/songs.py list --books <a,b|all> --langs <all|fa,de,...>
    python tools/dino/premade-audio/songs.py add --book <stem> --lang <code> --clip <name from the list> --file <song.mp3>

A line marked `sing` in audio-cast.json may be an ElevenLabs Music song. This tool never calls ElevenLabs: the songs are made through the signed-in connection (create-dino-story, *Sung lines*).
`list` prints JSON, one entry per missing song. `add` writes the clip, and the next generate.py or render_all.py run uses it; a sung line with no song file is an ordinary Gemini line.
"""
import argparse
import itertools
import json
import os
import re
import statistics
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import encode  # noqa: E402
import generate  # noqa: E402
import render_all  # noqa: E402
import run_lock  # noqa: E402
from adapter_gemini import Gemini  # noqa: E402
from clip_manifest import refuse_shared_books  # noqa: E402
from run_common import EXIT_ERRORS, EXIT_LOCKED, EXIT_NO_FFMPEG, EXIT_OK  # noqa: E402

CREDITS_PER_SECOND = 15
SECTION_NAME = "[Verse]"
SING_ONCE = " Sings the lines once each, in order, every word clearly pronounced, no repeated words and no ad-libs, then ends."
SENTENCE_END = re.compile(r"(?<=[!?！？؟。।])\s*|(?<=\.)\s+")
COMMA = re.compile("[,،、，]")
MEASURED_CLIPS = 20  # enough of one voice's clips to know how loud it is
DEFAULT_SPEECH_LUFS = -18.0  # used only when the folder has no speech clip yet (the Farsi songs are made before the Farsi render); the Gemini voices measured -16 to -21 on 2026-12-30


class SongError(ValueError):
    """The song cannot be added; nothing was written."""


def open_units(books, languages, out, dump):
    """The book-languages with their sentences and cast, read only."""
    return render_all.build_units(books, languages, out, dump, encode.find_ffmpeg(), Gemini, print, readonly=True)


def wanted_songs(unit):
    """clip name -> (sentence, delivery, Song) for every sung line of the book-language; lines that share a song are one entry."""
    songs = {}
    for sentence in unit.sentences:
        identity = unit.generator.song_identity(sentence)
        if identity:
            songs.setdefault(identity[2], (sentence, identity[0], unit.generator.cast.song_for(sentence)))
    return songs


def sung_rows(text):
    """The lyrics as ElevenLabs Music wants them: a section name, then each line of the verse on its own row. A verse of one sentence is cut at the comma nearest its middle.
    Sent as one row, a two-line verse had its first line sung three times and its second left out (Hans in Luck, 2027-01-01)."""
    rows = [row for row in (part.strip() for part in SENTENCE_END.split(text)) if row]
    if len(rows) == 1:
        commas = [match.end() for match in COMMA.finditer(text)]
        cut = min(commas, key=lambda end: abs(end - len(text) / 2), default=len(text))
        rows = [row for row in (text[:cut].strip(), text[cut:].strip()) if row]
    return "\n".join([SECTION_NAME, *rows])


def missing_songs(unit):
    """What `list` prints for one book-language. The rows and SING_ONCE are added here only, never to the Song, so they leave every clip name as it is."""
    return [{"book": unit.book, "language": unit.language, "line": sentence["index"], "lyrics": sung_rows(generate.spoken_text(sentence, delivery)), "prompt": song.prompt + SING_ONCE,
             "seconds": song.seconds, "credits": song.seconds * CREDITS_PER_SECOND, "clip": clip}
            for clip, (sentence, delivery, song) in wanted_songs(unit).items() if not unit.generator.has_clip(clip)]


# ---- add ----------------------------------------------------------------------------------------------------------------------------

def speech_clips(unit, voice, style):
    """The Gemini clips in the folder that this voice and style spoke, each once."""
    generator, stems = unit.generator, []
    for sentence in unit.sentences:
        delivery, _, stem = generator.speech_identity(sentence)
        if (delivery.voice, delivery.style) == (voice, style) and stem not in stems and generator.has_clip(stem):
            stems.append(stem)
    return [os.path.join(generator.folder, f"{stem}.{generator.fmt}") for stem in stems]


def reference_groups(unit, delivery):
    """The singer's own speech clips, then the narrator's; either may be empty."""
    cast = unit.generator.cast
    return speech_clips(unit, delivery.voice, delivery.style), speech_clips(unit, cast.narrator["voice"], cast.styled(cast.narrator["style"]))


def speech_level(ffmpeg, groups):
    """(LUFS, clips measured) of the first group with a clip long enough to measure, else the fixed level and 0. A clip under 0.4 s reads as silence (-70 LUFS) and is left out."""
    for clips in groups:
        measured = (encode.loudness(ffmpeg, clip) for clip in clips)
        levels = list(itertools.islice((level for level in measured if level > encode.SILENT_LUFS), MEASURED_CLIPS))
        if levels:
            return statistics.median(levels), len(levels)
    return DEFAULT_SPEECH_LUFS, 0


def add_song(unit, clip, path, ffmpeg, ffprobe):
    """Makes the downloaded song the clip `clip`; raises SongError or EncodeError with nothing written."""
    songs, generator = wanted_songs(unit), unit.generator
    if clip not in songs:
        raise SongError(f"{clip} is not a song of {unit.name}; `songs.py list` prints the names")
    if not os.path.isfile(path):
        raise SongError(f"there is no file {path}")
    refuse_shared_books(generator.folder)
    singer, narrator = reference_groups(unit, songs[clip][1])
    target, measured = speech_level(ffmpeg, (singer, narrator))
    references = singer or narrator
    wanted = encode.audio_format(ffprobe, references[0]) if references else encode.SPEECH_FORMAT
    os.makedirs(generator.folder, exist_ok=True)
    encode.song_to_m4a(ffmpeg, ffprobe, path, os.path.join(generator.folder, f"{clip}.{generator.fmt}"), target, wanted)
    forget_entries(unit, f"{clip}.{generator.fmt}")
    return target, measured


def forget_entries(unit, clip_file):
    """A song made again has the same file name, so its manifest entries are dropped: the next render records them again and counts the book as changed."""
    manifest = unit.generator.manifest
    kept = {index: entry for index, entry in manifest.entries.items() if entry["clip"] != clip_file}
    if len(kept) != len(manifest.entries):
        manifest.entries = kept
        manifest.save(unit.keep)


# ---- command line -------------------------------------------------------------------------------------------------------------------

def parse_args(argv):
    p = argparse.ArgumentParser(description="The ElevenLabs songs of a Dino book's sung lines: list the missing ones, add a downloaded one.")
    commands = p.add_subparsers(dest="command", required=True)
    listing = commands.add_parser("list", help="print the missing songs as JSON")
    listing.add_argument("--books", required=True, help="comma list of book stems, or all")
    listing.add_argument("--langs", default=render_all.ALL, help="comma list of language codes, or all (default all)")
    adding = commands.add_parser("add", help="make a downloaded song the clip of its line")
    adding.add_argument("--book", required=True)
    adding.add_argument("--lang", required=True)
    adding.add_argument("--clip", required=True, help="the clip name `list` printed")
    adding.add_argument("--file", required=True, help="the downloaded song")
    for command in (listing, adding):
        command.add_argument("--out", help="scratch output root, <out>/<book>/<language>/ (default: content/dino/<book>/audio/<language>/)")
    return p.parse_args(argv)


def run_list(args, dump):
    books = render_all.choose(args.books, render_all.all_books)
    units = open_units(books, lambda book: render_all.choose(args.langs, lambda: render_all.all_languages(book)), args.out, dump)
    print(json.dumps([song for unit in units for song in missing_songs(unit)], ensure_ascii=False, indent=1))
    return EXIT_OK


def run_add(args, dump):
    ffmpeg = encode.find_ffmpeg()
    ffprobe = encode.find_ffprobe(ffmpeg) if ffmpeg else None
    if not ffprobe:
        print("ffmpeg and ffprobe are needed on PATH (or set $FFMPEG and $FFPROBE)", file=sys.stderr)
        return EXIT_NO_FFMPEG
    with run_lock.RunLock(args.out or generate.DEFAULT_OUT):
        unit = open_units([args.book], lambda _: [args.lang], args.out, dump)[0]
        target, measured = add_song(unit, args.clip, args.file, ffmpeg, ffprobe)
    print(f"added {args.clip} to {unit.name} at {target:.1f} LUFS ({f'matched to {measured} speech clips' if measured else 'no speech clip to match yet'})")
    return EXIT_OK


def main(argv=None, dump=render_all.dump_with_builder):
    args = parse_args(argv)
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")  # the lyrics are in every language; a Windows console is not
    known = render_all.all_books()
    asked = render_all.choose(args.books, render_all.all_books) if args.command == "list" else [args.book]
    unknown = [book for book in asked if book not in known]
    if unknown:
        print(f"unknown book(s): {', '.join(unknown)}; a book needs {generate.CAST_NAME} in its content/dino folder", file=sys.stderr)
        return render_all.EXIT_UNKNOWN_BOOK
    if dump is render_all.dump_with_builder:
        render_all.build_builder()
    try:
        return run_list(args, dump) if args.command == "list" else run_add(args, dump)
    except run_lock.RunLocked as error:
        print(str(error), file=sys.stderr)
        return EXIT_LOCKED
    except (ValueError, RuntimeError, OSError) as error:  # a bad cast or clip name, a file that is not a song, the shared read-only books
        print(f"refused: {error}", file=sys.stderr)
        return EXIT_ERRORS


if __name__ == "__main__":
    sys.exit(main())
