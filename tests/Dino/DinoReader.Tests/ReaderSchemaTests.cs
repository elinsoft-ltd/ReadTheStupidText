using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 641: the reader schema number, what a book or sound pack says about it, the builder's lists and the app's gate.</summary>
public sealed class ReaderSchemaTests : IDisposable
{
    private const string Id = "0123456789abcdef0123456789abcdef";
    private const string Marked = "one ⟂ two";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-reader-schema-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static BookSchema Read(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return BookSchema.Read(document.RootElement);
    }

    private static StoreItem Listed(string audio)
    {
        string listing = """{"stories":[{"id":""" + $"\"{Id}\"" + ""","title":"Bear","language":"en","schemaVersion":1,"version":2,"downloadUrl":"/d","audio":{""" + audio + "}}]}";
        return Assert.Single(StoreCatalog.Parse(listing));
    }

    private static string Pack(string language, string fields = "") => $$"""  "{{language}}":{"version":1,"bytes":5,"url":"/u"{{fields}}}""";

    private static string Fields(int version, string older = "") => $$""","Schema-version":{{version}},"Compatibility-Schema-Versions":[{{older}}]""";

    [Fact]
    public void ALanguageTheOldReaderDoesNotKnow_IsStrippedFromABookAtAnyDepth_AndTheRestIsKept()
    {
        // Slice 664 part G: an older reader's book checks refuse a file that names a language it does not offer.
        JsonNode book = JsonNode.Parse("""{"title":"hi","hi":"x","creditsByLanguage":{"en":"By","hi":"द्वारा"},"audioPacks":{"ko":{"bytes":5},"hi":{"bytes":6}},"parts":[{"hi":1,"en":2},"hi",null]}""")!;

        FrozenReader.Strip(book, new HashSet<string> { "hi" });
        FrozenReader.Strip(null, new HashSet<string> { "hi" });

        Assert.Equal("""{"title":"hi","creditsByLanguage":{"en":"By"},"audioPacks":{"ko":{"bytes":5}},"parts":[{"en":2},"hi",null]}""", book.ToJsonString());
    }

    [Fact]
    public void AFileWithNoFields_IsReadAsVersionOne_WithNoOlderReader()
    {
        BookSchema schema = Read("""{"version":3}""");

        Assert.Equal(BookSchema.Original, schema);
        Assert.True(schema.IsOriginal);
        Assert.True(schema.Supports(1));
        Assert.False(schema.Supports(2));
    }

    [Fact]
    public void TheFields_AreRead_AndAnUnreadableEntryOfTheListIsLeftOut()
    {
        BookSchema schema = Read("""{"Schema-version":3,"Compatibility-Schema-Versions":[2,"1",0,1.5,2]}""");

        Assert.Equal(new BookSchema(3, [2]), schema);
        Assert.True(schema.Supports(3));
        Assert.True(schema.Supports(2));
        Assert.False(schema.Supports(1));
    }

    [Fact]
    public void Listing_APackForANewerReader_IsNotOffered_ButStaysListed()
    {
        StoreItem item = Listed(Pack("fa", Fields(ReaderSchema.Version + 1)) + "," + Pack("en", Fields(ReaderSchema.Version + 1, $"{ReaderSchema.Version}")));

        Assert.Null(item.AudioIn("fa"));
        Assert.NotNull(item.ListedAudioIn("fa"));
        Assert.NotNull(item.AudioIn("en"));
    }

    [Fact]
    public void Gate_AnUpdateIsSkippedWhileFarsiSoundIsOnThePhone_AndTakenWithEnglishSoundOnly()
    {
        StoreItem item = Listed(Pack("fa", Fields(2)) + "," + Pack("en", Fields(2, "1")));

        Assert.Equal(new BookSchema(2, []), ReaderGate.Blocking(item, ["fa"], app: 1));
        Assert.Equal(new BookSchema(2, []), ReaderGate.Blocking(item, ["en", "fa"], app: 1));
        Assert.Null(ReaderGate.Blocking(item, ["en"], app: 1));
        Assert.Null(ReaderGate.Blocking(item, [], app: 1));
    }

