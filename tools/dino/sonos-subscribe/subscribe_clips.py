"""Slice 439 C3, words of Slice 771 D3: renders the 22 spoken "you need Dino Plus, you can get it in the Dino app" clips for the Sonos media route and uploads them to R2.

  python tools/dino/sonos-subscribe/subscribe_clips.py render [--lang fa] [--dry-run] [--out artifacts/sonos-subscribe]
  python tools/dino/sonos-subscribe/subscribe_clips.py upload [--lang fa] [--dry-run] [--out artifacts/sonos-subscribe]

The texts are `SUBSCRIBE_MESSAGES` in `worker/sonos-labels.ts` (read from that file, so the clip and the text cannot drift).
`render` speaks each text with the apps' narrator voice (Gemini TTS through tools/dino/premade-audio, the voice and style of a book's
`audio-cast.json` narrator, plus the apps' accent line for Farsi) and encodes an AAC `.m4a`; a clip that already exists is kept (so a rerun after a
partial failure does not respend Gemini requests; after a text fix, delete that language's `subscribe-<lang>.m4a` and render again). `upload` puts each clip in R2 as
`dinoreader/sonos/subscribe-<language>.m4a` in the bucket `readthestupidtext-downloads` (the Worker's DOWNLOADS binding) with `wrangler r2 object put --remote`.
Neither step runs from CI or an agent run: the render sends requests to Gemini (key GEMINI_API_KEY, see premade-audio/README.md) and the upload writes to production R2.
`--dry-run` lists what would be done and sends or writes nothing.
"""
import argparse
import json
import os
import re
import shutil
import signal
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(HERE, "..", "premade-audio"))

LABELS_PATH = os.path.join(REPO_ROOT, "worker", "sonos-labels.ts")
DEFAULT_OUT = os.path.join(REPO_ROOT, "artifacts", "sonos-subscribe")
MESSAGES_START = "export const SUBSCRIBE_MESSAGES"
ENTRY = re.compile(r'^\s*([a-z]{2}):\s*"((?:[^"\\]|\\.)*)",?\s*$')
NARRATOR_VOICE = "Hali"  # the narrator of content/dino/<book>/audio-cast.json
NARRATOR_STYLE = "warm, gentle, expressive storyteller voice for young children"
BUCKET = "readthestupidtext-downloads"
KEY_PREFIX = "dinoreader/sonos/subscribe-"
CONTENT_TYPE = "audio/mp4"
WRANGLER_TIMEOUT_SECONDS = 180
STOP_CODES = (401, 403, 429)  # a bad key or a quota: every further language would fail the same way
LANGUAGES = "en ar da de es fa fi fr hi it ja ko nb nl pl pt ro ru sv tr uk zh".split()


def parse_messages(ts_text):
    """The language -> text table of SUBSCRIBE_MESSAGES in sonos-labels.ts."""
    lines = ts_text.splitlines()
    start = next((i for i, line in enumerate(lines) if line.startswith(MESSAGES_START)), None)
    if start is None:
        raise ValueError("SUBSCRIBE_MESSAGES not found")
    messages = {}
    for line in lines[start + 1:]:
        if line.startswith("}"):
            break
        match = ENTRY.match(line)
        if match:
            messages[match.group(1)] = json.loads(f'"{match.group(2)}"')
        elif line.strip() and not line.strip().startswith("//"):
            raise ValueError(f"cannot read this SUBSCRIBE_MESSAGES line: {line.strip()[:60]}")
    if not messages:
        raise ValueError("SUBSCRIBE_MESSAGES holds no messages")
    return messages


def require_all_languages(messages):
    """Every language the Worker serves must be in the table (a wrapped or mistyped line must not drop one silently)."""
    absent = [k for k in LANGUAGES if k not in messages]
    if absent:
        raise ValueError("SUBSCRIBE_MESSAGES has no text for " + ", ".join(absent))


def clip_path(out, language):
    return os.path.join(out, f"subscribe-{language}.m4a")


def r2_key(language):
    return f"{KEY_PREFIX}{language}.m4a"


def upload_command(language, path):
    """The wrangler command that puts one clip in R2 (run from the repo root, where wrangler.jsonc is)."""
    return ["npx", "wrangler", "r2", "object", "put", f"{BUCKET}/{r2_key(language)}", "--file", path, "--content-type", CONTENT_TYPE, "--remote"]


def chosen(messages, language):
    if language and language not in messages:
        raise ValueError(f"no message for language {language!r} (have {', '.join(sorted(messages))})")
    return {language: messages[language]} if language else messages


def styled(language):
    """The narrator style plus the language's accent line, as the apps do (audio_cast.ACCENTS, e.g. fa)."""
    import audio_cast
    accent = audio_cast.ACCENTS.get(language)
    return f"{NARRATOR_STYLE}{audio_cast.ACCENT_JOINER}{accent}" if accent else NARRATOR_STYLE


