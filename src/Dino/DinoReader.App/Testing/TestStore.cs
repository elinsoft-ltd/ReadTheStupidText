#if DINO_TEST_BOOKS
using System.IO.Compression;
using System.Text.Json;
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>How the Debug test store answers the store client's list (Slice 261): not at all (the live store), a fixed list, the same list with slow downloads, or "offline".</summary>
internal enum TestStoreMode
{
	Off,
	Ok,
	Slow,
	Stall,
	Offline,
	/// <summary>Slice 538 item 21 (Slice 453 follow-up 4): every list call hangs (60 s, or until it is cancelled, e.g. the flow taps Cancel on the picker's list wait) and then serves the same list as Ok; a Try again after Cancel and the silent prefetch stall the same way until the mode is switched (<c>test-store mode=liststall</c>); downloads are not slowed.</summary>
	ListStall,
	/// <summary>Slice 271: the same list as Ok, but <c>UnknownTagStem</c> lists a tag name this build does not know next to a known one (a newer store's), so a flow sees the unknown one dropped with no badge and no error.</summary>
	UnknownTag,
	/// <summary>Slice 357: the list is served as in Ok, but every book download is refused with that HTTP status and no body (as the Worker does), so a flow sees the row's own text per status.</summary>
	Status402,
	/// <summary>Slice 739 part D: refused as <see cref="StoreRefusedException"/> with 403, as the live store client throws it, so a sold book goes into the purchase wait and a flow can tap Cancel there.</summary>
	Status403,
	Status404,
	Status429,
	Status503,
	/// <summary>Slice 648c: the list as in Ok, but every book carries ages, minutes, a blurb, an author and themes (<see cref="TestStore.RichOf"/>), so a flow sees the book page's info line, blurb and both book rows. The default list is unchanged.</summary>
	Rich,
	/// <summary>Slice 739 D5: the list as in Ok, but every book fetch drops at once and goes into the store client's real retry wait (2, 5, 10, 20 s, about 37 s in all, or until the phone is back online), so a flow can tap Cancel on the book page during the network wait. Audio is held by <c>force-pack-failure mode=stall</c> with this store in <c>ok</c>.</summary>
	RetryWait,
}

#if DEBUG
/// <summary>Slice 641: the sound pack the test store lists for one book on request, with its reader fields.</summary>
internal sealed record TestPackSchema(string Stem, string Language, BookSchema Schema);

/// <summary>Slice 720 D1: a sound pack file on the phone that the test store lists for one book on request.</summary>
internal sealed record TestListedPack(string Stem, string Language, AudioPackInfo Pack);
#endif

/// <summary>
/// The Debug-only test store (Slice 261): lets the first-run book picker and the downloads run in a scripted flow without the live store. <see cref="StoreClient"/> asks it for the list while
/// <see cref="Mode"/> is on (the <c>test-store mode=ok|slow|offline|off</c> hook; off by default) and for any package whose address starts with <see cref="UrlScheme"/> (always, a Debug build never
/// has a live address like it). The books are the former starters, carried as Debug-only assets in <c>Resources/Raw/testbooks/</c>; Release has neither these assets nor this code.
/// Two of the books carry the Kids' favourite and Popular tags, so the "tagged first" order can be seen.
/// </summary>
internal static class TestStore
{
	public const string UrlScheme = "testbook:";
	/// <summary>The language the test store lists a pre-made audio pack in (Slice 262), for the book <see cref="AudioStem"/>.</summary>
	public const string AudioLanguage = "sv";
	private const string AudioStem = "gingerbread-man";
	private const string AudioAssetPrefix = "audio-";
	private const string FixtureClip = "fixture.m4a";
	private const string AssetExtension = ".dino";
	private const string UnknownTagStem = "good-enough"; // Slice 271: carries UnknownTag in TestStoreMode.UnknownTag
	// The tags array a newer store serves for the book: a name this build has no case for, then one it has. It goes through the same StoreTags.FromJson the real listing uses.
	private const string UnknownTagListing = """["FutureTag","Popular"]""";
	private const string TestCoverFolder = "test-store-covers";
	private const string TestCoverExtension = ".jpg";
	private const string ShelfListingFile = "shelf-listing.json";
	private const string PaidAccess = "paid";
	private const int MaxShelfProducts = 10;

