"""Render many books' spoken clips in one Gemini batch round (Slice 637).

    python tools/dino/premade-audio/render_all.py [--books a,b|all] [--langs all|fa,de,...] [--dry-run] [--no-book-steps]

For every chosen book and language it dumps the sentences (BookBuilder `dump-sentences`), finds the misses with the existing cache check and prints one plan. Then ONE submit phase puts every
book-language's misses into Batch API jobs (at most --max-jobs alive at once; the rest go in as jobs finish), and ONE wait phase polls all jobs together: as each job ends its clips are written,
encoded and recorded in its book-language's manifest, without waiting for the other books. The submitted jobs are kept in one run-level state file (render-all-state.json) before polling, so a rerun
polls them and submits nothing twice. After the wait, the book steps run once for the books that changed: build-listen-all, check-audio, stamp (version + 1), build, check.

Failure rules are BatchRunner's: a failed or silent key stays a miss, 400/401/403 stops with exit 4, 404/410 drops the job, --wait-minutes ends with exit 8 and the state kept.
"""
import argparse
import json
import os
import subprocess
import sys
import tempfile
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import audio_cast  # noqa: E402
import batch  # noqa: E402
import encode  # noqa: E402
import generate  # noqa: E402
import pacing  # noqa: E402
from adapter_base import STATUS_OK, HttpError  # noqa: E402
from adapter_gemini import Gemini  # noqa: E402
from run_common import EXIT_AUTH, EXIT_ERRORS, EXIT_LOCKED, EXIT_NO_FFMPEG, EXIT_NO_KEY, EXIT_OK, Summary  # noqa: E402

REPO_ROOT = generate.REPO_ROOT
BUILDER_PROJECT = os.path.join(REPO_ROOT, "tools", "dino", "DinoReader.BookBuilder")
STATE_NAME = "render-all-state.json"
DEFAULT_MAX_JOBS = 100  # the vendor's concurrent batch job limit (ai.google.dev rate-limits, read 2026-12-13)
ALL = "all"
UNIT_SEPARATOR = "/"
EXIT_STEP_FAILED = 10  # a book step (build-listen-all, check-audio, stamp, build, check) failed
EXIT_UNKNOWN_BOOK = 11  # a --books stem has no cast file


def unit_name(book, language):
    return f"{book}{UNIT_SEPARATOR}{language}"


def all_books():
    """Every book folder that has an audio cast (the books that get spoken clips)."""
    return sorted(name for name in os.listdir(generate.CONTENT_ROOT) if os.path.isfile(os.path.join(generate.CONTENT_ROOT, name, generate.CAST_NAME)))


def all_languages(book):
    """The languages a book has audio for: its audio/<lang> folders, plus its translation files, plus en."""
    root = os.path.join(generate.CONTENT_ROOT, book)
    found = {"en"}
    audio = os.path.join(root, generate.AUDIO_FOLDER)
    if os.path.isdir(audio):
        found |= {name for name in os.listdir(audio) if os.path.isdir(os.path.join(audio, name))}
    translations = os.path.join(root, "translations")
    if os.path.isdir(translations):
        found |= {name[:-5] for name in os.listdir(translations) if name.endswith(".json") and name.count(".") == 1 and name != "pieces.json"}
    return sorted(found)


def choose(value, everything):
    return everything() if value == ALL else [part for part in value.split(",") if part]


def dump_with_builder(book, language, out_path):
    """BookBuilder dump-sentences for one book-language (one `dotnet run --no-build` each, after build_builder)."""
    command = ["dotnet", "run", "--no-build", "--project", BUILDER_PROJECT, "--", "dump-sentences", book, "--lang", language, "--out", out_path]
    subprocess.run(command, check=True, cwd=REPO_ROOT, stdout=subprocess.DEVNULL)


def build_builder():
    """One build of the BookBuilder, so the many dump and book-step calls after it run with --no-build."""
    subprocess.run(["dotnet", "build", BUILDER_PROJECT, "--nologo", "-v", "q"], check=True, cwd=REPO_ROOT, stdout=subprocess.DEVNULL)