def render_one(adapter, encode, ffmpeg, language, text, out, fatal=None):
    """Renders one clip; `fatal`, when given, gets the language appended on a quota or auth failure (the caller stops the loop)."""
    target = clip_path(out, language)
    if os.path.isfile(target):
        print(f"kept {target}", flush=True)
        return True
    base = os.path.join(out, f"subscribe-{language}")
    result = adapter.render(text, NARRATOR_VOICE, base, styled(language))
    if result.status != "ok":
        print(f"FAILED {language}: {result.detail}", flush=True)
        if fatal is not None and (result.daily_limit or result.code in STOP_CODES):
            fatal.append(language)
        return False
    try:
        encode.to_m4a(ffmpeg, result.path, target)
    except encode.EncodeError as error:
        print(f"FAILED {language}: {error}", flush=True)
        return False
    finally:
        if os.path.isfile(result.path):
            os.remove(result.path)
    print(f"rendered {target}", flush=True)
    return True


def run_render(messages, out, dry_run):
    todo = {k: v for k, v in messages.items() if not os.path.isfile(clip_path(out, k))}
    print(f"{len(todo)} of {len(messages)} clips to render into {out} ({len(todo)} Gemini requests)", flush=True)
    if dry_run:
        for language, text in todo.items():
            print(f"  would render {language}: {text}")
        return 0
    import encode
    from adapter_gemini import Gemini
    ffmpeg = encode.find_ffmpeg()
    if not ffmpeg:
        print("stopped: ffmpeg not found (PATH or $FFMPEG)")
        return 2
    adapter = Gemini()
    if adapter.missing():
        print("skipped: no key (" + ", ".join(adapter.missing()) + ")")
        return 2
    os.makedirs(out, exist_ok=True)
    return render_all(adapter, encode, ffmpeg, messages, out)


def render_all(adapter, encode, ffmpeg, messages, out):
    failed, fatal, left = [], [], []
    for language, text in messages.items():
        if fatal:
            left.append(language)
        elif not render_one(adapter, encode, ffmpeg, language, text, out, fatal):
            failed.append(language)
    if fatal:
        print("stopped: quota or key problem at " + fatal[0] + "; not tried: " + (", ".join(left) or "none"), flush=True)
    print("failed: " + ", ".join(failed) if failed else "all rendered", flush=True)
    return 1 if failed else 0


def unusable_clips(messages, out):
    """Languages whose clip is missing, and those whose clip is empty."""
    paths = {k: clip_path(out, k) for k in messages}
    missing = [k for k, p in paths.items() if not os.path.isfile(p)]
    empty = [k for k, p in paths.items() if k not in missing and os.path.getsize(p) == 0]
    return missing, empty


def kill_tree(process):
    """Stops the process and everything it started (npx -> node -> wrangler), so a timed-out put cannot finish later and overwrite a newer upload."""
    if os.name == "nt":
        subprocess.run(["taskkill", "/T", "/F", "/PID", str(process.pid)], capture_output=True)
    else:
        os.killpg(process.pid, signal.SIGKILL)


def run_wrangler(command):
    """Runs the command (no shell: npx is resolved to npx.cmd on Windows) and returns its exit code; on a timeout kills the whole process tree, then raises TimeoutExpired."""
    resolved = [shutil.which(command[0]) or command[0]] + command[1:]
    group = {} if os.name == "nt" else {"start_new_session": True}
    with subprocess.Popen(resolved, cwd=REPO_ROOT, **group) as process:
        try:
            return process.wait(timeout=WRANGLER_TIMEOUT_SECONDS)
        except subprocess.TimeoutExpired:
            kill_tree(process)
            raise


def put_clip(language, out):
    """True when wrangler put the clip; a timeout or a missing npx is a failed upload, not a traceback."""
    command = upload_command(language, clip_path(out, language))
    print("running: " + " ".join(command), flush=True)
    try:
        return run_wrangler(command) == 0
    except (subprocess.TimeoutExpired, OSError) as error:
        print(f"{type(error).__name__}: {error}", flush=True)
        return False


def run_upload(messages, out, dry_run):
    missing, empty = unusable_clips(messages, out)
    if missing:
        print("stopped: no clip for " + ", ".join(missing) + " (run render first)")
        return 2
    if empty:
        print("stopped: empty clip for " + ", ".join(empty) + " (delete it and run render again)")
        return 2
    done = []
    for language in messages:
        if dry_run:
            print("would run: " + " ".join(upload_command(language, clip_path(out, language))), flush=True)
        elif put_clip(language, out):
            done.append(language)
        else:
            print(f"FAILED upload {language}; stopped. Uploaded so far: " + (", ".join(done) or "none"))
            return 1
    return 0


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("step", choices=["render", "upload"])
    parser.add_argument("--lang", help="one language code instead of all 22")
    parser.add_argument("--out", default=DEFAULT_OUT)
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args(argv)
    try:
        with open(LABELS_PATH, encoding="utf8") as f:
            table = parse_messages(f.read())
        if not args.lang:
            require_all_languages(table)
        messages = chosen(table, args.lang)
    except ValueError as error:  # includes json.JSONDecodeError
        print(f"stopped: {error}")
        return 2
    run = run_render if args.step == "render" else run_upload
    return run(messages, args.out, args.dry_run)


if __name__ == "__main__":
    sys.exit(main())
