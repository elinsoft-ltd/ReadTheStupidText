using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>The book builder and the content folders it reads (Slice 157, Decision 162).</summary>
[Collection(StoreOutputFolderCollection.Name)] // Slice 648: a test that sets StoreBuilder.OutputFolder never runs next to another that does
public sealed class BookBuilderTests : IDisposable
{
    private const string TreasureStem = "x-marks-the-treasure";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-book-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void EveryContentFolder_IsABookWithAnIdAndTheFilesItNeeds()
    {
        // Slice 239: no hard-coded book count, so adding or deleting a store book edits no test.
        Assert.NotEmpty(Books.All); // Slice 675 part D: an empty content/dino must never pass these checks by looping over nothing
        Assert.Equal(Books.All.Count, Books.Starters.Count + Books.StoreOnly.Count);
        Assert.Equal(Books.All.Count, Books.All.Select(b => b.Info.Id).Distinct().Count());
        Assert.All(Books.All, b => Assert.True(StoryIds.IsValid(b.Info.Id), b.Stem));
        Assert.All(Books.All, b => Assert.True(File.Exists(b.CoverPath) && File.Exists(b.CoverThumbPath), b.Stem));
        Assert.All(Books.All, b => Assert.True(b.Text is not null || File.Exists(b.LinesPath), b.Stem));
    }

    [Fact]
    public void RequireContentRoot_ThrowsThePullLineWhenTheFolderIsMissingOrHoldsNoBook_AndReturnsItWhenABookIsThere()
    {
        string root = Path.Combine(Path.GetTempPath(), "rcr-" + Guid.NewGuid().ToString("N"));
        try
        {
            var missing = Assert.Throws<DirectoryNotFoundException>(() => Books.RequireContentRoot(root));
            Assert.Contains(ContentHints.PullCommand, missing.Message);

            Directory.CreateDirectory(root);
            var empty = Assert.Throws<DirectoryNotFoundException>(() => Books.RequireContentRoot(root));
            Assert.Contains(ContentHints.PullCommand, empty.Message);

            Directory.CreateDirectory(Path.Combine(root, "notes")); // a folder with no book.json is not a book
            Assert.Throws<DirectoryNotFoundException>(() => Books.RequireContentRoot(root));

            string book = Path.Combine(root, "a-book");
            Directory.CreateDirectory(book);
            File.WriteAllText(Path.Combine(book, BookFolder.BookFile), "{}");
            Assert.Equal(root, Books.RequireContentRoot(root));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void BookFolders_SkipsAFolderWithNoBookFile_ButStillRejectsAWrongCaseBookFile()
    {
        // Slice 538 item 31: a README-only folder (Slice 483's content/dino/music) is not a book; Book.json is the Linux case mistake and still fails.
        string book = Path.Combine(_root, "a-book");
        string notes = Path.Combine(_root, "music");
        Directory.CreateDirectory(book);
        Directory.CreateDirectory(notes);
        File.WriteAllText(Path.Combine(book, BookFolder.BookFile), "{}");
        File.WriteAllText(Path.Combine(notes, "README.md"), "not a book");

        Assert.Equal(new[] { book }, Books.BookFolders(new[] { book, notes }));

        // misnamed book files differ from book.json by more than case, so these fail on Windows too
        foreach (string misnamed in new[] { "books.json", "book.json.txt" })
        {
            string folder = Path.Combine(_root, "misnamed-" + misnamed);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, misnamed), "{}");
            Assert.Throws<InvalidOperationException>(() => Books.BookFolders(new[] { book, folder }));
        }

        if (OperatingSystem.IsWindows())
        {
            return; // the Windows file system matches Book.json as book.json, so the wrong-case failure is only reachable on Linux (CI)
        }

        string wrongCase = Path.Combine(_root, "wrong-case");
        Directory.CreateDirectory(wrongCase);
        File.WriteAllText(Path.Combine(wrongCase, "Book.json"), "{}");
        Assert.Throws<InvalidOperationException>(() => Books.BookFolders(new[] { book, wrongCase }));
    }

    [Fact]
    public async Task Check_PassesOnTheCommittedBooks_SoNoStarterChangedWithoutAVersionBump()
    {
        Assert.Equal(0, await BookCommands.CheckAsync());
    }

