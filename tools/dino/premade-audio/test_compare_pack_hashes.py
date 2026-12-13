import contextlib
import io
import json
import os
import tempfile
import unittest
import unicodedata

import compare_pack_hashes as cmp
from clip_manifest import text_hash


def entry(index, text, hash_of=None):
    return {"index": index, "hash": text_hash(hash_of if hash_of is not None else text), "clip": f"c{index}.m4a", "text": text}


def write(path, data):
    with open(path, "w", encoding="utf8") as f:
        json.dump(data, f)


def sentence(index, text, **extra):
    return {"index": index, "text": text, **extra}


class ComparePackHashesTests(unittest.TestCase):
    def test_a_matching_pack_has_no_differences(self):
        self.assertEqual([], cmp.compare([sentence(0, "Hello."), sentence(1, "Bye.")], {"entries": [entry(0, "Hello."), entry(1, "Bye.")]}))

    def test_an_edited_text_is_a_text_mismatch(self):
        found = cmp.compare([sentence(0, "Hello there.")], {"entries": [entry(0, "Hello.")]})
        self.assertEqual(["text_mismatch"], [d["kind"] for d in found])
        self.assertEqual("text edited after the pack was built", found[0]["cause"])

    def test_a_duplicate_index_keeps_the_first_entry_like_the_app(self):
        stale_first = {"entries": [entry(5, "Hello.", hash_of="Old."), entry(5, "Hello.")]}
        self.assertEqual(["text_mismatch"], [d["kind"] for d in cmp.compare([sentence(5, "Hello.")], stale_first)])
        right_first = {"entries": [entry(5, "Hello."), entry(5, "Hello.", hash_of="Old.")]}
        self.assertEqual([], cmp.compare([sentence(5, "Hello.")], right_first))

    def test_a_missing_entry_is_named(self):
        found = cmp.compare([sentence(0, "A."), sentence(1, "B.")], {"entries": [entry(0, "A.")]})
        self.assertEqual([(1, "no_entry")], [(d["index"], d["kind"]) for d in found])

    def test_an_entry_past_the_end_is_extra(self):
        found = cmp.compare([sentence(0, "A.")], {"entries": [entry(0, "A."), entry(1, "B.")]})
        self.assertEqual([(1, "extra_entry")], [(d["index"], d["kind"]) for d in found])

    def test_a_hash_that_is_not_its_own_texts_is_told_apart(self):
        found = cmp.compare([sentence(0, "é.")], {"entries": [{"index": 0, "hash": "0" * 64, "clip": "c.m4a", "text": "é."}]})
        self.assertEqual("pack hash is not the hash of its own text", found[0]["cause"])  # identical text: the entry's hash is simply wrong

    def test_a_pack_text_in_another_unicode_form_is_told_apart(self):
        decomposed = unicodedata.normalize("NFD", "é.")
        found = cmp.compare([sentence(0, "é.")], {"entries": [{"index": 0, "hash": "0" * 64, "clip": "c.m4a", "text": decomposed}]})
        self.assertEqual("unicode normalisation", found[0]["cause"])

    def test_whitespace_is_told_apart(self):
        found = cmp.compare([sentence(0, "A  B.")], {"entries": [entry(0, "A B.")]})
        self.assertEqual("whitespace", found[0]["cause"])

    def test_pieces_with_no_letter_and_animal_sounds_are_left_out(self):
        found = cmp.compare([sentence(0, "..."), sentence(1, "Moo", sound=True), sentence(2, "A.")], {"entries": [entry(2, "A.")]})
        self.assertEqual([], found)

    def test_an_entry_with_no_clip_counts_as_missing(self):
        found = cmp.compare([sentence(0, "A.")], {"entries": [{"index": 0, "hash": text_hash("A."), "clip": "", "text": "A."}]})
        self.assertEqual("no_entry", found[0]["kind"])

    def test_the_report_names_positions_and_never_the_text(self):
        found = cmp.compare([sentence(3, "Secret words.")], {"entries": [entry(3, "Other words.")]})
        text = cmp.report("ar", found, 1)
        self.assertIn("piece 3", text)
        self.assertNotIn("Secret", text)
        self.assertNotIn("Other", text)

    def test_the_command_exit_codes(self):
        with tempfile.TemporaryDirectory() as folder:
            dump, manifest = os.path.join(folder, "d.json"), os.path.join(folder, "m.json")
            write(dump, {"language": "fa", "sentences": [sentence(0, "A.")]})
            write(manifest, {"language": "fa", "entries": [entry(0, "A.")]})
            with contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(0, cmp.main(["--sentences", dump, "--manifest", manifest]))
                write(manifest, {"language": "fa", "entries": [entry(0, "B.")]})
                self.assertEqual(1, cmp.main(["--sentences", dump, "--manifest", manifest]))
            with contextlib.redirect_stderr(io.StringIO()):
                self.assertEqual(2, cmp.main(["--sentences", dump, "--manifest", os.path.join(folder, "none.json")]))


if __name__ == "__main__":
    unittest.main()