class Unit:
    """One book-language: its generator, its batch runner (used for the cache check, grouping and saving results), its misses."""

    def __init__(self, book, language, sentences, generator, runner):
        self.book, self.language, self.sentences = book, language, sentences
        self.generator, self.runner = generator, runner
        self.name = unit_name(book, language)
        self.keep = {s["index"] for s in sentences}
        self.groups = runner.groups(sentences)
        self.summary = Summary()
        self.misses = []
        self.fresh = []
        self.chunks = []
        self.held = []
        self.submitted = 0
        self.changed = False


class Client:
    """The three vendor calls the round needs; the tests pass a fake with the same three methods."""

    def __init__(self, runner):
        self.runner = runner

    def submit(self, entries, display_name):
        return self.runner.submit(entries, display_name)

    def fetch(self, name):
        return batch.BatchRunner.fetch(self.runner, name)  # the class method: RenderAll points runner.fetch back at this client, so self.runner.fetch would loop

    def find(self, display_name):
        return self.runner.find_by_display_name(display_name)


def build_units(books, languages, out, dump, ffmpeg, adapter_factory, log, clock=time.monotonic, sleep=time.sleep, fmt=generate.FORMAT_M4A, chunk=batch.DEFAULT_CHUNK_REQUESTS,
                max_bytes=batch.MAX_CHUNK_BYTES, poll_seconds=batch.DEFAULT_POLL_SECONDS, wait_minutes=batch.DEFAULT_WAIT_MINUTES, readonly=False):
    units = []
    with tempfile.TemporaryDirectory() as scratch:
        for book in books:
            cast = audio_cast.load(os.path.join(generate.CONTENT_ROOT, book, generate.CAST_NAME))
            for language in languages(book):
                path = os.path.join(scratch, f"{book}-{language}.json")
                dump(book, language, path)
                _, _, sentences = generate.load_sentences(path)
                cast.check(sentences, language)
                pacer = pacing.Pacer(pacing.UsageLog(pacing.usage_path(out or generate.DEFAULT_OUT)), 0, 0, 0)
                generator = generate.Generator(adapter_factory(), cast, generate.clips_folder(out, book, language), pacer, book, language, fmt, ffmpeg, log=log, readonly=readonly)
                runner = batch.BatchRunner(generator, os.path.join(generator.folder, batch.STATE_NAME), chunk, 0, poll_seconds, wait_minutes, clock=clock, sleep=sleep, max_bytes=max_bytes)
                units.append(Unit(book, language, sentences, generator, runner))
    return units


def read_state(path):
    """{"jobs": [{name, unit, keys}], "intent": dict or None, "silent": {unit: [stem]}, "failures": {unit: {stem: n}}}. Only a missing file is empty; a bad one stops the run."""
    empty = {"jobs": [], "intent": None, "silent": {}, "failures": {}, "changed": [], "stamped": []}
    if not os.path.exists(path):
        return empty
    try:
        with open(path, encoding="utf8") as f:
            data = json.load(f)
        jobs = [batch.checked_batch(job) for job in data["jobs"]]
        if not all(isinstance(job.get("unit"), str) for job in jobs):
            raise ValueError("a job has no unit")
        intent = data.get("intent")
        if intent is not None:
            batch.checked_batch(intent, name_key="display_name")
            if not isinstance(intent.get("unit"), str):
                raise ValueError("the intent has no unit")
        return {"jobs": jobs, "intent": intent, "silent": {u: list(v) for u, v in (data.get("silent") or {}).items()},
                "failures": {u: {str(k): int(n) for k, n in v.items()} for u, v in (data.get("failures") or {}).items()},
                "changed": [str(name) for name in (data.get("changed") or [])], "stamped": [str(name) for name in (data.get("stamped") or [])]}
    except (OSError, ValueError, KeyError, TypeError, AttributeError) as error:
        raise batch.BatchStopped(f"{path} exists but cannot be read ({type(error).__name__}: {error}); it may hold batches already paid for, so nothing is submitted. Fix or move the file, then rerun",
                                 batch.EXIT_BATCH_FAILED) from error


def plan_line(unit):
    return f"{unit.name}: {len(unit.sentences)} pieces, {len(unit.fresh)} need a batch request"


