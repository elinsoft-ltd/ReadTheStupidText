"""Offline tests for subscribe_clips.py (no Gemini request, no upload): python -I -W error -m unittest discover -s tools/dino/sonos-subscribe"""
import os
import re
import tempfile
import unittest
from unittest import mock

import subscribe_clips as sc


class ParseMessages(unittest.TestCase):
    def test_reads_all_22_texts_from_the_worker_file(self):
        with open(sc.LABELS_PATH, encoding="utf8") as f:
            messages = sc.parse_messages(f.read())
        self.assertEqual(sorted(messages), sorted("en ar da de es fa fi fr hi it ja ko nb nl pl pt ro ru sv tr uk zh".split()))
        self.assertEqual(messages["en"], "You need Dino Plus to hear this story on Sonos. You can get Dino Plus in the Dino app.")
        self.assertIn("داینو پلاس", messages["fa"])
        self.assertIn("l'appli", messages["fr"])
        for language, text in messages.items():
            self.assertEqual(len(re.findall("Plus|پلاس|بلس", text)), 2, language)

    def test_a_missing_table_or_short_table_fails(self):
        with self.assertRaises(ValueError):
            sc.parse_messages("export const OTHER = {};")
        with self.assertRaises(ValueError):
            sc.parse_messages('export const SUBSCRIBE_MESSAGES = {\n};')

    def test_a_table_of_any_size_is_read(self):
        messages = sc.parse_messages('export const SUBSCRIBE_MESSAGES = {\n  en: "Hi",\n  xx: "Yo",\n};')
        self.assertEqual(messages, {"en": "Hi", "xx": "Yo"})

    def test_an_escape_in_a_text_is_decoded(self):
        messages = sc.parse_messages('export const SUBSCRIBE_MESSAGES = {\n  en: "a \\"b\\"",\n};')
        self.assertEqual(messages["en"], 'a "b"')


class Strict(unittest.TestCase):
    def test_a_line_the_parser_cannot_read_fails_instead_of_dropping_a_language(self):
        wrapped = 'export const SUBSCRIBE_MESSAGES = {\n  en: "Hi",\n  fa:\n    "x",\n};'
        with self.assertRaises(ValueError):
            sc.parse_messages(wrapped)

    def test_a_missing_language_fails_unless_one_language_was_asked_for(self):
        with self.assertRaises(ValueError):
            sc.require_all_languages({"en": "x"})
        sc.require_all_languages({k: "x" for k in sc.LANGUAGES})


class Main(unittest.TestCase):
    def test_an_unknown_language_stops_with_exit_2(self):
        self.assertEqual(sc.main(["render", "--lang", "jp", "--dry-run"]), 2)


class Styled(unittest.TestCase):
    def test_farsi_gets_the_accent_line_and_others_do_not(self):
        self.assertTrue(sc.styled("fa").startswith(sc.NARRATOR_STYLE + ", "))
        self.assertIn("Tehrani", sc.styled("fa"))
        self.assertEqual(sc.styled("de"), sc.NARRATOR_STYLE)


class FakeAdapter:
    def __init__(self, status="ok"):
        self.status, self.styles = status, []

    def render(self, text, voice, base, style):
        self.styles.append(style)
        path = base + ".wav"
        open(path, "wb").close()
        return type("R", (), {"status": self.status, "detail": "no", "path": path})()


class FakeEncode:
    class EncodeError(RuntimeError):
        pass

    def __init__(self, fail=False):
        self.fail = fail

    def to_m4a(self, ffmpeg, wav, target):
        if self.fail:
            raise self.EncodeError("silent")
        open(target, "wb").close()


class RenderOne(unittest.TestCase):
    def test_an_encode_error_fails_that_clip_and_removes_the_wav(self):
        with tempfile.TemporaryDirectory() as out:
            ok = sc.render_one(FakeAdapter(), FakeEncode(fail=True), "ff", "fa", "t", out)
            self.assertFalse(ok)
            self.assertEqual(os.listdir(out), [])

    def test_a_good_clip_is_encoded_and_the_accent_style_is_sent(self):
        with tempfile.TemporaryDirectory() as out:
            adapter = FakeAdapter()
            self.assertTrue(sc.render_one(adapter, FakeEncode(), "ff", "fa", "t", out))
            self.assertEqual(os.listdir(out), ["subscribe-fa.m4a"])
            self.assertIn("Tehrani", adapter.styles[0])

    def test_a_gemini_failure_fails_the_clip_and_an_existing_clip_is_kept(self):
        with tempfile.TemporaryDirectory() as out:
            self.assertFalse(sc.render_one(FakeAdapter("failed"), FakeEncode(), "ff", "de", "t", out))
            open(sc.clip_path(out, "en"), "wb").close()
            self.assertTrue(sc.render_one(FakeAdapter("failed"), FakeEncode(), "ff", "en", "t", out))


