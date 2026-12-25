"""Offline tests for the Gemini clip generator (Slice 246 A1-A4). No network: a fake transport stands in for the vendor.

    python -I -W error -m unittest discover -s tools/dino/premade-audio
"""
import argparse
import base64
import contextlib
import http.client
import io
import json
import os
import pathlib
import re
import shutil
import struct
import subprocess
import tempfile
import unittest
import unittest.mock
import urllib.error
import wave

import adapter_base
import audio_cast
import batch
import clip_manifest
import encode
import generate
import pacing
import render_all
import run_common
from adapter_base import HttpError
from adapter_gemini import Gemini, wav_bytes
from clip_manifest import Manifest, text_hash

REPO = pathlib.Path(__file__).resolve().parents[3]
KEY = {"GEMINI_API_KEY": "test-key"}
REAL_ACCENTS = dict(audio_cast.ACCENTS)
FARSI_STYLES = pathlib.Path(__file__).parent / "testdata" / "farsi-delivery-styles.json"


def setUpModule():
    audio_cast.ACCENTS.clear()  # the tests' toy casts compare exact styles; the accent tests put the real table back with patch.dict


def tearDownModule():
    audio_cast.ACCENTS.update(REAL_ACCENTS)
NARRATOR = {"voice": "Hali", "style": "warm storyteller"}
CAST_DATA = {"version": 1, "narrator": NARRATOR,
             "characters": {"Wolf": {"voice": "Elio", "style": "deep", "direction": "sly"}, "Pip": {"voice": "Cleo", "style": "bouncy"}},
             "lines": [{"direction": "huffing", "speaker": "Wolf", "source": "y"}]}


def checked(cast, sentences, language="fa"):
    """The cast bound to a dump, as generate.main does before any request."""
    cast.check(sentences, language)
    return cast


def tone_wav(seconds=0.5, silence=0.3):
    """A WAV: `silence` s of silence, `seconds` of a 440 Hz-ish square tone, `silence` s of silence (24 kHz mono 16-bit)."""
    rate = 24000
    quiet = b"\x00\x00" * int(rate * silence)
    tone = b"".join(struct.pack("<h", 8000 if (i // 27) % 2 else -8000) for i in range(int(rate * seconds)))
    out = io.BytesIO()
    with wave.open(out, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(quiet + tone + quiet)
    return out.getvalue()


def gemini_body(wav=None):
    data = base64.b64encode(wav or tone_wav()).decode()
    return json.dumps({"steps": [{"type": "model_output", "content": [{"type": "audio", "data": data}]}]}).encode()


class FakeTransport:
    """Answers each call from `answers` (a list of bytes or exceptions; the last repeats) and records the requests."""

    def __init__(self, answers=None):
        self.answers = answers or [gemini_body()]
        self.requests = []

    def __call__(self, request):
        self.requests.append(request)
        answer = self.answers[min(len(self.requests) - 1, len(self.answers) - 1)]
        if isinstance(answer, Exception):
            raise answer
        return answer, "application/json"


class Clock:
    def __init__(self):
        self.now = 1000.0
        self.slept = []

    def __call__(self):
        return self.now

    def sleep(self, seconds):
        self.slept.append(seconds)
        self.now += seconds


def sentence(index, text, speaker=None):
    return {"index": index, "sentence": index, "text": text, "source": text, "speaker": speaker, "narrator": speaker is None}


def http_error(code, retry_header=None, body="{}", daily=False):
    return HttpError(code, f"HTTP {code} X: {body}", adapter_base.retry_after_of(retry_header, body), daily)


class Base(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self._tmp.cleanup)
        self.tmp = self._tmp.name
        self.clock = Clock()

    def make(self, transport=None, rpm=0, rpd=0, max_requests=0, fmt=generate.FORMAT_WAV, ffmpeg=None, cast=None):
        self.transport = transport or FakeTransport()
        adapter = Gemini(environ=KEY, transport=self.transport)
        log = pacing.UsageLog(os.path.join(self.tmp, "usage.json"), clock=self.clock)
        pacer = pacing.Pacer(log, rpm, rpd, max_requests, clock=self.clock, sleep=self.clock.sleep)
        folder = os.path.join(self.tmp, "book", "fa")
        return generate.Generator(adapter, cast or checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[])), []), folder, pacer, "book", "fa", fmt, ffmpeg, log=lambda *_: None)


class GeminiTests(unittest.TestCase):
    def test_request_has_style_voice_and_plain_text(self):
        request = Gemini(environ=KEY).build_request("سلام", "Hali", "k", "warm")
        body = json.loads(request.body)
        part = body["input"][0]["content"][0]
        self.assertEqual("سلام", part["text"])
        self.assertEqual([{"type": "speech_metadata", "style": "warm"}], part["annotations"])
        self.assertEqual([{"voice": "Hali"}], body["generation_config"]["speech_config"])
        self.assertEqual("k", request.headers["x-goog-api-key"])

    def test_no_style_means_no_annotation(self):
        part = json.loads(Gemini(environ=KEY).build_request("a", "Hali", "k").body)["input"][0]["content"][0]
        self.assertNotIn("annotations", part)

    def test_tag_follows_voice_and_style(self):
        g = Gemini(environ=KEY)
        self.assertEqual(g.settings_tag("Hali", "a"), g.settings_tag("Hali", "a"))
        self.assertNotEqual(g.settings_tag("Hali", "a"), g.settings_tag("Hali", "b"))
        self.assertNotEqual(g.settings_tag("Hali", "a"), g.settings_tag("Cleo", "a"))

    def test_raw_pcm_is_wrapped_and_riff_kept(self):
        self.assertEqual(b"RIFF", wav_bytes(b"\x00\x01" * 100)[:4])
        riff = tone_wav()
        self.assertEqual(riff, wav_bytes(riff))

    def test_missing_key_is_skipped_and_sends_nothing(self):
        transport = FakeTransport()
        with tempfile.TemporaryDirectory() as tmp:
            result = Gemini(environ={adapter_base.SECRETS_FILE_ENV: os.path.join(tmp, "none.env")}, transport=transport).render("a", "Hali", os.path.join(tmp, "x"))
        self.assertEqual(adapter_base.STATUS_SKIPPED, result.status)
        self.assertEqual([], transport.requests)

    def test_http_error_carries_code_and_retry_after(self):
        error = urllib.error.HTTPError("u", 429, "Too Many", {"Retry-After": "17"}, io.BytesIO(b'{"error": "slow"}'))
        converted = adapter_base.http_error(error)
        self.assertEqual((429, 17.0), (converted.code, converted.retry_after))
        body_only = urllib.error.HTTPError("u", 429, "Too Many", {}, io.BytesIO(b'{"details":[{"retryDelay": "12s"}]}'))
        self.assertEqual(12.0, adapter_base.http_error(body_only).retry_after)
        error.close()
        body_only.close()

    def test_error_page_with_status_200_is_an_error_and_saves_nothing(self):
        with tempfile.TemporaryDirectory() as tmp:
            transport = FakeTransport([b'{"steps": []}'])
            result = Gemini(environ=KEY, transport=transport).render("a", "Hali", os.path.join(tmp, "x"))
            self.assertEqual(adapter_base.STATUS_ERROR, result.status)
            self.assertEqual([], os.listdir(tmp))


class CastTests(unittest.TestCase):
    def test_narrator_character_and_direction_precedence(self):
        dump = [sentence(1, "z", "Wolf"), sentence(3, "y", "Wolf")]
        cast = checked(audio_cast.AudioCast(CAST_DATA), dump)
        narration = cast.delivery(sentence(0, "x"))
        self.assertEqual(("Hali", "warm storyteller"), (narration.voice, narration.prompt))
        self.assertEqual("deep; sly", cast.delivery(dump[0]).prompt)
        self.assertEqual("deep; huffing", cast.delivery(dump[1]).prompt)  # the line's direction beats the character's
        by_hash = dict(CAST_DATA, directions={text_hash("y"): "whispering"})
        with self.assertRaises(audio_cast.CastError):
            checked(audio_cast.AudioCast(by_hash), dump)  # hash and line entry on one piece: no silent winner
        only_hash = dict(by_hash, lines=[])
        self.assertEqual("deep; whispering", checked(audio_cast.AudioCast(only_hash), dump).delivery(dump[1]).prompt)

    def test_unknown_speaker_and_bad_keys_fail_before_any_request(self):
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(CAST_DATA).check([sentence(0, "x", "Troll")], "fa")
        for bad_directions in ({"abc": "x"}, {"3": "huffing"}):  # an index key is no longer a thing
            with self.assertRaises(audio_cast.CastError):
                audio_cast.AudioCast(dict(CAST_DATA, directions=bad_directions))
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, narrator={"voice": "Hali"}))

    def test_a_line_entry_that_matches_no_piece_fails_before_any_request(self):
        cast = audio_cast.AudioCast(CAST_DATA)
        checked(cast, [sentence(3, "y", "Wolf")])
        for moved in ([sentence(3, "other", "Wolf")], [sentence(3, "y", "Pip")], []):
            with self.assertRaises(audio_cast.CastError):
                cast.check(moved, "fa")

    def test_a_line_entry_follows_its_line_to_any_position(self):
        cast = audio_cast.AudioCast(CAST_DATA)
        for index in (3, 9):
            self.assertEqual("deep; huffing", checked(cast, [sentence(index, "y", "Wolf")]).delivery(sentence(index, "y", "Wolf")).prompt)

    def test_occurrence_picks_the_nth_repeat_and_is_required_for_repeats(self):
        repeats = [sentence(0, "y", "Wolf"), sentence(1, "y", "Wolf"), sentence(2, "y", "Wolf")]
        entry = {"direction": "huffing", "speaker": "Wolf", "source": "y"}
        with self.assertRaises(audio_cast.CastError):
            checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[entry])), repeats)  # three matches, no occurrence
        cast = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[dict(entry, occurrence=2)])), repeats)
        self.assertEqual(["deep; sly", "deep; huffing", "deep; sly"], [cast.delivery(s).prompt for s in repeats])
        with self.assertRaises(audio_cast.CastError):
            checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[dict(entry, occurrence=4)])), repeats)
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, lines=[dict(entry, occurrence=0)]))

    def test_one_field_of_a_piece_cannot_be_set_twice(self):
        entry = {"direction": "huffing", "speaker": "Wolf", "source": "y"}
        with self.assertRaises(audio_cast.CastError):
            checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[entry, dict(entry, direction="other")])), [sentence(3, "y", "Wolf")])

    def test_a_say_applies_only_to_its_language_and_needs_one(self):
        entry = {"say": "سِه", "lang": "fa", "speaker": None, "source": "x"}
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, lines=[{"say": "s", "speaker": None, "source": "x"}]))
        cast = audio_cast.AudioCast(dict(CAST_DATA, lines=[entry]))
        self.assertEqual("سِه", checked(cast, [sentence(0, "x")], "fa").delivery(sentence(0, "x")).say)
        self.assertEqual("", checked(cast, [sentence(0, "x")], "nb").delivery(sentence(0, "x")).say)  # not applied to another language
        with self.assertRaises(audio_cast.CastError):
            checked(cast, [sentence(0, "other")], "nb")  # but still matched, so a stale entry fails in every language

    SPOKEN_DUMP = [sentence(0, "x")] + generate.spoken_lines([{"kind": "title", "text": "T"}, {"kind": "ending", "text": "End of T."}, {"kind": "nowStory", "text": "Now, T."}])

    def spoken_cast(self, *entries):
        return audio_cast.AudioCast(dict(CAST_DATA, lines=[], spoken=list(entries)))

    def test_a_spoken_say_reaches_the_dump_piece_of_its_kind_and_language_only(self):
        cast = checked(self.spoken_cast({"kind": "title", "lang": "fa", "say": "سِه"}, {"kind": "ending", "lang": "nb", "say": "other"}), self.SPOKEN_DUMP)
        title, ending, now = self.SPOKEN_DUMP[1:]
        self.assertEqual(("سِه", "", ""), (cast.delivery(title).say, cast.delivery(ending).say, cast.delivery(now).say))  # the nb entry is not applied to fa
        self.assertEqual("", cast.delivery(self.SPOKEN_DUMP[0]).say)
        self.assertEqual("Hali", cast.delivery(title).voice)  # still the narrator

    def test_a_spoken_entry_is_nfc_trimmed_and_all_three_kinds_bind(self):
        entries = [{"kind": k, "lang": "fa", "say": f" {k}é "} for k in clip_manifest.SPOKEN_KINDS]
        cast = checked(self.spoken_cast(*entries), self.SPOKEN_DUMP)
        self.assertEqual(["titleé", "endingé", "nowStoryé"], [cast.delivery(p).say for p in self.SPOKEN_DUMP[1:]])

    def test_a_bad_spoken_entry_fails_before_any_request(self):
        good = {"kind": "title", "lang": "fa", "say": "s"}
        bad = [dict(good, kind="intro"), {"lang": "fa", "say": "s"}, {"kind": "title", "say": "s"}, dict(good, lang="FA"), {"kind": "title", "lang": "fa"},
               dict(good, say="  "), dict(good, say=3), "title", [good, dict(good, say="again")]]
        for entry in bad:
            entries = entry if isinstance(entry, list) else [entry]
            with self.assertRaises(audio_cast.CastError, msg=repr(entry)):
                audio_cast.AudioCast(dict(CAST_DATA, spoken=entries))
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, spoken={"kind": "title"}))
        both = [good, dict(good, lang="nb")]  # the same kind in two languages is fine
        self.assertEqual(2, len(audio_cast.AudioCast(dict(CAST_DATA, spoken=both)).spoken))

    def test_a_spoken_entry_with_no_piece_in_the_dump_fails(self):
        with self.assertRaises(audio_cast.CastError):
            checked(self.spoken_cast({"kind": "title", "lang": "fa", "say": "s"}), [sentence(0, "x")])  # an older dump with no spoken list
        checked(self.spoken_cast({"kind": "title", "lang": "nb", "say": "s"}), [sentence(0, "x")])  # another language's entry is not judged

    def test_a_spoken_say_sets_the_clip_text_and_the_manifest_records_it_but_keeps_the_displayed_hash(self):
        cast = checked(self.spoken_cast({"kind": "title", "lang": "fa", "say": "سِه"}), self.SPOKEN_DUMP)
        title = self.SPOKEN_DUMP[1]
        delivery = cast.delivery(title)
        self.assertEqual("سِه", generate.spoken_text(title, delivery))
        with tempfile.TemporaryDirectory() as folder:
            manifest = clip_manifest.Manifest(folder, "b", "fa")
            manifest.set(title, delivery, "v", "t.wav")
            manifest.set(self.SPOKEN_DUMP[2], cast.delivery(self.SPOKEN_DUMP[2]), "v", "e.wav")
            self.assertEqual(("T", text_hash("T"), "سِه"), (manifest.spoken["title"]["text"], manifest.spoken["title"]["hash"], manifest.spoken["title"]["say"]))
            self.assertNotIn("say", manifest.spoken["ending"])

    def test_variants_work_on_a_spoken_piece_by_its_negative_index(self):
        args = generate.parse_args(["--sentences", "s.json", "--variants", "-1", "--say", "a", "--say", "b"])
        self.assertEqual(-1, args.variants)
        cast = checked(self.spoken_cast({"kind": "title", "lang": "fa", "say": "ignored"}), self.SPOKEN_DUMP)
        with tempfile.TemporaryDirectory() as tmp:
            transport = FakeTransport()
            generator = generate.Generator(Gemini(environ=KEY, transport=transport), cast, tmp, pacing.Pacer(pacing.UsageLog(os.path.join(tmp, "u.json")), 0, 0, 0),
                                           "book", "fa", generate.FORMAT_WAV, readonly=True, log=lambda *_: None)
            self.assertEqual(generate.EXIT_OK, generate.run_variants(args, generator, self.SPOKEN_DUMP))  # finds the piece by its negative index
            self.assertEqual(["a", "b"], [json.loads(r.body)["input"][0]["content"][0]["text"] for r in transport.requests])  # each variant's say, not the cast's
            variants = os.path.join(tmp, generate.VARIANTS_FOLDER, "-1")
            self.assertEqual(2, len(os.listdir(variants)))
            self.assertFalse(os.path.exists(os.path.join(tmp, "manifest.json")))

    def test_a_line_with_direction_and_say_keeps_its_direction_in_other_languages(self):
        entry = {"speaker": None, "source": "x", "direction": "d", "say": "y", "lang": "fa"}
        cast = audio_cast.AudioCast(dict(CAST_DATA, lines=[entry]))
        self.assertEqual("warm storyteller; d", checked(cast, [sentence(0, "x")], "nb").delivery(sentence(0, "x")).prompt)
        self.assertEqual("warm storyteller; d", checked(cast, [sentence(0, "x")], "fa").delivery(sentence(0, "x")).prompt)
        self.assertEqual("y", cast.delivery(sentence(0, "x")).say)

    def test_delivery_before_check_and_a_malformed_language_fail_loudly(self):
        cast = audio_cast.AudioCast(CAST_DATA)
        with self.assertRaises(audio_cast.CastError):
            cast.delivery(sentence(3, "y", "Wolf"))
        no_lines = audio_cast.AudioCast({k: v for k, v in CAST_DATA.items() if k != "lines"})
        with self.assertRaises(audio_cast.CastError):
            no_lines.delivery(sentence(0, "x"))  # no line entries: still must not drop the language's accent silently
        for bad in (None, "FA", "fa-IR", ""):
            with self.assertRaises(audio_cast.CastError):
                cast.check([sentence(3, "y", "Wolf")], bad)
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, lines=[{"say": "s", "lang": "FA", "speaker": None, "source": "x"}]))

    def test_a_line_entry_cannot_target_an_animal_sound(self):
        sound = dict(sentence(4, "Oink!", "Pip"), source="Oink!", sound=True)
        cast = audio_cast.AudioCast(dict(CAST_DATA, lines=[{"speaker": "Pip", "source": "Oink!", "direction": "squeal"}]))
        with self.assertRaises(audio_cast.CastError):
            checked(cast, [sound])

    def test_a_spoken_line_sharing_speaker_and_source_with_a_sound_is_selectable(self):
        sound = dict(sentence(4, "Achoo!", "Wolf"), sound=True)
        spoken = sentence(5, "Achoo!", "Wolf")
        entry = {"speaker": "Wolf", "source": "Achoo!", "direction": "sneezing"}
        cast = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[entry])), [sound, spoken])
        self.assertEqual("deep; sneezing", cast.delivery(spoken).prompt)
        self.assertEqual("deep; sly", cast.delivery(sound).prompt)
        more = [sound, spoken, sentence(6, "Achoo!", "Wolf")]  # occurrence counts spoken lines only
        picked = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[dict(entry, occurrence=2)])), more)
        self.assertEqual("deep; sneezing", picked.delivery(more[2]).prompt)
        self.assertEqual("deep; sly", picked.delivery(spoken).prompt)

    def test_the_real_pigs_directions_land_on_the_same_speaker_in_every_dumped_language(self):
        languages = ("en", "fa")
        dumps = [pathlib.Path(__file__).parent / "testdata" / f"pigs-{lang}.json" for lang in languages]  # dump-sentences three-little-pigs --lang en|fa, checked in
        path = str(REPO / "content" / "dino" / "three-little-pigs" / "audio-cast.json")
        data = json.loads(pathlib.Path(path).read_text(encoding="utf8"))
        # A say-only line of a language with no dump here (the Korean sneeze) is not applied by these dumps, so no bound piece is expected from it.
        expected = [e for e in data["lines"] if e.get("lang") in (None, *languages) or "direction" in e or "as" in e]
        seen = []
        for dump_path in dumps:
            dump = json.loads(dump_path.read_text(encoding="utf8"))
            checked(audio_cast.load(path), dump["sentences"], dump["language"])  # every line, of any language, must still match the book
            cast = checked(audio_cast.AudioCast(dict(data, lines=expected)), dump["sentences"], dump["language"])
            by_index = {s["index"]: s for s in dump["sentences"]}
            seen.append([(by_index[i]["speaker"], by_index[i]["source"], b.get("direction")) for i, b in sorted(cast.bound.items())])
        self.assertEqual(seen[0], seen[1])
        self.assertEqual(len(expected), len(seen[0]))

    def test_the_real_pigs_cast_is_valid_and_covers_every_speaker(self):
        cast = audio_cast.load(str(REPO / "content" / "dino" / "three-little-pigs" / "audio-cast.json"))
        dump = json.loads((pathlib.Path(__file__).parent / "testdata" / "pigs-en.json").read_text(encoding="utf8"))
        checked(cast, dump["sentences"], "en")
        for i, speaker in enumerate((None, "Pip", "Pop", "Pim", "Wolf")):
            cast.delivery(sentence(i, "t", speaker))
        self.assertEqual("Hali", cast.narrator["voice"])

    def test_the_real_pigs_farsi_spelling_fixes_land_on_their_lines(self):
        cast = audio_cast.load(str(REPO / "content" / "dino" / "three-little-pigs" / "audio-cast.json"))
        dump = json.loads((pathlib.Path(__file__).parent / "testdata" / "pigs-fa.json").read_text(encoding="utf8"))
        checked(cast, dump["sentences"], "fa")
        by_index = {s["index"]: s for s in dump["sentences"]}
        self.assertIn("گُنده‌ی", cast.say_for(by_index[16]))
        self.assertEqual("من یه وان گُنده پر از آب سرد و کف‌کفی گذاشتم زیر دودکش.", cast.say_for(by_index[66]))
        self.assertEqual("پیم با یه لبخند گُنده گفت:", cast.say_for(by_index[80]))


