"""The words the Gemini voice says wrong and the spelling it is asked to read instead (Slice 784): `say-words.json`, per language a list of {"word", "say", "onlyRepeated"?}.

A match is a run of the whole word, once or repeated, joined by one space, a half-space or nothing, with any vowel marks inside; every part is replaced, the separators stay. A letter, digit or
mark next to the run means no match. `onlyRepeated` needs two parts or more, and a part joined by a half-space to another word does not count.
Slice 809: an entry may also name kept recordings per voice, {"recordings": {"Hali": {"one": "words/fa/x.m4a", "many": [...]}}}, paths relative to this file's folder (kept_words.py cuts them in).
`DinoReader.BookBuilder/SayWords.cs` reads the same file with the same rules (check-audio); test_say_words.py and SayWordsTests.cs hold the same cases.
"""
import collections
import functools
import json
import os
import re
import unicodedata

LIST_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "say-words.json")
HALF_SPACE = "\u200c"
SEPARATOR = f"[ {HALF_SPACE}]?"
VOWEL_MARKS = "[\u064b-\u0652\u0670]*"
# What makes a neighbour part of the same word. Python's \w leaves combining marks out and .NET's takes them in, so both name the class: letters, digits and these marks.
MARKS = "\u0300-\u036f\u0610-\u061a\u064b-\u065f\u0670\u06d6-\u06dc\u06df-\u06e4\u06e7\u06e8\u06ea-\u06ed"
WORD_CHAR = rf"(?:[^\W_]|[{MARKS}])"


class SayWordsError(ValueError):
    """The list is missing or malformed: nothing may be recorded without it."""


Recording = collections.namedtuple("Recording", "one many")  # absolute paths: the file for one occurrence, and the files an occurrence in a longer line cycles through


def compile_run(word, only_repeated):
    """(part, run): the regex of one part of the word and of a whole run of it."""
    part = re.compile("".join(re.escape(letter) + VOWEL_MARKS for letter in word))
    repeats = "+" if only_repeated else "*"
    joined = HALF_SPACE if only_repeated else ""
    before = rf"(?<!{WORD_CHAR})" + (rf"(?<!{WORD_CHAR}{joined})" if joined else "")
    after = rf"(?!{joined}{WORD_CHAR})" + (rf"(?!{WORD_CHAR})" if joined else "")
    return part, re.compile(f"{before}{part.pattern}(?:{SEPARATOR}{part.pattern}){repeats}{after}")


class SayWord:
    def __init__(self, word, say, only_repeated, recordings=None):
        self.word = word
        self.say = say
        self.recordings = recordings or {}
        self.part, self.run = compile_run(word, only_repeated)
        self.say_part, self.say_run = compile_run(say, only_repeated)

    def apply(self, text):
        return self.run.sub(lambda run: self.part.sub(lambda _: self.say, run.group()), text)

    def spans(self, text):
        """(start, end) of every part of the word in the text, in the book spelling and in the list's `say` spelling."""
        found = set()
        for run, part in ((self.run, self.part), (self.say_run, self.say_part)):
            for match in run.finditer(text):
                found.update((match.start() + one.start(), match.start() + one.end()) for one in part.finditer(match.group()))
        return sorted(found)


@functools.lru_cache(maxsize=None)
def load(path):
    """The list by language; SayWordsError for a file that is missing, unreadable or of another shape."""
    try:
        with open(path, encoding="utf8") as f:
            base = os.path.dirname(os.path.abspath(path))
            return {language: [read_entry(entry, base) for entry in entries] for language, entries in json.load(f).items()}
    except (OSError, ValueError, TypeError, AttributeError) as error:
        raise SayWordsError(f"{path} cannot be read ({type(error).__name__}: {error})") from error


def read_entry(entry, base):
    word, say, only_repeated = entry.get("word"), entry.get("say"), entry.get("onlyRepeated", False)
    if not isinstance(word, str) or not word or not isinstance(say, str) or not say or not isinstance(only_repeated, bool) or not set(entry) <= {"word", "say", "onlyRepeated", "recordings"}:
        raise ValueError(f"{entry!r} must be a word, a say and an optional onlyRepeated (true or false) and recordings")
    return SayWord(unicodedata.normalize("NFC", word), unicodedata.normalize("NFC", say), only_repeated, read_recordings(entry.get("recordings", {}), base))


def read_recordings(recordings, base):
    """{voice: Recording}; every file must be there, or the list is unusable (a word cut in from a missing file would be silent)."""
    if not isinstance(recordings, dict):
        raise ValueError("recordings must be an object by voice")
    found = {}
    for voice, each in recordings.items():
        many = each.get("many", []) if isinstance(each, dict) else None
        if not isinstance(each, dict) or not set(each) <= {"one", "many"} or not isinstance(each.get("one"), str) or not isinstance(many, list) or not all(isinstance(m, str) for m in many):
            raise ValueError(f"the recordings of {voice!r} need a file `one` and an optional list `many`")
        paths = [os.path.join(base, name) for name in [each["one"], *many]]
        missing = [path for path in paths if not os.path.isfile(path)]
        if missing:
            raise ValueError(f"the recording {missing[0]} does not exist")
        found[voice] = Recording(paths[0], paths[1:])
    return found


def apply(text, language, path=None):
    """The text (NFC) with every listed word of the language in the spelling the voice says right."""
    text = unicodedata.normalize("NFC", text)
    for word in load(path or LIST_PATH).get(language, []):
        text = word.apply(text)
    return text


def find_words(text, language, path=None):
    """(the text as NFC, [(start, end, SayWord)] of every part of a listed word in it, by position); the positions are in that NFC text."""
    text = unicodedata.normalize("NFC", text)
    found, taken = [], []
    for word in load(path or LIST_PATH).get(language, []):
        for start, end in word.spans(text):
            if not any(start < other_end and other_start < end for other_start, other_end in taken):
                taken.append((start, end))
                found.append((start, end, word))
    return text, sorted(found, key=lambda one: one[0])


def say_of(text, language):
    """What to send instead of the book text, or "" when no listed word is in it (the line then keeps its clip name)."""
    said = apply(text, language)
    return said if said != unicodedata.normalize("NFC", text) else ""