class QuotaAdapter:
    def __init__(self):
        self.calls = []

    def render(self, text, voice, base, style):
        self.calls.append(base)
        return type("R", (), {"status": "error", "detail": "HTTP 429", "path": base + ".wav", "code": 429, "daily_limit": True})()


class RenderAll(unittest.TestCase):
    def test_a_quota_failure_stops_the_loop_and_names_the_languages_left(self):
        with tempfile.TemporaryDirectory() as out:
            adapter = QuotaAdapter()
            self.assertEqual(sc.render_all(adapter, FakeEncode(), "ff", {"en": "a", "de": "b", "fa": "c"}, out), 1)
            self.assertEqual(len(adapter.calls), 1)


class Upload(unittest.TestCase):
    def setUp(self):
        self.out = tempfile.TemporaryDirectory()
        self.addCleanup(self.out.cleanup)
        for language in ("en", "de"):
            with open(sc.clip_path(self.out.name, language), "wb") as f:
                f.write(b"x")

    def test_a_zero_byte_clip_is_refused_before_anything_is_uploaded(self):
        open(sc.clip_path(self.out.name, "de"), "wb").close()
        with mock.patch.object(sc, "run_wrangler") as run:
            self.assertEqual(sc.run_upload({"en": "a", "de": "b"}, self.out.name, False), 2)
            run.assert_not_called()

    def test_a_timeout_is_a_failed_upload_not_a_traceback(self):
        with mock.patch.object(sc, "run_wrangler", side_effect=sc.subprocess.TimeoutExpired("npx", 1)) as run:
            self.assertEqual(sc.run_upload({"en": "a", "de": "b"}, self.out.name, False), 1)
            self.assertEqual(run.call_count, 1)

    def test_a_missing_npx_is_a_failed_upload_after_the_first_clip_went_up(self):
        with mock.patch.object(sc, "run_wrangler", side_effect=[0, FileNotFoundError("npx")]):
            self.assertEqual(sc.run_upload({"en": "a", "de": "b"}, self.out.name, False), 1)

    def test_a_timeout_kills_the_whole_process_tree_and_uses_no_shell(self):
        process = mock.MagicMock()
        process.__enter__.return_value = process
        process.wait.side_effect = sc.subprocess.TimeoutExpired("npx", 1)
        with mock.patch.object(sc.subprocess, "Popen", return_value=process) as popen, mock.patch.object(sc, "kill_tree") as kill:
            with self.assertRaises(sc.subprocess.TimeoutExpired):
                sc.run_wrangler(["npx", "wrangler"])
        kill.assert_called_once_with(process)
        self.assertNotIn("shell", popen.call_args.kwargs)


class Commands(unittest.TestCase):
    def test_upload_command_targets_the_worker_key(self):
        command = sc.upload_command("fa", "x/subscribe-fa.m4a")
        self.assertIn("readthestupidtext-downloads/dinoreader/sonos/subscribe-fa.m4a", command)
        self.assertIn("--remote", command)
        self.assertEqual(command[command.index("--content-type") + 1], "audio/mp4")

    def test_chosen_rejects_an_unknown_language(self):
        with self.assertRaises(ValueError):
            sc.chosen({"en": "x"}, "xx")
        self.assertEqual(sc.chosen({"en": "x", "fa": "y"}, "fa"), {"fa": "y"})


class DryRun(unittest.TestCase):
    def test_render_dry_run_counts_only_missing_clips_and_sends_nothing(self):
        with tempfile.TemporaryDirectory() as out:
            open(sc.clip_path(out, "en"), "wb").close()
            self.assertEqual(sc.run_render({"en": "a", "fa": "b"}, out, True), 0)

    def test_upload_stops_when_a_clip_is_missing(self):
        with tempfile.TemporaryDirectory() as out:
            self.assertEqual(sc.run_upload({"en": "a"}, out, True), 2)
            with open(sc.clip_path(out, "en"), "wb") as f:
                f.write(b"x")
            self.assertEqual(sc.run_upload({"en": "a"}, out, True), 0)


if __name__ == "__main__":
    unittest.main()