class PigsWolfHuffTests(unittest.TestCase):
    """Slice 334: the three huff-and-puff lines must share one direction, or they render as different clips again."""

    def test_all_wolf_huff_lines_carry_the_same_direction(self):
        path = REPO / "content" / "dino" / "three-little-pigs" / "audio-cast.json"
        data = json.loads(path.read_text(encoding="utf8"))
        huff = [e for e in data["lines"] if e.get("speaker") == "Wolf" and "huff" in e.get("source", "")]
        self.assertEqual(3, len(huff))
        self.assertEqual(1, len({e["direction"] for e in huff}))


class AsLineTests(unittest.TestCase):
    """A line entry with `as` speaks a narration piece in a character's voice (Love from Seagull Island, the grandparents' chorus)."""

    def test_a_narration_line_is_spoken_as_the_named_character(self):
        data = dict(CAST_DATA, characters={"Granny": {"voice": "Gacrux", "style": "warm granny", "direction": "kind"}}, lines=[{"speaker": None, "source": "x", "as": "Granny"}])
        dump = [sentence(0, "x"), sentence(1, "y")]
        cast = checked(audio_cast.AudioCast(data), dump, "en")
        self.assertEqual(("Gacrux", "warm granny; kind"), (cast.delivery(dump[0]).voice, cast.delivery(dump[0]).prompt))
        self.assertEqual("warm storyteller", cast.delivery(dump[1]).prompt)

    def test_as_must_name_a_character(self):
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, lines=[{"speaker": None, "source": "x", "as": "Nobody"}]))

    def test_the_entrys_direction_beats_the_as_characters_direction(self):
        data = dict(CAST_DATA, characters={"Granny": {"voice": "Gacrux", "style": "warm granny", "direction": "kind"}},
                    lines=[{"speaker": None, "source": "x", "as": "Granny", "direction": "loud"}])
        dump = [sentence(0, "x")]
        cast = checked(audio_cast.AudioCast(data), dump, "en")
        self.assertEqual(("Gacrux", "warm granny; loud"), (cast.delivery(dump[0]).voice, cast.delivery(dump[0]).prompt))

    def test_as_still_applies_in_a_language_other_than_the_says(self):
        data = dict(CAST_DATA, characters={"Granny": {"voice": "Gacrux", "style": "warm granny"}},
                    lines=[{"speaker": None, "source": "x", "as": "Granny", "say": "iks", "lang": "fa"}])
        dump = [sentence(0, "x")]
        cast = checked(audio_cast.AudioCast(data), dump, "en")
        delivery = cast.delivery(dump[0])
        self.assertEqual(("Gacrux", ""), (delivery.voice, delivery.say))

    def test_a_non_string_as_is_rejected(self):
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(dict(CAST_DATA, lines=[{"speaker": None, "source": "x", "as": 5, "direction": "d"}]))

    def test_two_entries_setting_as_for_one_piece_are_rejected(self):
        data = dict(CAST_DATA, characters={"Granny": {"voice": "Gacrux", "style": "s"}},
                    lines=[{"speaker": None, "source": "x", "as": "Granny"}, {"speaker": None, "source": "x", "as": "Granny"}])
        with self.assertRaises(audio_cast.CastError):
            checked(audio_cast.AudioCast(data), [sentence(0, "x")], "en")

    def test_as_on_a_spoken_piece_is_rejected(self):
        data = dict(CAST_DATA, characters={"Granny": {"voice": "Gacrux", "style": "s"}},
                    lines=[{"speaker": "Granny", "source": "x", "as": "Granny"}])
        with self.assertRaises(audio_cast.CastError):
            audio_cast.AudioCast(data)


class AccentTests(unittest.TestCase):
    """Slice 246 A8: the accent is a per-language line added when the delivery is built, not part of any cast's style."""

    def test_every_casts_farsi_delivery_is_byte_identical_to_the_one_recorded_before_the_accent_moved(self):
        pinned = json.loads(FARSI_STYLES.read_text(encoding="utf8"))  # the style of every voice entry as the casts held it before A8
        mismatches = []  # every pinned book is checked; one stale entry must not hide the others
        with unittest.mock.patch.dict(audio_cast.ACCENTS, REAL_ACCENTS):
            for book, entry in sorted(pinned.items()):  # a book made after A8 has no "before" to compare with, so it needs no entry
                cast = audio_cast.load(str(REPO / "content" / "dino" / book / "audio-cast.json"))
                cast.language = "fa"
                actual_narrator = cast.styled(cast.narrator["style"])
                if entry.get("narrator") != actual_narrator:
                    mismatches.append(f"{book}: narrator pinned={entry.get('narrator')!r} actual={actual_narrator!r}")
                actual_characters = {n: cast.styled(e["style"]) for n, e in cast.characters.items()}
                pinned_characters = entry.get("characters")
                if pinned_characters != actual_characters:
                    for name in sorted(set(actual_characters) | set(pinned_characters or {})):
                        pinned_style = (pinned_characters or {}).get(name)
                        if pinned_style != actual_characters.get(name):
                            mismatches.append(f"{book}: character {name} pinned={pinned_style!r} actual={actual_characters.get(name)!r}")
                    if pinned_characters is None:
                        mismatches.append(f"{book}: characters missing from the pinned entry")
        self.assertEqual([], mismatches, "books whose Farsi delivery differs from the pinned one")

    def test_no_cast_style_carries_an_accent_any_more(self):
        for path in (REPO / "content" / "dino").glob("*/audio-cast.json"):
            self.assertNotIn("accent", path.read_text(encoding="utf8"), path.parent.name)

    def test_other_languages_get_no_accent_and_farsi_the_tehrani_one(self):
        dump = [sentence(0, "x")]
        with unittest.mock.patch.dict(audio_cast.ACCENTS, REAL_ACCENTS):
            fa = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[])), dump, "fa").delivery(dump[0])
            en = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[])), dump, "en").delivery(dump[0])
        self.assertEqual("warm storyteller, standard Tehrani accent", fa.prompt)
        self.assertEqual("warm storyteller", en.prompt)


class ManifestTests(Base):
    def test_round_trip_prunes_indexes_past_the_end(self):
        folder = os.path.join(self.tmp, "m")
        manifest = Manifest(folder, "book", "fa")
        delivery = audio_cast.Delivery("Hali", "s", "")
        manifest.set(sentence(0, "a"), delivery, "v", "a.wav")
        manifest.set(sentence(5, "b"), delivery, "v", "b.wav")
        manifest.save({0})
        data = json.loads(pathlib.Path(folder, "manifest.json").read_text(encoding="utf8"))
        self.assertEqual((3, "book", "fa", [0]), (data["version"], data["book"], data["language"], [e["index"] for e in data["entries"]]))
        self.assertEqual(text_hash("a"), data["entries"][0]["hash"])
        self.assertEqual({0}, set(Manifest(folder, "book", "fa").entries))

    def test_a_spoken_section_that_is_not_an_object_of_objects_takes_the_unreadable_manifest_path(self):
        for bad in ('null', '[]', '{"title": "x"}'):
            folder = os.path.join(self.tmp, "m")
            os.makedirs(folder, exist_ok=True)
            path = os.path.join(folder, "manifest.json")
            pathlib.Path(path).write_text('{"version": 3, "book": "b", "language": "fa", "entries": [], "spoken": %s}' % bad, encoding="utf8")
            manifest = Manifest(folder, "book", "fa")
            self.assertEqual({}, manifest.spoken)
            self.assertTrue(os.path.isfile(path + ".bak"))
            os.remove(path + ".bak")

    def test_the_spoken_section_holds_three_clips_stays_a_version_three_manifest_and_leaves_the_entries_alone(self):
        folder = os.path.join(self.tmp, "m")
        manifest = Manifest(folder, "book", "fa")
        delivery = audio_cast.Delivery("Hali", "s", "")
        manifest.set(sentence(0, "a"), delivery, "v", "a.wav")
        for kind, text in [("title", "T"), ("ending", "And that was the story of T."), ("nowStory", "Now, the story of T.")]:
            manifest.set_spoken(kind, text, delivery, "v", f"{kind}.wav")
        manifest.save({0})
        data = json.loads(pathlib.Path(folder, "manifest.json").read_text(encoding="utf8"))
        self.assertEqual(3, data["version"])  # shipped apps accept only version 3 and ignore the extra key
        self.assertEqual(["title", "ending", "nowStory"], list(data["spoken"]))
        self.assertEqual(text_hash("T"), data["spoken"]["title"]["hash"])
        self.assertEqual([0], [e["index"] for e in data["entries"]])  # check-audio reads entries only: the section never shifts a position
        reloaded = Manifest(folder, "book", "fa")
        self.assertEqual({"title", "ending", "nowStory"}, set(reloaded.spoken))
        self.assertEqual({0}, set(reloaded.entries))

    def test_a_manifest_without_the_spoken_section_stays_version_three_and_an_unknown_line_is_refused(self):
        folder = os.path.join(self.tmp, "m")
        manifest = Manifest(folder, "book", "fa")
        manifest.set(sentence(0, "a"), audio_cast.Delivery("Hali", "s", ""), "v", "a.wav")
        manifest.save({0})
        data = json.loads(pathlib.Path(folder, "manifest.json").read_text(encoding="utf8"))
        self.assertEqual(3, data["version"])
        self.assertNotIn("spoken", data)
        with self.assertRaises(ValueError):
            manifest.set_spoken("intro", "x", audio_cast.Delivery("Hali", "s", ""), "v", "x.wav")

    def test_a_dry_run_never_renames_an_unreadable_manifest(self):
        folder = os.path.join(self.tmp, "m")
        os.makedirs(folder)
        pathlib.Path(folder, "manifest.json").write_text('{"version": 2, "entries": []}', encoding="utf8")
        with contextlib.redirect_stderr(io.StringIO()):
            manifest = Manifest(folder, "book", "fa", readonly=True)
        self.assertEqual({}, manifest.entries)
        self.assertEqual(["manifest.json"], os.listdir(folder))

    def test_an_entry_whose_clip_file_is_gone_is_dropped(self):
        texts = GeneratorTests.TEXTS
        self.make().run(texts)
        clips = [n for n in os.listdir(os.path.join(self.tmp, "book", "fa")) if n.endswith(".wav")]
        os.remove(os.path.join(self.tmp, "book", "fa", clips[0]))
        self.make(FakeTransport([http_error(401)])).run(texts)  # ends at the first request; the surviving entries are those with a file
        data = json.loads(pathlib.Path(self.tmp, "book", "fa", "manifest.json").read_text(encoding="utf8"))
        self.assertEqual(2, len(data["entries"]))

    def stale_manifest(self, readonly=False):
        """Entry 0 (text "a") and entry 1 (text "b"), each with a clip file on disk; returns the manifest and the folder."""
        folder = os.path.join(self.tmp, "m")
        os.makedirs(folder)
        manifest = Manifest(folder, "book", "fa")
        delivery = audio_cast.Delivery("Hali", "s", "")
        for index, name in enumerate(["a", "b"]):
            manifest.set(sentence(index, name), delivery, "v", f"{name}.wav")
            pathlib.Path(folder, f"{name}.wav").write_bytes(b"x")
        manifest.save({0, 1})
        return Manifest(folder, "book", "fa", readonly=readonly), folder, delivery

    def test_drop_stale_deletes_the_dropped_entrys_clip_file(self):
        manifest, folder, delivery = self.stale_manifest()
        self.assertEqual(1, manifest.drop_stale({0: (delivery, "v", "a")}))
        self.assertEqual(["a.wav", "manifest.json"], sorted(os.listdir(folder)))

    def test_drop_stale_keeps_a_clip_file_a_current_sentence_still_wants(self):
        manifest, folder, delivery = self.stale_manifest()
        self.assertEqual(1, manifest.drop_stale({0: (delivery, "v", "a"), 1: (delivery, "v", "zzz"), 2: (delivery, "v", "b")}))  # entry 1 is stale, but index 2 now wants its file
        self.assertTrue(os.path.isfile(os.path.join(folder, "b.wav")))

    def test_drop_stale_keeps_a_clip_file_a_surviving_entry_names(self):
        manifest, folder, delivery = self.stale_manifest()
        manifest.entries[1]["clip"] = "a.wav"  # two entries share one file
        self.assertEqual(1, manifest.drop_stale({0: (delivery, "v", "a")}))
        self.assertTrue(os.path.isfile(os.path.join(folder, "a.wav")))

    def test_a_readonly_manifest_never_deletes_a_clip_file(self):
        manifest, folder, delivery = self.stale_manifest(readonly=True)
        manifest.drop_stale({0: (delivery, "v", "a")})
        self.assertTrue(os.path.isfile(os.path.join(folder, "b.wav")))

    def spoken_manifest(self):
        manifest, folder, delivery = self.stale_manifest()
        manifest.set_spoken("title", "T", delivery, "v", "t.wav")
        manifest.set_spoken("ending", "E", delivery, "v", "e.wav")
        for name in ("t", "e"):
            pathlib.Path(folder, f"{name}.wav").write_bytes(b"x")
        return manifest, folder, delivery

    def test_drop_stale_forgets_a_spoken_line_whose_text_changed_or_that_left_the_dump_and_deletes_its_clip(self):
        manifest, folder, delivery = self.spoken_manifest()
        current = {0: (delivery, "v", "a"), 1: (delivery, "v", "b")}
        self.assertEqual(2, manifest.drop_stale(current, {"title": (delivery, "v", "t2")}))  # the title was retitled, the ending is gone
        self.assertEqual({}, manifest.spoken)
        self.assertEqual(["a.wav", "b.wav"], sorted(n for n in os.listdir(folder) if n.endswith(".wav")))

    def test_drop_stale_keeps_a_spoken_line_that_still_matches(self):
        manifest, folder, delivery = self.spoken_manifest()
        current = {0: (delivery, "v", "a"), 1: (delivery, "v", "b")}
        self.assertEqual(0, manifest.drop_stale(current, {"title": (delivery, "v", "t"), "ending": (delivery, "v", "e")}))
        self.assertEqual({"title", "ending"}, set(manifest.spoken))
        self.assertTrue(os.path.isfile(os.path.join(folder, "t.wav")))

    def test_set_spoken_deletes_the_clip_it_replaces_unless_another_entry_names_it(self):
        manifest, folder, delivery = self.spoken_manifest()
        manifest.entries[0]["clip"] = "e.wav"  # an entry shares the ending's file
        manifest.set_spoken("title", "T2", delivery, "v", "t2.wav")
        manifest.set_spoken("ending", "E2", delivery, "v", "e2.wav")
        self.assertFalse(os.path.isfile(os.path.join(folder, "t.wav")))
        self.assertTrue(os.path.isfile(os.path.join(folder, "e.wav")))

    def test_a_dump_with_no_spoken_list_leaves_the_spoken_entries_and_clips_alone(self):
        manifest, folder, delivery = self.spoken_manifest()
        current = {0: (delivery, "v", "a"), 1: (delivery, "v", "b")}
        self.assertEqual(0, manifest.drop_stale(current, None))
        self.assertEqual({"title", "ending"}, set(manifest.spoken))
        self.assertTrue(os.path.isfile(os.path.join(folder, "t.wav")) and os.path.isfile(os.path.join(folder, "e.wav")))

    def test_set_spoken_keeps_a_replaced_clip_a_sentence_of_this_run_still_wants(self):
        manifest, folder, delivery = self.spoken_manifest()
        manifest.drop_stale({0: (delivery, "v", "a"), 1: (delivery, "v", "b"), 2: (delivery, "v", "t")}, None)  # sentence 2 has the title's old text and delivery
        manifest.set_spoken("title", "T2", delivery, "v", "t2.wav")
        self.assertTrue(os.path.isfile(os.path.join(folder, "t.wav")))

    def test_an_unknown_dump_line_is_refused_before_anything_is_rendered(self):
        with self.assertRaises(ValueError):
            generate.spoken_lines([{"kind": "intro", "text": "x"}])

    def test_delete_clip_skips_a_path_outside_the_clip_folder(self):
        manifest, folder, delivery = self.stale_manifest()
        outside = pathlib.Path(self.tmp, "outside.m4a")
        outside.write_bytes(b"x")
        manifest.delete_clip("../outside.m4a")
        manifest.delete_clip(str(outside))
        self.assertTrue(outside.is_file())

    def book_with_clips(self, folder):
        """A saved two-clip manifest in `folder`; returns what the folder holds."""
        manifest = Manifest(folder, "book", "fa")
        delivery = audio_cast.Delivery("Hali", "s", "")
        os.makedirs(folder)
        for index, clip in enumerate(("a.wav", "b.wav")):
            pathlib.Path(folder, clip).write_bytes(b"clip")
            manifest.set(sentence(index, clip), delivery, "v", clip)
        manifest.save({0, 1})
        return self.files_in(folder)

    def files_in(self, folder):
        return {p.name: p.read_bytes() for p in pathlib.Path(folder).iterdir()}

    def shared_book(self):
        """The book moved below a shared-books folder, opened through a folder symlink as a linked worktree does (by its real path where no symlink can be made)."""
        before = self.book_with_clips(os.path.join(self.tmp, "own", "fa"))
        version = os.path.join(self.tmp, clip_manifest.SHARED_FOLDER, "version")
        os.makedirs(os.path.dirname(version))
        os.rename(os.path.join(self.tmp, "own"), version)
        link = os.path.join(self.tmp, "content")
        try:
            os.symlink(version, link, target_is_directory=True)
        except OSError:
            link = version
        return os.path.join(link, "fa"), before

    def test_drop_stale_refuses_the_shared_books_and_keeps_every_clip(self):
        folder, before = self.shared_book()
        manifest = Manifest(folder, "book", "fa")
        with self.assertRaisesRegex(RuntimeError, "content.mjs pull --own"):
            manifest.drop_stale({})
        self.assertEqual(before, self.files_in(folder))
        self.assertEqual({0, 1}, set(manifest.entries))

    def test_delete_and_save_refuse_the_shared_books(self):
        folder, before = self.shared_book()
        manifest = Manifest(folder, "book", "fa")
        for refused in (lambda: manifest.delete_clip("a.wav"), lambda: manifest.delete_unwanted(["a.wav"], {}), lambda: manifest.save(set())):
            with self.assertRaisesRegex(RuntimeError, "shared read-only copy"):
                refused()
        self.assertEqual(before, self.files_in(folder))

    def test_a_dry_run_may_read_the_shared_books(self):
        folder, before = self.shared_book()
        self.assertEqual(2, Manifest(folder, "book", "fa", readonly=True).drop_stale({}))
        self.assertEqual(before, self.files_in(folder))

    def test_a_real_folder_still_deletes_and_saves(self):
        folder = os.path.join(self.tmp, "m")
        self.book_with_clips(folder)
        manifest = Manifest(folder, "book", "fa")
        manifest.delete_clip("a.wav")
        self.assertEqual(2, manifest.drop_stale({}))
        manifest.save(set())
        self.assertEqual(["manifest.json"], list(self.files_in(folder)))
        self.assertEqual({}, Manifest(folder, "book", "fa").entries)

    def test_old_version_is_kept_as_bak_and_starts_empty(self):
        folder = os.path.join(self.tmp, "m")
        os.makedirs(folder)
        pathlib.Path(folder, "manifest.json").write_text('{"version": 2, "entries": []}', encoding="utf8")
        with contextlib.redirect_stderr(io.StringIO()):
            manifest = Manifest(folder, "book", "fa")
        self.assertEqual({}, manifest.entries)
        self.assertTrue(os.path.isfile(os.path.join(folder, "manifest.json.bak")))

    def test_text_hash_is_nfc_normalised(self):
        self.assertEqual(text_hash("é"), text_hash("é"))


