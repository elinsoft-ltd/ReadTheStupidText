"""Gemini TTS, single speaker: the model, the key and the cache tag. Doc (read 2026-11-03): https://aistudio.google.com/docs/speech-generation. The language is auto-detected from the
text; the delivery goes in `speech_metadata.style` on the text part. Requests are sent by batch.py only (Slice 787)."""
import io
import json
import wave

from adapter_base import Adapter, Request

TAG_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"  # part of the hash in every recorded clip's file name: changing it renames (and re-records) them all. Nothing is sent to it
MODEL = "gemini-3.8-flash-tts"
BATCH_BASE = "https://generativelanguage.googleapis.com/v1beta"  # Batch API (batch.py): models/<model>:batchGenerateContent, then GET <batch name>
RIFF_MAGIC = b"RIFF"
RIFF_MAGIC_LENGTH = len(RIFF_MAGIC)
PCM_CHANNELS = 1
PCM_SAMPLE_BYTES = 2
PCM_RATE = 24000


class Gemini(Adapter):
    name = "gemini-tts"
    key_env = "GEMINI_API_KEY"

    def settings_request(self, text, voice, style=""):
        """Kept byte for byte as it was when the shipped clips were named (test_the_tag_of_the_recorded_clips_never_moves)."""
        part = {"type": "text", "text": text}
        if style:
            part["annotations"] = [{"type": "speech_metadata", "style": style}]
        body = {"model": MODEL, "input": [{"type": "user_input", "content": [part]}],
                "response_format": {"type": "audio"}, "generation_config": {"speech_config": [{"voice": voice}]}}
        return Request(TAG_URL, {"x-goog-api-key": "", "Content-Type": "application/json"}, json.dumps(body, ensure_ascii=False).encode("utf8"))


def wav_bytes(data):
    """The audio as a playable WAV: data that already has a RIFF header is kept, raw 24 kHz mono s16le PCM is wrapped."""
    if data[:RIFF_MAGIC_LENGTH] == RIFF_MAGIC:
        return data
    out = io.BytesIO()
    with wave.open(out, "wb") as w:
        w.setnchannels(PCM_CHANNELS)
        w.setsampwidth(PCM_SAMPLE_BYTES)
        w.setframerate(PCM_RATE)
        w.writeframes(data)
    return out.getvalue()