    [Fact]
    public void Gate_AListingWithNoFields_IsVersionOne()
    {
        StoreItem item = Listed(Pack("fa"));

        Assert.Null(ReaderGate.Blocking(item, ["fa"], app: 1));
        Assert.Equal(BookSchema.Original, ReaderGate.Blocking(item, ["fa"], app: 2));
    }

    [Fact]
    public void StagedPackage_IsJudgedAgainByTheListedReaders_WhenItIsApplied()
    {
        Directory.CreateDirectory(_root);
        string package = Path.Combine(_root, "v2.dino");
        StoreItem item = Listed(Pack("fa", Fields(1)) + "," + Pack("en", Fields(2, "1")));

        StagedReaders.Write(package, item.Audio);

        Assert.Null(StagedReaders.Blocking(package, ["fa", "en"], app: 1));
        Assert.Equal(new BookSchema(1, []), StagedReaders.Blocking(package, ["fa"], app: 2));
        Assert.Null(StagedReaders.Blocking(package, ["en"], app: 2));
        Assert.Null(StagedReaders.Blocking(package, [], app: 2));
    }

    [Fact]
    public void StagedPackage_WithNoReadersFile_IsVersionOne()
    {
        Directory.CreateDirectory(_root);
        string package = Path.Combine(_root, "v2.dino");

        Assert.Null(StagedReaders.Blocking(package, ["fa"], app: 1));
        Assert.Equal(BookSchema.Original, StagedReaders.Blocking(package, ["fa"], app: 2));

        StagedReaders.Write(package, Listed(Pack("fa", Fields(2))).Audio);
        StagedReaders.Delete(package);

        Assert.Null(StagedReaders.Blocking(package, ["fa"], app: 1));
    }

    [Fact]
    public async Task PackStore_NeverInstallsAPackForANewerReader()
    {
        var store = new AudioPackStore(Path.Combine(_root, "packs"), Path.Combine(_root, "cache"), new NoFetcher(), _ => { });

        PackInstall result = await store.InstallAsync(Id, "fa", new AudioPackInfo(1, 10, "u") { Schema = new BookSchema(ReaderSchema.Version + 1, []) }, null, CancellationToken.None);

        Assert.Equal(PackInstall.NotFound, result);
        Assert.Empty(store.InstalledLanguages(Id));
    }

    // Slice 720 E2: the fixture pack is built by the app that installs it, so it names that app's own reader; with no schema it counts as version 1 and the store refuses it.
    [Fact]
    public void InstallAudioPackHook_NamesThisAppsReader()
    {
        string testing = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Testing");
        string hook = File.ReadAllText(Path.Combine(testing, "DinoTestCommands.cs"));
        string thisReader = File.ReadAllText(Path.Combine(testing, "DinoTestCommands.PackNoAsk.cs"));

        Assert.Matches(@"new AudioPackInfo\([^;]*\bSchema = ThisReader\b", hook);
        Assert.Contains("BookSchema ThisReader => FixturePackSchema.ThisReader;", thisReader);
    }