def plan_text(units, max_jobs):
    """The one plan: misses per book-language, the number of jobs and the biggest job, and the phases (one submit, one wait)."""
    sizes = [len(chunk) for unit in units for chunk in unit.chunks]
    waves = -(-len(sizes) // max_jobs) if sizes else 0
    lines = [plan_line(unit) for unit in units if unit.fresh]
    lines.append(f"{len(units)} book-language(s), {sum(len(u.fresh) for u in units)} requests in {len(sizes)} job(s), biggest job {max(sizes, default=0)} requests")
    if sizes:
        lines.append(f"phase 1: submit {min(len(sizes), max_jobs)} job(s) now" + (f", the other {len(sizes) - max_jobs} as jobs finish ({waves} waves of at most {max_jobs})" if waves > 1 else ""))
        lines.append("phase 2: wait, polling every job together; each book-language is written when its own jobs finish")
    else:
        lines.append("nothing to submit or wait for")
    return lines


class RenderAll:
    def __init__(self, units, client, state_path, max_jobs=DEFAULT_MAX_JOBS, poll_seconds=batch.DEFAULT_POLL_SECONDS, wait_minutes=batch.DEFAULT_WAIT_MINUTES,
                 clock=time.monotonic, sleep=time.sleep, log=print):
        self.units = {unit.name: unit for unit in units}
        self.client = client
        self.state_path = state_path
        self.max_jobs = max(1, max_jobs)
        self.poll_seconds = poll_seconds
        self.wait_seconds = wait_minutes * batch.SECONDS_PER_MINUTE
        self.clock, self.sleep, self.log = clock, sleep, log
        self.pending = []  # [{name, unit, keys}] submitted, not finished
        self.queue = []  # [(unit, [(key, body)])] planned jobs not yet submitted
        self.intent = None
        self.foreign = []  # pending jobs of book-languages outside this run's --books/--langs: kept in the state, never polled here
        self.foreign_silent, self.foreign_failures = {}, {}
        self.changed = set()  # names of units whose clips changed and whose book steps have not run yet; kept in the state across runs
        self.stamped = set()  # books whose stamp (version + 1) already ran but whose later book steps have not all passed: a rerun must not stamp them again
        self.stopped = False  # the round ended on a BatchStopped (submit failure, pending, refused ...), not by finishing: the book steps must not run
        self.state_read = False  # until the state file was read, nothing may be written to or removed from it
        for unit in units:  # the unit runners poll and save through the shared client
            unit.runner.fetch = client.fetch

    # ---- state -----------------------------------------------------------------------------------------------------------------------

    def save_state(self):
        if not self.state_read:
            return
        silent = {name: sorted(set(unit.runner.silent)) for name, unit in self.units.items() if unit.runner.silent}
        silent.update(self.foreign_silent)
        failures = {name: dict(sorted(unit.runner.failures.items())) for name, unit in self.units.items() if unit.runner.failures}
        failures.update(self.foreign_failures)
        jobs = self.pending + self.foreign
        if not (jobs or self.intent or silent or failures or self.changed or self.stamped):
            if os.path.isfile(self.state_path):
                os.remove(self.state_path)
            return
        data = {"jobs": jobs}
        if self.intent:
            data["intent"] = self.intent
        if self.changed:
            data["changed"] = sorted(self.changed)
        if self.stamped:
            data["stamped"] = sorted(self.stamped)
        if silent:
            data["silent"] = silent
        if failures:
            data["failures"] = failures
        os.makedirs(os.path.dirname(self.state_path) or ".", exist_ok=True)
        temp = self.state_path + ".tmp"
        with open(temp, "w", encoding="utf8") as f:
            json.dump(data, f, indent=1)
        os.replace(temp, self.state_path)

    # ---- plan ------------------------------------------------------------------------------------------------------------------------

    def prepare(self):
        """Per unit: drop stale manifest entries, settle the clips that exist, then take the misses not already in a pending job. Fills self.pending, self.queue and unit.chunks."""
        state = read_state(self.state_path)
        self.state_read = True
        self.pending, self.intent = state["jobs"], state["intent"]
        self.changed = set(state["changed"])  # taken before resolve_intent: its network failure still saves the state, and must not wipe what is owed
        self.stamped = set(state["stamped"])
        self.foreign_silent, self.foreign_failures = dict(state["silent"]), dict(state["failures"])  # all of it until keep_foreign narrows it to the other book-languages
        self.resolve_intent()
        self.keep_foreign(state)
        covered = {}
        for job in self.pending:
            covered.setdefault(job["unit"], set()).update(job["keys"])
        for name, unit in self.units.items():
            self.prepare_unit(unit, state, covered.get(name, set()))
            if unit.changed:
                self.changed.add(name)
        self.save_state()

    def keep_foreign(self, state):
        """Jobs and held-back stems of book-languages this run does not cover stay in the state untouched (they are paid for); a later run that covers them polls them."""
        self.foreign = [job for job in self.pending if job["unit"] not in self.units]
        self.pending = [job for job in self.pending if job["unit"] in self.units]
        self.foreign_silent = {name: stems for name, stems in state["silent"].items() if name not in self.units}
        self.foreign_failures = {name: counts for name, counts in state["failures"].items() if name not in self.units}
        if self.foreign:
            self.log(f"{len(self.foreign)} pending job(s) of other book-languages are left alone in {self.state_path}; rerun with them in --books/--langs to collect them")

    def prepare_unit(self, unit, state, covered):
        generator, runner = unit.generator, unit.runner
        os.makedirs(generator.folder, exist_ok=True)
        if generator.manifest.drop_stale(*generator.current_identities(unit.sentences)):
            generator.manifest.save(unit.keep)
        unit.misses = runner.settle_cached(unit.groups, unit.summary)
        wanted = set(unit.misses)
        runner.silent = [stem for stem in state["silent"].get(unit.name, []) if stem in wanted]
        runner.failures = {stem: n for stem, n in state["failures"].get(unit.name, {}).items() if stem in wanted}
        unit.fresh = runner.fresh_stems(unit.misses, covered, runner.silent, runner.failures)
        unit.held = [stem for stem in unit.misses if stem in runner.silent and stem not in covered]
        unit.held += sorted(stem for stem in runner.exhausted(runner.failures) if stem in wanted and stem not in covered)
        unit.summary.held.update(unit.held)
        unit.chunks = batch.chunk_entries(runner.entries_for(unit.fresh, unit.groups), runner.chunk_requests, runner.max_bytes)
        unit.changed = bool(unit.chunks) or unit.summary.rendered > 0 or any(job["unit"] == unit.name for job in self.pending) or unit.name in self.changed

    def prepare_readonly(self):
        """The plan without a write: the misses as the cache sees them (no encode, no manifest or state change), minus what a pending job or an open intent already covers."""
        state = read_state(self.state_path)
        covered = {}
        for job in state["jobs"] + ([state["intent"]] if state["intent"] else []):
            covered.setdefault(job["unit"], set()).update(job["keys"])
        for name, unit in self.units.items():
            generator, runner = unit.generator, unit.runner
            unit.misses = sorted(stem for stem in unit.groups if not generator.has_clip(stem) and not generator.has_wav(stem))
            unit.fresh = runner.fresh_stems(unit.misses, covered.get(name, set()), state["silent"].get(name, []), state["failures"].get(name, {}))
            unit.chunks = batch.chunk_entries(runner.entries_for(unit.fresh, unit.groups), runner.chunk_requests, runner.max_bytes)

    def book_steps_done(self, books):
        """The book steps ran for these books: their units are no longer owed a stamp and build."""
        self.changed = {name for name in self.changed if name not in self.units or self.units[name].book not in books}
        self.stamped -= set(books)
        self.save_state()

    def mark_stamped(self, book):
        """The stamp of this book ran: kept in the state so a rerun after a later failed step does not bump the version again."""
        self.stamped.add(book)
        self.save_state()

    def resolve_intent(self):
        """A submit started before a kill whose answer was lost: find it by display name before anything is sent again."""
        intent = self.intent or {}
        wanted = intent.get("display_name")
        if wanted:
            try:
                name = self.client.find(wanted)
            except (HttpError, OSError, ValueError) as error:
                raise batch.BatchStopped(f"an earlier submit ({wanted}) may have gone through and the account's batch list could not be read ({error}); nothing is submitted again. "
                                         f"{batch.RESUME_HINT}", batch.EXIT_BATCH_FAILED) from error
            if name:
                self.log(f"the earlier submit {wanted} was created as {name}; polling it")
                self.pending.append({"name": name, "unit": intent["unit"], "keys": list(intent["keys"])})
            else:
                self.log(f"the earlier submit {wanted} is not in the account's batches; submitting its clips again")
        self.intent = None

    # ---- the round -------------------------------------------------------------------------------------------------------------------

    def run(self):
        """Returns the exit code; every unit's own Summary is on the unit."""
        try:
            self.prepare()
            self.queue = [(unit, chunk) for unit in self.units.values() for chunk in unit.chunks]
            self.round()
            code = EXIT_OK
        except batch.BatchStopped as stop:
            self.log(f"stopped: {stop}")
            self.stopped = True
            code = stop.exit_code
        for unit in self.units.values():
            unit.generator.manifest.save(unit.keep)
        self.save_state()
        return code or (EXIT_ERRORS if any(unit.summary.errors for unit in self.units.values()) else EXIT_OK)

    def round(self):
        """One submit phase then one wait phase: jobs go in up to max_jobs alive, and every poll round looks at all of them."""
        deadline = self.clock() + self.wait_seconds
        self.submit_wave()
        while self.pending or self.queue:
            for job in list(self.pending):
                unit = self.units[job["unit"]]
                if unit.runner.poll_one(job, unit.groups, unit.keep, unit.summary):
                    self.pending.remove(job)
                    self.save_state()
            self.submit_wave()
            if not (self.pending or self.queue):
                return
            if self.clock() + self.poll_seconds > deadline:
                names = ", ".join(job["name"] for job in self.pending)
                raise batch.BatchStopped(f"still running after {self.wait_seconds / batch.SECONDS_PER_MINUTE:g} min ({names}); {batch.RESUME_HINT}", batch.EXIT_BATCH_PENDING)
            self.sleep(self.poll_seconds)

    def submit_wave(self):
        while self.queue and len(self.pending) < self.max_jobs:  # foreign jobs are never polled here, so they do not count toward this run's cap
            unit, chunk = self.queue.pop(0)
            self.submit_one(unit, chunk)

    def submit_one(self, unit, chunk):
        display_name = unit.runner.display_name(unit.submitted + 1)
        keys = [key for key, _ in chunk]
        self.intent = {"display_name": display_name, "unit": unit.name, "keys": keys}  # written before the POST: a lost answer is found again by this name
        self.save_state()
        try:
            name = self.client.submit(chunk, display_name)
        except HttpError as error:
            refused = error.code in batch.HTTP_CODES_NO_RETRY
            self.intent = None if refused else self.intent
            self.save_state()
            if refused:
                code = batch.EXIT_BATCH_REFUSED if error.code == batch.HTTP_BAD_REQUEST else batch.EXIT_BATCH_AUTH
                raise batch.BatchStopped(f"batch submit refused, not retrying: {error}", code) from error
            raise batch.BatchStopped(f"batch submit {display_name} failed ({error}); it may have been created, so {batch.RESUME_HINT}", batch.EXIT_BATCH_FAILED) from error
        except (OSError, ValueError, KeyError) as error:
            raise batch.BatchStopped(f"batch submit {display_name} got no usable answer ({type(error).__name__}: {error}); it may have been created, "
                                     f"so the next run looks for it in the account's batches before submitting again", batch.EXIT_BATCH_FAILED) from error
        self.intent = None
        unit.submitted += 1
        self.pending.append({"name": name, "unit": unit.name, "keys": keys})
        self.save_state()
        self.log(f"submitted {name} ({unit.name}): {len(chunk)} requests")


# ---- book steps ---------------------------------------------------------------------------------------------------------------------

def builder_command(*arguments):
    return ["dotnet", "run", "--no-build", "--project", BUILDER_PROJECT, "--", *arguments]


def book_steps(changed, run_command, stamped=(), on_stamped=lambda book: None):
    """The steps after the wait, once for all changed books: build-listen-all, check-audio, stamp (version + 1), build, check. A book in `stamped` is not stamped again;
    on_stamped(book) is called as soon as a stamp succeeds. Returns [] or the failures."""
    if not changed:
        return []
    steps = [(f"build-listen-all {book}", builder_command("build-listen-all", book), None) for book in changed]
    steps.append(("check-audio", builder_command("check-audio", *changed), None))
    steps += [(f"stamp {book}", builder_command("stamp", book), book) for book in changed if book not in stamped]
    steps += [(f"build {book}", builder_command("build", book), None) for book in changed]
    steps.append(("check", builder_command("check"), None))
    failures = []
    for label, command, stamp_of in steps:
        if run_command(command) != 0:
            failures.append(label)
            break  # a later step would read the earlier one's output
        if stamp_of:
            on_stamped(stamp_of)
    return failures


def run_command(command):
    return subprocess.run(command, cwd=REPO_ROOT, check=False).returncode


def changed_books(units, done_ok, languages_of=None):
    """Books whose clips changed in this run and whose every book-language (all of the book's languages, not only this run's --langs) is in this run and complete; a book with a gap is not stamped."""
    languages_of = languages_of or all_languages
    books = sorted({unit.book for unit in units if unit.changed})
    return [book for book in books if {unit.language for unit in units if unit.book == book} >= set(languages_of(book)) and all(done_ok(unit) for unit in units if unit.book == book)]


def unit_complete(unit):
    """Complete means every clip exists: a stem held back (silent, or failed twice) is a gap here, though missing_clips with the run's summary skips it."""
    return not generate.missing_clips(unit.generator, unit.sentences, Summary()) and not unit.summary.errors


# ---- command line -------------------------------------------------------------------------------------------------------------------

def parse_args(argv):
    p = argparse.ArgumentParser(description="Render many Dino books' spoken clips in one Gemini batch round.")
    p.add_argument("--books", default=ALL, help="comma list of book stems, or all (default all)")
    p.add_argument("--langs", default=ALL, help="comma list of language codes, or all (default all)")
    p.add_argument("--out", help="scratch output root, <out>/<book>/<language>/ (default: content/dino/<book>/audio/<language>/)")
    p.add_argument("--dry-run", action="store_true", help="print the plan (misses, jobs, phases); sends nothing")
    p.add_argument("--max-jobs", type=int, default=DEFAULT_MAX_JOBS, help=f"most batch jobs alive at once (default {DEFAULT_MAX_JOBS}, the vendor limit)")
    p.add_argument("--batch-chunk", type=int, default=batch.DEFAULT_CHUNK_REQUESTS, metavar="N", help=f"most requests per job (default {batch.DEFAULT_CHUNK_REQUESTS})")
    p.add_argument("--poll-seconds", type=float, default=batch.DEFAULT_POLL_SECONDS)
    p.add_argument("--wait-minutes", type=float, default=batch.DEFAULT_WAIT_MINUTES, help=f"most minutes to wait (default {batch.DEFAULT_WAIT_MINUTES:g}); then exit {batch.EXIT_BATCH_PENDING}, state kept")
    p.add_argument("--format", choices=(generate.FORMAT_M4A, generate.FORMAT_WAV), default=generate.FORMAT_M4A)
    p.add_argument("--no-book-steps", action="store_true", help="stop after the clips: no build-listen-all, check-audio, stamp, build, check")
    return p.parse_args(argv)


def main(argv=None, dump=dump_with_builder, client_factory=Client, command_runner=run_command):
    args = parse_args(argv)
    books = choose(args.books, all_books)
    ffmpeg = encode.find_ffmpeg() if args.format == generate.FORMAT_M4A else None
    early = early_error(args, books, ffmpeg)
    if early is not None:
        return early
    if dump is dump_with_builder:
        build_builder()
    units = build_units(books, (lambda book: choose(args.langs, lambda: all_languages(book))), args.out, dump, ffmpeg, Gemini, print, fmt=args.format, chunk=args.batch_chunk,
                        poll_seconds=args.poll_seconds, wait_minutes=args.wait_minutes, readonly=args.dry_run)
    if not units:
        print("nothing to render: no book-language matches --books/--langs")
        return EXIT_OK
    if not args.dry_run and units[0].generator.adapter.missing():
        print("skipped: no key (" + ", ".join(units[0].generator.adapter.missing()) + ")", file=sys.stderr)
        return EXIT_NO_KEY
    runner = RenderAll(units, client_factory(units[0].runner), os.path.join(args.out or generate.DEFAULT_OUT, STATE_NAME), args.max_jobs, args.poll_seconds, args.wait_minutes)
    if args.dry_run:
        return dry_run(runner, units, args)
    leftovers = unit_batch_states(units)
    if leftovers:
        print("stopped: generate.py --batch left pending batches that this run would submit again (paid twice): " + ", ".join(leftovers)
              + ". Finish them with generate.py --batch for that book, or move the file, then rerun", file=sys.stderr)
        return batch.EXIT_BATCH_FAILED
    return locked_round(runner, units, args, command_runner)


def early_error(args, books, ffmpeg):
    """The checks that need no build and no network: an exit code, or None when the run may go on."""
    unknown = [book for book in books if book not in all_books()]
    if unknown:
        print(f"unknown book(s): {', '.join(unknown)}; a book needs {generate.CAST_NAME} in its content/dino folder (known: {', '.join(all_books())})", file=sys.stderr)
        return EXIT_UNKNOWN_BOOK
    if not args.dry_run and args.format == generate.FORMAT_M4A and not ffmpeg:
        print("ffmpeg was not found on PATH (set $FFMPEG to its path); rerun with --format wav to keep raw WAV clips", file=sys.stderr)
        return EXIT_NO_FFMPEG
    return None


def locked_round(runner, units, args, command_runner):
    try:
        with pacing.RunLock(args.out or generate.DEFAULT_OUT):
            return run_round(runner, units, args, command_runner)
    except pacing.RunLocked as error:
        print(str(error), file=sys.stderr)
        return EXIT_LOCKED


def unit_batch_states(units):
    """The per-book batch-state.json files (written by generate.py --batch) that still hold a batch, an open submit or are unreadable; this run does not read them."""
    found = []
    for unit in units:
        path = os.path.join(unit.generator.folder, batch.STATE_NAME)
        if not os.path.isfile(path):
            continue
        try:
            with open(path, encoding="utf8") as f:
                data = json.load(f)
            busy = bool(data.get("batches") or data.get("intent"))
        except (OSError, ValueError, AttributeError):
            busy = True
        if busy:
            found.append(path)
    return found


def dry_run(runner, units, args):
    """Reads the cache and the state file only: nothing is written, nothing is sent."""
    try:
        runner.prepare_readonly()
    except batch.BatchStopped as stop:
        print(f"stopped: {stop}")
        return stop.exit_code
    print("\n".join(plan_text(units, args.max_jobs)))
    return EXIT_OK


def run_round(runner, units, args, command_runner):
    code = runner.run()
    for unit in units:
        print(f"{unit.name}: {unit.summary.line(len(unit.sentences))}")
    if args.no_book_steps or runner.stopped:  # a batch stop shares exit code 1 with a unit error, so the flag, not the code, tells them apart
        return code
    if args.out:
        print("--out is a scratch folder: the book steps (build-listen-all, check-audio, stamp, build, check) read content/dino and are skipped")
        return code or EXIT_OK
    changed = changed_books(units, unit_complete)  # a unit error (the round finished, runner.stopped is False) still lets the complete books through; a book with a gap is not in this list
    failed = book_steps(changed, command_runner, runner.stamped, runner.mark_stamped)
    if failed:
        print(f"book step failed: {failed[0]}", file=sys.stderr)
        return EXIT_STEP_FAILED
    runner.book_steps_done(changed)
    print(f"{len(changed)} book(s) updated: {', '.join(changed) or 'none'}; one branch, one PR")
    return code or EXIT_OK


if __name__ == "__main__":
    sys.exit(main())
