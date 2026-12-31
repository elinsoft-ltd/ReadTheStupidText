"""Offline tests for subscribe_clips.py (no Gemini request, no upload): python -I -W error -m unittest discover -s tools/dino/sonos-subscribe"""
import base64
import json
import os
import re
import sys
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


class FakeBatch:
    """The Batch API as the adapter's transport: a POST is recorded, a GET answers every key of that job with a WAV, or an error for the texts in `failing`."""

    def __init__(self, failing=(), submit_error=None):
        self.failing, self.submit_error, self.jobs = set(failing), submit_error, []
        self.killed = False  # the run is stopped while it waits: the job stays pending

    def __call__(self, request):
        if request.method == "POST":
            if self.submit_error:
                raise self.submit_error
            self.jobs.append(json.loads(request.body)["batch"]["input_config"]["requests"]["requests"])
            return json.dumps({"name": f"batches/{len(self.jobs) - 1}"}).encode(), ""
        if self.killed:
            raise KeyboardInterrupt
        items = self.jobs[int(request.url.rsplit("/", 1)[1])]
        results = {"inlinedResponses": {"inlinedResponses": [self.result(item) for item in items]}}
        return json.dumps({"metadata": {"state": "BATCH_STATE_SUCCEEDED"}, "response": results}).encode(), ""

    def result(self, item):
        if self.part(item)["text"] in self.failing:
            return {"metadata": item["metadata"], "error": {"message": "no"}}
        data = base64.b64encode(b"RIFFwav").decode()
        return {"metadata": item["metadata"], "response": {"candidates": [{"content": {"parts": [{"inlineData": {"data": data}}]}}]}}

    @staticmethod
    def part(item):
        return item["request"]["contents"][0]["parts"][0]


def fake_encode(_ffmpeg, _wav, target, _min_seconds):
    with open(target, "wb") as f:
        f.write(b"m4a")


class Render(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.out = folder.name

    def render(self, transport, messages):
        environ = {"GEMINI_API_KEY": "test-key", "FFMPEG": sys.executable}
        with mock.patch.dict(os.environ, environ), mock.patch("adapter_base.http_send", transport), mock.patch("encode.to_m4a", fake_encode):
            return sc.run_render(messages, self.out, False)

    def test_the_missing_clips_go_as_one_batch_job_and_the_accent_style_is_sent(self):
        open(sc.clip_path(self.out, "en"), "wb").close()
        transport = FakeBatch()
        self.assertEqual(self.render(transport, {"en": "a", "de": "b", "fa": "c"}), 0)
        self.assertEqual([[FakeBatch.part(item)["text"] for item in job] for job in transport.jobs], [["b", "c"]])
        self.assertIn("Tehrani", FakeBatch.part(transport.jobs[0][1])["speech_metadata"]["style"])
        self.assertEqual(sorted(os.listdir(self.out)), [".run.lock", "subscribe-de.m4a", "subscribe-en.m4a", "subscribe-fa.m4a"])

    def test_a_failed_clip_fails_the_run_and_a_rerun_asks_only_for_it(self):
        self.assertEqual(self.render(FakeBatch(failing=["b"]), {"en": "a", "de": "b"}), 1)
        self.assertTrue(os.path.isfile(sc.clip_path(self.out, "en")))
        again = FakeBatch()
        self.assertEqual(self.render(again, {"en": "a", "de": "b"}), 0)
        self.assertEqual([FakeBatch.part(item)["text"] for item in again.jobs[0]], ["b"])

    def test_a_refused_submit_stops_with_no_clip(self):
        from adapter_base import HttpError
        self.assertEqual(self.render(FakeBatch(submit_error=HttpError(403, "HTTP 403")), {"en": "a", "de": "b"}), 4)
        self.assertEqual([n for n in os.listdir(self.out) if n.endswith(".m4a")], [])

    def test_a_one_language_run_collects_a_full_runs_pending_job_and_drops_no_other_language(self):
        both, transport = {"de": "b", "fa": "c"}, FakeBatch()
        transport.killed = True
        with self.assertRaises(KeyboardInterrupt):
            self.render(transport, both)
        transport.killed = False
        self.assertEqual(self.render(transport, {"fa": "c"}), 0)
        self.assertEqual(self.render(transport, both), 0)  # de was paid for too and waited on disk
        self.assertEqual(len(transport.jobs), 1)
        self.assertEqual([os.path.isfile(sc.clip_path(self.out, language)) for language in both], [True, True])

    def test_a_second_run_on_the_same_folder_is_refused_and_sends_nothing(self):
        import run_lock
        transport = FakeBatch()
        with run_lock.RunLock(self.out):
            self.assertEqual(self.render(transport, {"en": "a"}), 7)
        self.assertEqual(transport.jobs, [])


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