    [Fact]
    public void PackStore_NamesTheLanguagesItHasAPackFor()
    {
        foreach (string folder in new[] { "fa-v1", "fa-v2", "en-v1", "de-v1.tmp" })
        {
            string path = Path.Combine(_root, "packs", Id, folder);
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, PremadeAudio.ManifestFile), "{}");
        }

        var store = new AudioPackStore(Path.Combine(_root, "packs"), Path.Combine(_root, "cache"), new NoFetcher(), _ => { });

        Assert.Equal(["en", "fa"], store.InstalledLanguages(Id));
    }

    // The older reader does not know the marker: it reads "one ⟂ two" as one piece and finds no clip for it, while the untouched language is found whole.
    [Fact]
    public void Builder_OneLanguageWithAMarkerLine_ListsNoOlderReader_AndTheOtherKeepsTheList()
    {
        var older = new ReaderBuild(1, "abc");
        BookSchema fa = SchemaForOlderPieces(older, clips: ["one", "two"], oldPieces: [Marked]);
        BookSchema en = SchemaForOlderPieces(older, clips: ["one", "two"], oldPieces: ["one", "two"]);

        Assert.Equal(new BookSchema(2, []), fa);
        Assert.Equal(new BookSchema(2, [1]), en);
    }

    private static BookSchema SchemaForOlderPieces(ReaderBuild older, string[] clips, string[] oldPieces)
    {
        PremadeAudio audio = PremadeAudio.Parse(Manifest(clips));
        string listing = JsonSerializer.Serialize(new { sentences = oldPieces.Select((text, index) => new { index, text }) });
        return ReaderCompatibility.SchemaFor([older], _ => FrozenReader.Count(FrozenReader.Pieces(listing), audio.ClipAt), current: 2);
    }

    private static string Manifest(string[] texts) =>
        JsonSerializer.Serialize(new { version = 3, book = "tiny", language = "fa", entries = texts.Select((text, index) => new { index, hash = PremadeAudio.HashOf(text), clip = $"{index}.m4a" }) });

    [Fact]
    public void Builder_EveryVersionBeforeTheCurrentOneIsProbed_FromOne()
    {
        ReaderBuild[] readers = [new(3, "c"), new(1, "a"), new(2, "b"), new(4, "d")];

        Assert.Equal([1, 2, 3],ReaderCompatibility.Previous(readers, current: 4).Select(r => r.Version));
        Assert.Empty(ReaderCompatibility.Previous(readers, current: 1));
    }

    [Fact]
    public void WrittenList_OnlyMissingReaderOne_IsAnUnderClaimAndPasses()
    {
        var probed = new BookSchema(4, [1, 2, 3]);

        Assert.True(ReaderCompatibility.WrittenMatches(probed, new BookSchema(4, [2, 3])));
        Assert.True(ReaderCompatibility.WrittenMatches(probed, new BookSchema(4, [1, 2, 3])));
    }

    [Fact]
    public void WrittenList_NamingAReaderTheProbeDoesNotFind_OrMissingAnotherOne_OrOtherOwnNumber_Fails()
    {
        var probed = new BookSchema(4, [1, 2, 3]);

        Assert.False(ReaderCompatibility.WrittenMatches(probed, new BookSchema(4, [1, 2, 3, 5])));
        Assert.False(ReaderCompatibility.WrittenMatches(new BookSchema(4, [2, 3]), new BookSchema(4, [1, 2, 3])));
        Assert.False(ReaderCompatibility.WrittenMatches(probed, new BookSchema(4, [1, 3])));
        Assert.False(ReaderCompatibility.WrittenMatches(probed, new BookSchema(3, [1, 2, 3])));
    }

    [Fact]
    public void Pack_SaysItsReaders_InTheZipAndTheMeta_AndOnlyChangedSoundMakesANewVersion()
    {
        (BookFolder book, string clips, string store) = Arrange();

        AudioPackRecord first = AudioPacks.Build(book, "fa", clips, store);
        byte[] firstZip = File.ReadAllBytes(Path.Combine(store, Id, "audio-fa-v1.zip"));
        AudioPackRecord raised = AudioPacks.Build(book, "fa", clips, store, new BookSchema(5, [2, 3, 4]));

        Assert.Equal((1, 1), (first.Version, raised.Version));
        Assert.Equal((first.Bytes, first.Hash), (raised.Bytes, raised.Hash));
        Assert.Equal(firstZip, File.ReadAllBytes(Path.Combine(store, Id, "audio-fa-v1.zip")));
        Assert.Equal(new BookSchema(ReaderSchema.Version, []), raised.ZipFields);
        Assert.Contains("\"Schema-version\":5,\"Compatibility-Schema-Versions\":[2,3,4]", JsonSerializer.Serialize(AudioPacks.MetaOf(book)));

        File.WriteAllText(Path.Combine(clips, "0.m4a"), "clip changed");
        AudioPackRecord changed = AudioPacks.Build(book, "fa", clips, store, new BookSchema(5, [2, 3, 4]));

        Assert.Equal(2, changed.Version);
        using ZipArchive zip = ZipFile.OpenRead(Path.Combine(store, Id, "audio-fa-v2.zip"));
        using var reader = new StreamReader(zip.GetEntry(AudioPacks.ManifestFile)!.Open(), Encoding.UTF8);
        string manifest = reader.ReadToEnd();
        Assert.Equal(new BookSchema(5, [2, 3, 4]), Read(manifest));
        Assert.NotNull(PremadeAudio.Parse(manifest).ClipAt(0, "one"));
    }

    [Fact]
    public void Record_WithNoSchema_HasAZipWithNoFields_EvenOnceItIsListed_AndAnOldRecordIsReadTheSame()
    {
        (BookFolder book, string clips, string store) = Arrange();
        AudioPacks.Build(book, "fa", clips, store);
        string cast = Path.Combine(book.Dir, AudioPacks.CastFile);
        JsonNode node = JsonNode.Parse(File.ReadAllText(cast))!;
        node[AudioPacks.RecordsKey]!["fa"]!.AsObject().Remove("schema");
        node[AudioPacks.RecordsKey]!["fa"]!.AsObject().Remove("zipSchema");
        File.WriteAllText(cast, node.ToJsonString());
        AudioPackRecord old = AudioPacks.RecordsIn(book.Dir)["fa"];
        Assert.Null(old.ZipFields);

        AudioPackRecord listed = old.Listed(new BookSchema(4, [2, 3]));

        Assert.Null(listed.ZipFields);
        Assert.Equal(AudioPacks.NoFields, listed.ZipSchema);
        AudioPacks.SaveRecord(book.Dir, "fa", listed);
        Assert.Null(AudioPacks.RecordsIn(book.Dir)["fa"].ZipFields);
        Assert.Equal(new BookSchema(1, []), new AudioPackRecord(1, "h", 1, Schema: new BookSchema(1, [])).ZipFields);
        Assert.Null(new AudioPackRecord(1, "h", 1, Schema: new BookSchema(1, [])).Listed(new BookSchema(1, [])).ZipSchema);
    }

    [Fact]
    public void Rebuild_OfAnOldRecordWithNoSchema_KeepsItsHashVersionAndBytes()
    {
        (BookFolder book, string clips, string store) = Arrange();
        IReadOnlyList<string> files = AudioPacks.PackFiles(clips, "fa");
        string zip = Path.Combine(store, Id, "audio-fa-v1.zip");
        Directory.CreateDirectory(Path.GetDirectoryName(zip)!);
        AudioPacks.WriteZip(zip, clips, files); // a pack from before the fields existed: a zip with none, a plain hash, no schema
        var first = new AudioPackRecord(1, AudioPacks.ContentHash(clips, files), new FileInfo(zip).Length);
        AudioPacks.SaveRecord(book.Dir, "fa", first);

        AudioPackRecord again = AudioPacks.Build(book, "fa", clips, store);

        Assert.Equal((first.Version, first.Hash, first.Bytes), (again.Version, again.Hash, again.Bytes));
        Assert.Null(again.ZipFields);
        Assert.Equal(new BookSchema(ReaderSchema.Version, []), again.Schema);
    }

    [Fact]
    public void Previous_ListsEveryVersionFromOne_NewestTen_AndNeverDropsOneListedBefore()
    {
        ReaderBuild[] readers = [.. Enumerable.Range(1, 12).Select(v => new ReaderBuild(v, "c" + v))];

        Assert.Equal([1, 2, 3, 4],ReaderCompatibility.Previous(readers, current: 5).Select(r => r.Version));
        Assert.Equal(Enumerable.Range(3, 10), ReaderCompatibility.Previous(readers, current: 13).Select(r => r.Version));
        IEnumerable<int> before = readers.Where(r => r.Version < ReaderSchema.Version && r.Version >= ReaderSchema.Version - 2).Select(r => r.Version);
        Assert.All(before, v => Assert.Contains(v, ReaderCompatibility.Previous(readers).Select(r => r.Version)));
        Assert.Equal(new BookSchema(5, [1, 2, 3, 4]), ReaderCompatibility.SchemaFor(ReaderCompatibility.Previous(readers, 5), _ => new ProbeResult(1, []), current: 5));
    }

    // Slice 806 A2: minimum 1.140.4 still allows an app of every schema, so all four are tested, and schema 1 is listed when (and only when) it reads the pack.
    [Theory]
    [InlineData(true, new[] { 1, 2, 3, 4 })]
    [InlineData(false, new[] { 2, 3, 4 })]
    public void AtSchemaFive_WithMinimum_1_140_4_APackListsSchemaOne_WhenSchemaOneReadsIt(bool oneReadsIt, int[] listed)
    {
        ReaderBuild[] readers = [new(1, "a"), new(2, "b"), new(3, "c"), new(4, "d")];
        IReadOnlyList<ReaderBuild> tested = ReaderCompatibility.Previous(readers, current: 5, allowed: new HashSet<int> { 1, 2, 3, 4 });

        BookSchema schema = ReaderCompatibility.SchemaFor(tested, r => new ProbeResult(3, r.Version == 1 && !oneReadsIt ? [0] : []), current: 5);

        Assert.Equal(new BookSchema(5, listed), schema);
    }

    [Fact]
    public void Previous_WithTheAllowedVersions_LeavesOutTheOnesNoMinimumAllows_AndTheCurrentOne()
    {
        ReaderBuild[] readers = [new(1, "a"), new(2, "b"), new(3, "c"), new(4, "d"), new(5, "e")];

        Assert.Equal([3, 4], ReaderCompatibility.Previous(readers, current: 5, allowed: new HashSet<int> { 3, 4, 5 }).Select(r => r.Version));
        Assert.Empty(ReaderCompatibility.Previous(readers, current: 5, allowed: new HashSet<int>()));
    }

    [Fact]
    public void ReaderFields_ListsTheAcceptedLanguage_RefusesTheOtherByName_AndChangesNoVersionHashSizeOrTake()
    {
        (BookFolder book, _, string store) = Arrange();
        foreach (string language in new[] { "en", "fa" })
        {
            string folder = AudioPacks.ClipsFolderOf(book, language);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "0.m4a"), "clip");
            File.WriteAllText(Path.Combine(folder, AudioPacks.ManifestFile), Manifest(["one"]).Replace("\"fa\"", $"\"{language}\""));
            AudioPacks.Build(book, language, folder, store, new BookSchema(3, [2]));
        }

        AudioPackRecord withTake = AudioPacks.RecordsIn(book.Dir)["en"] with { ListenSeconds = 7, ListenTake = 2 };
        AudioPacks.SaveRecord(book.Dir, "en", withTake);
        File.WriteAllText(Path.Combine(book.Dir, BookFolder.StoryFile), "one");
        Dictionary<string, string> credits = UiLanguage.Supported.Where(code => code != UiLanguage.English).ToDictionary(code => code, _ => "Mine");
        Books.WriteInfo(book.Dir, book.Info with { StoryBy = "traditional", Retold = true, CreditsByLanguage = credits,
            NamesByLanguage = credits.Keys.ToDictionary(code => code, code => new Dictionary<string, string> { [DinoReader.Core.BackCover.Maker] = code is "ar" or "fa" ? "اشکان" : code is "zh" or "ja" ? "阿什坎" : "Ашкан Сирус" }) });
        Dictionary<string, AudioPackRecord> before = AudioPacks.RecordsIn(book.Dir).ToDictionary(r => r.Key, r => r.Value);
        var checks = new ReaderFields.Checks((_, language, _) => language == "fa" ? "1 gap(s)" : null, (_, _, _) => new BookSchema(4, [2, 3]));
        var error = new StringWriter();
        TextWriter original = Console.Error;
        Console.SetError(error);
        int refused;
        try
        {
            refused = ReaderFields.UpdateBook(book, checks);
        }
        finally
        {
            Console.SetError(original);
        }

        IReadOnlyDictionary<string, AudioPackRecord> after = AudioPacks.RecordsIn(book.Dir);
        Assert.Equal(1, refused);
        Assert.Contains("tiny fa: refused", error.ToString());
        Assert.Equal(before["fa"], after["fa"]);
        Assert.Equal(new BookSchema(4, [2, 3]), after["en"].Schema);
        Assert.Equal((withTake.Version, withTake.Hash, withTake.Bytes, withTake.ListenSeconds, withTake.ListenTake), (after["en"].Version, after["en"].Hash, after["en"].Bytes, after["en"].ListenSeconds, after["en"].ListenTake));
        Assert.Equal(new BookSchema(3, [2]), after["en"].ZipFields);
        BookInfo written = Books.ReadInfo(book.Dir);
        Assert.Equal(new BookSchema(4, [2, 3]), written.Schema!["en"]);
        Assert.False(written.Schema.ContainsKey("fa"));
    }

    [Fact]
    public void ZipSize_EqualsAReallyWrittenZip_AndSoundProblem_ReadsRealClipsAndPointers()
    {
        (BookFolder book, string clips, string store) = Arrange();
        AudioPackRecord record = AudioPacks.Build(book, "fa", clips, store);
        string zip = Path.Combine(store, Id, "audio-fa-v1.zip");
        IReadOnlyList<string> files = AudioPacks.PackFiles(clips, "fa");
        byte[] manifest = AudioPacks.ManifestInZip(clips, record.ZipFields);

        Assert.Equal(new FileInfo(zip).Length, AudioPacks.ZipSize(files, n => n == AudioPacks.ManifestFile ? manifest.Length : new FileInfo(Path.Combine(clips, n)).Length));
        Assert.Null(ReaderFields.SoundProblem("fa", record, clips));

        File.WriteAllText(Path.Combine(clips, "0.m4a"), $"version https://git-lfs.github.com/spec/v1\noid sha256:aa\nsize {"clip".Length}\n");
        Assert.Null(ReaderFields.SoundProblem("fa", record, clips));
        File.WriteAllText(Path.Combine(clips, "0.m4a"), $"version https://git-lfs.github.com/spec/v1\noid sha256:aa\nsize 99\n");
        Assert.NotNull(ReaderFields.SoundProblem("fa", record, clips));
    }

    [Fact]
    public void Book_GetsTheFieldsOfEveryLanguageWithAPack()
    {
        (BookFolder book, string clips, string store) = Arrange();
        BookFolder real = Books.All[0]; // a real book.json passes the reader's checks; the fixture's own info has no back cover
        File.Copy(Path.Combine(real.Dir, BookFolder.BookFile), Path.Combine(book.Dir, BookFolder.BookFile));
        File.WriteAllText(Path.Combine(book.Dir, BookFolder.StoryFile), "one");
        AudioPacks.Build(book, "fa", clips, store);

        ReaderCompatibility.WriteBookFields(book);

        Assert.Equal(new BookSchema(ReaderSchema.Version, []), Books.ReadInfo(book.Dir).Schema!["fa"]);
    }

    private (BookFolder Book, string Clips, string Store) Arrange()
    {
        string bookDir = Path.Combine(_root, "book");
        string clips = Path.Combine(_root, "clips");
        Directory.CreateDirectory(bookDir);
        Directory.CreateDirectory(clips);
        File.WriteAllText(Path.Combine(bookDir, AudioPacks.CastFile), """{"version":1,"narrator":{"voice":"Hali","style":"warm"},"characters":{}}""");
        File.WriteAllText(Path.Combine(clips, "0.m4a"), "clip");
        File.WriteAllText(Path.Combine(clips, AudioPacks.ManifestFile), Manifest(["one"]));
        var info = new BookInfo(BookKind.Store, Id, "Tiny", 1, 3, 6, "Me", "Mine", 0, "2026-10-27", 0, null, null, null, null, null);
        return (new BookFolder("tiny", bookDir, info), clips, Path.Combine(_root, "store"));
    }

    private sealed class NoFetcher : IAudioPackFetcher
    {
        public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel) =>
            throw new InvalidOperationException("A refused pack is never fetched.");
    }

    [Fact]
    public async Task Two_callers_at_once_build_the_frozen_reader_once_and_both_succeed()
    {
        string cache = Path.Combine(_root, "cache", "abc");
        int builds = 0;
        string Call() => FrozenReader.EnsureBuilt(cache, () =>
        {
            Interlocked.Increment(ref builds);
            Thread.Sleep(300);
        });

        string[] sources = await Task.WhenAll(Task.Run(Call), Task.Run(Call));

        Assert.Equal(1, builds);
        Assert.All(sources, source => Assert.Equal(Path.Combine(cache, "source"), source));
        Assert.True(File.Exists(Path.Combine(cache, "built")));
    }

    [Fact]
    public void A_half_built_folder_is_started_again()
    {
        string cache = Path.Combine(_root, "cache", "half");
        Directory.CreateDirectory(Path.Combine(cache, "source"));
        File.WriteAllText(Path.Combine(cache, "source", "old.txt"), "x");

        FrozenReader.EnsureBuilt(cache, () => { });

        Assert.False(File.Exists(Path.Combine(cache, "source", "old.txt")));
    }

    [Fact]
    public void A_lock_file_left_by_a_dead_process_does_not_block()
    {
        string cache = Path.Combine(_root, "cache", "dead");
        string lockFile = FrozenReader.LockFileFor(cache, "build");
        Directory.CreateDirectory(Path.GetDirectoryName(lockFile)!);
        File.WriteAllText(lockFile, "left behind, nobody holds it");

        Assert.Equal(Path.Combine(cache, "source"), FrozenReader.EnsureBuilt(cache, () => { }));
    }

    [Fact]
    public void The_built_marker_holds_the_commit_and_lock_files_stay_at_16_per_kind()
    {
        string root = Path.Combine(_root, "cache");
        for (int i = 0; i < 40; i++)
        {
            FrozenReader.EnsureBuilt(Path.Combine(root, $"commit{i}"), () => { });
        }

        Assert.Equal("commit7", File.ReadAllText(Path.Combine(root, "commit7", "built")));
        string[] lockFiles = [.. Enumerable.Range(0, 40).Select(i => FrozenReader.LockFileFor(Path.Combine(root, $"commit{i}"), "build")).Distinct()];
        Assert.InRange(lockFiles.Length, 2, 16);
        Assert.All(lockFiles.Where(File.Exists), file => Assert.Equal(Path.Combine(root, "locks"), Path.GetDirectoryName(file)));
        Assert.Equal(FrozenReader.LockFileFor(Path.Combine(root, "commit7"), "build"), FrozenReader.LockFileFor(Path.Combine(root, "commit7"), "build"));
    }

    [Fact]
    public void Every_book_of_one_commit_takes_the_same_lock_so_a_dump_never_reads_a_half_copied_neighbour()
    {
        string cache = Path.Combine(_root, "cache", "same-commit");
        Assert.Equal(FrozenReader.BookLockFile(cache), FrozenReader.BookLockFile(cache));
        Assert.NotEqual(FrozenReader.BookLockFile(cache), FrozenReader.LockFileFor(cache, "build"));
        using FileStream held = FrozenReader.WaitForLock(FrozenReader.BookLockFile(cache), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(10));
        Assert.Throws<IOException>(() => FrozenReader.WaitForLock(FrozenReader.BookLockFile(cache), TimeSpan.Zero, TimeSpan.FromMilliseconds(10)));
    }

    [Fact]
    public void A_failure_that_is_not_a_held_lock_is_not_waited_for()
    {
        string notAFolder = Path.Combine(_root, "a-file");
        Directory.CreateDirectory(_root);
        File.WriteAllText(notAFolder, "x");
        var started = System.Diagnostics.Stopwatch.StartNew();

        Assert.ThrowsAny<IOException>(() => FrozenReader.WaitForLock(Path.Combine(notAFolder, "x.lock"), TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(10)));

        Assert.True(started.Elapsed < TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void A_held_lock_is_told_apart_from_other_IO_errors()
    {
        string lockFile = Path.Combine(_root, "told.lock");
        using FileStream first = FrozenReader.WaitForLock(lockFile, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(10));

        IOException held = Assert.ThrowsAny<IOException>(() => new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));

        Assert.True(FrozenReader.IsHeldByAnotherProcess(held));
        Assert.False(FrozenReader.IsHeldByAnotherProcess(new IOException("disk full")));
    }

    [Fact]
    public void A_held_lock_is_waited_for_until_the_time_limit_and_then_fails()
    {
        string lockFile = Path.Combine(_root, "held.lock");
        using FileStream first = FrozenReader.WaitForLock(lockFile, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(10));

        Assert.Throws<IOException>(() => FrozenReader.WaitForLock(lockFile, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(10)));
    }
}