class GeneratorTests(Base):
    TEXTS = [sentence(0, "یک"), sentence(1, "دو", "Pip"), sentence(2, "سه")]

    def test_renders_each_sentence_once_then_the_cache_serves_the_rerun(self):
        summary = self.make().run(self.TEXTS)
        self.assertEqual((3, 0, ""), (summary.rendered, summary.cached, summary.stopped))
        again = self.make().run(self.TEXTS)
        self.assertEqual((0, 3, 0), (again.rendered, again.cached, len(self.transport.requests)))

    SPOKEN = [{"kind": "title", "text": "T"}, {"kind": "ending", "text": "And that was the story of T."}, {"kind": "nowStory", "text": "Now, the story of T."}]

    def test_the_three_spoken_lines_render_in_the_narrator_voice_into_the_spoken_section_not_the_entries(self):
        """Slice 485 items 2 and 2b: the dump's spoken lines go through the same render path and land in `spoken`, so check-audio's entries stay one per sentence."""
        lines = self.TEXTS + generate.spoken_lines(self.SPOKEN)
        generator = self.make()
        summary = generator.run(lines)
        self.assertEqual((6, 0), (summary.rendered, summary.cached))
        self.assertEqual([0, 1, 2], sorted(generator.manifest.entries))
        self.assertEqual(["title", "ending", "nowStory"], list(generator.manifest.spoken))
        title = generator.manifest.spoken["title"]
        self.assertEqual((text_hash("T"), "Hali"), (title["hash"], title["voice"]))  # the cast's narrator voice
        self.assertEqual(text_hash("And that was the story of T."), generator.manifest.spoken["ending"]["hash"])
        data = json.loads(pathlib.Path(generator.folder, "manifest.json").read_text(encoding="utf8"))
        self.assertEqual((3, [0, 1, 2], ["title", "ending", "nowStory"]), (data["version"], [e["index"] for e in data["entries"]], list(data["spoken"])))
        again = self.make().run(lines)
        self.assertEqual((0, 6), (again.rendered, again.cached))

    def test_a_dump_without_spoken_lines_renders_as_before_and_load_sentences_appends_them_after_the_sentences(self):
        self.assertEqual([], generate.spoken_lines([]))
        path = os.path.join(self.tmp, "s.json")
        pathlib.Path(path).write_text(json.dumps({"book": "b", "language": "fa", "sentences": self.TEXTS, "spoken": self.SPOKEN}, ensure_ascii=False), encoding="utf8")
        book, language, loaded = generate.load_sentences(path)
        self.assertEqual(("b", "fa", [0, 1, 2, -1, -2, -3]), (book, language, [s["index"] for s in loaded]))
        self.assertTrue(all(s["narrator"] for s in loaded[3:]))
        pathlib.Path(path).write_text(json.dumps({"book": "b", "language": "fa", "sentences": self.TEXTS}), encoding="utf8")
        self.assertEqual(3, len(generate.load_sentences(path)[2]))

    def test_an_edited_sentence_renders_alone(self):
        self.make().run(self.TEXTS)
        edited = [self.TEXTS[0], sentence(1, "دو، ویرایش‌شده", "Pip"), self.TEXTS[2]]
        summary = self.make().run(edited)
        self.assertEqual((1, 2, 1), (summary.rendered, summary.cached, len(self.transport.requests)))

    def test_a_changed_direction_renders_only_that_line(self):
        self.make().run(self.TEXTS)
        changed = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[{"direction": "whispering", "speaker": "Pip", "source": "دو"}])), self.TEXTS)
        summary = self.make(cast=changed).run(self.TEXTS)
        self.assertEqual((1, 2), (summary.rendered, summary.cached))
        self.assertIn("whispering", json.loads(self.transport.requests[0].body)["input"][0]["content"][0]["annotations"][0]["style"])

    @staticmethod
    def say_cast(says):
        """A cast whose narrator lines 0 and 2 carry the given `say` (index -> text)."""
        entries = [{"say": say, "lang": "fa", "speaker": None, "source": GeneratorTests.TEXTS[i]["source"]} for i, say in says.items()]
        return checked(audio_cast.AudioCast(dict(CAST_DATA, lines=entries)), GeneratorTests.TEXTS)

    def sent_texts(self):
        return [json.loads(r.body)["input"][0]["content"][0]["text"] for r in self.transport.requests]

    def test_say_replaces_the_request_text_and_the_manifest_keeps_the_book_text(self):
        generator = self.make(cast=self.say_cast({2: "سِه"}))
        generator.run(self.TEXTS)
        self.assertEqual(["یک", "دو", "سِه"], self.sent_texts())
        entry = generator.manifest.entries[2]
        self.assertEqual(("سه", text_hash("سه"), "سِه"), (entry["text"], entry["hash"], entry["say"]))
        self.assertNotIn("say", generator.manifest.entries[0])

    def test_a_changed_say_renders_only_that_line(self):
        self.make(cast=self.say_cast({2: "سِه"})).run(self.TEXTS)
        summary = self.make(cast=self.say_cast({2: "سیه"})).run(self.TEXTS)
        self.assertEqual((1, 2, ["سیه"]), (summary.rendered, summary.cached, self.sent_texts()))

    def test_adding_a_say_re_renders_that_line_and_removing_it_renders_it_again_because_the_dropped_clip_was_deleted(self):
        self.make().run(self.TEXTS)
        self.assertEqual(1, self.make(cast=self.say_cast({0: "یِک"})).run(self.TEXTS).rendered)
        back = self.make().run(self.TEXTS)  # Slice 546: the plain clip left with the dropped entry, so the line is rendered again
        self.assertEqual((1, 2), (back.rendered, back.cached))

    def test_lines_with_the_same_say_voice_and_style_share_one_clip(self):
        twice = [sentence(0, "الف"), sentence(1, "ب")]
        cast = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[
            {"say": "همان", "lang": "fa", "speaker": None, "source": "الف"}, {"say": "همان", "lang": "fa", "speaker": None, "source": "ب"}])), twice)
        generator = self.make(cast=cast)
        summary = generator.run(twice)
        self.assertEqual((1, 1, 1), (summary.rendered, summary.cached, len(self.transport.requests)))
        self.assertEqual(generator.manifest.entries[0]["clip"], generator.manifest.entries[1]["clip"])

    def test_a_say_whose_line_moved_fails_before_any_request(self):
        cast = self.say_cast({2: "سِه"})
        for moved in (sentence(2, "other"), sentence(2, "سه", "Pip")):
            with self.assertRaises(audio_cast.CastError):
                cast.check([moved], "fa")
        cast.check([sentence(7, "سه")], "fa")  # a different position is fine

    def test_variants_write_one_file_each_and_leave_the_manifest_alone(self):
        generator = self.make(cast=self.say_cast({2: "سِه"}))
        generator.run(self.TEXTS)
        manifest_path = pathlib.Path(generator.folder, "manifest.json")
        before = manifest_path.read_bytes()
        args = unittest.mock.Mock(variants=2, say=["سه‌ی", "سُه"])
        with contextlib.redirect_stdout(io.StringIO()):
            code = generate.run_variants(args, generator, self.TEXTS)
        folder = pathlib.Path(self.tmp, "book", "fa", "variants", "2")
        self.assertEqual((0, ["1.wav", "2.wav"]), (code, sorted(p.name for p in folder.iterdir())))
        self.assertEqual(["یک", "دو", "سِه", "سه‌ی", "سُه"], self.sent_texts())  # the line's own say is not sent for a candidate
        self.assertEqual(before, manifest_path.read_bytes())
        self.assertEqual(["سِه"], [e["say"] for e in generator.manifest.entries.values() if "say" in e])

    def test_variants_count_against_the_request_budget(self):
        generator = self.make(max_requests=1)
        args = unittest.mock.Mock(variants=0, say=["a", "b", "c"])
        with contextlib.redirect_stdout(io.StringIO()):
            generate.run_variants(args, generator, self.TEXTS)
        self.assertEqual(1, len(self.transport.requests))
        self.assertEqual(["1.wav"], sorted(p.name for p in pathlib.Path(self.tmp, "book", "fa", "variants", "0").iterdir()))

    def test_max_requests_ends_cleanly_and_the_next_run_resumes(self):
        first = self.make(max_requests=2).run(self.TEXTS)
        self.assertEqual((2, "--max-requests budget reached (2)"), (first.rendered, first.stopped))
        rest = self.make().run(self.TEXTS)
        self.assertEqual((1, 2), (rest.rendered, rest.cached))

    def test_the_day_limit_stops_and_survives_a_new_run(self):
        first = self.make(rpd=2).run(self.TEXTS)
        self.assertEqual(2, first.rendered)
        self.assertIn(pacing.REASON_DAY_LIMIT, first.stopped)
        blocked = self.make(rpd=2).run(self.TEXTS)
        self.assertEqual((0, 2, 0), (blocked.rendered, blocked.cached, len(self.transport.requests)))
        self.assertIn(pacing.REASON_DAY_LIMIT, blocked.stopped)
        self.clock.now += pacing.SECONDS_PER_DAY + 1
        self.assertEqual(1, self.make(rpd=2).run(self.TEXTS).rendered)

    def test_no_balance_or_forbidden_ends_the_run_with_one_call(self):
        for code in (402, 403, 401):
            generator = self.make(FakeTransport([http_error(code)]))
            summary = generator.run(self.TEXTS)
            self.assertEqual((0, 1), (summary.rendered, len(self.transport.requests)), code)
            self.assertIn(f"HTTP {code}", summary.stopped)

    def test_first_429_waits_the_retry_after_once_then_continues(self):
        transport = FakeTransport([http_error(429, "30"), gemini_body()])
        summary = self.make(transport).run(self.TEXTS)
        self.assertEqual((3, ""), (summary.rendered, summary.stopped))
        self.assertEqual([30.0], self.clock.slept)

    def test_second_429_ends_the_run(self):
        transport = FakeTransport([gemini_body(), http_error(429, "5"), http_error(429, "5")])
        summary = self.make(transport).run(self.TEXTS)
        self.assertEqual(1, summary.rendered)
        self.assertIn("429", summary.stopped)
        self.assertEqual([5.0], self.clock.slept)

    def test_a_per_day_429_ends_the_run_at_once_with_no_wait_and_no_retry(self):
        summary = self.make(FakeTransport([http_error(429, "30", daily=True)])).run(self.TEXTS)
        self.assertEqual(([], 0, 1), (self.clock.slept, summary.rendered, len(self.transport.requests)))
        self.assertEqual(generate.EXIT_RATE_LIMITED, summary.exit_code)

    def test_the_http_error_reads_a_per_day_quota_from_the_body(self):
        body = b'{"error": {"details": [{"violations": [{"quotaId": "GenerateRequestsPerDayPerProjectPerModel-FreeTier"}]}]}}'
        with urllib.error.HTTPError("u", 429, "Too Many", {}, io.BytesIO(body)) as day_error:
            per_day = adapter_base.http_error(day_error)
        with urllib.error.HTTPError("u", 429, "Too Many", {}, io.BytesIO(b'{"quotaId": "RequestsPerMinute"}')) as minute_error:
            per_minute = adapter_base.http_error(minute_error)
        self.assertEqual((True, False), (per_day.daily_limit, per_minute.daily_limit))

    def test_a_429_with_a_huge_wait_ends_without_waiting(self):
        summary = self.make(FakeTransport([http_error(429, "7200")])).run(self.TEXTS)
        self.assertEqual(([], 0), (self.clock.slept, summary.rendered))
        self.assertIn("429", summary.stopped)

    def test_three_errors_in_a_row_end_the_run_but_one_is_survived(self):
        boom = RuntimeError("boom")
        self.assertEqual(2, self.make(FakeTransport([boom, gemini_body()])).run(self.TEXTS).rendered)
        fresh = [sentence(i + 10, f"تازه {i}") for i in range(4)]
        summary = self.make(FakeTransport([boom])).run(fresh)
        self.assertEqual((0, 3), (summary.rendered, len(self.transport.requests)))
        self.assertIn("3 errors in a row", summary.stopped)

    def test_requests_per_minute_spaces_the_calls(self):
        self.make(rpm=3).run(self.TEXTS)
        self.assertEqual([20.0, 20.0], [round(s, 3) for s in self.clock.slept])

    def test_free_preset_values(self):
        args = generate.parse_args(["--sentences", "x", "--free"])
        self.assertEqual((3, 10), generate.limits(args))
        self.assertEqual((7, 0), generate.limits(generate.parse_args(["--sentences", "x", "--rpm", "7"])))

    def test_manifest_lists_every_sentence_with_its_voice_and_clip(self):
        self.make().run(self.TEXTS)
        data = json.loads(pathlib.Path(self.tmp, "book", "fa", "manifest.json").read_text(encoding="utf8"))
        self.assertEqual([0, 1, 2], [e["index"] for e in data["entries"]])
        self.assertEqual(["Hali", "Cleo", "Hali"], [e["voice"] for e in data["entries"]])
        self.assertTrue(all(os.path.isfile(os.path.join(self.tmp, "book", "fa", e["clip"])) for e in data["entries"]))