    [Theory]
    [InlineData(1, "same", 5, "same", 5)]
    [InlineData(1, "new", 5, "old", 6)]
    [InlineData(9, "new", 5, "old", 9)]
    [InlineData(1, "new", 5, null, 6)]
    public void AStoreBook_IsVersionedFromItsHash_NeverBelowOrEqualToTheLiveVersionWhenChanged(int bookVersion, string hash, int liveVersion, string? liveHash, int expected)
    {
        Assert.Equal(expected, StoreVersioning.Decide(bookVersion, hash, new LiveEntry(liveVersion, liveHash)));
    }

    // A package left by a half-finished run (live meta still v4, story-v5.dino in the bucket), or by a delisted book, is never reused: the next version is above every package.
    [Theory]
    [InlineData(1, "new", 4, "old", 5, 6)]
    [InlineData(1, "same", 4, "same", 5, 4)]
    [InlineData(1, "new", 0, null, 3, 4)]
    [InlineData(9, "new", 0, null, 3, 9)]
    public void AStoreBook_IsNeverVersionedOntoAnExistingPackage(int bookVersion, string hash, int liveVersion, string? liveHash, int maxPackage, int expected)
    {
        Assert.Equal(expected, StoreVersioning.Decide(bookVersion, hash, new LiveEntry(liveVersion, liveHash, maxPackage)));
    }

    [Fact]
    public void EveryBookOfTheRepo_PassesTheStoreValidationThatPublishStoreRuns()
    {
        Assert.Empty(StoreValidation.Problems(Books.StoreOnly));
    }

    [Fact]
    public void TheValidationByBook_IsEmptyForTheRepoAndNamesNoValidBook()
    {
        Assert.Empty(StoreValidation.ProblemsByBook(Books.StoreOnly));
    }

    [Fact]
    public void AStoreBook_WithoutCompleteTitles_FailsTheStoreValidation()
    {
        Assert.NotNull(BookCommands.TitlesProblem("x", null));
        Assert.NotNull(BookCommands.TitlesProblem("x", new Dictionary<string, string> { ["fa"] = "t" }));
    }

    [Fact]
    public void AStoreBook_ThatIsNotLive_KeepsItsBookJsonVersion()
    {
        Assert.Equal(3, StoreVersioning.Decide(3, "any", null));
    }

    [Fact]
    public void AStoreBook_BuiltAgainstTheLiveStore_CarriesItsHashAndTheDecidedVersion()
    {
        BookFolder book = Books.Folder(TreasureStem);
        string hash = BookHash.Of(book);
        var live = new Dictionary<string, LiveEntry> { [book.Info.Id] = new(40, "older") };

        StoreStorySpec changed = StoreVersioning.Versioned(book, live);
        StoreStorySpec unchanged = StoreVersioning.Versioned(book, new Dictionary<string, LiveEntry> { [book.Info.Id] = new(40, hash) });

        Assert.Equal((41, hash), (changed.Version, changed.ContentHash));
        Assert.Equal(40, unchanged.Version);
        using JsonDocument meta = JsonDocument.Parse(StoreBuilder.MetaJson(changed, StoreBuilder.Build(changed)));
        Assert.Equal(hash, meta.RootElement.GetProperty("contentHash").GetString());
    }

    [Fact]
    public void AStoreBook_AtTheLiveVersion_KeepsTheLiveSize_AChangedOneDoesNot()
    {
        BookFolder book = Books.Folder(TreasureStem);
        string hash = BookHash.Of(book);

        StoreStorySpec unchanged = StoreVersioning.Versioned(book, new Dictionary<string, LiveEntry> { [book.Info.Id] = new(40, hash, 0, 1234) });
        StoreStorySpec changed = StoreVersioning.Versioned(book, new Dictionary<string, LiveEntry> { [book.Info.Id] = new(40, "older", 0, 1234) });

        Assert.Equal(1234, unchanged.LiveBytes);
        Assert.Null(changed.LiveBytes);
    }