	/// <summary>Slice 434: what the live list says about one shelf book (ages and, for a paid book, the sale fields <see cref="StoreCatalog"/> reads), from shelf-listing.json.</summary>
	private sealed record ShelfEntry(int? AgeMin, int? AgeMax, bool Paid, string? ProductId, IReadOnlyList<string>? UnlockedBy);
	private const int SlowChunks = 8;
	private const int SlowChunkMilliseconds = 350;
	// Stall: a chunk takes far longer than any flow waits, so a download is still in flight when the flow taps Cancel (a cancel ends the delay at once).
	private const int StallChunkMilliseconds = 30000;
	private const int ListStallMilliseconds = 60000; // Slice 538 item 21: the list call outlasts any flow's wait, so WaitCancel can be tapped on it
	private const int CopyBufferBytes = 81920;

	// Oldest first: the last one imported is the newest and so comes first on the shelf, as the former starters did.
	private static readonly string[] Stems = ["tortoise-and-hare", "gingerbread-man", "three-little-pigs", "good-enough"];

	// Listed with the tagged ones last on purpose: the picker must put them first.
	private static readonly Dictionary<string, StoreTag[]> TagsByStem = new() { ["three-little-pigs"] = [StoreTag.KidsFavourite], ["tortoise-and-hare"] = [StoreTag.Popular] };

#if DINO_TEST_STORE_ON
	// The Windows VM test package has no Debug hooks to switch the test store on, so it starts on (-p:DinoTestBooks=true).
	public static TestStoreMode Mode { get; set; } = TestStoreMode.Ok;
#else
	public static TestStoreMode Mode { get; set; } = TestStoreMode.Off;
#endif

	/// <summary>The test book stems, in import order (oldest first).</summary>
	public static IReadOnlyList<string> AllStems => Stems;

	public static bool IsListing => Mode != TestStoreMode.Off;

	/// <summary>Slice 404: the address of a package file on the device (the <c>full-shelf</c> hook's paid books, built by BookBuilder and copied onto the device); the store client reads it like a test book, never a network call.</summary>
	public const string FileScheme = "testfile:";

	public static bool Serves(string url) => url.StartsWith(UrlScheme, StringComparison.Ordinal) || url.StartsWith(FileScheme, StringComparison.Ordinal);

	private static Task<Stream> OpenSourceAsync(string url)
	{
		if (url.StartsWith(FileScheme, StringComparison.Ordinal))
		{
			return Task.FromResult<Stream>(File.OpenRead(url[FileScheme.Length..]));
		}

		string assetName = url[UrlScheme.Length..];
		if (assetName.EndsWith(PreviewSuffix, StringComparison.Ordinal))
		{
			return OpenPreviewCutAsync(assetName[..^PreviewSuffix.Length]);
		}

		string[] copyParts = assetName.Split(CopyMark);
		if (copyParts.Length > 1)
		{
			string mark = copyParts.Length > 2 ? copyParts[2] : string.Empty;
			return OpenCopyAsync(copyParts[0], copyParts[1], retitle: mark == LastMark, thanks: mark == ThanksMark);
		}

		return assetName.StartsWith(AudioAssetPrefix, StringComparison.Ordinal) ? Task.FromResult<Stream>(new MemoryStream(FixturePack(PackLanguageOf(assetName)), writable: false)) : FileSystem.OpenAppPackageFileAsync(assetName);
	}

	private const char CopyMark = '#';
	private const string LastMark = "last";
	private const string ThanksMark = "thanks";

