"""The words the Gemini voice says wrong and the spelling it is asked to read instead (Slice 784): `say-words.json`, per language a list of {"word", "say", "onlyRepeated"?}.

A match is a run of the whole word, once or repeated, joined by one space, a half-space or nothing, with any vowel marks inside; every part is replaced, the separators stay. A letter, digit or
mark next to the run means no match. `onlyRepeated` needs two parts or more, and a part joined by a half-space to another word does not count.
`DinoReader.BookBuilder/SayWords.cs` reads the same file with the same rules (check-audio); test_say_words.py and SayWordsTests.cs hold the same cases.
"""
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


class SayWord:
    def __init__(self, word, say, only_repeated):
        self.say = say
        self.part = re.compile("".join(re.escape(letter) + VOWEL_MARKS for letter in word))
        repeats = "+" if only_repeated else "*"
        joined = HALF_SPACE if only_repeated else ""
        before = rf"(?<!{WORD_CHAR})" + (rf"(?<!{WORD_CHAR}{joined})" if joined else "")
        after = rf"(?!{joined}{WORD_CHAR})" + (rf"(?!{WORD_CHAR})" if joined else "")
        self.run = re.compile(f"{before}{self.part.pattern}(?:{SEPARATOR}{self.part.pattern}){repeats}{after}")

    def apply(self, text):
        return self.run.sub(lambda run: self.part.sub(lambda _: self.say, run.group()), text)


@functools.lru_cache(maxsize=None)
def load(path):
    """The list by language; SayWordsError for a file that is missing, unreadable or of another shape."""
    try:
        with open(path, encoding="utf8") as f:
            return {language: [read_entry(entry) for entry in entries] for language, entries in json.load(f).items()}
    except (OSError, ValueError, TypeError, AttributeError) as error:
        raise SayWordsError(f"{path} cannot be read ({type(error).__name__}: {error})") from error


def read_entry(entry):
    word, say, only_repeated = entry.get("word"), entry.get("say"), entry.get("onlyRepeated", False)
    if not isinstance(word, str) or not word or not isinstance(say, str) or not say or not isinstance(only_repeated, bool) or not set(entry) <= {"word", "say", "onlyRepeated"}:
        raise ValueError(f"{entry!r} must be a word, a say and an optional onlyRepeated (true or false)")
    return SayWord(unicodedata.normalize("NFC", word), unicodedata.normalize("NFC", say), only_repeated)


def apply(text, language, path=None):
    """The text (NFC) with every listed word of the language in the spelling the voice says right."""
    text = unicodedata.normalize("NFC", text)
    for word in load(path or LIST_PATH).get(language, []):
        text = word.apply(text)
    return text


def say_of(text, language):
    """What to send instead of the book text, or "" when no listed word is in it (the line then keeps its clip name)."""
    said = apply(text, language)
    return said if said != unicodedata.normalize("NFC", text) else ""