@unittest.skipUnless(encode.find_ffmpeg(), "ffmpeg is not installed")
class EncodeTests(Base):
    def duration(self, path):
        probe = subprocess.run([encode.find_ffmpeg(), "-hide_banner", "-i", path], capture_output=True, text=True, check=False).stderr
        stamp = probe.split("Duration: ")[1].split(",")[0]
        hours, minutes, seconds = stamp.split(":")
        return int(hours) * 3600 + int(minutes) * 60 + float(seconds)

    def test_m4a_is_aac_and_silence_is_trimmed(self):
        wav = os.path.join(self.tmp, "a.wav")
        pathlib.Path(wav).write_bytes(tone_wav(0.5, 0.3))
        out = os.path.join(self.tmp, "a.m4a")
        encode.to_m4a(encode.find_ffmpeg(), wav, out)
        self.assertEqual(b"ftyp", pathlib.Path(out).read_bytes()[4:8])
        self.assertLess(self.duration(out), 0.8)  # 1.1 s in, about 0.5 s of tone plus the two 0.05 s pads
        self.assertGreater(self.duration(out), 0.45)

    def test_a_silent_clip_is_an_error_and_the_sentence_is_requested_again(self):
        wav = os.path.join(self.tmp, "s.wav")
        pathlib.Path(wav).write_bytes(tone_wav(0.0, 0.5))
        with self.assertRaises(encode.SilentClipError):
            encode.to_m4a(encode.find_ffmpeg(), wav, os.path.join(self.tmp, "s.m4a"))
        self.assertEqual([], [n for n in os.listdir(self.tmp) if n.endswith(".m4a")])
        silent = FakeTransport([gemini_body(tone_wav(0.0, 0.5)), gemini_body()])
        generator = self.make(silent, fmt=generate.FORMAT_M4A, ffmpeg=encode.find_ffmpeg())
        summary = generator.run(self.TEXTS[:1])
        self.assertEqual((0, 1), (summary.rendered, len(summary.errors)))
        self.assertEqual(1, self.make(silent, fmt=generate.FORMAT_M4A, ffmpeg=encode.find_ffmpeg()).run(self.TEXTS[:1]).rendered)

    def test_a_short_sound_word_clip_passes_and_silent_clips_never_end_the_run(self):
        sound = dict(sentence(1, "اینک!", "Pip"), sound=True)
        speech = sentence(1, "اینک!", "Pip")
        ffmpeg = encode.find_ffmpeg()
        with unittest.mock.patch.object(encode, "duration_seconds", return_value=0.05):  # shorter than speech may be, longer than nothing
            self.assertEqual(1, self.make(FakeTransport(), fmt=generate.FORMAT_M4A, ffmpeg=ffmpeg).run([sound]).rendered)
            self.setUp()
            self.assertEqual(0, self.make(FakeTransport(), fmt=generate.FORMAT_M4A, ffmpeg=ffmpeg).run([speech]).rendered)
        self.setUp()
        quiet, loud = gemini_body(tone_wav(0.0, 0.5)), gemini_body()
        texts = [sentence(i, f"خط {i}") for i in range(6)]
        summary = self.make(FakeTransport([quiet, quiet, loud, quiet, quiet, loud]), fmt=generate.FORMAT_M4A, ffmpeg=ffmpeg).run(texts)
        self.assertEqual((2, 4, ""), (summary.rendered, len(summary.errors), summary.stopped))

    def test_silent_clips_end_the_run_after_three_in_a_row_or_five_in_all(self):
        ffmpeg = encode.find_ffmpeg()
        quiet, loud = gemini_body(tone_wav(0.0, 0.5)), gemini_body()
        texts = [sentence(i, f"خط {i}") for i in range(8)]
        summary = self.make(FakeTransport([quiet] * 8), fmt=generate.FORMAT_M4A, ffmpeg=ffmpeg).run(texts)
        self.assertEqual((0, 3, generate.EXIT_ERRORS), (summary.rendered, len(summary.errors), summary.exit_code))
        self.assertIn("silent clips in a row", summary.stopped)
        self.setUp()
        summary = self.make(FakeTransport([quiet, quiet, loud, quiet, quiet, loud, quiet, loud]), fmt=generate.FORMAT_M4A, ffmpeg=ffmpeg).run(texts)
        self.assertEqual((2, 5, generate.EXIT_ERRORS), (summary.rendered, len(summary.errors), summary.exit_code))
        self.assertIn("in this run", summary.stopped)

    def test_a_locked_silent_wav_does_not_crash_the_run(self):
        quiet = gemini_body(tone_wav(0.0, 0.5))
        real_remove = os.remove

        def locked_remove(path):
            if path.endswith(".wav"):
                raise PermissionError("locked")
            real_remove(path)

        with unittest.mock.patch.object(os, "remove", side_effect=locked_remove):
            summary = self.make(FakeTransport([quiet]), fmt=generate.FORMAT_M4A, ffmpeg=encode.find_ffmpeg()).run(self.TEXTS[:1])
        self.assertEqual((0, 1), (summary.rendered, len(summary.errors)))

    def test_generator_encodes_and_removes_the_wav(self):
        summary = self.make(fmt=generate.FORMAT_M4A, ffmpeg=encode.find_ffmpeg()).run(self.TEXTS[:1])
        self.assertEqual(1, summary.rendered)
        self.assertEqual([".json", ".m4a"], sorted(os.path.splitext(n)[1] for n in os.listdir(os.path.join(self.tmp, "book", "fa"))))

    TEXTS = GeneratorTests.TEXTS


class MainTests(Base):
    def files(self):
        sentences = os.path.join(self.tmp, "s.json")
        cast = os.path.join(self.tmp, "cast.json")
        pathlib.Path(sentences).write_text(json.dumps({"book": "b", "language": "fa", "sentences": GeneratorTests.TEXTS}, ensure_ascii=False), encoding="utf8")
        pathlib.Path(cast).write_text(json.dumps(dict(CAST_DATA, lines=[])), encoding="utf8")
        return sentences, cast

    def test_dry_run_counts_pending_sentences_and_sends_nothing(self):
        sentences, cast = self.files()
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--dry-run", "--free"])
        self.assertEqual(0, code)
        self.assertIn("3 sentences, 3 need a request", out.getvalue())
        self.assertIn("3/min, 10/day", out.getvalue())

    def test_clips_go_to_the_books_lfs_folder_unless_out_names_a_scratch_root(self):
        """Slice 265: no --out means content/dino/<book>/audio/<language>; --out keeps the old <out>/<book>/<language> layout."""
        expected = os.path.join(generate.REPO_ROOT, "content", "dino", "b", "audio", "fa")
        self.assertEqual(expected, generate.clips_folder(None, "b", "fa"))
        self.assertEqual(os.path.join(self.tmp, "b", "fa"), generate.clips_folder(self.tmp, "b", "fa"))

    def test_an_lfs_pointer_manifest_stops_the_run_before_any_request(self):
        """Slice 265 review: a pointer manifest.json would load as empty and re-request every sentence from the paid API."""
        sentences, cast = self.files()
        folder = generate.clips_folder(self.tmp, "b", "fa")
        os.makedirs(folder, exist_ok=True)
        pathlib.Path(folder, "manifest.json").write_bytes(b"version https://git-lfs.github.com/spec/v1\noid sha256:00\nsize 1\n")
        err = io.StringIO()
        with contextlib.redirect_stderr(err):
            code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--dry-run"])
        self.assertEqual(generate.EXIT_ERRORS, code)
        self.assertIn("node tools/dino/content/content.mjs pull --dir content/dino --include", err.getvalue())
        self.assertNotIn("git lfs", err.getvalue())

    def test_a_bad_spoken_line_ends_with_the_error_code_and_a_message_not_a_traceback(self):
        sentences, cast = self.files()
        for bad in ({"kind": "intro", "text": "x"}, {"text": "x"}, {"kind": "title"}):
            pathlib.Path(sentences).write_text(json.dumps({"book": "b", "language": "fa", "sentences": GeneratorTests.TEXTS, "spoken": [bad]}), encoding="utf8")
            err = io.StringIO()
            with contextlib.redirect_stderr(err):
                code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--dry-run"])
            self.assertEqual(generate.EXIT_ERRORS, code)
            self.assertIn("spoken line", err.getvalue())

    def test_a_speaker_without_a_voice_fails_before_any_request(self):
        sentences, cast = self.files()
        pathlib.Path(sentences).write_text(json.dumps({"book": "b", "language": "fa", "sentences": [sentence(0, "x", "Troll")]}), encoding="utf8")
        with self.assertRaises(audio_cast.CastError):
            generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--dry-run"])

    def test_missing_ffmpeg_is_a_clear_exit_not_a_crash(self):
        sentences, cast = self.files()
        with unittest.mock.patch.dict(os.environ, {encode.FFMPEG_ENV: "", "PATH": ""}):
            err = io.StringIO()
            with contextlib.redirect_stderr(err):
                code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp])
        self.assertEqual(generate.EXIT_NO_FFMPEG, code)
        self.assertIn("--format wav", err.getvalue())

    def test_dry_run_needs_no_ffmpeg(self):
        sentences, cast = self.files()
        with unittest.mock.patch.dict(os.environ, {encode.FFMPEG_ENV: "", "PATH": ""}), contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(0, generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--dry-run"]))

    def test_a_second_run_on_the_same_folder_is_refused(self):
        sentences, cast = self.files()
        with pacing.RunLock(self.tmp), contextlib.redirect_stderr(io.StringIO()):
            code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav"])
        self.assertEqual(generate.EXIT_LOCKED, code)
        with pacing.RunLock(self.tmp):  # released when the first run ended
            pass

    def test_a_say_guard_mismatch_fails_before_any_request_and_variants_need_both_options(self):
        sentences, cast = self.files()
        bad = dict(CAST_DATA, lines=[{"say": "سِه", "lang": "fa", "speaker": None, "source": "not the source"}])
        pathlib.Path(cast).write_text(json.dumps(bad, ensure_ascii=False), encoding="utf8")
        with unittest.mock.patch.object(generate, "Gemini", side_effect=AssertionError("no request may be prepared")):
            with self.assertRaises(audio_cast.CastError):
                generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav"])
        for lone in (["--variants", "1"], ["--say", "x"]):
            with self.assertRaises(SystemExit), contextlib.redirect_stderr(io.StringIO()):
                generate.parse_args(["--sentences", sentences] + lone)
        self.assertEqual(["x"], generate.parse_args(["--sentences", sentences, "--variants", "1", "--say", "x"]).say)

    def test_an_empty_or_blank_say_option_is_rejected_before_any_request(self):
        sentences, _ = self.files()
        for blank in ("", "   "):
            with self.assertRaises(SystemExit), contextlib.redirect_stderr(io.StringIO()):
                generate.parse_args(["--sentences", sentences, "--variants", "1", "--say", "ok", "--say", blank])

    def test_a_say_is_nfc_normalised_in_the_option_and_the_cast(self):
        decomposed, composed = "é", "é"
        sentences, _ = self.files()
        args = generate.parse_args(["--sentences", sentences, "--variants", "1", "--say", decomposed])
        self.assertEqual([composed], args.say)
        entry = {"say": decomposed, "lang": "fa", "speaker": None, "source": "x"}
        cast = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[entry])), [sentence(2, "x")])
        self.assertEqual(composed, cast.say_for({"index": 2}))

    def test_a_run_has_a_default_request_cap(self):
        sentences, _ = self.files()
        self.assertEqual(pacing.DEFAULT_MAX_REQUESTS, generate.parse_args(["--sentences", sentences]).max_requests)
        self.assertEqual(0, generate.parse_args(["--sentences", sentences, "--max-requests", "0"]).max_requests)


class RobustnessTests(Base):
    TEXTS = GeneratorTests.TEXTS

    def test_a_stale_entry_for_edited_text_is_dropped_even_when_the_run_stops_before_it(self):
        self.make().run(self.TEXTS)
        edited = [sentence(0, "یک، ویرایش‌شده"), self.TEXTS[1], self.TEXTS[2]]
        self.make(FakeTransport([http_error(401)])).run(edited)  # ends at the first sentence, before reaching the rest
        data = json.loads(pathlib.Path(self.tmp, "book", "fa", "manifest.json").read_text(encoding="utf8"))
        self.assertEqual([1, 2], [e["index"] for e in data["entries"]])

    def test_stale_entries_are_saved_at_once_not_only_at_the_end(self):
        self.make().run(self.TEXTS)
        edited = [sentence(0, "یک، ویرایش‌شده"), self.TEXTS[1], self.TEXTS[2]]
        generator = self.make()
        with unittest.mock.patch.object(generator, "step", side_effect=KeyboardInterrupt), self.assertRaises(KeyboardInterrupt):
            generator.run(edited)  # killed before the first sentence is handled
        data = json.loads(pathlib.Path(self.tmp, "book", "fa", "manifest.json").read_text(encoding="utf8"))
        self.assertEqual([1, 2], [e["index"] for e in data["entries"]])

    def test_exit_codes_tell_the_causes_apart(self):
        missing = Gemini(environ={adapter_base.SECRETS_FILE_ENV: os.path.join(self.tmp, "none.env")}, transport=FakeTransport())
        generator = self.make()
        generator.adapter = missing
        summary = generator.run(self.TEXTS)
        self.assertEqual(generate.EXIT_NO_KEY, summary.exit_code)
        self.assertEqual(generate.EXIT_AUTH, self.make(FakeTransport([http_error(403)])).run(self.TEXTS).exit_code)
        self.assertEqual(generate.EXIT_RATE_LIMITED, self.make(FakeTransport([http_error(429, "7200")])).run(self.TEXTS).exit_code)
        self.assertEqual(generate.EXIT_OK, self.make(max_requests=1).run(self.TEXTS).exit_code)

    def test_an_encode_failure_keeps_the_wav_and_the_rerun_encodes_it_without_a_request(self):
        with unittest.mock.patch.object(encode, "to_m4a", side_effect=encode.EncodeError("no aac")):
            first = self.make(fmt=generate.FORMAT_M4A, ffmpeg="ffmpeg").run(self.TEXTS[:1])
        self.assertEqual((generate.EXIT_ENCODE, 1), (first.exit_code, len(self.transport.requests)))

        def fake_encode(_ffmpeg, _wav, out, _min_seconds):
            pathlib.Path(out).write_bytes(b"m4a")

        with unittest.mock.patch.object(encode, "to_m4a", side_effect=fake_encode):
            second = self.make(fmt=generate.FORMAT_M4A, ffmpeg="ffmpeg").run(self.TEXTS[:1])
        self.assertEqual((1, 0), (second.rendered, len(self.transport.requests)))

    def test_a_hung_ffmpeg_is_an_encode_failure_not_a_crash(self):
        with unittest.mock.patch.object(encode, "to_m4a", side_effect=subprocess.TimeoutExpired("ffmpeg", 1)):
            summary = self.make(fmt=generate.FORMAT_M4A, ffmpeg="ffmpeg").run(self.TEXTS[:1])
        self.assertEqual(generate.EXIT_ENCODE, summary.exit_code)
        self.assertTrue(os.path.isfile(os.path.join(self.tmp, "book", "fa", "manifest.json")))

    def test_the_first_request_of_a_run_waits_for_the_previous_runs_last(self):
        self.make(rpm=3, max_requests=1).run(self.TEXTS)
        self.clock.slept.clear()
        self.clock.now += 5
        self.make(rpm=3, max_requests=1).run(self.TEXTS)
        self.assertEqual([15.0], [round(s, 3) for s in self.clock.slept])

    def test_a_429_that_used_the_last_request_does_not_wait_for_a_retry_it_cannot_send(self):
        summary = self.make(FakeTransport([http_error(429, "30")]), max_requests=1).run(self.TEXTS)
        self.assertEqual(([], 0), (self.clock.slept, summary.rendered))
        self.assertEqual(generate.EXIT_OK, summary.exit_code)


def batch_result(key, wav=None, error=None):
    if error:
        return {"metadata": {"key": key}, "error": {"code": 13, "message": error}}
    data = base64.b64encode(wav or tone_wav()).decode()
    return {"metadata": {"key": key}, "response": {"candidates": [{"content": {"parts": [{"inlineData": {"mimeType": "audio/wav", "data": data}}]}}]}}


class FakeBatchTransport:
    """The Batch API: a POST stores the submitted keys and answers a name; a GET answers `states` in turn (the last repeats), a final one carrying a result per key
    (those in `failing` as errors, those in `missing` left out)."""

    def __init__(self, states=("BATCH_STATE_RUNNING", "BATCH_STATE_SUCCEEDED"), failing=(), missing=(), submit_error=None, null_metadata=()):
        self.states = list(states)
        self.failing = set(failing)
        self.missing = set(missing)
        self.null_metadata = set(null_metadata)
        self.submit_error = submit_error
        self.get_error = None
        self.lose_next_response = False  # the next POST is created on the server but its answer never arrives
        self.posts = []
        self.keys = {}
        self.display_names = {}
        self.gets = 0

    def __call__(self, request):
        if request.method == "POST":
            return self.post(request)
        return self.get(request)

    def post(self, request):
        if self.submit_error:
            raise self.submit_error
        body = json.loads(request.body)
        items = body["batch"]["input_config"]["requests"]["requests"]
        name = f"batches/job{len(self.posts)}"
        self.posts.append(body)
        self.keys[name] = [item["metadata"]["key"] for item in items]
        self.display_names[name] = body["batch"]["display_name"]
        if self.lose_next_response:
            self.lose_next_response = False
            raise TimeoutError("response lost")
        return json.dumps({"name": name}).encode(), "application/json"

    def get(self, request):
        name = request.url.split("/v1beta/", 1)[1]
        if name.startswith("batches?"):
            listing = [{"name": n, "metadata": {"displayName": d}} for n, d in self.display_names.items()]
            return json.dumps({"operations": listing}).encode(), "application/json"
        if self.get_error:
            raise self.get_error
        state = self.states[min(self.gets, len(self.states) - 1)]
        self.gets += 1
        job = {"name": name, "metadata": {"state": state}}
        if state.endswith("SUCCEEDED"):
            results = [batch_result(k, error="boom" if k in self.failing else None) for k in self.keys[name] if k not in self.missing]
            for result in results:
                if result["metadata"]["key"] in self.null_metadata:
                    result["metadata"] = None
            job["response"] = {"inlinedResponses": {"inlinedResponses": results}}
        return json.dumps(job).encode(), "application/json"