    [Fact]
    public void TheTitles_RideInEachLanguagesTable_SoTheInstalledBookCanShowThem()
    {
        BookFolder book = Books.Folder(TreasureStem);
        Story story = StoreBuilder.Build(book.ToSpec());

        foreach (var (language, title) in book.Titles!)
        {
            Assert.Equal(title, BundledTranslations.Lookup(story, language, story.Title));
        }
    }

    [Fact]
    public void ATitlesFile_MustHoldEveryOtherLanguage_AndNothingElse()
    {
        var all = UiLanguage.Supported.Where(l => l != UiLanguage.English).ToDictionary(l => l, l => "T " + l);

        Assert.Null(BookCommands.TitlesProblem("x", all));
        Assert.NotNull(BookCommands.TitlesProblem("x", null));
        Assert.Contains("fa", BookCommands.TitlesProblem("x", all.Where(t => t.Key != "fa").ToDictionary())!);
        Assert.Contains("xx", BookCommands.TitlesProblem("x", new Dictionary<string, string>(all) { ["xx"] = "T" })!);
        Assert.Contains("de", BookCommands.TitlesProblem("x", new Dictionary<string, string>(all) { ["de"] = " " })!);
    }

    [Fact]
    public void TheHash_ChangesWithAWord_AndNotWithLineEndingsOrTheVersion()
    {
        BookFolder book = TinyBook("One.\n---\nTwo.");
        string hash = BookHash.Of(book);

        File.WriteAllText(Path.Combine(book.Dir, BookFolder.StoryFile), "One.\r\n---\r\nTwo.");
        Assert.Equal(hash, BookHash.Of(book));

        Assert.Equal(hash, BookHash.Of(new BookFolder(book.Stem, book.Dir, book.Info with { Version = 99, Order = 5 })));

        File.WriteAllText(Path.Combine(book.Dir, BookFolder.StoryFile), "One.\n---\nTwo!");
        Assert.NotEqual(hash, BookHash.Of(book));
    }

    [Fact]
    public void TheHash_ChangesWithAPictureAndATranslation()
    {
        BookFolder book = TinyBook("One.");
        string hash = BookHash.Of(book);

        Directory.CreateDirectory(book.PicturesPath);
        File.WriteAllBytes(Path.Combine(book.PicturesPath, "1.jpg"), [1, 2, 3]);
        string withPicture = BookHash.Of(book);
        Assert.NotEqual(hash, withPicture);

        Directory.CreateDirectory(book.TranslationsPath);
        File.WriteAllText(Path.Combine(book.TranslationsPath, "fr.json"), "{}");
        Assert.NotEqual(withPicture, BookHash.Of(book));
    }

    [Fact]
    public void TheHash_IgnoresFilesTheBuildDoesNotRead()
    {
        BookFolder book = TinyBook("One.");
        Directory.CreateDirectory(book.PicturesPath);
        Directory.CreateDirectory(book.TranslationsPath);
        string hash = BookHash.Of(book);

        File.WriteAllBytes(Path.Combine(book.PicturesPath, "Thumbs.db"), [1]);
        File.WriteAllText(Path.Combine(book.TranslationsPath, BookFolder.PiecesFile), "[]");
        File.WriteAllText(Path.Combine(book.Dir, "art.md"), "notes");

        Assert.Equal(hash, BookHash.Of(book));
    }

    [Fact]
    public void AnIncompleteHighResFolder_ChangesNeitherTheHashNorThePictureList() // a complete one is covered in HighResPackTests (Slice 375 B)
    {
        BookFolder book = TinyBook("One.");
        Directory.CreateDirectory(book.PicturesPath);
        File.WriteAllBytes(Path.Combine(book.PicturesPath, "1.jpg"), [1, 2, 3]);
        string hash = BookHash.Of(book);
        string[] pictures = StarterBuilder.PictureFilesIn(book.PicturesPath).ToArray();

        string highRes = Path.Combine(book.Dir, "high-res", "pictures");
        Directory.CreateDirectory(highRes);
        File.WriteAllBytes(Path.Combine(highRes, "1.jpg"), [9, 9, 9]);
        File.WriteAllBytes(Path.Combine(book.Dir, "high-res", "cover.jpg"), [9]);

        Assert.Equal(hash, BookHash.Of(book));
        Assert.Equal(pictures, StarterBuilder.PictureFilesIn(book.PicturesPath).ToArray());
    }

