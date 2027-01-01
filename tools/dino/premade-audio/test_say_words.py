"""Offline tests for say-words.json (Slice 784): what counts as the word, and where the list is and is not used. The CASES are the same in tests/Dino/DinoReader.Tests/SayWordsTests.cs.

    python -I -W error -m unittest discover -s tools/dino/premade-audio
"""
import json
import os
import pathlib
import tempfile
import unittest
import unittest.mock

import audio_cast
import say_words
import test_premade_audio as base
from clip_manifest import clip_stem, text_hash
from test_premade_audio import CAST_DATA, checked, sentence

HALF = "\u200c"
FATHA, KASRA, SUKUN = "\u064e", "\u0650", "\u0652"
SPLASH, SPLASH_SAID = "شالاپ", "شاآلاپ"
PLOP, PLOP_SAID = "تالاپ", "تاآلاپ"
BAH, BAH_SAID = "به", "ب" + FATHA + "ه"

# (book text, what is sent); the same text twice means the list leaves it alone
CASES = [
    (f"{SPLASH}!", f"{SPLASH_SAID}!"),
    (f"غول، {SPLASH}{HALF}{SPLASH}، رفت.", f"غول، {SPLASH_SAID}{HALF}{SPLASH_SAID}، رفت."),
    (f"{SPLASH} {SPLASH} {SPLASH}!", f"{SPLASH_SAID} {SPLASH_SAID} {SPLASH_SAID}!"),
    (f"{SPLASH}{SPLASH}", f"{SPLASH_SAID}{SPLASH_SAID}"),
    (f"{SPLASH} شلوپ {PLOP} تولوپ", f"{SPLASH_SAID} شلوپ {PLOP_SAID} تولوپ"),
    (f"ش{FATHA}الاپ{SUKUN}!", f"{SPLASH_SAID}!"),
    (f"{SPLASH}{HALF}کنان", f"{SPLASH_SAID}{HALF}کنان"),
    (f"{SPLASH}ی", f"{SPLASH}ی"),
    (f"ا{SPLASH}", f"ا{SPLASH}"),
    (f"{SPLASH}2", f"{SPLASH}2"),
    (f"۲{SPLASH}", f"۲{SPLASH}"),
    (f"{SPLASH}\u0654", f"{SPLASH}\u0654"),
    (f"{SPLASH} {SPLASH}ی", f"{SPLASH_SAID} {SPLASH}ی"),
    (SPLASH_SAID, SPLASH_SAID),
    (f"{BAH}{HALF}{BAH}، چه خوب!", f"{BAH_SAID}{HALF}{BAH_SAID}، چه خوب!"),
    (f"{BAH} {BAH}!", f"{BAH_SAID} {BAH_SAID}!"),
    (f"{BAH}{BAH}!", f"{BAH_SAID}{BAH_SAID}!"),
    (f"{BAH} {BAH} {BAH}!", f"{BAH_SAID} {BAH_SAID} {BAH_SAID}!"),
    (f"ب{KASRA}ه ب{KASRA}ه!", f"{BAH_SAID} {BAH_SAID}!"),
    (f"{BAH_SAID}{HALF}{BAH_SAID}!", f"{BAH_SAID}{HALF}{BAH_SAID}!"),
    (f"رفت {BAH} خونه.", f"رفت {BAH} خونه."),
    (f"{BAH} ب{FATHA}هرام گفت", f"{BAH} ب{FATHA}هرام گفت"),
    (f"{BAH} بهت گفتم", f"{BAH} بهت گفتم"),
    (f"{BAH} {BAH}{HALF}زودی", f"{BAH} {BAH}{HALF}زودی"),
    (f"رو{HALF}{BAH} {BAH} خونه", f"رو{HALF}{BAH} {BAH} خونه"),
    (f"{BAH} {BAH} {BAH}{HALF}زودی", f"{BAH_SAID} {BAH_SAID} {BAH}{HALF}زودی"),
    (f"{BAH}، {BAH} خونه", f"{BAH}، {BAH} خونه"),
]
SPLASH_LINE = f"{SPLASH}! پرید تو آب."
SPLASH_LINE_SAID = f"{SPLASH_SAID}! پرید تو آب."


class MatchingTests(unittest.TestCase):
    def test_every_case(self):
        for text, said in CASES:
            with self.subTest(text=text):
                self.assertEqual(said, say_words.apply(text, "fa"))
                self.assertEqual("" if said == text else said, say_words.say_of(text, "fa"))
                self.assertEqual(said, say_words.apply(said, "fa"))  # a corrected line is not corrected again, so check-audio passes it

    def test_another_language_is_left_alone(self):
        self.assertEqual("", say_words.say_of(SPLASH_LINE, "ar"))

    def test_a_missing_or_malformed_list_is_an_error_and_never_an_empty_list(self):
        with tempfile.TemporaryDirectory() as folder:
            with self.assertRaises(say_words.SayWordsError):
                say_words.apply("x", "fa", os.path.join(folder, "none.json"))
            bad = ["", "[]", '{"fa": 3}', '{"fa": ["x"]}', '{"fa": [{"word": "x"}]}', '{"fa": [{"word": "", "say": "y"}]}', '{"fa": [{"word": "x", "say": 5}]}',
                   '{"fa": [{"word": "x", "say": "y", "onlyRepeated": "yes"}]}', '{"fa": [{"word": "x", "say": "y", "onlyrepeated": true}]}']
            for number, content in enumerate(bad):
                path = pathlib.Path(folder, f"{number}.json")
                path.write_text(content, encoding="utf8")
                with self.subTest(content=content), self.assertRaises(say_words.SayWordsError):
                    say_words.apply("x", "fa", str(path))