class BatchTests(Base):
    TEXTS = GeneratorTests.TEXTS

    def runner(self, transport=None, chunk=200, max_requests=0, wait_minutes=60.0, max_bytes=batch.MAX_CHUNK_BYTES, cast=None):
        self.batch_transport = transport or FakeBatchTransport()
        generator = self.make(transport=self.batch_transport, cast=cast)
        path = os.path.join(generator.folder, batch.STATE_NAME)
        return batch.BatchRunner(generator, path, chunk, max_requests, 20.0, wait_minutes, clock=self.clock, sleep=self.clock.sleep, max_bytes=max_bytes)

    def test_request_body_shape(self):
        runner = self.runner()
        runner.run(self.TEXTS)
        body = self.batch_transport.posts[0]
        items = body["batch"]["input_config"]["requests"]["requests"]
        self.assertEqual(3, len(items))
        request = items[1]["request"]
        self.assertEqual("Cleo", request["generationConfig"]["speechConfig"]["voiceConfig"]["prebuiltVoiceConfig"]["voiceName"])
        self.assertEqual(["AUDIO"], request["generationConfig"]["responseModalities"])
        part = request["contents"][0]["parts"][0]
        self.assertEqual(("user", "دو", "bouncy"), (request["contents"][0]["role"], part["text"], part["speech_metadata"]["style"]))
        self.assertEqual(items[1]["metadata"]["key"], clip_manifest.clip_stem("دو", "Cleo", runner.generator.identity(self.TEXTS[1])[1]))

    def test_manifest_and_clip_names_match_the_unary_path(self):
        unary = self.make()
        unary.run(self.TEXTS)
        entries, files = unary.manifest.entries, sorted(os.listdir(unary.folder))
        shutil.rmtree(unary.folder)
        runner = self.runner()
        summary = runner.run(self.TEXTS)
        self.assertEqual((3, 0, 0), (summary.rendered, summary.cached, summary.exit_code))
        self.assertEqual(entries, runner.generator.manifest.entries)
        self.assertEqual(files, sorted(os.listdir(runner.generator.folder)))

    def test_the_spoken_lines_go_through_the_batch_route_into_the_spoken_section(self):
        lines = self.TEXTS + generate.spoken_lines(GeneratorTests.SPOKEN)
        runner = self.runner()
        summary = runner.run(lines)
        self.assertEqual((6, 0, 0), (summary.rendered, summary.cached, summary.exit_code))
        self.assertEqual(6, len(self.batch_transport.posts[0]["batch"]["input_config"]["requests"]["requests"]))
        manifest = runner.generator.manifest
        self.assertEqual(([0, 1, 2], ["title", "ending", "nowStory"]), (sorted(manifest.entries), list(manifest.spoken)))
        self.assertTrue(all(os.path.isfile(os.path.join(runner.generator.folder, v["clip"])) for v in manifest.spoken.values()))

    def test_say_and_direction_are_used_as_in_the_unary_path(self):
        cast = GeneratorTests.say_cast({2: "سِه"})
        runner = self.runner(cast=cast)
        runner.run(self.TEXTS)
        items = self.batch_transport.posts[0]["batch"]["input_config"]["requests"]["requests"]
        self.assertEqual("سِه", items[2]["request"]["contents"][0]["parts"][0]["text"])
        self.assertEqual("سِه", runner.generator.manifest.entries[2]["say"])

    def test_only_cache_misses_are_submitted(self):
        self.make().run(self.TEXTS[:2])
        runner = self.runner()
        summary = runner.run(self.TEXTS)
        items = self.batch_transport.posts[0]["batch"]["input_config"]["requests"]["requests"]
        self.assertEqual((1, 2, 1), (summary.rendered, summary.cached, len(items)))

    def test_nothing_missing_submits_nothing(self):
        self.make().run(self.TEXTS)
        runner = self.runner()
        summary = runner.run(self.TEXTS)
        self.assertEqual((0, 3, 0), (summary.rendered, summary.cached, len(self.batch_transport.posts)))

    def test_chunking_by_request_count(self):
        runner = self.runner(chunk=2)
        summary = runner.run(self.TEXTS)
        self.assertEqual([2, 1], [len(p["batch"]["input_config"]["requests"]["requests"]) for p in self.batch_transport.posts])
        self.assertEqual(3, summary.rendered)

    def test_chunking_by_size(self):
        entries = [(f"k{i}", batch.batch_request("x" * 100, "Hali", "s")) for i in range(5)]
        size = batch.entry_bytes(entries[0])
        self.assertEqual([2, 2, 1], [len(c) for c in batch.chunk_entries(entries, 200, size * 2 + 1)])
        self.assertEqual([1] * 5, [len(c) for c in batch.chunk_entries(entries, 200, 10)])

    def test_max_requests_caps_the_misses_submitted(self):
        runner = self.runner(max_requests=2)
        summary = runner.run(self.TEXTS)
        self.assertEqual((2, 2), (summary.rendered, len(self.batch_transport.posts[0]["batch"]["input_config"]["requests"]["requests"])))

    def test_state_file_is_written_before_polling_and_cleared_after(self):
        runner = self.runner()
        seen = []
        original = runner.fetch
        runner.fetch = lambda name: (seen.append(runner.load_state()), original(name))[1]
        runner.run(self.TEXTS)
        self.assertEqual([{"name": "batches/job0", "keys": seen[0][0]["keys"]}], seen[0])
        self.assertEqual(3, len(seen[0][0]["keys"]))
        self.assertFalse(os.path.exists(runner.state_path))

    def test_timeout_keeps_the_state_and_a_rerun_polls_without_submitting(self):
        runner = self.runner(FakeBatchTransport(states=["BATCH_STATE_RUNNING"]), wait_minutes=1)
        summary = runner.run(self.TEXTS)
        self.assertEqual((batch.EXIT_BATCH_PENDING, 0), (summary.exit_code, summary.rendered))
        self.assertIn("resume", summary.stopped)
        self.assertTrue(os.path.isfile(runner.state_path))
        transport = self.batch_transport
        transport.states = ["BATCH_STATE_SUCCEEDED"]
        again = self.runner(transport)
        result = again.run(self.TEXTS)
        self.assertEqual((3, 1, 0), (result.rendered, len(transport.posts), result.exit_code))
        self.assertFalse(os.path.exists(again.state_path))

    def test_partial_errors_save_the_good_clips_and_leave_the_rest_as_misses(self):
        stems = [clip_manifest.clip_stem(t["text"], d.voice, v) for t in self.TEXTS for d, v, _ in [self.make().identity(t)]]
        runner = self.runner(FakeBatchTransport(failing=[stems[1]], missing=[stems[2]]))
        summary = runner.run(self.TEXTS)
        self.assertEqual((1, batch.EXIT_BATCH_FAILED, 2), (summary.rendered, summary.exit_code, len(summary.errors)))
        self.assertIn(stems[1], summary.errors[0])
        self.assertEqual([0], sorted(runner.generator.manifest.entries))
        state = runner.read_state()
        self.assertEqual(([], {stems[1]: 1, stems[2]: 1}), (state["batches"], state["failures"]))
        retry = self.runner()
        self.assertEqual(2, retry.run(self.TEXTS).rendered)

    def test_a_failed_job_clears_its_state_and_exits_non_zero(self):
        runner = self.runner(FakeBatchTransport(states=["BATCH_STATE_FAILED"]))
        summary = runner.run(self.TEXTS)
        self.assertEqual((batch.EXIT_BATCH_FAILED, 0), (summary.exit_code, summary.rendered))
        self.assertFalse(os.path.exists(runner.state_path))

    def test_expired_and_job_state_prefix_are_final(self):
        for state in ("JOB_STATE_EXPIRED", "BATCH_STATE_CANCELLED"):
            summary = self.runner(FakeBatchTransport(states=[state])).run(self.TEXTS)
            self.assertEqual(batch.EXIT_BATCH_FAILED, summary.exit_code)

    def test_job_state_succeeded_prefix_is_accepted(self):
        summary = self.runner(FakeBatchTransport(states=["JOB_STATE_SUCCEEDED"])).run(self.TEXTS)
        self.assertEqual(3, summary.rendered)

    def test_flat_inlined_responses_and_dest_are_read(self):
        entry = batch_result("k")
        self.assertEqual([entry], batch.job_entries({"response": {"inlinedResponses": [entry]}}))
        self.assertEqual([entry], batch.job_entries({"dest": {"inlinedResponses": {"inlinedResponses": [entry]}}}))

    def test_submit_refusal_exits_cleanly_without_retry(self):
        for code in (400, 401, 403):
            runner = self.runner(FakeBatchTransport(submit_error=http_error(code)))
            summary = runner.run(self.TEXTS)
            expected = batch.EXIT_BATCH_REFUSED if code == 400 else batch.EXIT_BATCH_AUTH
            self.assertEqual((expected, 0, 0), (summary.exit_code, summary.rendered, self.batch_transport.gets))
            self.assertIn(f"HTTP {code}", summary.stopped)
        self.assertNotEqual(batch.EXIT_BATCH_REFUSED, batch.EXIT_BATCH_AUTH)

    def test_a_later_chunk_refused_keeps_the_first_chunks_state(self):
        runner = self.runner(chunk=2)
        transport = self.batch_transport
        original = transport.post
        transport.post = lambda request: original(request) if not transport.posts else (_ for _ in ()).throw(http_error(400))
        summary = runner.run(self.TEXTS)
        self.assertEqual(batch.EXIT_BATCH_REFUSED, summary.exit_code)
        self.assertEqual(1, len(runner.load_state()))

    def test_missing_key_exits_before_any_request(self):
        sentences = os.path.join(self.tmp, "s.json")
        cast = os.path.join(self.tmp, "cast.json")
        pathlib.Path(sentences).write_text(json.dumps({"book": "b", "language": "fa", "sentences": self.TEXTS}, ensure_ascii=False), encoding="utf8")
        pathlib.Path(cast).write_text(json.dumps(dict(CAST_DATA, lines=[])), encoding="utf8")
        env = {"PREMADE_AUDIO_SECRETS": os.path.join(self.tmp, "none.env"), "GEMINI_API_KEY": ""}
        with unittest.mock.patch.dict(os.environ, env), contextlib.redirect_stderr(io.StringIO()), contextlib.redirect_stdout(io.StringIO()):
            code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--batch"])
        self.assertEqual(generate.EXIT_NO_KEY, code)

    def test_dry_run_with_batch_reports_the_jobs(self):
        sentences = os.path.join(self.tmp, "s.json")
        cast = os.path.join(self.tmp, "cast.json")
        pathlib.Path(sentences).write_text(json.dumps({"book": "b", "language": "fa", "sentences": self.TEXTS}, ensure_ascii=False), encoding="utf8")
        pathlib.Path(cast).write_text(json.dumps(dict(CAST_DATA, lines=[])), encoding="utf8")
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--dry-run", "--batch", "--batch-chunk", "2"])
        self.assertEqual(0, code)
        self.assertIn("3 need a batch request in 2 job(s)", out.getvalue())

    def test_a_resumed_batch_whose_keys_left_the_sentence_set_does_not_crash(self):
        first = self.runner(FakeBatchTransport(states=["BATCH_STATE_RUNNING"]), wait_minutes=1)
        first.run(self.TEXTS)
        transport = self.batch_transport
        transport.states = ["BATCH_STATE_SUCCEEDED"]
        again = self.runner(transport)
        summary = again.run(self.TEXTS[:2])  # the third sentence was edited out after the submit
        self.assertEqual((2, 0, 1), (summary.rendered, summary.exit_code, len(transport.posts)))
        self.assertFalse(os.path.exists(again.state_path))
        self.assertEqual([0, 1], sorted(again.generator.manifest.entries))

    def test_a_job_that_is_gone_clears_its_state_and_its_keys_become_misses(self):
        first = self.runner(FakeBatchTransport(states=["BATCH_STATE_RUNNING"]), wait_minutes=1)
        first.run(self.TEXTS)
        transport = self.batch_transport
        for code in (404, 410):
            transport.get_error = http_error(code)
            gone = self.runner(transport, wait_minutes=1).run(self.TEXTS)
            self.assertEqual((batch.EXIT_BATCH_FAILED, 0, 1), (gone.exit_code, gone.rendered, len(transport.posts)))
            self.assertIn("job gone", gone.errors[0])
            self.assertFalse(os.path.exists(os.path.join(self.tmp, "book", "fa", batch.STATE_NAME)))
            transport.get_error = None
            transport.states = ["BATCH_STATE_RUNNING"]
            self.runner(transport, wait_minutes=1).run(self.TEXTS)  # a fresh submit of the freed keys, left pending for the next round
            transport.posts.pop()
        transport.states = ["BATCH_STATE_SUCCEEDED"]
        self.assertEqual(3, self.runner(transport).run(self.TEXTS).rendered)

    def test_a_lost_submit_response_is_found_again_by_display_name_not_resubmitted(self):
        transport = FakeBatchTransport(states=["BATCH_STATE_SUCCEEDED"])
        transport.lose_next_response = True
        first = self.runner(transport)
        summary = first.run(self.TEXTS)
        self.assertEqual((batch.EXIT_BATCH_FAILED, 0, 1), (summary.exit_code, summary.rendered, len(transport.posts)))
        state = first.read_state()
        self.assertEqual(([], 3), (state["batches"], len(state["intent"]["keys"])))
        name = transport.posts[0]["batch"]["display_name"]
        self.assertTrue(name.startswith("rtst-book-fa-1-") and len(name) > len("rtst-book-fa-1-"))
        again = self.runner(transport).run(self.TEXTS)
        self.assertEqual((3, 0, 1), (again.rendered, again.exit_code, len(transport.posts)))

    def test_a_lost_submit_that_never_reached_the_vendor_is_submitted_again(self):
        transport = FakeBatchTransport(states=["BATCH_STATE_SUCCEEDED"], submit_error=TimeoutError("down"))
        first = self.runner(transport)
        self.assertEqual(batch.EXIT_BATCH_FAILED, first.run(self.TEXTS).exit_code)
        self.assertIsNotNone(first.read_state()["intent"])
        transport.submit_error = None
        again = self.runner(transport).run(self.TEXTS)
        self.assertEqual((3, 1), (again.rendered, len(transport.posts)))
        self.assertIsNone(self.runner(transport).read_state()["intent"])

    def test_an_unreadable_batch_list_blocks_a_resubmit(self):
        transport = FakeBatchTransport(submit_error=TimeoutError("down"))
        self.runner(transport).run(self.TEXTS)
        transport.submit_error = None
        original = transport.get
        transport.get = lambda request: (_ for _ in ()).throw(OSError("offline")) if "batches?" in request.url else original(request)
        summary = self.runner(transport).run(self.TEXTS)
        self.assertEqual((batch.EXIT_BATCH_FAILED, 0), (summary.exit_code, len(transport.posts)))

    def test_an_unparseable_state_file_stops_the_run_and_submits_nothing(self):
        for content in ("{not json", '{"batches": 5}', "[]"):
            runner = self.runner()
            os.makedirs(runner.generator.folder, exist_ok=True)
            pathlib.Path(runner.state_path).write_text(content, encoding="utf8")
            summary = runner.run(self.TEXTS)
            self.assertEqual((batch.EXIT_BATCH_FAILED, 0, 0), (summary.exit_code, summary.rendered, len(self.batch_transport.posts)))
            self.assertIn(batch.STATE_NAME, summary.stopped)
            self.assertEqual(content, pathlib.Path(runner.state_path).read_text(encoding="utf8"))
            os.remove(runner.state_path)

    def test_an_unexpected_batch_list_shape_blocks_a_resubmit(self):
        for listing in ({"batches": []}, {"operations": "x"}, {"operations": [{"displayName": "n"}]}, [], {"operations": [{"name": "batches/x", "metadata": None}]}):
            transport = FakeBatchTransport(submit_error=TimeoutError("down"))
            self.runner(transport).run(self.TEXTS)
            transport.submit_error = None
            original = transport.get
            transport.get = lambda request, listing=listing, original=original: (json.dumps(listing).encode(), "application/json") if "batches?" in request.url else original(request)
            summary = self.runner(transport).run(self.TEXTS)
            self.assertEqual((batch.EXIT_BATCH_FAILED, 0), (summary.exit_code, len(transport.posts)), listing)
            os.remove(os.path.join(self.tmp, "book", "fa", batch.STATE_NAME))

    def test_the_batch_list_is_paged_by_next_page_token(self):
        runner = self.runner()
        pages = {"": {"operations": [{"name": "batches/a", "metadata": {"displayName": "other"}}], "nextPageToken": "t2"},
                 "t2": {"operations": [{"name": "batches/b", "metadata": {"displayName": "wanted"}}]}}

        def call(method, url, body=None):
            return pages["t2" if "pageToken=t2" in url else ""]

        runner.call = call
        self.assertEqual("batches/b", runner.find_by_display_name("wanted"))
        self.assertEqual("", runner.find_by_display_name("absent"))

    def test_a_key_that_keeps_failing_inside_succeeded_jobs_is_not_billed_a_third_time(self):
        transport = FakeBatchTransport(states=["BATCH_STATE_SUCCEEDED"])
        stems = [clip_manifest.clip_stem(t["text"], d.voice, v) for t in self.TEXTS for d, v, _ in [self.make().identity(t)]]
        transport.failing = {stems[1]}
        first = self.runner(transport).run(self.TEXTS)
        self.assertEqual((2, 1, 1), (first.rendered, len(transport.posts), len(first.errors)))
        second = self.runner(transport).run(self.TEXTS)
        self.assertEqual((0, 2, batch.EXIT_BATCH_FAILED), (second.rendered, len(transport.posts), second.exit_code))
        third = self.runner(transport).run(self.TEXTS)
        self.assertEqual((0, 2), (third.rendered, len(transport.posts)))
        self.assertEqual(([], generate.EXIT_OK), (third.errors, third.exit_code))
        self.assertIn(stems[1], third.notes[0])
        self.assertIn("not requested again", third.notes[0])
        os.remove(os.path.join(self.tmp, "book", "fa", batch.STATE_NAME))
        transport.failing = set()
        self.assertEqual(1, self.runner(transport).run(self.TEXTS).rendered)

    def test_batch_does_not_import_generate_so_a_script_run_has_one_summary_class(self):
        self.assertFalse(hasattr(batch, "generate"))
        self.assertIs(batch.Summary, generate.Summary)
        self.assertIs(self.runner().run([]).__class__, generate.Summary)

    def test_sentences_sharing_a_clip_count_like_the_unary_path(self):
        shared = [sentence(0, "یک"), sentence(1, "یک"), sentence(2, "دو")]
        unary = self.make().run(shared)
        shutil.rmtree(os.path.join(self.tmp, "book"))
        summary = self.runner().run(shared)
        self.assertEqual((unary.rendered, unary.cached), (summary.rendered, summary.cached))
        self.assertEqual("2 rendered, 1 already had a clip, 0 left", summary.line(3))

    def test_a_dry_run_with_batch_honours_max_requests_pending_batches_and_a_zero_chunk(self):
        sentences = os.path.join(self.tmp, "s.json")
        cast = os.path.join(self.tmp, "cast.json")
        pathlib.Path(sentences).write_text(json.dumps({"book": "book", "language": "fa", "sentences": self.TEXTS}, ensure_ascii=False), encoding="utf8")
        pathlib.Path(cast).write_text(json.dumps(dict(CAST_DATA, lines=[])), encoding="utf8")

        def dry(*extra):
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                generate.main(["--sentences", sentences, "--cast", cast, "--out", self.tmp, "--format", "wav", "--dry-run", "--batch", *extra])
            return out.getvalue()

        self.assertIn("2 need a batch request in 2 job(s) of up to 1", dry("--max-requests", "2", "--batch-chunk", "0"))
        self.runner(FakeBatchTransport(states=["BATCH_STATE_RUNNING"], ), max_requests=0, wait_minutes=1).run(self.TEXTS[:2])
        self.assertIn("1 need a batch request in 1 job(s) of up to 200; 2 already in pending batches", dry())
        self.assertIn("0 need a batch request in 0 job(s)", dry("--max-requests", "2"))

    def test_a_null_metadata_result_does_not_crash_and_stays_a_miss(self):
        stems = [clip_manifest.clip_stem(t["text"], d.voice, v) for t in self.TEXTS for d, v, _ in [self.make().identity(t)]]
        runner = self.runner(FakeBatchTransport(states=["BATCH_STATE_SUCCEEDED"], null_metadata=[stems[1]]))
        summary = runner.run(self.TEXTS)
        self.assertEqual((2, batch.EXIT_BATCH_FAILED), (summary.rendered, summary.exit_code))
        self.assertIn(stems[1], summary.errors[0])
        self.assertEqual(([], {stems[1]: 1}), (runner.read_state()["batches"], runner.read_state()["failures"]))

    def test_silent_clips_are_not_paid_for_again_on_a_rerun(self):
        runner = self.runner(FakeBatchTransport(states=["BATCH_STATE_SUCCEEDED"]))
        silent_for = {self.TEXTS[1]["text"]}

        def finish(path, sentence, stem, summary):
            if sentence["text"] in silent_for:
                summary.errors.append(f"sentence {sentence['index']}: silent")
                os.remove(path)
                return generate.OUTCOME_SILENT
            return adapter_base.STATUS_OK

        runner.generator.finish_clip = finish
        first = runner.run(self.TEXTS)
        self.assertEqual((2, 1), (first.rendered, len(self.batch_transport.posts)))
        self.assertEqual(1, len(runner.read_state()["silent"]))
        again = self.runner(self.batch_transport)
        second = again.run(self.TEXTS)
        self.assertEqual((1, generate.EXIT_OK, []), (len(self.batch_transport.posts), second.exit_code, second.errors))
        self.assertIn("not requested again", second.notes[0])
        os.remove(again.state_path)
        self.assertEqual(1, self.runner(self.batch_transport).run(self.TEXTS).rendered)

    def stems_of_texts(self):
        return [clip_manifest.clip_stem(t["text"], d.voice, v) for t in self.TEXTS for d, v, _ in [self.make().identity(t)]]

    def test_a_rerun_with_only_held_back_clips_exits_zero_and_prints_notes(self):  # item 2
        transport = FakeBatchTransport(states=["BATCH_STATE_SUCCEEDED"], failing=[self.stems_of_texts()[1]])
        for _ in range(2):
            self.runner(transport).run(self.TEXTS)
        again = self.runner(transport).run(self.TEXTS)
        self.assertEqual(([], 0, 1), (again.errors, again.exit_code, len(again.notes)))

    # One exit rule (review finding 1, medium 9): 0 only when the run had no errors and every expected clip exists or is held back; anything else is EXIT_ERRORS.
    def exit_for(self, generator, summary):
        return generate.exit_code_for(generator, self.TEXTS, summary)

    def test_exit_rule_nothing_to_do_is_zero(self):
        generator = self.make()
        generator.run(self.TEXTS)
        self.assertEqual(generate.EXIT_OK, self.exit_for(generator, run_common.Summary()))

    def test_exit_rule_only_held_back_clips_missing_is_zero(self):
        generator = self.make()
        generator.run(self.TEXTS[:1])
        summary = run_common.Summary()
        summary.held.update(self.stems_of_texts()[1:])
        self.assertEqual(generate.EXIT_OK, self.exit_for(generator, summary))

    def test_exit_rule_a_missing_clip_that_is_not_held_back_is_one(self):
        generator = self.make()
        generator.run(self.TEXTS[:1])
        summary = run_common.Summary()
        summary.held.add("not-a-real-stem")
        self.assertEqual(generate.EXIT_ERRORS, self.exit_for(generator, summary))

    def test_exit_rule_a_partial_error_is_one_even_when_clips_were_rendered(self):
        generator = self.make()
        generator.run(self.TEXTS)
        summary = run_common.Summary()
        summary.rendered = 1
        summary.errors.append("sentence 1: failed")
        self.assertEqual(generate.EXIT_ERRORS, self.exit_for(generator, summary))

    def test_a_result_for_a_clip_that_already_exists_is_not_rewritten(self):  # item 3
        first = self.runner(FakeBatchTransport(states=["BATCH_STATE_RUNNING"]), wait_minutes=1)
        first.run(self.TEXTS)
        self.make().run(self.TEXTS[:1])  # an earlier run saved clip 0 before its encode stop
        folder = first.generator.folder
        clip = os.path.join(folder, self.stems_of_texts()[0] + ".wav")
        before = pathlib.Path(clip).read_bytes()
        transport = self.batch_transport
        transport.states = ["BATCH_STATE_SUCCEEDED"]
        summary = self.runner(transport).run(self.TEXTS)
        self.assertEqual((2, 0, before), (summary.rendered, summary.exit_code, pathlib.Path(clip).read_bytes()))
        self.assertEqual({}, self.runner(transport).read_state()["failures"])

    def test_a_submit_that_failed_with_429_or_5xx_says_a_rerun_resumes(self):  # item 4
        for code in (429, 500, 503):
            summary = self.runner(FakeBatchTransport(submit_error=http_error(code))).run(self.TEXTS)
            self.assertEqual(batch.EXIT_BATCH_FAILED, summary.exit_code)
            self.assertNotIn("refused", summary.stopped)
            self.assertIn("rerun the same command to resume", summary.stopped)
            os.remove(os.path.join(self.tmp, "book", "fa", batch.STATE_NAME))

    def test_max_requests_is_not_used_up_by_pending_keys_that_no_longer_need_a_clip(self):  # item 5
        runner = self.runner(max_requests=2)
        self.assertEqual(["a", "b"], runner.fresh_stems(["a", "b", "c"], {"old1", "old2"}))
        self.assertEqual(["b"], runner.fresh_stems(["a", "b", "c"], {"a"}))

    def test_the_dry_run_job_count_follows_the_byte_split(self):  # item 6
        args = unittest.mock.Mock(batch_chunk=200, max_requests=0)
        generator = self.make()
        self.assertIn("3 need a batch request in 1 job(s)", generate.batch_dry_run_line(args, generator, self.TEXTS))
        self.assertIn("3 need a batch request in 3 job(s)", generate.batch_dry_run_line(args, generator, self.TEXTS, max_bytes=1))

    def test_done_with_no_state_and_no_results_is_not_a_success(self):  # item 7
        self.assertFalse(batch.job_succeeded({"done": True}))
        self.assertFalse(batch.job_succeeded({"done": True, "response": {"inlinedResponses": []}}))
        self.assertTrue(batch.job_succeeded({"done": True, "response": {"inlinedResponses": [batch_result("k")]}}))
        self.assertFalse(batch.job_succeeded({"done": True, "error": {"code": 13}, "response": {"inlinedResponses": [batch_result("k")]}}))

    def test_a_state_file_with_a_malformed_entry_stops_the_run_with_a_message(self):  # item 8
        contents = ['{"batches": [5]}', '{"batches": ["x"]}', '{"batches": [{"name": "b"}]}', '{"batches": [{"name": "b", "keys": "abc"}]}',
                    '{"batches": [{"name": 3, "keys": []}]}', '{"batches": [], "intent": 5}', '{"batches": [], "intent": {"display_name": "n"}}']
        for content in contents:
            runner = self.runner()
            os.makedirs(runner.generator.folder, exist_ok=True)
            pathlib.Path(runner.state_path).write_text(content, encoding="utf8")
            summary = runner.run(self.TEXTS)
            self.assertEqual((batch.EXIT_BATCH_FAILED, 0, 0), (summary.exit_code, summary.rendered, len(self.batch_transport.posts)), content)
            self.assertIn(batch.STATE_NAME, summary.stopped)
            os.remove(runner.state_path)

    def test_the_key_is_sent_in_a_header_and_never_in_the_url_or_body(self):
        requests = []
        inner = FakeBatchTransport()
        runner = self.runner(inner)
        runner.generator.adapter.transport = lambda request: (requests.append(request), inner(request))[1]
        runner.run(self.TEXTS)
        self.assertTrue(all(r.headers["x-goog-api-key"] == "test-key" and b"test-key" not in (r.body or b"") and "test-key" not in r.url for r in requests))