    [Fact]
    public void ChangedContent_WithTheSameVersionAsMain_FailsTheVersionCheck()
    {
        BookInfo onMain = TinyBook("One.").Info with { Version = 3, ContentHash = "old" };

        Assert.NotNull(GitBaseline.VersionProblem("tiny", onMain with { ContentHash = "new" }, onMain));
        Assert.Null(GitBaseline.VersionProblem("tiny", onMain with { ContentHash = "new", Version = 4 }, onMain));
        Assert.Null(GitBaseline.VersionProblem("tiny", onMain, onMain));
        Assert.Null(GitBaseline.VersionProblem("tiny", onMain with { ContentHash = "new" }, null));
    }

    [Fact]
    public void ABookJson_WithATypoedKeyOrAMissingOne_FailsWithTheFileNamed()
    {
        BookFolder book = TinyBook("One.");
        Books.WriteInfo(book.Dir, book.Info);
        string path = Path.Combine(book.Dir, BookFolder.BookFile);
        Assert.Equal("Tiny", Books.ReadInfo(book.Dir).Title);

        File.WriteAllText(path, File.ReadAllText(path).Replace("\"ageMin\"", "\"ageMn\""));
        Assert.Contains(path, Assert.Throws<InvalidOperationException>(() => Books.ReadInfo(book.Dir)).Message);

        Books.WriteInfo(book.Dir, book.Info);
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"title\"", "\"name\""));
        Assert.Contains(path, Assert.Throws<InvalidOperationException>(() => Books.ReadInfo(book.Dir)).Message);
    }

    [Fact]
    public void BookJson_RoundTripsThroughTheWriter_SoStampChangesOnlyTheVersionAndHash()
    {
        BookFolder book = Books.Folder(TreasureStem);
        string before = File.ReadAllText(Path.Combine(book.Dir, BookFolder.BookFile)).ReplaceLineEndings("\n");

        Directory.CreateDirectory(_root);
        Books.WriteInfo(_root, book.Info);

        Assert.Equal(before, File.ReadAllText(Path.Combine(_root, BookFolder.BookFile)));
    }

    // X Marks the Treasure! builds from its folder the way the old test-project builder did: one picture per page, a picture cover, the folder's version in meta.json.
    [Fact]
    public void XMarksTheTreasure_BuildsFromItsFolder_WithOnePicturePerPageAndItsVersion()
    {
        BookFolder book = Books.Folder(TreasureStem);
        StoreStorySpec spec = book.ToSpec();

        Story story = StoreBuilder.Build(spec);

        Assert.Equal(StarterBuilder.PictureFilesOf(TreasureStem).Count, story.Pages.Count);
        Assert.All(story.Pages, p => Assert.NotNull(p.ImageFile));
        using JsonDocument meta = JsonDocument.Parse(StoreBuilder.MetaJson(spec, story));
        Assert.Equal(book.Info.Version, meta.RootElement.GetProperty("version").GetInt32());
        Assert.Equal(book.Info.Id, story.Id);
    }

    [Fact]
    public async Task APackageRebuiltFromUnchangedContent_CountsAsTheSame_WhateverItsTimestamps()
    {
        string first = Path.Combine(_root, "a.dino");
        string second = Path.Combine(_root, "b.dino");
        Directory.CreateDirectory(_root);

        await StarterBuilder.InScratchAsync(async library =>
        {
            Story story = StarterBuilder.WithPictures(StarterBuilder.Build("a02c0731b7ac475a896e9184f3575e7b", "T", "One.\n---\nTwo.", 0), []);
            await library.AddAsync(story);
            await StarterBuilder.WriteOneAsync(story, first, library, 1);
            await Task.Delay(2100, TestContext.Current.CancellationToken);
            await StarterBuilder.WriteOneAsync(story, second, library, 1);
            Assert.True(PackageContent.Same(first, second));
            await StarterBuilder.WriteOneAsync(story with { Title = "Other" }, second, library, 1);
            Assert.False(PackageContent.Same(first, second));
        });
    }

    private static Dictionary<string, string> AllCredits() =>
        UiLanguage.Supported.Where(l => l != UiLanguage.English).ToDictionary(l => l, l => "Mine " + l);

    // Slice 405: every back-cover name spelled in every non-English language (the fixture's writer "Me" and the maker, who illustrates).
    private static Dictionary<string, Dictionary<string, string>> AllNames() =>
        UiLanguage.Supported.Where(l => l != UiLanguage.English).ToDictionary(l => l, l => new Dictionary<string, string> { ["Me"] = "Me " + l + OwnScript(l), [BackCover.Maker] = BackCover.Maker + " " + l + OwnScript(l) });

    // A letter of the language's own script, for the languages that are not written in Latin letters (the builder refuses a name with none, Slice 405).
    private static string OwnScript(string language) => language switch
    {
        "ar" or "fa" => "ا",
        "ja" => "あ",
        "zh" => "中",
        "ru" => "я",
        _ => string.Empty,
    };

    [Fact]
    public void ABookJson_WithoutAllFourteenCreditLanguages_FailsWithTheFileNamed()
    {
        BookFolder book = TinyBook("One.");
        string path = Path.Combine(book.Dir, BookFolder.BookFile);
        var partial = AllCredits();
        partial.Remove("fa");
        partial["xx"] = "Mine";
        Books.WriteInfo(book.Dir, book.Info with { CreditsByLanguage = partial });

        string message = Assert.Throws<InvalidOperationException>(() => Books.ReadInfo(book.Dir)).Message;
        Assert.Contains(path, message);
        Assert.Contains("missing: fa", message);
        Assert.Contains("unknown: xx", message);
    }

    // Slice 643: a book.json may still hold the old hand-set tags array; nothing reads or checks it.
    [Fact]
    public void ABookJson_WithAnOldTagsArray_ReadsWithoutAnError()
    {
        BookFolder book = TinyBook("One.");
        Books.WriteInfo(book.Dir, book.Info with { Tags = JsonSerializer.SerializeToElement(new[] { "Hot", "Hot", "Sale" }) });

        Assert.NotNull(Books.ReadInfo(book.Dir).Tags);
    }

    // Slice 346: access is free or paid (a closed set; left out means paid) and productId a store id; neither is part of the hash, so marking a book never bumps its version.
    [Fact]
    public void ABookJson_ReadsFreeAndPaidAccessAndAProductId_AndRefusesAnythingElse()
    {
        BookFolder book = TinyBook("One.");
        Books.WriteInfo(book.Dir, book.Info with { Access = "free", ProductId = "uk.sirous.dinoreader.book.tiny" });
        BookInfo read = Books.ReadInfo(book.Dir);
        Assert.Equal(("free", "uk.sirous.dinoreader.book.tiny"), (read.Access, read.ProductId));
        Assert.Null(TinyBook("Two.").Info.Access);

        Books.WriteInfo(book.Dir, book.Info with { Access = "Free" });
        Assert.Contains("access must be one of free, paid", Assert.Throws<InvalidOperationException>(() => Books.ReadInfo(book.Dir)).Message);
        Books.WriteInfo(book.Dir, book.Info with { ProductId = "no spaces!" });
        Assert.Contains("is not a store product id", Assert.Throws<InvalidOperationException>(() => Books.ReadInfo(book.Dir)).Message);
    }

    [Fact]
    public void ChangingAccessOrProductId_NeverChangesTheHash_SoItNeverBumpsTheVersion()
    {
        BookFolder book = TinyBook("One.");
        string hash = BookHash.Of(book);

        Assert.Equal(hash, BookHash.Of(new BookFolder(book.Stem, book.Dir, book.Info with { Access = "free", ProductId = "uk.sirous.dinoreader.book.tiny" })));
    }

    [Fact]
    public void ChangingTags_NeverChangesTheHash_SoItNeverBumpsTheVersion()
    {
        BookFolder book = TinyBook("One.");
        string hash = BookHash.Of(book);

        Assert.Equal(hash, BookHash.Of(new BookFolder(book.Stem, book.Dir, book.Info with { Tags = JsonSerializer.SerializeToElement(new[] { "Hot", "New" }) })));
    }

    [Fact]
    public void MetaJson_CarriesTheGivenPackageBytes_AndNoneWhenAbsent_AndNeverTags()
    {
        StoreStorySpec spec = Books.StoreOnly[0].ToSpec();
        Story story = StoreBuilder.Build(spec);

        using JsonDocument sized = JsonDocument.Parse(StoreBuilder.MetaJson(spec, story, 9_000_000));
        Assert.False(sized.RootElement.TryGetProperty("tags", out _));
        Assert.Equal(9_000_000, sized.RootElement.GetProperty("bytes").GetInt64());

        using JsonDocument plain = JsonDocument.Parse(StoreBuilder.MetaJson(spec, story));
        Assert.False(plain.RootElement.TryGetProperty("tags", out _));
        Assert.False(plain.RootElement.TryGetProperty("bytes", out _));
    }

    private static readonly byte[] StandardPicture = [1, 2, 3];
    private static readonly byte[] QuickPicture = [5, 5];

    private BookFolder TwoPageBook()
    {
        BookFolder book = TinyBook("One.\n---\nTwo.");
        Directory.CreateDirectory(book.PicturesPath);
        File.WriteAllBytes(Path.Combine(book.PicturesPath, "1.jpg"), StandardPicture);
        File.WriteAllBytes(Path.Combine(book.PicturesPath, "2.jpg"), StandardPicture);
        return book;
    }

    private static void WriteQuick(BookFolder book, params string[] names)
    {
        Directory.CreateDirectory(QuickPack.FolderOf(book));
        foreach (string name in names)
        {
            File.WriteAllBytes(Path.Combine(QuickPack.FolderOf(book), name), QuickPicture);
        }
    }

    [Fact]
    public void Slice463_AQuickSetIsAPackOnlyWhenEveryPageIsThereAsARealFile()
    {
        BookFolder book = TwoPageBook();
        Assert.Null(QuickPack.Find(book));

        WriteQuick(book, "1.jpg");
        Assert.Null(QuickPack.Find(book)); // page 2 missing

        WriteQuick(book, "2.jpg");
        Assert.Equal(2, QuickPack.Find(book)!.Pages.Count);

        File.WriteAllText(Path.Combine(QuickPack.FolderOf(book), "2.jpg"), "version https://git-lfs.github.com/spec/v1\noid sha256:ab\nsize 2\n");
        Assert.Null(QuickPack.Find(book)); // never built from a pointer: the book ships standard only
        Assert.NotNull(QuickPack.FindSet(book)); // but the hash still sees the set
    }

    [Fact]
    public void Slice463_TheHashCoversACompleteQuickSet_AndIsTheSameWithPointersOrRealFiles()
    {
        BookFolder book = TwoPageBook();
        string plain = BookHash.Of(book);
        WriteQuick(book, "1.jpg");
        Assert.Equal(plain, BookHash.Of(book)); // incomplete: not part of it

        WriteQuick(book, "2.jpg");
        string with = BookHash.Of(book);
        Assert.NotEqual(plain, with);

        foreach (string name in new[] { "1.jpg", "2.jpg" })
        {
            File.WriteAllText(Path.Combine(QuickPack.FolderOf(book), name), $"version https://git-lfs.github.com/spec/v1\noid sha256:{HighResPack.Oid(Path.Combine(book.PicturesPath, name))}\nsize 2\n");
        }

        File.WriteAllBytes(Path.Combine(QuickPack.FolderOf(book), "x.tmp"), [1]);
        Assert.NotEqual(with, BookHash.Of(book)); // a pointer to another object is another hash
        WriteQuick(book, "1.jpg", "2.jpg");
        File.WriteAllBytes(Path.Combine(QuickPack.FolderOf(book), "2.jpg"), [7]);
        Assert.NotEqual(with, BookHash.Of(book)); // a quick-only change raises the version
    }

    [Fact]
    public async Task Slice463_TheQuickPackCarriesTheSameStoryWithTheQuickPictures_AndMetaListsItsSize()
    {
        BookFolder book = TwoPageBook();
        WriteQuick(book, "1.jpg", "2.jpg");
        string folder = Path.Combine(_root, "out");
        Directory.CreateDirectory(folder);
        long quickBytes = 0;
        Story built = StarterBuilder.WithPictures(StarterBuilder.Build(book.Info.Id, book.Info.Title, book.Text!, book.Info.Colour), StarterBuilder.PictureFilesIn(book.PicturesPath));

        await StarterBuilder.InScratchAsync(async library =>
        {
            await library.AddAsync(built);
            StarterBuilder.CopyPictures(built, StarterBuilder.PictureFilesIn(book.PicturesPath), library);
            await using (FileStream standard = File.Create(Path.Combine(folder, StoreBuilder.PackageFileName(3))))
            {
                await StoryPackageWriter.WriteAsync(built, library, standard, includeRecordings: false, version: 3);
            }

            quickBytes = await QuickPack.WriteAsync(built, library, QuickPack.Find(book)!, folder, 3);
        });

        string quickPath = Path.Combine(folder, QuickPack.QuickPackageFileName(3));
        Assert.Equal("story-v3.quick.dino", Path.GetFileName(quickPath));
        Assert.Equal(new FileInfo(quickPath).Length, quickBytes);
        Assert.Null(HighResPack.SameTextAndNames(Path.Combine(folder, StoreBuilder.PackageFileName(3)), quickPath));
        using System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(quickPath);
        Assert.Equal(QuickPicture, HighResPack.BytesOf(zip, "page-1.jpg"));
        Assert.Equal(QuickPicture, HighResPack.BytesOf(zip, "page-2.jpg"));

        using JsonDocument with = JsonDocument.Parse(StoreBuilder.MetaJson(book.ToSpec(), built, 1000, null, quickBytes));
        using JsonDocument without = JsonDocument.Parse(StoreBuilder.MetaJson(book.ToSpec(), built, 1000));
        Assert.Equal(quickBytes, with.RootElement.GetProperty("quickBytes").GetInt64());
        Assert.False(without.RootElement.TryGetProperty("quickBytes", out _));
    }

    [Fact]
    public async Task Slice463_AQuickSetWithAnotherPageCountThanTheStoryIsANamedProblem()
    {
        BookFolder book = TwoPageBook();
        string folder = Path.Combine(_root, "out");
        Directory.CreateDirectory(folder);
        HighResFiles files = new(["1.jpg", "2.jpg", "3.jpg"], null, null);
        Story built = StarterBuilder.WithPictures(StarterBuilder.Build(book.Info.Id, book.Info.Title, book.Text!, book.Info.Colour), StarterBuilder.PictureFilesIn(book.PicturesPath));

        await StarterBuilder.InScratchAsync(async library =>
        {
            await library.AddAsync(built);
            InvalidOperationException e = await Assert.ThrowsAsync<InvalidOperationException>(() => QuickPack.WriteAsync(built, library, files, folder, 3));
            Assert.Contains("quick page count differs", e.Message);
        });
    }

    [Fact]
    public async Task Slice658_AStoreBookThatFailsBeforeItsStoreFolderExistsReturnsTheRealMessage()
    {
        // "tiny" is not a content/dino folder, so the build fails before the store folder is made; the cleanup must not throw DirectoryNotFoundException over that.
        BookFolder book = TinyBook("One page.");
        string? previous = StoreBuilder.OutputFolder;
        StoreBuilder.OutputFolder = Path.Combine(_root, "never-made");
        try
        {
            string? problem = null;
            await StarterBuilder.InScratchAsync(async library => problem = await BookCommands.TryWriteStoreBookAsync(book, book.ToSpec(), library));

            Assert.Equal("tiny did not build: No book folder content/dino/tiny.", problem);
            Assert.False(Directory.Exists(StoreBuilder.OutputFolder));
        }
        finally
        {
            StoreBuilder.OutputFolder = previous;
        }
    }

    private BookFolder TinyBook(string text)
    {
        string dir = Path.Combine(_root, "tiny");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, BookFolder.StoryFile), text);
        var info = new BookInfo(BookKind.Store, "a02c0731b7ac475a896e9184f3575e7b", "Tiny", 1, 3, 6, "Me", "Mine", 0, "2026-10-27", 0, null, null, null, null, null, null, AllCredits(), "Me", NamesByLanguage: AllNames());
        return new BookFolder("tiny", dir, info);
    }
}
