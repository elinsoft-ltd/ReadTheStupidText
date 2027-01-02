"""Offline tests for the sung lines (Slice 770): the clip choice, songs.py list and add, and the changed-book rule. Nothing is sent; the encode tests need ffmpeg.

    python -I -W error -m unittest discover -s tools/dino/premade-audio
"""
import contextlib
import io
import json
import os
import pathlib
import unittest
import unittest.mock

import audio_cast
import batch
import encode
import generate
import render_all
import songs
import test_premade_audio as base
from adapter_gemini import Gemini
from clip_manifest import SHARED_FOLDER, clip_stem
from test_premade_audio import KEY, FakeRoundClient, FakeTransport, checked, sentence, tone_wav

STYLE = "Jolly children's marching song, one warm bright solo female voice"
APPROVED_PROMPT = ("Jolly children's marching song, one warm bright solo female voice singing in Farsi, light acoustic guitar and hand claps, simple catchy melody, mid tempo. "
                   "Starts singing immediately, no intro.")
SING = {"style": STYLE, "seconds": 10}
LYRICS = "دونه به دونه"
PIECES = [sentence(0, "یکی بود"), sentence(1, "سلام", "Wolf"), sentence(2, LYRICS, "Wolf")]
SONG_LINE = PIECES[2]


def cast_data(sing=SING, **extra):
    marker = {"sing": sing} if sing else {}
    return {"version": 1, "narrator": {"voice": "Hali", "style": "warm"}, "characters": {"Wolf": {"voice": "Elio", "style": "deep", "direction": "sly"}},
            "lines": [{"speaker": "Wolf", "source": LYRICS, "direction": "jolly", **marker, **extra}]}


def cast_for(language="fa", **extra):
    return checked(audio_cast.AudioCast(cast_data(**extra)), PIECES, language)


class SingMarkerTests(unittest.TestCase):
    def test_the_prompt_is_the_approved_one_in_the_language_of_the_book(self):
        song = cast_for().song_for(SONG_LINE)
        self.assertEqual((APPROVED_PROMPT, 10), (song.prompt, song.seconds))
        self.assertIn("singing in German,", cast_for("de").song_for(SONG_LINE).prompt)
        self.assertIsNone(cast_for().song_for(PIECES[1]))

    def test_the_marker_stands_alone_and_seconds_are_optional(self):
        alone = {"speaker": "Wolf", "source": LYRICS, "sing": {"style": "s"}}
        cast = checked(audio_cast.AudioCast(dict(cast_data(), lines=[alone])), PIECES)
        self.assertEqual(10, cast.song_for(SONG_LINE).seconds)

    def test_a_bad_shape_is_refused(self):
        for bad in ("jolly", {}, None, {"style": " "}, {"style": 5}, {"style": "s", "seconds": 2}, {"style": "s", "seconds": 31}, {"style": "s", "seconds": "10"},
                    {"style": "s", "seconds": True}, {"style": "s", "lang": "fa"}):
            with self.subTest(bad=bad), self.assertRaises(audio_cast.CastError):
                audio_cast.AudioCast(dict(cast_data(), lines=[{"speaker": "Wolf", "source": LYRICS, "sing": bad}]))

    def test_a_language_without_a_name_is_refused_only_for_a_sung_line(self):
        with self.assertRaises(audio_cast.CastError):
            cast_for("xx")
        self.assertIsNone(cast_for("xx", sing=None).song_for(SONG_LINE))

    def test_another_style_or_length_is_another_clip(self):
        variants = {cast_for(sing=sing).song_for(SONG_LINE).variant for sing in (SING, {"style": "other"}, {"style": STYLE, "seconds": 11})}
        self.assertEqual(3, len(variants))
        self.assertTrue(all(variant.startswith("elevenlabs-song-") for variant in variants))