if __name__ == "__main__":
    unittest.main()


class FakeRoundClient:
    """The three vendor calls of render_all.Client. A job reports SUCCEEDED once `rounds` (bumped by the test's sleep) reaches ready(job number); the rest report RUNNING."""

    def __init__(self, ready=lambda number: 1):
        self.ready = ready
        self.rounds = 0
        self.jobs = {}
        self.names = {}
        self.finished = set()
        self.max_alive = 0
        self.submits = 0
        self.files = {}  # file route: uploaded name -> entries
        self.from_file = {}  # job name -> True when it was created from an uploaded file

    def upload(self, entries, display_name):
        name = f"files/in{len(self.files)}"
        self.files[name] = entries
        return name

    def submit_file(self, file_name, display_name):
        name = self.submit(self.files[file_name], display_name)
        self.from_file[name] = True
        return name

    def download(self, file_name):
        return [{"key": key, "response": batch_result(key)["response"]} for key in self.jobs[file_name.removeprefix("files/out-")][1]]

    def submit(self, entries, display_name):
        name = f"batches/job{self.submits}"
        self.jobs[name] = (self.submits, [key for key, _ in entries])
        self.names[display_name] = name
        self.submits += 1
        self.max_alive = max(self.max_alive, len(self.jobs) - len(self.finished))
        return name

    def fetch(self, name):
        number, keys = self.jobs[name]
        if self.rounds < self.ready(number):
            return {"name": name, "metadata": {"state": "BATCH_STATE_RUNNING"}}
        self.finished.add(name)
        if self.from_file.get(name):
            return {"name": name, "metadata": {"state": "BATCH_STATE_SUCCEEDED"}, "response": {"responsesFile": f"files/out-{name}"}}
        results = [batch_result(key) for key in keys]
        return {"name": name, "metadata": {"state": "BATCH_STATE_SUCCEEDED"}, "response": {"inlinedResponses": {"inlinedResponses": results}}}

    def find(self, display_name):
        return self.names.get(display_name, "")


