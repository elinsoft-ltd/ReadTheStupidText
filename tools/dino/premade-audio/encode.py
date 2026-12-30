"""WAV to AAC `.m4a` with ffmpeg, leading and trailing silence trimmed (Slice 246 A4).

The encoder is ffmpeg's native `aac` (in every ffmpeg build; found on PATH, or named by $FFMPEG). Speech at 24 kHz mono 48 kb/s is about 6 KB a second.
Silence is cut at both ends (the second pass runs on the reversed audio) but a short pad is kept, so clips join without a gap and without a clipped consonant.
A song (Slice 770) also gets its volume matched and its sample rate set, and is read back with ffprobe before it is kept.
"""
import json
import os
import re
import shutil
import subprocess

FFMPEG_ENV = "FFMPEG"
CODEC = "aac"
BITRATE = "48k"
CHANNELS = "1"
EXTENSION = "m4a"
THRESHOLD_DB = "-50dB"
PAD_SECONDS = "0.05"
TRIM_FILTER = (
    f"silenceremove=start_periods=1:start_threshold={THRESHOLD_DB}:start_silence={PAD_SECONDS},areverse,"
    f"silenceremove=start_periods=1:start_threshold={THRESHOLD_DB}:start_silence={PAD_SECONDS},areverse"
)
TIMEOUT_SECONDS = 120
MIN_CLIP_SECONDS = 0.1  # a shorter result is an empty or silent clip, never a spoken sentence
MIN_SOUND_CLIP_SECONDS = 0.03  # an animal sound word ("Oink!") can be this short and still be real; only an empty result is silent
DURATION = re.compile(r"Duration: (\d+):(\d+):(\d+(?:\.\d+)?)")
FFPROBE_ENV = "FFPROBE"
SPEECH_FORMAT = (CODEC, 24000, int(CHANNELS))  # codec, sample rate, channels of a clip made from Gemini's WAV
MONO_FILTER = "aformat=channel_layouts=mono"
LIMIT_FILTER = "alimiter=limit=0.95:level=disabled"  # level off: it would raise the matched volume again
LOUDNESS = re.compile(r"I:\s+(-?[\d.]+) LUFS")
SILENT_LUFS = -60.0  # ebur128 reports -70 for silence


class EncodeError(RuntimeError):
    pass


class SilentClipError(EncodeError):
    """The vendor returned audio with no speech in it: retrying the sentence is right (unlike a broken ffmpeg)."""


def find_ffmpeg(environ=None):
    """The ffmpeg to use ($FFMPEG, else PATH), or None."""
    environ = os.environ if environ is None else environ
    return environ.get(FFMPEG_ENV) or shutil.which("ffmpeg")


def find_ffprobe(ffmpeg, environ=None):
    """The ffprobe to use, found as ListenTrack.cs does: $FFPROBE, else the one beside the ffmpeg in use, else PATH; None when there is none."""
    environ = os.environ if environ is None else environ
    beside = os.path.join(os.path.dirname(ffmpeg), "ffprobe" + os.path.splitext(ffmpeg)[1])
    return environ.get(FFPROBE_ENV) or (beside if os.path.isfile(beside) else shutil.which("ffprobe"))


def command(ffmpeg, wav_path, out_path):
    return [ffmpeg, "-hide_banner", "-loglevel", "error", "-y", "-i", wav_path, "-af", TRIM_FILTER,
            "-c:a", CODEC, "-b:a", BITRATE, "-ac", CHANNELS, "-movflags", "+faststart", out_path]


def duration_seconds(ffmpeg, path):
    """The length of an audio file read from ffmpeg's banner; 0.0 when it has none (an empty file reports N/A)."""
    probe = subprocess.run([ffmpeg, "-hide_banner", "-i", path], capture_output=True, text=True, timeout=TIMEOUT_SECONDS, check=False)
    found = DURATION.search(probe.stderr)
    return int(found.group(1)) * 3600 + int(found.group(2)) * 60 + float(found.group(3)) if found else 0.0


