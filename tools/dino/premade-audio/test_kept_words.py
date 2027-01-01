"""Offline tests for the kept word recordings (Slice 809): the list's `recordings`, the split of a line, the join, the accepted clips and the report.

    python -I -W error -m unittest discover -s tools/dino/premade-audio
"""
import json
import os
import pathlib
import shutil
import unittest
import unittest.mock

import audio_cast
import batch
import encode
import generate
import kept_words
import say_words
import test_premade_audio as base
from clip_manifest import text_hash
from test_premade_audio import CAST_DATA, checked, sentence

SPLASH, PLOP = "شالاپ", "تالاپ"
HERE = pathlib.Path(__file__).parent
FFMPEG = encode.find_ffmpeg()
TEXT_AROUND = "پرید تو آب."
LINE = f"{SPLASH}! {TEXT_AROUND}"
ONLY_WORD = f"{SPLASH}، {SPLASH}!"
PLOP_LINE = f"{TEXT_AROUND} {PLOP}"


def plan_of(text, voice="Hali"):
    return kept_words.make_plan(text, "fa", voice)


class ListTests(unittest.TestCase):
    def test_the_shipped_list_names_recordings_that_exist_and_every_accepted_clip_is_in_the_record(self):
        words = {word.word: word for word in say_words.load(say_words.LIST_PATH)["fa"]}
        self.assertEqual(2, len(words[SPLASH].recordings["Hali"].many))
        self.assertTrue(os.path.isfile(words[PLOP].recordings["Hali"].one))
        self.assertEqual({}, words["به"].recordings)
        record = json.loads((HERE / "accepted-clips.json").read_text(encoding="utf8"))
        self.assertEqual(22, sum(len(names) for names in record.values()))
        self.assertTrue(all(name.endswith(".m4a") and "-Hali-gemini-tts-" in name for names in record.values() for name in names))

    def test_a_bad_recordings_field_or_a_missing_file_makes_the_list_unusable(self):
        folder = pathlib.Path(self.enterContext(base.tempfile.TemporaryDirectory()))
        (folder / "a.m4a").write_bytes(b"x")
        bad = [{"Hali": {}}, {"Hali": {"one": 3}}, {"Hali": {"one": "a.m4a", "many": "a.m4a"}}, {"Hali": {"one": "none.m4a"}}, {"Hali": {"one": "a.m4a", "extra": 1}}, ["Hali"]]
        for number, recordings in enumerate(bad):
            path = folder / f"{number}.json"
            path.write_text(json.dumps({"fa": [{"word": "x", "say": "y", "recordings": recordings}]}), encoding="utf8")
            with self.subTest(recordings=recordings), self.assertRaises(say_words.SayWordsError):
                say_words.load(str(path))

    def test_a_missing_or_malformed_accepted_record_is_an_error_never_an_empty_record(self):
        folder = pathlib.Path(self.enterContext(base.tempfile.TemporaryDirectory()))
        for number, content in enumerate(["", "[]", '{"a/fa": "x"}', '{"a/fa": [1]}']):
            path = folder / f"{number}.json"
            path.write_text(content, encoding="utf8")
            with self.subTest(content=content), self.assertRaises(kept_words.KeptWordError):
                kept_words.accepted_clips("a", "fa", str(path))
        with self.assertRaises(kept_words.KeptWordError):
            kept_words.accepted_clips("a", "fa", str(folder / "none.json"))

    def test_both_spellings_are_found(self):
        _, found = say_words.find_words(f"{SPLASH} و شاآلاپ", "fa")
        self.assertEqual([SPLASH, SPLASH], [word.word for _, _, word in found])


