"""One run at a time per output folder."""
import os

LOCK_NAME = ".run.lock"


class RunLocked(RuntimeError):
    """Another run holds the output folder."""


class RunLock:
    """An exclusive OS lock on `<out>/.run.lock` for the life of a run, so two runs never share one state file and manifest. The OS drops it when the process
    dies, so a crash leaves nothing to clean up."""

    def __init__(self, out_root):
        self.path = os.path.join(out_root, LOCK_NAME)
        self.handle = None

    def __enter__(self):
        os.makedirs(os.path.dirname(os.path.abspath(self.path)), exist_ok=True)
        self.handle = open(self.path, "a+b")
        try:
            lock_file(self.handle)
        except OSError as error:
            self.handle.close()
            raise RunLocked(f"another run is using {os.path.dirname(self.path)} (lock {self.path})") from error
        return self

    def __exit__(self, *_):
        unlock_file(self.handle)
        self.handle.close()


def lock_file(handle):
    if os.name == "nt":
        import msvcrt
        msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
    else:
        import fcntl
        fcntl.flock(handle.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)


def unlock_file(handle):
    if os.name == "nt":
        import msvcrt
        handle.seek(0)
        msvcrt.locking(handle.fileno(), msvcrt.LK_UNLCK, 1)
    else:
        import fcntl
        fcntl.flock(handle.fileno(), fcntl.LOCK_UN)