def to_m4a(ffmpeg, wav_path, out_path, min_seconds=MIN_CLIP_SECONDS):
    """Encodes `wav_path` to `out_path` (.m4a); raises EncodeError with ffmpeg's message (SilentClipError when less than `min_seconds` is left). Writes a temp name first so a failure leaves no half clip."""
    temp = out_path + ".part." + EXTENSION
    try:
        run_encode(ffmpeg, wav_path, temp)
        if duration_seconds(ffmpeg, temp) < min_seconds:
            raise SilentClipError("the clip is silent or empty after trimming")
    except subprocess.TimeoutExpired as error:
        remove_quietly(temp)
        raise EncodeError(f"ffmpeg did not finish within {TIMEOUT_SECONDS} s") from error
    except EncodeError:
        remove_quietly(temp)
        raise
    os.replace(temp, out_path)


def run_tool(command_line, path):
    """Runs ffmpeg or ffprobe on `path`; raises EncodeError when it fails or hangs."""
    try:
        done = subprocess.run(command_line, capture_output=True, encoding="utf8", errors="replace", timeout=TIMEOUT_SECONDS, check=False)
    except subprocess.TimeoutExpired as error:
        raise EncodeError(f"{path}: {command_line[0]} did not finish within {TIMEOUT_SECONDS} s") from error
    if done.returncode != 0:
        raise EncodeError(f"{path} cannot be read as audio: {done.stderr.strip()[-300:]}")
    return done


def loudness(ffmpeg, path):
    """The integrated loudness in LUFS of the file as a mono clip."""
    done = run_tool([ffmpeg, "-hide_banner", "-nostats", "-i", path, "-vn", "-af", f"{MONO_FILTER},ebur128=framelog=quiet", "-f", "null", "-"], path)
    found = LOUDNESS.findall(done.stderr)
    if not found:
        raise EncodeError(f"{path} has no sound to measure")
    return float(found[-1])


def audio_format(ffprobe, path):
    """(codec, sample rate, channels) of a clip."""
    done = run_tool([ffprobe, "-v", "error", "-select_streams", "a:0", "-show_entries", "stream=codec_name,sample_rate,channels", "-of", "json", path], path)
    streams = json.loads(done.stdout).get("streams")
    if not streams:
        raise EncodeError(f"{path} has no audio in it")
    return streams[0]["codec_name"], int(streams[0]["sample_rate"]), int(streams[0]["channels"])


def song_to_m4a(ffmpeg, ffprobe, path, out_path, target_lufs, wanted=SPEECH_FORMAT):
    """Slice 770: a downloaded song as a clip: silence trimmed, volume moved to `target_lufs`, in the `wanted` format of the clips it is joined with. Nothing is left at `out_path` unless the
    result reads back in that format (SilentClipError for a silent song, EncodeError for a file that is not audio)."""
    level = loudness(ffmpeg, path)
    if level <= SILENT_LUFS:
        raise SilentClipError(f"{path} is silent")
    _, rate, channels = wanted
    filters = f"{MONO_FILTER},{TRIM_FILTER},volume={target_lufs - level:.2f}dB,{LIMIT_FILTER}"
    temp = out_path + ".part." + EXTENSION
    try:
        run_tool([ffmpeg, "-hide_banner", "-loglevel", "error", "-y", "-i", path, "-vn", "-af", filters, "-c:a", CODEC, "-b:a", BITRATE, "-ar", str(rate), "-ac", str(channels),
                  "-movflags", "+faststart", temp], path)
        if duration_seconds(ffmpeg, temp) < MIN_CLIP_SECONDS:
            raise SilentClipError(f"{path} is silent or empty after trimming")
        made = audio_format(ffprobe, temp)
        if made != wanted:
            raise EncodeError(f"the clip made from {path} is {made}, the other clips are {wanted}")
        os.replace(temp, out_path)
    finally:
        remove_quietly(temp)


def remove_quietly(path):
    if os.path.isfile(path):
        os.remove(path)


def run_encode(ffmpeg, wav_path, temp):
    done = subprocess.run(command(ffmpeg, wav_path, temp), capture_output=True, text=True, timeout=TIMEOUT_SECONDS, check=False)
    if done.returncode != 0 or not os.path.isfile(temp) or os.path.getsize(temp) == 0:
        raise EncodeError(f"ffmpeg failed ({done.returncode}): {done.stderr.strip()[:300]}")