class SplitTests(unittest.TestCase):
    def kinds(self, text, voice="Hali"):
        return [(item.kind, item.text, os.path.basename(item.file), item.tail) for item in plan_of(text, voice).items]

    def test_a_lone_word_uses_one_and_the_text_around_it_is_a_piece(self):
        self.assertEqual([("word", "", "shaalaap-one.m4a", "! "), ("text", TEXT_AROUND, "", "")], self.kinds(LINE))
        self.assertEqual([("text", TEXT_AROUND.rstrip(".") + ".", "", ""), ("word", "", "taalaap-one.m4a", "")], [(i.kind, i.text, os.path.basename(i.file), i.tail) for i in plan_of(PLOP_LINE).items])

    def test_a_doubled_word_cycles_through_many_and_a_line_of_only_the_word_has_no_piece(self):
        plan = plan_of(ONLY_WORD)
        self.assertEqual(["shaalaap-many-1.m4a", "shaalaap-many-2.m4a"], [os.path.basename(i.file) for i in plan.items])
        self.assertEqual([], plan.pieces)
        self.assertEqual(["shaalaap-many-1.m4a", "shaalaap-many-2.m4a", "shaalaap-many-1.m4a"], [os.path.basename(i.file) for i in plan_of(f"{SPLASH} {SPLASH} {SPLASH}").items])

    def test_a_word_without_many_repeats_its_one_file(self):
        self.assertEqual(["taalaap-one.m4a"] * 2, [os.path.basename(i.file) for i in plan_of(f"{PLOP}، {PLOP}").items])

    def test_no_recording_in_this_voice_or_no_listed_word_is_no_plan(self):
        self.assertIsNone(plan_of(LINE, "Cleo"))
        self.assertIsNone(plan_of("سلام به همه", "Hali"))
        self.assertIsNone(plan_of("سلام", "Hali"))

    def test_a_listed_word_without_a_recording_stays_in_the_text_and_is_spelled_as_listed(self):
        self.assertEqual([say_words.apply("به به خونه", "fa")], plan_of(f"{SPLASH}! به به خونه").pieces)

    def test_the_pause_follows_the_punctuation_and_the_tag_the_recordings(self):
        self.assertEqual((kept_words.PAUSE_STRONG, kept_words.PAUSE_WEAK, kept_words.PAUSE_NONE), (kept_words.pause_of("! "), kept_words.pause_of("، "), kept_words.pause_of("")))
        self.assertEqual(plan_of(LINE).tag, plan_of(LINE).tag)
        self.assertNotEqual(plan_of(LINE).tag, plan_of(ONLY_WORD).tag)


