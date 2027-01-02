using DinoReader.BookBuilder;

// The Dino book builder (Slice 157, Decision 162): content/dino/<stem>/ in, .dino packages and artifacts/store/<id>/ out.
const string OutFlag = "--out";
const string KeepVersionFlag = "--keep-version";
const string ForceFlag = "--force";
const string LiveFlag = "--live";
const string LangFlag = "--lang";
const string ClipsFlag = "--clips";
const string VerdictFlag = "--verdict";
const string StageFlag = "--stage";
const string ReaderFlag = "--reader";
const string VersionFlag = "--version";
const string PacksFlag = "--packs";
const string PackageFlag = "--package";
const string ExactFlag = "--exact";
const string Usage = """
    usage: DinoReader.BookBuilder <command> [<stem>...]
      build [<stem>...] [--out <folder>] [--live <file>]   write artifacts/store/<id>/ for each book and rewrite committed starters whose content changed;
                                           --live (publish-store) is the live store's id to {version, contentHash}, so a changed store book is built as live + 1, and each store book is
                                           validated first: an invalid one is skipped and named, the valid ones are built, and the exit code is 2
      check [<stem> --stage text|pictures|audio]   fail when a starter changed without a version bump or is stale, or a store book does not build
      stamp [<stem>...] [--keep-version]   raise the version of changed starters and store their content hash (store books need none); --keep-version is for one-off seeding only
      dump-pieces [<stem>...]              write translations/pieces.json (the texts a book needs translated)
      dump-sentences <stem> --lang <code> [--out <file>]   print every piece the app reads aloud for a store book or a bundled starter in a language (index, highlight sentence, spoken text, speaker, narrator) as JSON, for tools/dino/premade-audio
      build-audio <stem> --lang <code> [--clips <folder>] [--out <folder>]   pack the clips folder (default content/dino/<stem>/audio/<code>, fetch it first: node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/<stem>/audio/<code>/**"; manifest.json v3 + its clips) into artifacts/store/<id>/audio-<code>-v<n>.zip and record
                                           the pack in the book's audio-cast.json (audioPacks); the version rises only when the content hash changes; the next build lists it in meta.json
      build-listen <stem> --lang <code>[,<code>...]   on the PC, after build-audio (Slice 281, 409): join the pack's clips in the app's read order, 150 ms between sentences and 900 ms at a page turn, into
                                           content/dino/<stem>/audio/<code>/listen-<code>-v<n>.m4a beside the clips (push it with content.mjs push; AAC mono 48 kb/s, ffmpeg from $FFMPEG or the PATH; a missing clip, or clips that no longer match the pack record, fails)
                                           and record its length in audio-cast.json; the next build lists it in meta.json. CI never builds a track: check-audio fails a missing one
      build-listen-all [<stem>...] [--force]   on the PC (Slice 409): build-audio then build-listen for every language of every book (or the named ones); the repeatable step before pushing tracks. A language whose track is current is skipped (no new file in the store); --force rebuilds all
      stage-listen <stem> --lang <code>[,<code>...] [--clips <folder>] [--out <folder>]   CI (Slice 409): copy the committed, pulled track of each language into artifacts/store/<id>/ for the upload; no ffmpeg
      join-audio [<stem>...]             rewrite the Persian and Arabic audio manifests to the speaker-first join the app builds as it translates (Slice 280), from the clips already there (no recording, no
                                           translation); fails and writes nothing for a manifest if any piece the app reads would have no clip. Run build-audio for each book and language afterwards to raise the pack's version
      speaker-first-lines [<stem>...]    write, in each book's fa.json and ar.json, one whole speaker-first entry for every dialogue line (Slice 491: «X گفت: «...»», the key is the line's source pieces joined with " ‖ "), from the piece entries and the
                                           join; piece entries stay untouched (no clip text changes). Lists lines the join leaves quote first for a human (exit 1). Run it after writing or changing a Persian or Arabic table
      check-speaker-first [<stem>...]    fail a Persian or Arabic table (every book by default) with a dialogue line stored quote first, missing its whole-line entry or whose entry does not match its pieces; `check` holds every book to this except those listed in SpeakerFirstBaseline.txt (unconverted; the list may only shrink)
      check-audio [<stem>...] [--live] [--verdict <file>]   fail unless every book has a complete audio pack in every language the app offers (Slice 272, 277): a pack exists, every sentence the app reads has its clip, no clip
                                           is for text that is gone, every clip file is there and not empty; needs the manifests pulled (content.mjs pull). --live checks what the live store serves instead (downloads
                                           its packs; read only) and compares the text the store serves now with each pack by position and hash (Slice 622); paid books' files come from the store only with
                                           a purchase, so run node .github/scripts/fetch-live-audio-packs.mjs first: it fills the check's cache folder. --verdict writes a JSON verdict per book (stem, id, complete, gaps) for the publish job, which uploads only complete books
      preview-needs <stem> [--packs <lang>:<pack version>,...]   (Slice 648 E2) prove the 2-page cut of a paid book in every language and print the clip files (content/dino/<stem>/audio/<lang>/<clip>) the preview sound of those packs needs,
                                           so the publish job fetches only those; needs the manifests pulled. Exit 1 names the book, language and position of a failed proof (never text)
      build-preview <stem> --version <story version> [--package] [--packs <lang>:<pack version>,...] [--out <folder>]   (Slice 648 E2) write preview-v<n>.dino (with --package) and preview-audio-<lang>-v<n>.zip into
                                           artifacts/store/<id>/ (or --out); writes no book file and no meta.json, so a failed preview never holds back a book. The pack versions must be the committed audioPacks records
      reader-fields [<stem>...]          (Slice 800) after ReaderSchema.Version was raised: write the listed reader fields of every pack record and book.json from the manifests alone (no clip fetched, no zip or track built;
                                           no version, hash, size, listening length or take changes). A language whose sentences or spoken lines lack a clip, or whose sound no longer matches its record, is refused by name and its fields are not written (exit 1)
      check-schema [<stem>...] [--lang <code>] [--reader <commit|tag>] [--verdict <file>] [--exact]   (Slice 641) fail when a book language's written compatibility list is not what the frozen readers of the two previous schema versions
                                           (tools/dino/reader-schema/versions.json) find; --reader instead says how many clips that one reader finds (needs the manifests pulled with content.mjs pull). --verdict (Slice 801) also
                                           writes which readers of versions.json read the whole story of each pack (only a title or ending line may be missed), for publish-store-books.mjs.
                                           --exact (Slice 840 C) also fails a language whose pack record is not what build-audio would write (the publisher would hold the book back as <book>/record) or whose sound
                                           no longer matches the record (pointer stubs are fine); the fix is reader-fields <stem>, content push, commit content.lock. Without it nothing changes
    """;