class ClipChoiceTests(base.Base):
    def generator(self, **extra):
        return self.make(cast=cast_for(**extra))

    def put_song(self):
        generator = self.generator()
        path = pathlib.Path(generator.folder, f"{generator.song_identity(SONG_LINE)[2]}.m4a")
        os.makedirs(generator.folder, exist_ok=True)
        path.write_bytes(b"song")
        return path

    def recorded_clip(self):
        manifest = json.loads(pathlib.Path(self.tmp, "book", "fa", "manifest.json").read_text(encoding="utf8"))
        return next(entry["clip"] for entry in manifest["entries"] if entry["index"] == SONG_LINE["index"])

    def test_a_wav_run_keeps_a_recorded_song_and_asks_gemini_for_nothing(self):
        song = self.put_song()
        self.make(cast=cast_for(), fmt=generate.FORMAT_M4A).run([SONG_LINE])
        summary = self.make(cast=cast_for(), fmt=generate.FORMAT_WAV).run([SONG_LINE])
        self.assertEqual((1, 0), (summary.cached, len(self.transport.requests)))
        self.assertTrue(song.is_file())
        self.assertEqual(song.name, self.recorded_clip())

    def test_marking_a_line_re_renders_nothing(self):
        plain = self.generator(sing=None)
        plain.run(PIECES)
        marked = self.generator()
        self.assertEqual(plain.identity(SONG_LINE)[1:], marked.identity(SONG_LINE)[1:])
        self.assertEqual((3, 0), (marked.run(PIECES).cached, len(self.transport.requests)))

    def test_a_song_file_wins_with_no_request_and_removing_it_falls_back_to_gemini(self):
        self.generator().run(PIECES)
        song = self.put_song()
        self.assertEqual(clip_stem(LYRICS, "Elio", cast_for().song_for(SONG_LINE).variant), song.stem)
        self.assertEqual((3, 0), (self.generator().run(PIECES).cached, len(self.transport.requests)))
        self.assertEqual(song.name, self.recorded_clip())
        song.unlink()
        self.assertEqual(1, self.generator().run(PIECES).rendered)
        self.assertIn("gemini-tts", self.recorded_clip())

    def test_the_dry_run_asks_for_no_request_for_a_song(self):
        self.generator().run(PIECES[:2])
        args = generate.parse_args(["--sentences", "x", "--dry-run"])
        self.assertIn("1 need a batch request", generate.dry_run_line(args, self.generator(), PIECES))
        self.put_song()
        self.assertIn("0 need a batch request", generate.dry_run_line(args, self.generator(), PIECES))

    def test_the_lyrics_are_the_say_when_the_line_has_one(self):
        said = self.generator(say="دونِه", lang="fa")
        self.assertEqual(clip_stem("دونِه", "Elio", said.cast.song_for(SONG_LINE).variant), said.song_identity(SONG_LINE)[2])


class ChangedBookTests(base.Base):
    def unit(self):
        folder = os.path.join(self.tmp, "a", "fa")
        generator = generate.Generator(Gemini(environ=KEY, transport=FakeTransport()), cast_for(), folder, "a", "fa", generate.FORMAT_WAV, None, log=lambda *_: None)
        runner = batch.BatchRunner(generator, os.path.join(folder, batch.STATE_NAME), clock=self.clock, sleep=self.clock.sleep)
        return render_all.Unit("a", "fa", PIECES, generator, runner)

    def render(self):
        """(jobs submitted, changed books) of one round whose book steps then ran."""
        unit, client = self.unit(), FakeRoundClient()

        def sleep(seconds):
            client.rounds += 1
            self.clock.sleep(seconds)
        runner = render_all.RenderAll([unit], client, os.path.join(self.tmp, render_all.STATE_NAME), clock=self.clock, sleep=sleep, log=lambda *_: None)
        self.assertEqual(0, runner.run())
        changed = render_all.changed_books([unit], render_all.unit_complete, lambda book: ["fa"])
        runner.book_steps_done(changed)
        return client.submits, changed

    def test_a_book_where_only_a_song_was_added_or_removed_is_changed(self):
        self.assertEqual((1, ["a"]), self.render())
        self.assertEqual((0, []), self.render())
        generator = self.unit().generator
        song = pathlib.Path(generator.folder, f"{generator.song_identity(SONG_LINE)[2]}.m4a")  # these rounds are --format wav
        song.write_bytes(b"song")
        self.assertEqual((0, ["a"]), self.render())
        self.assertEqual(song.name, self.unit().generator.manifest.entries[SONG_LINE["index"]]["clip"])
        self.assertEqual((0, []), self.render())
        song.unlink()
        self.assertEqual((1, ["a"]), self.render())


