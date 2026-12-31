"""Shared adapter plumbing (Slice 246) of a TTS service (today only Gemini): its key, the cache tag of its settings, and the injectable transport (default: urllib) batch.py sends through.

An adapter cannot render by itself: every request goes through the Batch API (batch.py), at half the price (Slice 787).
"""
import hashlib
import os
import urllib.error
import urllib.request
from dataclasses import dataclass, field

STATUS_OK = "ok"

SECRETS_FILE_ENV = "PREMADE_AUDIO_SECRETS"
DEFAULT_SECRETS_FILE = "D:/secrets/readthestupidtext/secrets.env"  # the repo's folder in the secrets store (manage-secrets)
TIMEOUT_SECONDS = 120
USER_AGENT = "ReadTheStupidText-premade-audio/1.0"
ERROR_BODY_CHARS = 500
PROBE_TEXT = "settings probe text for the cache tag"
TAG_CHARS = 8
TEXT_BODY_STARTS = (b"<", b"{", b"[")  # real wav/mp3/ogg/flac data never starts with these


class HttpError(RuntimeError):
    """A vendor HTTP error. The message starts "HTTP <code> <reason>:" and carries the first characters of the body."""

    def __init__(self, code, message):
        super().__init__(message)
        self.code = code


@dataclass
class Request:
    url: str
    headers: dict
    body: bytes
    method: str = "POST"


@dataclass
class Audio:
    data: bytes
    extension: str = field(default="wav")


def read_secrets_file(path):
    """KEY=VALUE lines of the secrets file (comments and blanks ignored); an absent file is an empty dict."""
    values = {}
    if not os.path.isfile(path):
        return values
    with open(path, encoding="utf8") as f:
        for line in f:
            line = line.strip()
            if line and not line.startswith("#") and "=" in line:
                name, _, value = line.partition("=")
                values[name.strip()] = value.strip().strip('"').strip("'")
    return values


def lookup(name, environ=None):
    """The value of `name`: the environment first, then the secrets file (see secrets_path)."""
    environ = os.environ if environ is None else environ
    if environ.get(name):
        return environ[name]
    return read_secrets_file(secrets_path(environ)).get(name, "")


def secrets_path(environ=None):
    """The secrets file searched: $PREMADE_AUDIO_SECRETS, else D:/secrets/readthestupidtext/secrets.env."""
    environ = os.environ if environ is None else environ
    return environ.get(SECRETS_FILE_ENV, DEFAULT_SECRETS_FILE)


def http_send(request):
    """The real transport: returns (response bytes, content type). Never used by tests. An HTTP error raises HttpError with the vendor's response body in the message."""
    headers = {"User-Agent": USER_AGENT, **request.headers}
    req = urllib.request.Request(request.url, data=request.body, headers=headers, method=request.method)
    try:
        with urllib.request.urlopen(req, timeout=TIMEOUT_SECONDS) as response:  # noqa: S310 - https vendor URLs only
            return response.read(), response.headers.get("Content-Type", "")
    except urllib.error.HTTPError as error:
        raise http_error(error) from error


def http_error(error):
    body = error.read()[:ERROR_BODY_CHARS * 4].decode("utf8", errors="replace")
    return HttpError(error.code, f"HTTP {error.code} {error.reason}: {body[:ERROR_BODY_CHARS]}")


def audio_problem(audio):
    """Why these bytes are not audio (empty, or an HTML/JSON/text error page sent with status 200), else ''."""
    data = audio.data
    if not data:
        return "empty audio body"
    if data.lstrip()[:1] in TEXT_BODY_STARTS:
        return "body looks like text (HTML/JSON error), not audio"
    return ""


class Adapter:
    """Subclasses set `name`, `key_env` and implement `settings_request`."""
    name = ""
    key_env = ""

    def __init__(self, environ=None, transport=None):
        self.environ = environ
        self.transport = transport or http_send

    def key(self):
        return lookup(self.key_env, self.environ)

    def missing(self):
        """Names of the env vars that are required and unset."""
        return [] if self.key() else [self.key_env]

    def settings_tag(self, voice, style=""):
        """A short tag of everything that shapes the audio besides the text (URL, headers, model, style, voice): the hash of a request built for a fixed probe text,
        so a changed model, voice or style changes the clip cache key."""
        request = self.settings_request(PROBE_TEXT, voice, style)
        return hashlib.sha256(request.url.encode("utf8") + repr(sorted(request.headers.items())).encode("utf8") + request.body).hexdigest()[:TAG_CHARS]

    def settings_request(self, text, voice, style=""):
        """The request `settings_tag` hashes. It is never sent."""
        raise NotImplementedError