string[] arguments = args;
string command = arguments.FirstOrDefault() ?? string.Empty;
string? Option(string name) => Array.IndexOf(arguments, name) is var at and >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
string? outPath = Option(OutFlag);
string? livePath = Option(LiveFlag);
string? language = Option(LangFlag);
string? clipsPath = Option(ClipsFlag);
string? verdictPath = Option(VerdictFlag);
string? stageName = Option(StageFlag);
string? reader = Option(ReaderFlag);
string? versionText = Option(VersionFlag);
string? packs = Option(PacksFlag);
bool liveCheck = command == "check-audio" && Array.IndexOf(arguments, LiveFlag) >= 0; // for check-audio --live is a switch, not a file
List<string> stems = arguments.Skip(1).Where(a => !a.StartsWith("--") && a != outPath && (liveCheck || a != livePath) && a != language && a != clipsPath && a != verdictPath && a != stageName && a != reader && a != versionText && a != packs).ToList();

try
{
    switch (command)
    {
        case "build":
            if (Array.IndexOf(arguments, LiveFlag) >= 0 && livePath is null)
            {
                return Fail("build --live needs the path of the live store state file; refusing to build without validation");
            }

            StoreBuilder.OutputFolder = outPath;
            return await BookCommands.BuildAsync(stems, livePath);
        case "check":
            return stageName is not null || Array.IndexOf(arguments, StageFlag) >= 0 ? BookCommands.CheckStage(stems, stageName) : await BookCommands.CheckAsync();
        case "stamp":
            return BookCommands.Stamp(stems, arguments.Contains(KeepVersionFlag));
        case "dump-pieces":
            return await BookCommands.DumpPiecesAsync(stems);
        case "dump-sentences":
            return SentenceDump.Run(stems.FirstOrDefault(), language, outPath);
        case "join-audio":
            return JoinAudio.Run(stems);
        case "speaker-first-lines":
            return SpeakerFirstLines.Run(stems);
        case "check-speaker-first":
            return SpeakerFirstLines.CheckRun(stems);
        case "preview-needs":
            return stems.Count != 1 ? Fail("preview-needs needs one book") : await PreviewCommands.NeedsAsync(stems[0], packs);
        case "build-preview":
            StoreBuilder.OutputFolder = outPath;
            return stems.Count != 1 || !int.TryParse(versionText, out int storyVersion) || storyVersion < 1
                ? Fail("build-preview needs one book and --version <story version>")
                : await PreviewCommands.BuildAsync(stems[0], storyVersion, packs, arguments.Contains(PackageFlag));
        case "check-schema":
            return CheckSchema.Run(stems, language, reader, verdictPath, arguments.Contains(ExactFlag));
        case "reader-fields":
            return ReaderFields.Run(stems);
        case "check-audio":
            return AudioAlignment.Run(stems, liveCheck, verdictPath);
        case "build-audio":
            StoreBuilder.OutputFolder = outPath;
            return stems.Count != 1 || language is null ? Fail("build-audio needs one book and --lang <code>") : BookCommands.BuildAudio(stems[0], language, clipsPath);
        case "build-listen":
            if (clipsPath is not null || outPath is not null)
            {
                return Fail("build-listen takes no --clips or --out: the track is written beside the clips in content/dino/<stem>/audio/<code>, where check-audio and stage-listen read it");
            }

            return stems.Count != 1 || language is null ? Fail("build-listen needs one book and --lang <code>[,<code>...]") : ListenTrack.Run(stems[0], language, clipsPath);
        case "build-listen-all":
            return ListenTrackFiles.BuildAll(stems, arguments.Contains(ForceFlag));
        case "stage-listen":
            StoreBuilder.OutputFolder = outPath;
            return stems.Count != 1 || language is null ? Fail("stage-listen needs one book and --lang <code>[,<code>...]") : ListenTrackFiles.Stage(stems[0], language, clipsPath);
        default:
            return Fail(Usage);
    }
}
catch (Exception e) when (e is InvalidOperationException or System.Text.Json.JsonException or IOException or HttpRequestException or TaskCanceledException)
{
    return Fail(e is InvalidOperationException ? e.Message : $"{e.GetType().Name}: {e.Message}");
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