class MainVersionTests(unittest.TestCase):
    """The one git read, against a real repository."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.addCleanup(folder.cleanup)
        self.repo = folder.name
        book = pathlib.Path(self.repo, render_all.BOOK_GIT_FOLDER, "a", render_all.BOOK_FILE)
        book.parent.mkdir(parents=True)
        book.write_bytes(b'{\r\n  "version": 7\r\n}\r\n')
        patcher = unittest.mock.patch.object(render_all, "REPO_ROOT", self.repo)
        patcher.start()
        self.addCleanup(patcher.stop)
        self.git("init", "-q")
        self.git("add", ".")
        self.git("-c", "user.name=t", "-c", "user.email=t@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "--no-verify", "-m", "book")

    def git(self, *arguments):
        subprocess.run(["git", *arguments], cwd=self.repo, check=True, capture_output=True)

    def test_the_version_comes_from_origin_main_not_the_working_file(self):
        self.git("update-ref", "refs/remotes/origin/main", "HEAD")
        pathlib.Path(self.repo, render_all.BOOK_GIT_FOLDER, "a", render_all.BOOK_FILE).write_text('{\n  "version": 9\n}\n', encoding="utf8")
        self.assertEqual(7, render_all.main_version("a"))
        self.assertIsNone(render_all.main_version("new-book"))

    def test_a_missing_origin_main_raises_with_gits_message(self):
        with self.assertRaisesRegex(ValueError, "git ls-tree origin/main .*fatal"):
            render_all.main_version("a")


class MainVersionFromTheCloneTests(unittest.TestCase):
    """Slice 675 part D: origin/main no longer tracks content/dino, so the version comes from the clone at the commit content.lock names."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.addCleanup(folder.cleanup)
        self.repo = folder.name
        self.clone = os.path.join(self.repo, "content", "dino")
        self.git(self.clone, "init", "-q", create=True)
        pathlib.Path(self.clone, "a").mkdir()
        pathlib.Path(self.clone, "a", render_all.BOOK_FILE).write_bytes(b'{\r\n  "version": 7\r\n}\r\n')
        self.commit_in(self.clone, "a")
        self.pin = self.git(self.clone, "rev-parse", "HEAD").strip()
        pathlib.Path(self.repo, ".gitignore").write_text("content/dino/\n", encoding="utf8")
        pathlib.Path(self.repo, "content.lock").write_text(self.pin + "\n" + "0" * 64 + "\n", encoding="utf8")
        self.git(self.repo, "init", "-q")
        self.commit_in(self.repo, "pin")
        self.git(self.repo, "update-ref", "refs/remotes/origin/main", "HEAD")
        for target, value in (("REPO_ROOT", self.repo),):
            patcher = unittest.mock.patch.object(render_all, target, value)
            patcher.start()
            self.addCleanup(patcher.stop)
        patcher = unittest.mock.patch.object(generate, "CONTENT_ROOT", self.clone)
        patcher.start()
        self.addCleanup(patcher.stop)

    def git(self, cwd, *arguments, create=False):
        if create:
            os.makedirs(cwd, exist_ok=True)
        return subprocess.run(["git", *arguments], cwd=cwd, check=True, capture_output=True, encoding="utf8").stdout

    def commit_in(self, cwd, message):
        self.git(cwd, "add", ".")
        self.git(cwd, "-c", "user.name=t", "-c", "user.email=t@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "--no-verify", "-m", message)

    def test_the_version_is_read_from_the_clone_at_the_pin(self):
        pathlib.Path(self.clone, "a", render_all.BOOK_FILE).write_text('{\n  "version": 9\n}\n', encoding="utf8")  # an edit after the pin does not count
        self.assertEqual(7, render_all.main_version("a"))

    def test_a_book_not_in_the_pinned_commit_is_new(self):
        self.assertIsNone(render_all.main_version("new-book"))

    def test_a_folder_that_is_not_a_pulled_clone_raises_naming_the_pull_command(self):
        shutil.rmtree(os.path.join(self.clone, ".git"), onerror=lambda function, path, _: (os.chmod(path, 0o700), function(path)))
        with self.assertRaisesRegex(ValueError, "content.mjs pull --dir content/dino"):
            render_all.main_version("a")


class RenderAllTests(Base):
    def setUp(self):
        super().setUp()
        self.fake_books("a", "b", "three-little-pigs")

    def fake_books(self, *stems, version=3):
        """Scratch book.json files: the version raise must never touch the repo's books."""
        root = os.path.join(self.tmp, "books")
        for stem in stems:
            os.makedirs(os.path.join(root, stem), exist_ok=True)
            text = f'{{\r\n  "kind": "Store",\r\n  "version": {version},\r\n  "schema": {{\r\n    "version": 9\r\n  }}\r\n}}\r\n'
            pathlib.Path(root, stem, render_all.BOOK_FILE).write_bytes(text.encode("utf8"))
        self.released = {stem: version for stem in stems}  # stands in for each book.json in origin/main
        for name, value in (("BOOK_ROOT", root), ("main_version", lambda book: self.released.get(book))):
            patcher = unittest.mock.patch.object(render_all, name, value)
            patcher.start()
            self.addCleanup(patcher.stop)

    def book_json(self, book):
        return pathlib.Path(self.tmp, "books", book, render_all.BOOK_FILE).read_bytes()

    def set_version(self, book, version):
        """What a stamp, a git checkout or a merge of main does to the working book.json."""
        path = pathlib.Path(self.tmp, "books", book, render_all.BOOK_FILE)
        path.write_bytes(re.sub(rb'(?m)^  "version": \d+', b'  "version": %d' % version, path.read_bytes()))

    def steps_run(self, book_commands=lambda verb, book: 0):
        """One whole run over the store-or-starter book `a`; returns (exit code, stdout)."""
        units = self.units(["a"], ["fa"])
        runner = self.round(units, FakeRoundClient())
        args = argparse.Namespace(out=None, no_book_steps=False, test_sentence=None)
        out = io.StringIO()
        with unittest.mock.patch.object(render_all, "all_languages", lambda book: ["fa"]), contextlib.redirect_stdout(out), contextlib.redirect_stderr(io.StringIO()):
            code = render_all.run_round(runner, units, args, lambda command: book_commands(command[command.index("--") + 1], command[-1]))
        return code, out.getvalue()

    def test_a_changed_book_ends_one_version_higher_before_it_is_built(self):  # item 4: stamp leaves it (store book, or only audio changed)
        seen = []
        before = self.book_json("a")
        code, out = self.steps_run(lambda verb, book: seen.append((verb, render_all.book_version("a"))) or 0)
        self.assertEqual(0, code)
        self.assertEqual(before.replace(b'"version": 3', b'"version": 4'), self.book_json("a"))  # only that number: line endings and the nested one stay
        self.assertEqual([("build", 4), ("check", 4)], seen[-2:])
        self.assertIn("1 book(s) updated: a v4", out)
        self.assertEqual(3, render_all.book_version("b"))  # not changed, not raised

    def test_a_version_stamp_already_raised_is_not_raised_again(self):  # item 4
        def commands(verb, book):
            if verb == "stamp":
                self.set_version(book, 4)  # what stamp does to a starter whose content changed too
            return 0
        self.assertEqual(0, self.steps_run(commands)[0])
        self.assertEqual(4, render_all.book_version("a"))

    def test_a_rerun_after_a_failed_step_does_not_raise_the_version_again(self):  # item 4
        for failing in ("check-audio", "stamp", "build"):
            with self.subTest(failing=failing):
                self.fake_books("a")
                self.assertEqual(render_all.EXIT_STEP_FAILED, self.steps_run(lambda verb, book: int(verb == failing))[0])
                self.assertEqual(4 if failing == "build" else 3, render_all.book_version("a"))
                self.assertEqual(0, self.steps_run()[0])
                self.assertEqual(4, render_all.book_version("a"))
                shutil.rmtree(os.path.join(self.tmp, "out"))

    def test_a_rerun_after_book_json_was_restored_still_raises_the_version(self):  # bump finding 1
        self.assertEqual(render_all.EXIT_STEP_FAILED, self.steps_run(lambda verb, book: int(verb == "check"))[0])
        self.set_version("a", 3)  # git checkout content/dino/a/book.json
        self.assertEqual(0, self.steps_run()[0])
        self.assertEqual(4, render_all.book_version("a"))

    def test_leftover_state_from_a_finished_by_hand_run_does_not_skip_the_raise(self):  # bump finding 2
        state = pathlib.Path(self.tmp, "out", render_all.STATE_NAME)
        state.parent.mkdir(parents=True, exist_ok=True)
        state.write_text(json.dumps({"jobs": [], "stamped": ["a"], "versions": {"a": 3}}), encoding="utf8")
        self.set_version("a", 4)
        self.released["a"] = 4  # merged by hand
        verbs = []
        self.assertEqual(0, self.steps_run(lambda verb, book: verbs.append(verb) or 0)[0])
        self.assertIn("stamp", verbs)
        self.assertEqual(5, render_all.book_version("a"))

    def test_a_newer_main_merged_between_runs_is_raised_above(self):  # bump finding 2
        self.assertEqual(render_all.EXIT_STEP_FAILED, self.steps_run(lambda verb, book: int(verb == "check-audio"))[0])
        self.set_version("a", 5)
        self.released["a"] = 5
        self.assertEqual(0, self.steps_run()[0])
        self.assertEqual(6, render_all.book_version("a"))

    def test_a_book_main_does_not_have_keeps_its_version(self):
        del self.released["a"]
        self.assertEqual(0, self.steps_run()[0])
        self.assertEqual(3, render_all.book_version("a"))

    def test_a_failed_git_read_fails_the_step_with_its_message(self):
        def broken(book):
            raise ValueError("fatal: bad revision")
        verbs = []
        with unittest.mock.patch.object(render_all, "main_version", broken):
            failed = render_all.book_steps(["a"], lambda command: verbs.append(command) or 0, render_all.raise_version)
        self.assertEqual(["version of a (fatal: bad revision)"], failed)
        self.assertFalse(any("build" in command for command in verbs))  # nothing is built at the old version

    def test_a_book_json_without_a_version_fails_the_step(self):
        pathlib.Path(self.tmp, "books", "a", render_all.BOOK_FILE).write_text("{}", encoding="utf8")
        failed = render_all.book_steps(["a"], lambda command: 0, render_all.raise_version)
        self.assertEqual(1, len(failed))
        self.assertIn("version of a", failed[0])

    def units(self, books, languages, pieces=3):
        units = []
        cast = checked(audio_cast.AudioCast(dict(CAST_DATA, lines=[])), [])
        for book in books:
            for language in languages:
                folder = os.path.join(self.tmp, "out", book, language)
                texts = [sentence(i, f"{book} {language} piece {i}") for i in range(pieces)]
                pacer = pacing.Pacer(pacing.UsageLog(os.path.join(self.tmp, "usage.json"), clock=self.clock), 0, 0, 0, clock=self.clock, sleep=self.clock.sleep)
                generator = generate.Generator(Gemini(environ=KEY, transport=FakeTransport()), cast, folder, pacer, book, language, generate.FORMAT_WAV, None, log=lambda *_: None)
                runner = batch.BatchRunner(generator, os.path.join(folder, batch.STATE_NAME), 200, 0, 20.0, 60.0, clock=self.clock, sleep=self.clock.sleep)
                units.append(render_all.Unit(book, language, texts, generator, runner))
        return units

    def round(self, units, client, max_jobs=100, wait_minutes=60.0):
        def sleep(seconds):
            client.rounds += 1
            self.clock.sleep(seconds)
            self.after_round()
        self.after_round = lambda: None
        return render_all.RenderAll(units, client, os.path.join(self.tmp, "out", render_all.STATE_NAME), max_jobs, 20.0, wait_minutes, clock=self.clock, sleep=sleep, log=lambda *_: None)

    def test_19_books_in_15_languages_go_in_one_pass_under_the_job_limit(self):
        books, languages = [f"book{n}" for n in range(19)], [f"l{n}" for n in range(15)]
        units = self.units(books, languages)
        client = FakeRoundClient()
        runner = self.round(units, client)
        self.assertEqual(0, runner.run())
        self.assertEqual(19 * 15, client.submits)  # one job per book-language
        self.assertLessEqual(client.max_alive, 100)
        self.assertEqual(100, client.max_alive)  # the first wave filled the limit, the rest went in as jobs finished
        self.assertTrue(all(render_all.unit_complete(unit) for unit in units))
        self.assertEqual([], json.loads(pathlib.Path(runner.state_path).read_text(encoding="utf8"))["jobs"])  # nothing pending; only the book steps still owed are kept

    def test_each_book_language_keeps_its_own_cast_binding_so_a_rerun_deletes_nothing(self):
        pieces = [("x", None), ("y", "Wolf"), ("z", None)]
        orders = {"de": [0, 1, 2], "fa": [1, 0, 2], "zh": [0, 2, 1]}  # each dump orders its pieces differently; fa (the accent) is not last
        content, out = os.path.join(self.tmp, "content"), os.path.join(self.tmp, "out")
        os.makedirs(os.path.join(content, "toy"))
        pathlib.Path(content, "toy", generate.CAST_NAME).write_text(json.dumps(CAST_DATA), encoding="utf8")

        def dump(book, language, path):
            sentences = [sentence(i, *pieces[piece]) for i, piece in enumerate(orders[language])]
            pathlib.Path(path).write_text(json.dumps({"book": book, "language": language, "sentences": sentences}), encoding="utf8")

        def build():
            return render_all.build_units(["toy"], lambda book: list(orders), out, dump, None, lambda: Gemini(environ=KEY, transport=FakeTransport()), lambda *_: None,
                                          clock=self.clock, sleep=self.clock.sleep, fmt=generate.FORMAT_WAV)

        client = FakeRoundClient()
        with unittest.mock.patch.object(generate, "CONTENT_ROOT", content), unittest.mock.patch.dict(audio_cast.ACCENTS, REAL_ACCENTS):
            first = build()
            self.assertEqual(0, self.round(first, client).run())
            self.assertEqual([True] * 3, [render_all.unit_complete(unit) for unit in first])
            again = build()
            self.round(again, client).prepare()
            self.assertEqual([[]] * 3, [unit.chunks for unit in again])
            self.assertEqual([True] * 3, [render_all.unit_complete(unit) for unit in again])

    def test_every_job_name_says_its_book_and_language(self):
        units = self.units(["pigs"], ["fa", "de"])
        client = FakeRoundClient()
        self.round(units, client).run()
        self.assertEqual(2, len(client.names))
        self.assertTrue(all(name.startswith(("rtst-pigs-fa-1-", "rtst-pigs-de-1-")) for name in client.names))

    def test_a_rerun_after_a_kill_polls_and_submits_nothing_new(self):
        client = FakeRoundClient(ready=lambda number: 10 ** 6)  # never finishes: the wait runs out
        first = self.round(self.units(["a", "b"], ["fa", "de"]), client, wait_minutes=1.0)
        self.assertEqual(batch.EXIT_BATCH_PENDING, first.run())
        self.assertEqual(4, client.submits)
        self.assertTrue(os.path.exists(first.state_path))
        client.ready = lambda number: 0
        second_units = self.units(["a", "b"], ["fa", "de"])
        self.assertEqual(0, self.round(second_units, client).run())
        self.assertEqual(4, client.submits)  # polled, not submitted again
        self.assertTrue(all(render_all.unit_complete(unit) for unit in second_units))

    def test_a_lost_submit_answer_is_found_by_its_display_name(self):
        units = self.units(["a"], ["fa"])
        client = FakeRoundClient(ready=lambda number: 10 ** 6)
        runner = self.round(units, client, wait_minutes=1.0)
        runner.prepare()
        unit = units[0]
        display_name = unit.runner.display_name(1)
        keys = [key for key, _ in unit.chunks[0]]
        client.names[display_name] = client.submit(unit.chunks[0], display_name)  # created on the server, answer lost
        with open(runner.state_path, "w", encoding="utf8") as f:
            json.dump({"jobs": [], "intent": {"display_name": display_name, "unit": unit.name, "keys": keys}}, f)
        before = client.submits
        client.ready = lambda number: 0
        again = self.round(self.units(["a"], ["fa"]), client)
        self.assertEqual(0, again.run())
        self.assertEqual(before, client.submits)

    def test_each_book_language_is_written_when_its_own_job_finishes(self):
        units = self.units(["a", "b", "c"], ["fa"])
        order = {0: 3, 1: 1, 2: 2}  # job 0 (book a) finishes last, job 1 (b) first, job 2 (c) second
        client = FakeRoundClient(ready=lambda number: order[number])
        runner = self.round(units, client)
        written = []
        runner.after_round = None

        def snapshot():
            written.append([unit.book for unit in units if os.path.isfile(os.path.join(unit.generator.folder, "manifest.json"))])
        original = runner.sleep

        def sleep(seconds):
            original(seconds)
            snapshot()
        runner.sleep = sleep
        self.assertEqual(0, runner.run())
        self.assertEqual([[], ["b"], ["b", "c"]], written[:3])  # b is on disk before a's job has even finished
        self.assertTrue(all(render_all.unit_complete(unit) for unit in units))

    def test_a_failed_key_stays_a_miss_and_the_book_is_not_stamped(self):
        units = self.units(["a", "b"], ["fa"])
        client = FakeRoundClient()
        real_fetch = client.fetch

        def fetch(name):
            job = real_fetch(name)
            if client.jobs[name][0] == 0 and "response" in job:
                job["response"]["inlinedResponses"]["inlinedResponses"][0] = batch_result(client.jobs[name][1][0], error="boom")
            return job
        client.fetch = fetch
        runner = self.round(units, client)
        for unit in units:
            unit.runner.fetch = fetch
        self.assertEqual(1, runner.run())
        self.assertEqual(["b"], render_all.changed_books(units, render_all.unit_complete, lambda book: ["fa"]))

    def test_a_refused_submit_stops_with_exit_4(self):
        units = self.units(["a"], ["fa"])
        client = FakeRoundClient()

        def refuse(entries, display_name):
            raise http_error(403)
        client.submit = refuse
        self.assertEqual(batch.EXIT_BATCH_AUTH, self.round(units, client).run())

    def test_the_plan_has_one_submit_phase_and_one_wait_phase_and_writes_nothing(self):
        units = self.units([f"book{n}" for n in range(19)], ["fa", "de", "en"])
        runner = self.round(units, FakeRoundClient())
        runner.prepare_readonly()
        lines = render_all.plan_text(units, 100)
        self.assertEqual(1, sum(line.startswith("phase 1") for line in lines))
        self.assertEqual(1, sum(line.startswith("phase 2") for line in lines))
        self.assertIn("171 requests in 57 job(s), biggest job 3 requests", lines[-3])
        self.assertFalse(os.path.exists(os.path.join(self.tmp, "out")))  # nothing was written

    def test_book_steps_run_once_for_the_changed_books(self):
        commands = []
        self.assertEqual([], render_all.book_steps(["a", "b", "c"], lambda command: commands.append(command) or 0))
        verbs = [command[command.index("--") + 1] for command in commands]
        self.assertEqual(["build-listen-all"] * 3 + ["check-audio"] + ["stamp"] * 3 + ["build"] * 3 + ["check"], verbs)
        self.assertEqual(["a", "b", "c"], commands[3][-3:])
        self.assertEqual([], render_all.book_steps([], lambda command: 1))

    def test_a_failing_book_step_stops_the_rest(self):
        commands = []
        failed = render_all.book_steps(["a"], lambda command: commands.append(command) or (1 if "check-audio" in command else 0))
        self.assertEqual(["check-audio"], failed)
        self.assertEqual(2, len(commands))

    # ---- review round 1 (items 1-8) ----------------------------------------------------------------------------------------------------

    def test_the_real_client_fetch_does_not_loop_through_the_runner_it_replaced(self):  # item 1
        units = self.units(["a"], ["fa"])
        runner = units[0].runner
        seen = []
        runner.call = lambda method, url, body=None: seen.append((method, url)) or {"name": "batches/x"}
        self.round(units, render_all.Client(runner))  # points runner.fetch at the client
        self.assertEqual({"name": "batches/x"}, runner.fetch("batches/x"))
        self.assertEqual(1, len(seen))

    def test_an_unreadable_state_file_is_kept_and_nothing_is_submitted(self):  # item 2
        units = self.units(["a"], ["fa"])
        client = FakeRoundClient()
        runner = self.round(units, client)
        os.makedirs(os.path.dirname(runner.state_path), exist_ok=True)
        pathlib.Path(runner.state_path).write_text("{ not json: 40 paid jobs", encoding="utf8")
        self.assertEqual(batch.EXIT_BATCH_FAILED, runner.run())
        self.assertEqual("{ not json: 40 paid jobs", pathlib.Path(runner.state_path).read_text(encoding="utf8"))
        self.assertEqual(0, client.submits)

    def test_pending_jobs_of_books_outside_this_run_stay_in_the_state(self):  # item 3
        client = FakeRoundClient(ready=lambda number: 10 ** 6)
        first = self.round(self.units(["a", "b"], ["fa"]), client, wait_minutes=1.0)
        self.assertEqual(batch.EXIT_BATCH_PENDING, first.run())
        client.ready = lambda number: 0
        narrow = self.round(self.units(["a"], ["fa"]), client)
        self.assertEqual(0, narrow.run())
        kept = json.loads(pathlib.Path(narrow.state_path).read_text(encoding="utf8"))["jobs"]
        self.assertEqual(["b/fa"], [job["unit"] for job in kept])  # b's job was not polled or dropped
        wide_units = self.units(["a", "b"], ["fa"])
        self.assertEqual(0, self.round(wide_units, client).run())
        self.assertEqual(2, client.submits)  # the later full run polled b's job; nothing was paid for twice
        self.assertTrue(all(render_all.unit_complete(unit) for unit in wide_units))

    def test_a_book_finished_in_an_earlier_run_still_gets_its_book_steps(self):  # item 4
        client = FakeRoundClient(ready=lambda number: 0 if number == 0 else 10 ** 6)  # a's job finishes, b's does not
        first = self.round(self.units(["a", "b"], ["fa"]), client, wait_minutes=1.0)
        self.assertEqual(batch.EXIT_BATCH_PENDING, first.run())
        client.ready = lambda number: 0
        second_units = self.units(["a", "b"], ["fa"])
        second = self.round(second_units, client)
        self.assertEqual(0, second.run())
        self.assertEqual(["a", "b"], render_all.changed_books(second_units, render_all.unit_complete, lambda book: ["fa"]))
        second.book_steps_done(["a", "b"])
        self.assertFalse(os.path.exists(second.state_path))  # the debt is paid once the steps ran

    def test_a_book_with_held_back_clips_is_not_complete(self):  # item 5
        unit = self.units(["a"], ["fa"])[0]
        unit.summary.held.update(unit.groups)
        self.assertFalse(render_all.unit_complete(unit))
        self.assertEqual([], render_all.changed_books([unit], render_all.unit_complete, lambda book: ["fa"]))

    def test_no_matching_book_language_is_a_clear_no_op(self):  # item 6
        self.assertEqual(0, render_all.main(["--books", "", "--format", "wav"], dump=lambda *args: None))

    def test_a_pending_per_book_batch_state_is_found_before_anything_is_submitted(self):  # item 7
        units = self.units(["a", "b"], ["fa"])
        os.makedirs(units[0].generator.folder)
        path = os.path.join(units[0].generator.folder, batch.STATE_NAME)
        pathlib.Path(path).write_text('{"batches": [{"name": "batches/old", "keys": ["k"]}]}', encoding="utf8")
        self.assertEqual([path], render_all.unit_batch_states(units))
        pathlib.Path(path).write_text('{"batches": []}', encoding="utf8")
        self.assertEqual([], render_all.unit_batch_states(units))

    def test_a_scratch_out_run_skips_the_book_steps(self):  # item 8
        units = self.units(["a"], ["fa"])
        runner = self.round(units, FakeRoundClient())
        commands = []
        args = argparse.Namespace(out="scratch", no_book_steps=False, test_sentence=None)
        self.assertEqual(0, render_all.run_round(runner, units, args, lambda command: commands.append(command) or 0))
        self.assertEqual([], commands)
        other = self.units(["b"], ["fa"])
        args.out = None
        with unittest.mock.patch.object(render_all, "all_languages", lambda book: ["fa"]):
            render_all.run_round(self.round(other, FakeRoundClient()), other, args, lambda command: commands.append(command) or 0)
        self.assertTrue(commands)

    # ---- review round 2 (medium findings 1, 2, 3, 5, 6) --------------------------------------------------------------------------------

    def test_foreign_pending_jobs_do_not_fill_the_job_cap(self):  # medium 1
        units = self.units(["a"], ["fa"])
        client = FakeRoundClient()
        runner = self.round(units, client, max_jobs=1)
        os.makedirs(os.path.dirname(runner.state_path), exist_ok=True)
        pathlib.Path(runner.state_path).write_text(json.dumps({"jobs": [{"name": "batches/z", "unit": "z/fa", "keys": ["k"]}]}), encoding="utf8")
        self.assertEqual(0, runner.run())  # before the fix: nothing submitted, waited to the deadline, exit 8
        self.assertEqual(1, client.submits)
        self.assertEqual(["z/fa"], [job["unit"] for job in json.loads(pathlib.Path(runner.state_path).read_text(encoding="utf8"))["jobs"]])

    def test_a_book_is_not_stamped_while_another_of_its_languages_is_not_in_the_run(self):  # medium 2
        units = self.units(["a"], ["fa"])
        self.assertEqual(0, self.round(units, FakeRoundClient()).run())
        self.assertEqual([], render_all.changed_books(units, render_all.unit_complete, lambda book: ["fa", "de"]))
        self.assertEqual(["a"], render_all.changed_books(units, render_all.unit_complete, lambda book: ["fa"]))

    def test_a_rerun_after_a_failed_build_does_not_raise_the_version_twice(self):  # medium 3
        commands = []

        def run_round_with(failing):
            units = self.units(["a"], ["fa"])
            runner = self.round(units, FakeRoundClient())
            args = argparse.Namespace(out=None, no_book_steps=False, test_sentence=None)
            with unittest.mock.patch.object(render_all, "all_languages", lambda book: ["fa"]):
                return render_all.run_round(runner, units, args, lambda command: commands.append(command[command.index("--") + 1]) or (1 if command[command.index("--") + 1] == failing else 0))
        self.assertEqual(render_all.EXIT_STEP_FAILED, run_round_with("build"))
        self.assertEqual(0, run_round_with(None))
        self.assertEqual(4, render_all.book_version("a"))  # one change, one version bump (stamp itself leaves a book whose stored hash matches)
        self.assertEqual(2, commands.count("build"))
        self.assertFalse(os.path.exists(os.path.join(self.tmp, "out", render_all.STATE_NAME)))  # all steps passed: the debt is gone

    def test_a_failed_intent_lookup_keeps_the_owed_state(self):  # check 1
        units = self.units(["a"], ["fa"])
        client = FakeRoundClient()

        def find(display_name):
            raise OSError("timed out")
        client.find = find
        runner = self.round(units, client)
        state = {"jobs": [], "intent": {"display_name": "rtst-a-fa-1-x", "unit": "a/fa", "keys": ["k"]}, "changed": ["b/fa"],
                 "silent": {"b/fa": ["s1"]}, "failures": {"b/fa": {"s2": 1}}}
        os.makedirs(os.path.dirname(runner.state_path), exist_ok=True)
        pathlib.Path(runner.state_path).write_text(json.dumps(state), encoding="utf8")
        self.assertEqual(batch.EXIT_BATCH_FAILED, runner.run())
        saved = json.loads(pathlib.Path(runner.state_path).read_text(encoding="utf8"))
        self.assertEqual(["b/fa"], saved["changed"])
        self.assertEqual({"b/fa": ["s1"]}, saved["silent"])
        self.assertEqual({"b/fa": {"s2": 1}}, saved["failures"])
        self.assertEqual(state["intent"], saved["intent"])  # the lookup is tried again next run

    def test_a_unit_error_does_not_skip_the_book_steps_of_complete_books(self):  # check 5
        units = self.units(["a", "b"], ["fa"])
        client = FakeRoundClient()
        real_fetch = client.fetch

        def fetch(name):
            job = real_fetch(name)
            if client.jobs[name][0] == 1 and "response" in job:
                job["response"]["inlinedResponses"]["inlinedResponses"][0] = batch_result(client.jobs[name][1][0], error="boom")
            return job
        client.fetch = fetch
        runner = self.round(units, client)
        for unit in units:
            unit.runner.fetch = fetch
        commands = []
        args = argparse.Namespace(out=None, no_book_steps=False, test_sentence=None)
        with unittest.mock.patch.object(render_all, "all_languages", lambda book: ["fa"]), contextlib.redirect_stdout(io.StringIO()):
            code = render_all.run_round(runner, units, args, lambda command: commands.append(command) or 0)
        self.assertEqual(render_all.EXIT_ERRORS, code)  # the error is still reported
        self.assertIn(["a"], [command[-1:] for command in commands if "stamp" in command])  # a was stamped and built; b (a failed key) was not
        self.assertEqual([], [command for command in commands if command[-1:] == ["b"]])

    def run_stopped_round(self, client, **options):
        units = self.units(["a", "b"], ["fa"])
        runner = self.round(units, client, **options)
        commands = []
        args = argparse.Namespace(out=None, no_book_steps=False, test_sentence=None)
        with unittest.mock.patch.object(render_all, "all_languages", lambda book: ["fa"]), contextlib.redirect_stdout(io.StringIO()):
            code = render_all.run_round(runner, units, args, lambda command: commands.append(command) or 0)
        return code, commands

    def test_a_batch_failure_that_exits_1_skips_the_book_steps(self):  # check 2 finding 1: exit 1 is shared with a unit error
        client = FakeRoundClient()
        real_submit = client.submit

        def submit(entries, display_name):
            if client.submits == 1:
                raise http_error(500)
            return real_submit(entries, display_name)
        client.submit = submit
        code, commands = self.run_stopped_round(client, max_jobs=1)
        self.assertEqual(batch.EXIT_BATCH_FAILED, code)
        self.assertEqual(render_all.EXIT_ERRORS, code)  # the collision this test is about
        self.assertEqual(1, client.submits)  # a was submitted and finished; b's submit failed
        self.assertEqual([], commands)

    def test_a_pending_batch_exit_8_skips_the_book_steps(self):  # check 2 nit 2
        client = FakeRoundClient(ready=lambda number: 1 if number == 0 else 10 ** 9)
        code, commands = self.run_stopped_round(client, wait_minutes=1.0)
        self.assertEqual(batch.EXIT_BATCH_PENDING, code)
        self.assertEqual([], commands)

    def test_an_unknown_book_stem_is_a_plain_error_not_a_traceback(self):  # medium 6
        err = io.StringIO()
        with contextlib.redirect_stderr(err):
            code = render_all.main(["--books", "dino-typo-xyz", "--format", "wav"], dump=lambda *args: None)
        self.assertEqual(render_all.EXIT_UNKNOWN_BOOK, code)
        self.assertIn("dino-typo-xyz", err.getvalue())


def client_jobs_from_files(client):
    return sum(client.from_file.values())


class FakeFilesApi:
    """The Files API route: the upload's first step, the upload, the job, its status and the results file."""

    def __init__(self, download_errors=()):
        self.download_errors = list(download_errors)
        self.starts, self.uploaded, self.created, self.downloads = [], b"", [], 0

    def header(self, request, name):
        self.starts.append((request, name))
        return "https://upload.example/session"

    def __call__(self, request):
        if request.url == "https://upload.example/session":
            self.upload_headers, self.uploaded = request.headers, request.body
            return json.dumps({"file": {"name": "files/in1"}}).encode(), "application/json"
        if request.method == "POST":
            self.created.append(json.loads(request.body))
            return b'{"name": "batches/f1"}', "application/json"
        if request.url.startswith(batch.DOWNLOAD_BASE):
            self.downloads += 1
            self.download_url = request.url
            if self.download_errors:
                raise self.download_errors.pop(0)
            return self.results(), "application/jsonl"
        return json.dumps({"name": "batches/f1", "metadata": {"state": "BATCH_STATE_SUCCEEDED"}, "response": {"responsesFile": "files/out1"}}).encode(), "application/json"

    def results(self):
        keys = [json.loads(line)["key"] for line in self.uploaded.decode("utf8").splitlines()]
        return "".join(json.dumps({"key": key, "response": batch_result(key)["response"]}) + "\n" for key in keys).encode()


class RenderAllLargeTotalTests(RenderAllTests.__base__):
    """Slice 637 items 7 and 8: the file route, the enqueued-token cap and the small-run hook."""

    units, round = RenderAllTests.units, RenderAllTests.round
    fake_books, book_json = RenderAllTests.fake_books, RenderAllTests.book_json

    def setUp(self):
        super().setUp()
        self.fake_books("a", "b", "three-little-pigs")

    def real_client(self, api):
        units = self.units(["a"], ["fa"])
        runner = units[0].runner
        runner.header_transport = api.header
        runner.generator.adapter.transport = api
        client = render_all.Client(runner)
        client.rounds = 0  # counted by the test's sleep, as on the fake client
        render = self.round(units, client)
        render.file_input = True
        return units, render

    def test_the_file_route_uploads_jsonl_creates_the_job_from_it_and_reads_the_results_file(self):
        api = FakeFilesApi()
        units, render = self.real_client(api)
        self.assertEqual(0, render.run())
        start, header = api.starts[0]
        self.assertEqual((batch.UPLOAD_URL, batch.UPLOAD_URL_HEADER), (start.url, header))
        self.assertEqual(("resumable", "start", str(len(api.uploaded)), "application/jsonl"), tuple(start.headers[name] for name in
                         ("X-Goog-Upload-Protocol", "X-Goog-Upload-Command", "X-Goog-Upload-Header-Content-Length", "X-Goog-Upload-Header-Content-Type")))
        self.assertEqual(("0", "upload, finalize"), (api.upload_headers["X-Goog-Upload-Offset"], api.upload_headers["X-Goog-Upload-Command"]))
        lines = [json.loads(line) for line in api.uploaded.decode("utf8").splitlines()]
        self.assertEqual(3, len(lines))
        self.assertEqual({"key", "request"}, set(lines[0]))
        self.assertEqual({"file_name": "files/in1"}, api.created[0]["batch"]["input_config"])
        self.assertEqual(f"{batch.DOWNLOAD_BASE}/files/out1:download?alt=media", api.download_url)
        self.assertTrue(render_all.unit_complete(units[0]))

    def test_a_failed_results_download_is_tried_again_and_nothing_is_lost(self):
        api = FakeFilesApi(download_errors=[OSError("reset"), http_error(500)])
        units, render = self.real_client(api)
        self.assertEqual(0, render.run())
        self.assertEqual(3, api.downloads)
        self.assertEqual(1, len(api.created))
        self.assertTrue(render_all.unit_complete(units[0]))

    def test_a_results_file_that_is_gone_leaves_misses_and_an_error(self):
        units, render = self.real_client(FakeFilesApi(download_errors=[http_error(404)]))
        self.assertEqual(render_all.EXIT_ERRORS, render.run())
        self.assertFalse(render_all.unit_complete(units[0]))
        self.assertIn("gone", units[0].summary.errors[0])

    def test_a_total_over_the_inline_limit_goes_through_files_and_a_small_one_inline(self):
        small = FakeRoundClient()
        self.assertEqual(0, self.round(self.units(["a"], ["fa"]), small).run())
        self.assertEqual({}, small.files)
        large = FakeRoundClient()
        units = [render_all.Unit(u.book, u.language, [sentence(0, u.book * 6_000_000)], u.generator, u.runner) for u in self.units(["b", "c", "d"], ["fa"])]  # 18 MB in all
        runner = self.round(units, large)
        runner.prepare_readonly()
        self.assertIn("as uploaded JSONL files", render_all.plan_text(units, 100)[-2])
        self.assertEqual(0, runner.run())
        self.assertEqual((3, 3), (len(large.files), client_jobs_from_files(large)))
        self.assertTrue(all(render_all.unit_complete(unit) for unit in units))

    def test_a_refused_upload_stops_before_any_job_or_intent(self):
        client = FakeRoundClient()

        def upload(entries, display_name):
            raise http_error(400)
        client.upload = upload
        units = self.units(["a"], ["fa"])
        runner = self.round(units, client)
        runner.file_input = True
        self.assertEqual(batch.EXIT_BATCH_REFUSED, runner.run())
        self.assertEqual(0, client.submits)
        state = json.loads(pathlib.Path(runner.state_path).read_text(encoding="utf8"))  # only the book steps owed are kept: nothing to look for on the next run
        self.assertEqual(([], False), (state["jobs"], "intent" in state))

    def test_the_file_route_says_what_it_waits_for_before_each_upload_and_download(self):
        api = FakeFilesApi()
        units, render = self.real_client(api)
        runner, events = units[0].runner, []
        render.log = runner.log = events.append
        runner.header_transport = lambda request, name: events.append("<upload>") or api.header(request, name)

        def transport(request):
            if request.url.startswith(batch.DOWNLOAD_BASE):
                events.append("<download>")
            return api(request)
        runner.generator.adapter.transport = transport
        self.assertEqual(0, render.run())
        self.assertRegex(events[events.index("<upload>") - 1], r"^uploading 3 requests \(\d+\.\d MB\) for a/fa")
        self.assertEqual("downloading the results of batches/f1 (3 clips)", events[events.index("<download>") - 1])

    def test_a_cut_off_upload_answer_stops_cleanly_with_nothing_submitted(self):
        client = FakeRoundClient()

        def upload(entries, display_name):
            raise http.client.IncompleteRead(b"")
        client.upload = upload
        runner = self.round(self.units(["a"], ["fa"]), client)
        runner.file_input = True
        self.assertEqual(batch.EXIT_BATCH_FAILED, runner.run())
        self.assertEqual(0, client.submits)

    def test_the_token_cap_splits_jobs_and_holds_them_back(self):
        units = self.units(["a", "b"], ["fa"])
        client = FakeRoundClient()
        runner = self.round(units, client)
        runner.max_tokens = 1  # every request is over it, so each gets its own job and they run one at a time
        self.assertEqual(0, runner.run())
        self.assertEqual((6, 1), (client.submits, client.max_alive))
        entries = units[0].runner.entries_for(list(units[0].groups), units[0].groups)
        one = batch.entry_tokens(entries[0])
        self.assertEqual([1, 1, 1], [len(c) for c in batch.chunk_entries(entries, 200, max_tokens=one)])
        self.assertEqual([3], [len(c) for c in batch.chunk_entries(entries, 200)])
        self.assertEqual(2, render_all.first_wave([entries, entries, entries], 100, 2 * batch.chunk_tokens(entries)))

    def test_pending_jobs_keep_their_tokens_across_a_rerun(self):
        client = FakeRoundClient(ready=lambda number: 10 ** 6)
        first = self.round(self.units(["a"], ["fa"]), client, wait_minutes=1.0)
        self.assertEqual(batch.EXIT_BATCH_PENDING, first.run())
        jobs = json.loads(pathlib.Path(first.state_path).read_text(encoding="utf8"))["jobs"]
        self.assertGreater(jobs[0]["tokens"], 0)

    def run_test_sentence(self, client, commands, extra=()):
        def dump(*args):
            raise AssertionError("a test-sentence run dumps nothing")
        argv = ["--books", "three-little-pigs", "--langs", "en,fa", "--test-sentence", "A small test sentence.", "--format", "wav", *extra]
        with unittest.mock.patch.dict(os.environ, KEY), unittest.mock.patch.object(generate, "DEFAULT_OUT", os.path.join(self.tmp, "out")), contextlib.redirect_stdout(io.StringIO()):
            return render_all.main(argv, dump=dump, client_factory=lambda runner: client, command_runner=lambda command: commands.append(command) or 0)

    def test_a_test_sentence_run_sends_one_request_per_book_language_and_runs_the_book_steps(self):
        client, commands = FakeRoundClient(ready=lambda number: 0), []  # main() sleeps in real time, so every job is finished at the first poll
        self.assertEqual(0, self.run_test_sentence(client, commands, ["--file-input"]))
        self.assertEqual((2, 2), (client.submits, len(client.files)))
        self.assertEqual([1, 1], [len(entries) for entries in client.files.values()])
        self.assertTrue(os.path.isfile(os.path.join(self.tmp, "out", render_all.TEST_FOLDER, "three-little-pigs", "en", "manifest.json")))
        verbs = [command[command.index("--") + 1] for command in commands]
        self.assertEqual(["build-listen-all", "check-audio", "stamp", "build", "check"], verbs)
        self.assertEqual(4, render_all.book_version("three-little-pigs"))

    def test_a_blank_test_sentence_is_refused(self):
        with contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit):
            render_all.parse_args(["--test-sentence", "  "])

    def test_a_dry_run_prints_one_warning_for_many_unreadable_manifests(self):
        out = os.path.join(self.tmp, "out")
        for language in ("en", "fa"):
            folder = os.path.join(out, render_all.TEST_FOLDER, "three-little-pigs", language)
            os.makedirs(folder)
            pathlib.Path(folder, "manifest.json").write_text("version https://git-lfs.github.com/spec/v1", encoding="utf8")
        err = io.StringIO()
        with contextlib.redirect_stderr(err):
            render_all.build_units(["three-little-pigs"], lambda book: ["en", "fa"], out, None, None, lambda: Gemini(environ=KEY, transport=FakeTransport()), lambda *_: None,
                                   fmt=generate.FORMAT_WAV, readonly=True, test_sentence="x")
        self.assertEqual(1, err.getvalue().count("WARNING:"), err.getvalue())
        self.assertIn("and 1 more like it", err.getvalue())
