"""Names shared by generate.py and batch.py: the run summary, exit codes and outcome markers.

They live here so batch.py never imports generate.py: run as a script, generate.py is `__main__`, and a second import of it would create a second copy of every class.
"""

FORMAT_WAV = "wav"
OUTCOME_SILENT = "silent-clip"  # a clip that failed the silence check: recorded, the run goes on
EXIT_OK = 0
EXIT_ERRORS = 1  # sentences failed, or a clip is missing at the end
EXIT_NO_FFMPEG = 2
EXIT_NO_KEY = 3
EXIT_ENCODE = 5  # ffmpeg failed or hung (the vendor WAV is kept and encoded on the next run, with no new request)
EXIT_LOCKED = 7  # another run is using the output folder; 4, 8 and 9 are batch.py's


class Summary:
    def __init__(self):
        self.rendered = 0
        self.cached = 0
        self.stopped = ""
        self.exit_code = EXIT_OK
        self.errors = []
        self.held = set()  # stems held back by an earlier run (silent, or failed in several batch results): the only missing clips a rerun may exit 0 with
        self.notes = []  # things to tell the user that are not failures (clips held back by an earlier run): they do not change the exit code

    def stop(self, reason, exit_code):
        self.stopped = reason
        self.exit_code = exit_code

    def line(self, total):
        text = f"{self.rendered} rendered, {self.cached} already had a clip, {total - self.rendered - self.cached} left"
        return text + (f"; stopped: {self.stopped}" if self.stopped else "")