class WithoutRecordings(base.Base):
    """The spelling fix alone, as in Slice 784: the real list with its kept recordings (Slice 809) taken out, so the voice is asked for every listed word."""

    def setUp(self):
        super().setUp()
        with open(say_words.LIST_PATH, encoding="utf8") as f:
            plain = {language: [{k: v for k, v in entry.items() if k != "recordings"} for entry in entries] for language, entries in json.load(f).items()}
        path = os.path.join(self.tmp, "plain-words.json")
        pathlib.Path(path).write_text(json.dumps(plain, ensure_ascii=False), encoding="utf8")
        patch = unittest.mock.patch.object(say_words, "LIST_PATH", path)
        patch.start()
        self.addCleanup(patch.stop)


class DeliveryTests(WithoutRecordings):
    PIECES =[sentence(0, "یک"), sentence(1, SPLASH_LINE), sentence(2, SPLASH_LINE, "Pip")]

    def cast(self, *lines, language="fa", spoken=()):
        return checked(audio_cast.AudioCast(dict(CAST_DATA, lines=list(lines), spoken=list(spoken))), self.PIECES, language)

    def test_a_listed_word_is_sent_corrected_and_the_book_text_and_hash_stay(self):
        generator = self.make(cast=self.cast())
        generator.run(self.PIECES)
        self.assertEqual(["یک", SPLASH_LINE_SAID, SPLASH_LINE_SAID], self.sent_texts())
        entry = generator.manifest.entries[1]
        self.assertEqual((SPLASH_LINE, text_hash(SPLASH_LINE), SPLASH_LINE_SAID), (entry["text"], entry["hash"], entry["say"]))
        self.assertNotIn("say", generator.manifest.entries[0])

    def test_a_line_with_no_listed_word_keeps_its_exact_clip_name(self):
        text = " cafe\u0301 به خونه "  # not NFC and not trimmed: still sent and named as the book has it
        _, variant, stem = self.make(cast=self.cast()).identity(sentence(5, text))
        self.assertEqual(clip_stem(text, "Hali", variant), stem)

    def test_the_clip_recorded_before_the_list_is_rendered_again_once(self):
        with unittest.mock.patch.object(say_words, "say_of", lambda text, language: ""):
            self.assertEqual(3, self.make(cast=self.cast()).run(self.PIECES).rendered)
        again = self.make(cast=self.cast()).run(self.PIECES)
        self.assertEqual((2, 1), (again.rendered, again.cached))
        self.assertEqual(3, self.make(cast=self.cast()).run(self.PIECES).cached)

    def test_the_lines_own_say_wins(self):
        own = f"{SPLASH}، پرید."
        cast = self.cast({"say": own, "lang": "fa", "speaker": None, "source": SPLASH_LINE})
        self.assertEqual((own, SPLASH_LINE_SAID), (cast.delivery(self.PIECES[1]).say, cast.delivery(self.PIECES[2]).say))

    def test_another_language_of_the_same_book_is_not_corrected(self):
        self.assertEqual("", self.cast(language="ar").delivery(self.PIECES[1]).say)

    def test_a_spoken_title_is_corrected_too_unless_the_cast_has_its_own_say(self):
        title = {**sentence(-1, SPLASH_LINE), "kind": "title"}
        self.assertEqual(SPLASH_LINE_SAID, self.cast().delivery(title).say)
        cast = audio_cast.AudioCast(dict(CAST_DATA, lines=[], spoken=[{"kind": "title", "lang": "fa", "say": SPLASH}]))
        self.assertEqual(SPLASH, checked(cast, [title]).delivery(title).say)

    def test_a_listening_test_reads_each_candidate_as_typed(self):
        generator = self.make(cast=self.cast())
        runner = base.generate.LooseRunner(generator, os.path.join(generator.folder, base.batch.STATE_NAME))
        base.generate.render_variants(runner, self.PIECES[1], [SPLASH, SPLASH_SAID])
        self.assertEqual([SPLASH, SPLASH_SAID], self.sent_texts())


class SongTests(WithoutRecordings):
    LINE = sentence(0, SPLASH_LINE, "Pip")

    def generator(self, **extra):
        line = {"speaker": "Pip", "source": SPLASH_LINE, "sing": {"style": "Jolly song"}, **extra}
        return self.make(cast=checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[line])), [self.LINE]))

    def test_a_song_keeps_its_lyrics_and_clip_name_and_the_gemini_fallback_is_corrected(self):
        generator = self.generator()
        delivery, variant, stem = generator.song_identity(self.LINE)
        self.assertEqual(("", clip_stem(SPLASH_LINE, delivery.voice, variant)), (delivery.say, stem))
        self.assertEqual(SPLASH_LINE_SAID, generator.speech_identity(self.LINE)[0].say)

    def test_the_manifest_entry_of_a_song_records_no_corrected_say(self):
        generator = self.generator()
        os.makedirs(generator.folder, exist_ok=True)
        pathlib.Path(generator.folder, f"{generator.song_identity(self.LINE)[2]}.m4a").write_bytes(b"song")
        self.assertEqual((1, 0), (generator.run([self.LINE]).cached, len(self.transport.requests)))
        self.assertNotIn("say", generator.manifest.entries[0])

    def test_a_songs_own_say_is_still_its_lyrics(self):
        self.assertEqual(SPLASH, self.generator(say=SPLASH, lang="fa").song_identity(self.LINE)[0].say)


if __name__ == "__main__":
    unittest.main()