	/// <summary>Slice 686 item 10: the <c>import-test-book</c> name of a copy of a test book whose back cover carries a made-up thanks sentence (no test book has one; the only real book with one is paid).</summary>
	public const string ThanksBookName = "thanks-book";
	private const string ThanksStem = "three-little-pigs";
	private const string ThanksBookId = "7ba11686000000000000000000000001";
	private const string ThanksSentence = "Thank you for reading this test book.";

	/// <summary>The listing line of the thanks copy: the test book's own, under the copy's id and address.</summary>
	public static async Task<StoreItem> ThanksBookAsync()
	{
		StoreItem original = await FindAsync(ThanksStem) ?? throw new InvalidOperationException($"No test book {ThanksStem}");
		return original with { Id = ThanksBookId, DownloadUrl = CopyUrlOf(ThanksStem, ThanksBookId) + CopyMark + ThanksMark, Audio = null };
	}

	/// <summary>Slice 648 E6: the address of a paid test book's free preview, <c>testbook:&lt;stem&gt;.dino@preview</c>: the same package with its story cut to <see cref="PreviewPages"/> pages and no back cover, with the real book id, as the Worker's preview file is.</summary>
	public const string PreviewSuffix = "@preview";

	/// <summary>The pages of a test book's preview (the real previews have 2, or 3 for two books).</summary>
	public const int PreviewPages = 2;