class GeneratorTests(base.Base):
    PIECES = [sentence(0, LINE), sentence(1, ONLY_WORD), sentence(2, LINE, "Pip"), sentence(3, "سلام")]

    def cast(self, *lines, pieces=None):
        return checked(audio_cast.AudioCast(dict(CAST_DATA, lines=list(lines))), pieces or self.PIECES, "fa")

    def generator(self, cast=None):
        return self.make(fmt=generate.FORMAT_M4A, ffmpeg=FFMPEG, cast=cast or self.cast())

    def test_only_the_text_around_the_word_is_sent_and_a_voice_without_a_recording_is_asked_as_before(self):
        self.assertIsNotNone(FFMPEG)
        generator = self.generator()
        summary = generator.run(self.PIECES)
        said = say_words.apply(LINE, "fa")
        self.assertEqual(sorted([TEXT_AROUND, said, "سلام"]), sorted(self.sent_texts()))
        self.assertEqual((0, 4), (summary.exit_code, len(generator.manifest.entries)))
        self.assertIn("-kept-", generator.manifest.entries[0]["variant"])
        self.assertIn("-kept-", generator.manifest.entries[1]["variant"])
        self.assertNotIn("-kept-", generator.manifest.entries[2]["variant"])
        self.assertEqual((LINE, text_hash(LINE)), (generator.manifest.entries[0]["text"], generator.manifest.entries[0]["hash"]))
        for index in (0, 1):
            self.assertGreater(encode.duration_seconds(FFMPEG, os.path.join(generator.folder, generator.manifest.entries[index]["clip"])), 0.5)

    def test_the_pieces_are_clips_of_the_folder_and_never_entries_and_a_rerun_asks_for_nothing(self):
        generator = self.generator()
        generator.run(self.PIECES)
        manifest = json.loads(pathlib.Path(generator.folder, "manifest.json").read_text(encoding="utf8"))
        self.assertEqual([0, 1, 2, 3], [entry["index"] for entry in manifest["entries"]])
        self.assertFalse(any(entry["text"] == TEXT_AROUND for entry in manifest["entries"]))
        again = self.generator().run(self.PIECES)
        self.assertEqual(([], 0, 4), (self.transport.requests, again.rendered, again.cached))

    def test_swapping_a_recording_rebuilds_the_line_and_asks_for_nothing_new(self):
        generator = self.generator()
        generator.run(self.PIECES)
        old = generator.manifest.entries[0]["clip"]
        path = os.path.join(self.tmp, "words.json")
        shutil.copy(str(HERE / "words/fa/taalaap-one.m4a"), os.path.join(self.tmp, "other.m4a"))
        swapped = {"fa": [{"word": SPLASH, "say": "شاآلاپ", "recordings": {"Hali": {"one": "other.m4a"}}}]}
        pathlib.Path(path).write_text(json.dumps(swapped, ensure_ascii=False), encoding="utf8")
        with unittest.mock.patch.object(say_words, "LIST_PATH", path):
            fresh = self.generator()
            summary = fresh.run([sentence(0, LINE)])
        self.assertEqual(([], 1, 0), (self.transport.requests, summary.rendered, summary.exit_code))
        self.assertNotEqual(old, fresh.manifest.entries[0]["clip"])

    def test_a_line_only_of_the_word_sends_nothing_even_on_its_own(self):
        generator = self.generator()
        summary = generator.run([sentence(1, ONLY_WORD)])
        self.assertEqual(([], 1, 0), (self.transport.requests, summary.rendered, summary.exit_code))

    def test_the_dry_run_counts_the_pieces_and_not_the_joined_line(self):
        args = unittest.mock.Mock(batch_chunk=200, max_requests=0)
        line = generate.dry_run_line(args, self.generator(), self.PIECES)
        self.assertIn("4 sentences, 3 need a batch request", line)  # the piece around the word, the Pip line and the plain line; the word-only line is not one

    def test_an_accepted_plain_clip_is_kept_and_never_recorded_again(self):
        generator = self.generator()
        folder_clip = generate.clip_stem(LINE.replace(SPLASH, say_words.apply(SPLASH, "fa")), "Hali", generator.speech_identity(self.PIECES[0])[1])
        os.makedirs(generator.folder)
        pathlib.Path(generator.folder, f"{folder_clip}.m4a").write_bytes(b"clip")
        record = {"book/fa": [f"{folder_clip}.m4a"]}
        path = os.path.join(self.tmp, "accepted.json")
        pathlib.Path(path).write_text(json.dumps(record), encoding="utf8")
        with unittest.mock.patch.object(kept_words, "ACCEPTED_PATH", path):
            identity = self.generator().identity(self.PIECES[0])
        self.assertEqual(folder_clip, identity[2])
        self.assertNotIn("-kept-", identity[1])

    def test_an_accepted_clip_of_an_older_spelling_stays_through_its_manifest_entry(self):
        generator = self.generator()
        os.makedirs(generator.folder)
        clip = "0123456789abcdef-Hali-gemini-tts-6de2d2f6.m4a"
        pathlib.Path(generator.folder, clip).write_bytes(b"clip")
        entry = {"index": 0, "sentence": 0, "hash": text_hash(LINE), "voice": "Hali", "direction": "", "variant": "gemini-tts-6de2d2f6", "clip": clip, "text": LINE}
        pathlib.Path(generator.folder, "manifest.json").write_text(json.dumps({"version": 3, "book": "book", "language": "fa", "entries": [entry]}), encoding="utf8")
        path = os.path.join(self.tmp, "accepted.json")
        pathlib.Path(path).write_text(json.dumps({"book/fa": [clip]}), encoding="utf8")
        with unittest.mock.patch.object(kept_words, "ACCEPTED_PATH", path):
            fresh = self.generator()
            summary = fresh.run([self.PIECES[0]])
        self.assertEqual((0, clip, []), (summary.exit_code, fresh.manifest.entries[0]["clip"], self.transport.requests))
        self.assertTrue(os.path.isfile(os.path.join(fresh.folder, clip)))

    def test_a_say_of_the_cast_that_hides_the_word_stops_the_run_before_any_request(self):
        own = {"say": "شالا پ، پرید.", "lang": "fa", "speaker": None, "source": LINE}
        generator = self.generator(self.cast(own, pieces=[sentence(0, LINE)]))
        with self.assertRaisesRegex(kept_words.KeptWordError, "hides a word"):
            generator.kept.report([sentence(0, LINE)])
        self.assertEqual([], self.transport.requests)

    def test_the_report_names_where_each_sound_comes_from(self):
        report = self.generator().kept.report(self.PIECES)
        self.assertEqual(3, len(report))
        self.assertTrue(report[0].endswith(kept_words.SOURCE_KEPT) and report[1].endswith(kept_words.SOURCE_KEPT))
        self.assertTrue(report[2].endswith(kept_words.SOURCE_VOICE) and "position 2" in report[2])
        self.assertIn("the owner has to hear this one", kept_words.SOURCE_VOICE)

    def test_a_piece_that_cannot_be_joined_is_an_error_of_the_run(self):
        generator = self.generator()
        with unittest.mock.patch.object(kept_words, "join_wav", side_effect=encode.EncodeError("boom")):
            summary = generator.run([sentence(0, LINE)])
        self.assertEqual(1, summary.exit_code)
        self.assertIn("boom", summary.errors[0])


if __name__ == "__main__":
    unittest.main()