class SongsCommandTests(base.Base):
    """songs.py on a toy book whose dump is a fake; clips go to a scratch --out."""

    def setUp(self):
        super().setUp()
        self.content, self.out = os.path.join(self.tmp, "content"), os.path.join(self.tmp, "out")
        os.makedirs(os.path.join(self.content, "toy"))
        self.write_cast(cast_data())
        self.pieces = PIECES
        patcher = unittest.mock.patch.object(generate, "CONTENT_ROOT", self.content)
        patcher.start()
        self.addCleanup(patcher.stop)
        self.folder = os.path.join(self.out, "toy", "fa")

    def write_cast(self, data):
        pathlib.Path(self.content, "toy", generate.CAST_NAME).write_text(json.dumps(data), encoding="utf8")

    def dump(self, book, language, path):
        pathlib.Path(path).write_text(json.dumps({"book": book, "language": language, "sentences": self.pieces}), encoding="utf8")

    def call(self, *argv):
        """(exit code, stdout, stderr)"""
        out, err = io.StringIO(), io.StringIO()
        with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
            code = songs.main([*argv, "--out", self.out], dump=self.dump)
        return code, out.getvalue(), err.getvalue()

    def listed(self, langs="fa"):
        code, out, _ = self.call("list", "--books", "toy", "--langs", langs)
        self.assertEqual(0, code)
        return json.loads(out)

    def add(self, clip, path):
        return self.call("add", "--book", "toy", "--lang", "fa", "--clip", clip, "--file", path)

    def file(self, name, data):
        path = os.path.join(self.tmp, name)
        pathlib.Path(path).write_bytes(data)
        return path

    def files_written(self):
        return sorted(os.listdir(self.folder)) if os.path.isdir(self.folder) else []

    def speech_clip(self, piece, volume, seconds=1.0):
        """One Gemini clip of `piece` in the folder, a tone at `volume`; returns its loudness."""
        unit = songs.open_units(["toy"], lambda _: ["fa"], self.out, self.dump)[0]
        path = os.path.join(self.folder, f"{unit.generator.speech_identity(piece)[2]}.m4a")
        os.makedirs(self.folder, exist_ok=True)
        encode.run_tool([encode.find_ffmpeg(), "-v", "error", "-y", "-i", self.file("speech.wav", tone_wav(seconds, 0.0)), "-af", f"volume={volume}", "-c:a", "aac", path], path)
        return encode.loudness(encode.find_ffmpeg(), path)

    def test_list_prints_each_missing_song_once_with_what_the_generation_needs(self):
        self.pieces = [*PIECES, sentence(3, LYRICS, "Wolf")]
        entry = cast_data()["lines"][0]
        self.write_cast(dict(cast_data(), lines=[dict(entry, occurrence=1), dict(entry, occurrence=2)]))
        clip = clip_stem(LYRICS, "Elio", cast_for().song_for(SONG_LINE).variant)
        self.assertEqual([{"book": "toy", "language": "fa", "line": 2, "lyrics": f"[Verse]\n{LYRICS}", "prompt": APPROVED_PROMPT + songs.SING_ONCE, "seconds": 10, "credits": 150,
                           "clip": clip}], self.listed())
        self.assertEqual(["fa", "de"], [song["language"] for song in self.listed("fa,de")])
        self.assertEqual([], self.files_written())

    def test_the_lyrics_go_out_one_row_per_line_of_the_verse(self):
        for text, rows in (("Heave-ho, off we go! One more grain before the snow!", ["Heave-ho, off we go!", "One more grain before the snow!"]),
                           ("شانسو بِبین، شانسو بِبین! خوش‌شانس‌تر از من نیست رو زمین!", ["شانسو بِبین، شانسو بِبین!", "خوش‌شانس‌تر از من نیست رو زمین!"]),
                           ("えっさ、さあ行こう！もうひとつぶ運ぼう！", ["えっさ、さあ行こう！", "もうひとつぶ運ぼう！"]),
                           ("Quelle chance ! Personne n'est aussi chanceux !", ["Quelle chance !", "Personne n'est aussi chanceux !"]),
                           ("I sharpen the scissors, I quickly grind, and my coat blows out behind!", ["I sharpen the scissors, I quickly grind,", "and my coat blows out behind!"]),
                           ("A bottle of milk for Golbaghali!", ["A bottle of milk for Golbaghali!"])):
            self.assertEqual("\n".join(["[Verse]", *rows]), songs.sung_rows(text))

    def test_an_added_song_is_trimmed_in_the_clips_format_at_the_singers_volume_and_leaves_the_list(self):
        singer = self.speech_clip(PIECES[1], 0.2)
        self.speech_clip(PIECES[0], 0.9)  # the narrator, louder
        clip = self.listed()[0]["clip"]
        code, _, err = self.add(clip, self.file("song.wav", tone_wav(2.0, 1.0)))
        self.assertEqual((0, ""), (code, err))
        made = os.path.join(self.folder, f"{clip}.m4a")
        ffmpeg = encode.find_ffmpeg()
        self.assertAlmostEqual(singer, encode.loudness(ffmpeg, made), delta=1.0)
        self.assertEqual(("aac", 24000, 1), encode.audio_format(encode.find_ffprobe(ffmpeg), made))
        self.assertLess(encode.duration_seconds(ffmpeg, made), 2.3)
        self.assertEqual([], self.listed())

    def test_the_volume_falls_back_to_the_narrator_then_to_a_fixed_level(self):
        clip = self.listed()[0]["clip"]
        made, song = os.path.join(self.folder, f"{clip}.m4a"), self.file("song.wav", tone_wav(2.0))
        self.assertEqual(0, self.add(clip, song)[0])
        self.assertAlmostEqual(songs.DEFAULT_SPEECH_LUFS, encode.loudness(encode.find_ffmpeg(), made), delta=1.0)
        narrator = self.speech_clip(PIECES[0], 0.1)
        self.assertEqual(0, self.add(clip, song)[0])
        self.assertAlmostEqual(narrator, encode.loudness(encode.find_ffmpeg(), made), delta=1.0)

    def test_a_clip_too_short_to_measure_does_not_drag_the_volume_down(self):
        self.pieces = [*PIECES, sentence(3, "آی", "Wolf")]
        self.assertLessEqual(self.speech_clip(self.pieces[3], 0.2, seconds=0.2), encode.SILENT_LUFS)
        singer = self.speech_clip(PIECES[1], 0.2)
        clip = self.listed()[0]["clip"]
        self.assertEqual(0, self.add(clip, self.file("song.wav", tone_wav(2.0)))[0])
        self.assertAlmostEqual(singer, encode.loudness(encode.find_ffmpeg(), os.path.join(self.folder, f"{clip}.m4a")), delta=1.0)

    def test_only_short_clips_fall_back_to_the_narrator_then_to_a_fixed_level(self):
        clip = self.listed()[0]["clip"]
        made, song = os.path.join(self.folder, f"{clip}.m4a"), self.file("song.wav", tone_wav(2.0))
        self.speech_clip(PIECES[1], 0.2, seconds=0.2)  # the singer's only clip
        self.assertEqual(0, self.add(clip, song)[0])
        self.assertAlmostEqual(songs.DEFAULT_SPEECH_LUFS, encode.loudness(encode.find_ffmpeg(), made), delta=1.0)
        narrator = self.speech_clip(PIECES[0], 0.1)
        self.assertEqual(0, self.add(clip, song)[0])
        self.assertAlmostEqual(narrator, encode.loudness(encode.find_ffmpeg(), made), delta=1.0)

    def test_a_refused_song_writes_nothing(self):
        clip = self.listed()[0]["clip"]
        good = self.file("good.wav", tone_wav(1.0))
        cases = {"an unknown name": ("0000-Elio-elevenlabs-song-1", good), "a silent file": (clip, self.file("silent.wav", tone_wav(0.0, 2.0))),
                 "not audio": (clip, self.file("page.mp3", b"<html>not found</html>" * 50)), "no file": (clip, os.path.join(self.tmp, "none.mp3"))}
        for name, (stem, path) in cases.items():
            with self.subTest(name):
                code, _, err = self.add(stem, path)
                self.assertEqual(1, code)
                self.assertIn("refused:", err)
                self.assertEqual([], self.files_written())

    def test_a_clip_that_reads_back_in_another_format_is_not_kept(self):
        clip = self.listed()[0]["clip"]
        with unittest.mock.patch.object(encode, "audio_format", return_value=("aac", 48000, 2)):
            self.assertEqual(1, self.add(clip, self.file("song.wav", tone_wav(1.0)))[0])
        self.assertEqual([], self.files_written())

    def test_the_shared_read_only_books_are_refused(self):
        clip = self.listed()[0]["clip"]
        self.out = os.path.join(self.tmp, SHARED_FOLDER)
        self.folder = os.path.join(self.out, "toy", "fa")
        code, _, err = self.add(clip, self.file("song.wav", tone_wav(1.0)))
        self.assertEqual((1, []), (code, self.files_written()))
        self.assertIn("read-only copy", err)

    def test_a_song_made_again_is_recorded_again_so_the_book_counts_as_changed(self):
        clip, song = self.listed()[0]["clip"], self.file("song.wav", tone_wav(1.0))
        self.assertEqual(0, self.add(clip, song)[0])
        unit = songs.open_units(["toy"], lambda _: ["fa"], self.out, self.dump)[0]
        unit.generator.manifest.set(SONG_LINE, *unit.generator.identity(SONG_LINE)[:2], f"{clip}.m4a")
        unit.generator.manifest.save(unit.keep)
        self.assertEqual(0, self.add(clip, song)[0])
        self.assertEqual([], json.loads(pathlib.Path(self.folder, "manifest.json").read_text(encoding="utf8"))["entries"])

    def test_an_unknown_book_is_a_plain_error(self):
        for argv in (("list", "--books", "nope"), ("add", "--book", "all", "--lang", "fa", "--clip", "x", "--file", "y")):
            code, _, err = self.call(*argv)
            self.assertEqual(render_all.EXIT_UNKNOWN_BOOK, code)
            self.assertIn("unknown book", err)


if __name__ == "__main__":
    unittest.main()