	private static async Task<Stream> OpenPreviewCutAsync(string assetName)
	{
		await using Stream asset = await FileSystem.OpenAppPackageFileAsync(assetName);
		using var source = new MemoryStream();
		await asset.CopyToAsync(source);
		source.Position = 0;
		var output = new MemoryStream();
		using (var read = new ZipArchive(source, ZipArchiveMode.Read))
		using (var write = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
		{
			foreach (ZipArchiveEntry entry in read.Entries)
			{
				ZipArchiveEntry target = write.CreateEntry(entry.FullName);
				await using Stream to = target.Open();
				if (entry.FullName == StoryPackageManifest.StoryFileName)
				{
					using var reader = new StreamReader(entry.Open());
					Story story = StoryJson.Deserialize(await reader.ReadToEndAsync());
					await to.WriteAsync(System.Text.Encoding.UTF8.GetBytes(StoryJson.Serialize(story with { Pages = [.. story.Pages.Take(PreviewPages)], BackCover = null })));
					continue;
				}

				await using Stream from = entry.Open();
				await from.CopyToAsync(to);
			}
		}

		output.Position = 0;
		return output;
	}

	/// <summary>Slice 601 (<c>big-shelf</c> hook): the address of a test book served under another book id, <c>testbook:&lt;stem&gt;.dino#&lt;copy id&gt;</c>: the same package with only its manifest id replaced, so the store client imports it as a book of its own.
	/// With <paramref name="last"/> (<c>#last</c> after the id) its title is also <see cref="BigShelfPlan.LastTitle"/>, which a flow waits for.</summary>
	public static string CopyUrlOf(string stem, string copyId, bool last = false) => UrlScheme + AssetNameOf(stem) + CopyMark + copyId + (last ? CopyMark + LastMark : string.Empty);

	private static Story WithThanks(Story story) => story with
	{
		BackCover = (story.BackCover ?? throw new InvalidOperationException("The test book has no back cover.")) with
		{
			ThanksByLanguage = new() { [BackCover.ThanksFallbackLanguage] = ThanksSentence },
		},
	};

	private static async Task<Stream> OpenCopyAsync(string assetName, string copyId, bool retitle, bool thanks)
	{
		await using Stream asset = await FileSystem.OpenAppPackageFileAsync(assetName);
		using var source = new MemoryStream();
		await asset.CopyToAsync(source);
		source.Position = 0;
		var output = new MemoryStream();
		using (var read = new ZipArchive(source, ZipArchiveMode.Read))
		using (var write = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
		{
			foreach (ZipArchiveEntry entry in read.Entries)
			{
				ZipArchiveEntry target = write.CreateEntry(entry.FullName);
				await using Stream to = target.Open();
				if (entry.FullName == StoryPackageManifest.ManifestFileName)
				{
					using var reader = new StreamReader(entry.Open());
					await to.WriteAsync(System.Text.Encoding.UTF8.GetBytes((StoryPackageManifest.Parse(await reader.ReadToEndAsync()) with { Id = copyId }).ToJson()));
					continue;
				}

				if ((retitle || thanks) && entry.FullName == StoryPackageManifest.StoryFileName)
				{
					using var reader = new StreamReader(entry.Open());
					Story story = StoryJson.Deserialize(await reader.ReadToEndAsync());
					await to.WriteAsync(System.Text.Encoding.UTF8.GetBytes(StoryJson.Serialize(thanks ? WithThanks(story) : story with { Title = BigShelfPlan.LastTitle })));
					continue;
				}

				await using Stream from = entry.Open();
				await from.CopyToAsync(to);
			}
		}

		output.Position = 0;
		return output;
	}

	public static string AssetNameOf(string stem) => stem + AssetExtension;

	/// <summary>The list the test store serves for the current mode.</summary>
	public static async Task<StoreListing> ListAsync(CancellationToken cancel = default)
	{
		if (Mode == TestStoreMode.Offline)
		{
			return new StoreListing(StoreLoadStatus.Offline, []);
		}

		if (Mode == TestStoreMode.ListStall)
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[TestStore] list stalled until cancelled"); // Slice 538 item 21: proves the stall branch ran
#endif
			await Task.Delay(ListStallMilliseconds, cancel); // a Cancel on the list wait ends the delay at once (OperationCanceledException, as a real cancelled list call)
		}

		var items = new List<StoreItem>();
		foreach (string stem in Stems.Reverse())
		{
			items.Add(await ItemOfAsync(stem));
		}

		await AddShelfItemsAsync(items);
		return new StoreListing(StoreLoadStatus.Ok, StoreCatalog.Readable(items));
	}

	/// <summary>The listing line of one test book, or null for an unknown stem or id.</summary>
	public static async Task<StoreItem?> FindAsync(string stemOrId)
	{
		foreach (string stem in Stems)
		{
			StoreItem item = await ItemOfAsync(stem);
			if (string.Equals(stem, stemOrId, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Id, stemOrId, StringComparison.OrdinalIgnoreCase))
			{
				return item;
			}
		}

		return null;
	}

	/// <summary>Slice 434: the listing line of a book package on disk (the offline Windows VM's full shelf), downloaded through the <see cref="FileScheme"/> address, so no network and no receipt are involved.</summary>
	public static async Task<StoreItem> ItemFromPackageAsync(string path, bool withSale = false)
	{
		await using FileStream file = File.OpenRead(path);
		using var copy = new MemoryStream();
		await file.CopyToAsync(copy);
		StoryPackageManifest manifest = ManifestOf(copy);
		copy.Position = 0;
		Story story = await StoryPackageReader.ReadStoryOnlyAsync(copy);
		ShelfEntry? entry = ShelfEntryOf(manifest.Id);
		string? cover = await CoverUrlOfAsync(copy, story, manifest.Id);
		var item = new StoreItem(manifest.Id, story.Title, story.Language, manifest.SchemaVersion, manifest.Version ?? 1, story.Pages.Count, null, cover, FileScheme + path, AgeMin: entry?.AgeMin, AgeMax: entry?.AgeMax, Bytes: copy.Length);
		return withSale && entry is { Paid: true } ? item with { Sale = BookSale.Paid, ProductId = entry.ProductId, UnlockedBy = entry.UnlockedBy } : item;
	}

	// Slice 434: the staged shelf books (the offline VM's full-shelf folder) are listed too, after the four test books and never twice; Debug flows (no DINO_TEST_STORE_ON) list only the four.
	private static async Task AddShelfItemsAsync(List<StoreItem> items)
	{
#if DINO_TEST_STORE_ON
		string folder = Path.Combine(FileSystem.AppDataDirectory, FullShelfPlan.PackageFolder);
		if (!Directory.Exists(folder))
		{
			return;
		}

		foreach (string path in Directory.EnumerateFiles(folder, "*" + AssetExtension).Order(StringComparer.OrdinalIgnoreCase))
		{
			StoreItem shelf = await ItemFromPackageAsync(path, withSale: true); // the Store tab shows the live list's sale state; the shelf import (PackageItemsAsync) keeps the books free so no receipt is asked
			if (items.All(item => !string.Equals(item.Id, shelf.Id, StringComparison.OrdinalIgnoreCase)))
			{
				items.Add(shelf);
			}
		}
#else
		await Task.CompletedTask;
#endif
	}

	// Slice 434: the Store card's thumbnail is the cover picture inside the package, written once to the cache and served as a <see cref="FileScheme"/> address that the store client's cover read opens (no network). Null for a colour cover.
	private static async Task<string?> CoverUrlOfAsync(MemoryStream package, Story story, string id)
	{
#if !DINO_TEST_STORE_ON
		if (Mode != TestStoreMode.Rich) // Debug flows list the books without covers; only the rich list shows them
		{
			return null;
		}
#endif
		if (story.CoverImageFile is not { } name)
		{
			return null;
		}

		package.Position = 0;
		using var zip = new ZipArchive(package, ZipArchiveMode.Read, leaveOpen: true);
		ZipArchiveEntry? entry = zip.Entries.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
		if (entry is null)
		{
			return null;
		}

		string path = Path.Combine(FileSystem.CacheDirectory, TestCoverFolder, id + TestCoverExtension);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		await using Stream source = entry.Open();
		await using FileStream target = File.Create(path);
		await source.CopyToAsync(target);
		return FileScheme + path;
	}

	/// <summary>The cover file behind a <see cref="FileScheme"/> cover address, or null when it is not one or the file is gone.</summary>
	public static string? CoverFileOf(string? coverUrl) =>
		coverUrl is not null && coverUrl.StartsWith(FileScheme, StringComparison.Ordinal) && File.Exists(coverUrl[FileScheme.Length..]) ? coverUrl[FileScheme.Length..] : null;

	// Slice 434: shelf-listing.json (id -> { min, max, access, productId, unlockedBy }) sits in the full-shelf folder, written by fetch-shelf-packages.mjs from the live list and copied in with the packages.
	private static ShelfEntry? ShelfEntryOf(string id)
	{
#if DINO_TEST_STORE_ON
		string file = Path.Combine(FileSystem.AppDataDirectory, FullShelfPlan.PackageFolder, ShelfListingFile);
		if (!File.Exists(file))
		{
			return null;
		}

		using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
		return doc.RootElement.TryGetProperty(id, out JsonElement entry) && entry.ValueKind == JsonValueKind.Object ? ParseShelfEntry(entry) : null;
#else
		return null;
#endif
	}

	private static ShelfEntry ParseShelfEntry(JsonElement entry)
	{
		int? low = entry.TryGetProperty("min", out JsonElement min) && min.TryGetInt32(out int lowValue) ? lowValue : null;
		int? high = entry.TryGetProperty("max", out JsonElement max) && max.TryGetInt32(out int highValue) ? highValue : null;
		bool complete = low is not null && high is not null;
		bool paid = entry.TryGetProperty("access", out JsonElement access) && access.GetString() == PaidAccess;
		string? product = entry.TryGetProperty("productId", out JsonElement productId) ? productId.GetString() : null;
		string[]? unlockedBy = entry.TryGetProperty("unlockedBy", out JsonElement products) && products.ValueKind == JsonValueKind.Array
			? [.. products.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Take(MaxShelfProducts)]
			: null;
		return new ShelfEntry(complete ? low : null, complete ? high : null, paid, product, unlockedBy);
	}

	private static async Task<StoreItem> ItemOfAsync(string stem)
	{
		await using Stream asset = await FileSystem.OpenAppPackageFileAsync(AssetNameOf(stem));
		using var copy = new MemoryStream();
		await asset.CopyToAsync(copy);
		StoryPackageManifest manifest = ManifestOf(copy);
		copy.Position = 0;
		Story story = await StoryPackageReader.ReadStoryOnlyAsync(copy);
		StoreTag[] tags = TagsByStem.TryGetValue(stem, out StoreTag[]? found) ? found : [];
		if (Mode == TestStoreMode.UnknownTag && stem == UnknownTagStem)
		{
			using JsonDocument listed = JsonDocument.Parse(UnknownTagListing);
			tags = [.. StoreTags.FromJson(listed.RootElement)]; // Slice 271 (Slice 269): the real parse drops the name this build has no case for
		}

		(int? ageMin, int? ageMax) = AgesOf(stem);
		string? cover = await CoverUrlOfAsync(copy, story, manifest.Id);
		var item = new StoreItem(manifest.Id, story.Title, story.Language, manifest.SchemaVersion, manifest.Version ?? 1, story.Pages.Count, null, cover, UrlScheme + AssetNameOf(stem), AgeMin: ageMin, AgeMax: ageMax, Tags: tags, Bytes: copy.Length, Audio: AudioListing(stem));
		StoreItem sold = FakePurchases.Marked(Mode == TestStoreMode.Rich ? RichOf(item, stem) : item, stem); // Slice 346: sold when the fake-purchases hook says so
		if (sold.Sale != BookSale.Paid)
		{
			return sold;
		}

		StoreItem previewed = sold with { PreviewUrl = UrlScheme + AssetNameOf(stem) + PreviewSuffix }; // Slice 648 E6: a paid test book lists its free preview, as the Worker's list does
		return Mode == TestStoreMode.Rich ? WithPreviewSound(previewed, stem) : previewed;
	}

	private const string RichAuthorOne = "Test Author One";
	private const string RichAuthorTwo = "Test Author Two";
	private const string RichBlurbKey = "en";
	private const int RichMinutes = 4;

	/// <summary>Slice 648c (<c>test-store mode=rich</c>): ages, minutes, an English blurb, an author and themes for the four test books. Pigs and Gingerbread share an author (so "From the same author" shows on Pigs); Tortoise shares Pigs' theme (so "If you like this one" shows there); Good Enough has the other author and older ages.</summary>
	internal static StoreItem RichOf(StoreItem item, string stem)
	{
		bool older = stem == UnknownTagStem;
		string author = stem is "three-little-pigs" or "gingerbread-man" ? RichAuthorOne : RichAuthorTwo;
		StoreTheme theme = stem switch
		{
			"three-little-pigs" or "tortoise-and-hare" => StoreTheme.Bedtime,
			"gingerbread-man" => StoreTheme.Animals,
			_ => StoreTheme.Funny,
		};
		var blurbs = new Dictionary<string, string> { [RichBlurbKey] = $"A short test blurb for {item.Title}: one calm sentence that tells a parent what the story is about." };
		return item with { AgeMin = older ? 6 : 3, AgeMax = older ? 8 : 5, Minutes = RichMinutes, Author = author, Blurbs = blurbs, Themes = [theme], Paperbacks = PaperbacksOf(stem) };
	}

	// Slice 775 part E: the paperback cases of the rich list, one book each, so a scripted run sees every form of the "Buy the paperback" row. The products are made up (Amazon answers "page not found").
	//   three-little-pigs: links in English, Farsi and Arabic (its own link in each of them)
	//   gingerbread-man: an English link only ("On Amazon", "in English" for any other story language)
	//   tortoise-and-hare and good-enough: no link, so no row
	private static Dictionary<string, string>? PaperbacksOf(string stem) => stem switch
	{
		"three-little-pigs" => new() { ["en"] = TestPaperback + "PIGSEN", ["fa"] = TestPaperback + "PIGSFA", ["ar"] = TestPaperback + "PIGSAR" },
		"gingerbread-man" => new() { ["en"] = TestPaperback + "GINGEREN" },
		_ => null,
	};

	private const string TestPaperback = "https://www.amazon.co.uk/dp/TEST";

	// Slice 434: the offline Windows VM's Store tab (shot 06) shows each book's "Ages x-y", which only the live list carries; its test list gets the books' real ranges (content/dino/<stem>/book.json).
	// Only the VM package (DINO_TEST_STORE_ON) has them: the Debug flows keep the list without ages, so no age chip appears in their store pages.
	private static (int? Min, int? Max) AgesOf(string stem)
	{
#if DINO_TEST_STORE_ON
		return stem == UnknownTagStem ? (6, 8) : (3, 5);
#else
		return (null, null);
#endif
	}

	// Slice 262: one test book (gingerbread-man) lists a pre-made audio pack in AudioLanguage, so the side-language flow sees a pack arrive; the other books list none, so the quiet "has no audio yet" line shows.
	private static IReadOnlyDictionary<string, AudioPackInfo>? AudioListing(string stem)
	{
		var packs = new Dictionary<string, AudioPackInfo>();
		if (stem == AudioStem)
		{
			packs[AudioLanguage] = FixtureListing(stem);
		}

#if DEBUG
		// Slice 641: the pack the store-pack-schema hook lists, with its reader fields.
		if (_packSchema is { } set && set.Stem == stem)
		{
			packs[set.Language] = FixtureListing(stem, set.Language) with { Schema = set.Schema }; // Slice 801: the zip is that language's own, so the pack can also land
		}

		// Slice 720 D1: the pack with the book's real texts that the list-audio-pack hook lists.
		if (_listedPack is { } listed && listed.Stem == stem)
		{
			packs[listed.Language] = listed.Pack;
		}
#endif

		return packs.Count > 0 ? packs : null;
	}

	private static AudioPackInfo FixtureListing(string stem, string language = AudioLanguage) =>
		new(1, FixturePack(language).Length, UrlScheme + AudioAssetPrefix + stem + (language == AudioLanguage ? string.Empty : LanguageMark + language) + PackExtension) { Schema = FixturePackSchema.ThisReader };

	private const char LanguageMark = '@';
	private const string PackExtension = ".zip";
	private const string PreviewSoundOther = "en"; // Slice 693: with AudioLanguage, the second language of a paid test book's preview sound

	// A pack's language from its asset name (audio-<stem>.zip is AudioLanguage; audio-<stem>@<language>.zip is that language).
	private static string PackLanguageOf(string assetName)
	{
		int mark = assetName.IndexOf(LanguageMark);
		return mark < 0 ? AudioLanguage : assetName[(mark + 1)..^PackExtension.Length];
	}

	/// <summary>
	/// Slice 693 (<c>test-store mode=rich</c>): a paid test book lists sound for its free preview, and for the book itself, in <see cref="AudioLanguage"/> and <c>en</c>, so a scripted flow can open a preview and switch its
	/// language (the second language is added as a story language with the <c>shelf-audio</c> hook). The packs are the fixture ones, one clip each.
	/// </summary>
	private static StoreItem WithPreviewSound(StoreItem item, string stem)
	{
		var packs = new Dictionary<string, AudioPackInfo> { [AudioLanguage] = FixtureListing(stem), [PreviewSoundOther] = FixtureListing(stem, PreviewSoundOther) };
		return item with { Audio = packs, PreviewAudio = packs };
	}

#if DEBUG
	private static TestPackSchema? _packSchema;

	/// <summary>Slice 641: sets (or with null clears) the sound pack the <c>store-pack-schema</c> hook lists.</summary>
	public static void ListPackSchema(TestPackSchema? packSchema) => _packSchema = packSchema;

	private static TestListedPack? _listedPack;

	/// <summary>Slice 720 D1: sets (or with null clears) the sound pack the <c>list-audio-pack</c> hook lists.</summary>
	public static void ListPack(TestListedPack? pack) => _listedPack = pack;
#endif

	// A pack of one clip for the book in AudioLanguage, built in memory (manifest v3 + a 4-byte clip), so the real pack store's size check, unzip, completeness check and rename all run.
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> FixtureZips = new();

	private static byte[] FixturePack(string language) => FixtureZips.GetOrAdd(language, BuildFixturePack);

	private static byte[] BuildFixturePack(string language)
	{
		using var stream = new MemoryStream();
		using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
		{
			string manifest = $$"""{"version":3,"book":"test","language":"{{language}}","entries":[{"index":0,"hash":"{{PremadeAudio.HashOf("x")}}","clip":"{{FixtureClip}}"}]}""";
			using (var writer = new StreamWriter(zip.CreateEntry(PremadeAudio.ManifestFile).Open()))
			{
				writer.Write(manifest);
			}

			using Stream clip = zip.CreateEntry(FixtureClip).Open();
			clip.Write([1, 2, 3, 4]);
		}

		return stream.ToArray();
	}

	private static StoryPackageManifest ManifestOf(MemoryStream package)
	{
		package.Position = 0;
		using var zip = new ZipArchive(package, ZipArchiveMode.Read, leaveOpen: true);
		ZipArchiveEntry entry = zip.GetEntry(StoryPackageManifest.ManifestFileName) ?? throw new StoryPackageException("A test book has no manifest.");
		using var reader = new StreamReader(entry.Open());
		return StoryPackageManifest.Parse(reader.ReadToEnd());
	}

	private static System.Net.HttpStatusCode? RefusalOf(TestStoreMode mode) => mode switch
	{
		TestStoreMode.Status402 => System.Net.HttpStatusCode.PaymentRequired,
		TestStoreMode.Status403 => System.Net.HttpStatusCode.Forbidden,
		TestStoreMode.Status404 => System.Net.HttpStatusCode.NotFound,
		TestStoreMode.Status429 => System.Net.HttpStatusCode.TooManyRequests,
		TestStoreMode.Status503 => System.Net.HttpStatusCode.ServiceUnavailable,
		_ => null,
	};

	/// <summary>Writes the test book behind <paramref name="url"/> to <paramref name="toPath"/>, reporting bytes as a download would; in slow mode in a few timed chunks.</summary>
	public static async Task CopyAsync(string url, string toPath, Action<long, long?>? bytes, CancellationToken cancel)
	{
		if (RefusalOf(Mode) is { } refusal)
		{
			if (refusal == System.Net.HttpStatusCode.Forbidden)
			{
				throw new StoreRefusedException(refusal, null); // Slice 739 part D: only this type starts the purchase wait
			}

			throw new HttpRequestException($"The test store refuses with {(int)refusal}.", null, refusal); // Slice 357: the Worker's answer for the status, with no body
		}

		await using Stream asset = await OpenSourceAsync(url);
		using var all = new MemoryStream();
		await asset.CopyToAsync(all, cancel);
		Directory.CreateDirectory(Path.GetDirectoryName(toPath)!);
		await using FileStream file = File.Create(toPath);
		long total = all.Length;
		bool timed = Mode is TestStoreMode.Slow or TestStoreMode.Stall;
		int chunk = timed ?(int)Math.Max(1, total / SlowChunks) : CopyBufferBytes;
		all.Position = 0;
		byte[] buffer = new byte[chunk];
		long done = 0;
		int read;
		while ((read = await all.ReadAsync(buffer, cancel)) > 0)
		{
			await file.WriteAsync(buffer.AsMemory(0, read), cancel);
			done += read;
			bytes?.Invoke(done, total);
			if (timed)
			{
				await Task.Delay(Mode == TestStoreMode.Stall ? StallChunkMilliseconds : SlowChunkMilliseconds, cancel);
			}
		}
	}
}
#endif
