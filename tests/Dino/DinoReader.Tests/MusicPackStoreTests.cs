using System.Security.Cryptography;
using System.Text;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 656c C1/C2: the music tracks on disk, one file per track: adopt the packs-13 folder by sha256, publish a finished partial only when its hash matches, read the list from the catalog.</summary>
public sealed class MusicPackStoreTests : IDisposable
{
	private const string CatalogUrl = "https://h/packs.json";
	private const string ListUrl = "https://h/packs-14/dino-music-tracks-2.json";
	private readonly string _root = Path.Combine(Path.GetTempPath(), "music-pack-store-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	internal static string Sha(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

	internal static string ListJson(string version, params (string Id, string Body)[] tracks) =>
		$$"""{"id":"dino-music-tracks","kind":"music","version":"{{version}}","defaultLoudness":0.4,"credits":["c1"],"tracks":[{{string.Join(",", tracks.Select((t, i) =>
			$$"""{"id":"{{t.Id}}","title":"{{t.Id}}","author":"A","file":"{{t.Id}}.m4a","seconds":60,"sha256":"{{Sha(t.Body)}}","sizeBytes":{{Encoding.UTF8.GetByteCount(t.Body)}},"order":{{i + 1}}}"""))}}]}""";

	internal const string Catalog = """[{"id":"dino-music-tracks","kind":"music","version":"2","sha256":"x","sizeBytes":10,"url":"https://h/packs-14/dino-music-tracks-2.json"}]""";

	private MusicPackStore Store(Func<string, string>? text = null, List<string>? log = null) =>
		new(_root, (url, _) => Task.FromResult((text ?? (u => u == CatalogUrl ? Catalog : ListJson("2", ("a", "AAAA"), ("b", "BBBB"))))(url)), CatalogUrl, line => log?.Add(line));

	private void WriteLegacy(int version, params (string Id, string File, string Body)[] tracks)
	{
		string folder = Path.Combine(_root, $"dino-music-v{version}");
		Directory.CreateDirectory(folder);
		foreach ((string _, string file, string body) in tracks)
		{
			File.WriteAllText(Path.Combine(folder, file), body);
		}

		string items = string.Join(",", tracks.Select((t, i) => $$"""{"id":"{{t.Id}}","file":"{{t.File}}","order":{{i + 1}},"sha256":"{{Sha(t.Body)}}"}"""));
		File.WriteAllText(Path.Combine(folder, "music.json"), $$"""{"version":"{{version}}","tracks":[{{items}}]}""");
	}

	[Fact]
	public void The_packs_13_folder_is_adopted_by_sha256_and_removed()
	{
		WriteLegacy(13, ("a", "old-a.mp3", "AAAA"), ("b", "old-b.mp3", "BBBB"));
		MusicPackStore store = Store();

		store.AdoptLegacyFolder();

		Assert.False(Directory.Exists(Path.Combine(_root, "dino-music-v13")));
		Assert.Equal(["old-a.mp3", "old-b.mp3"], store.FilesOnPhone().Select(f => f.Name).Order());
		Assert.Equal(["a", "b"], store.Installed!.ReadyIds.Order());
		Assert.True(File.Exists(store.Installed.PathOf("a")));
	}

	[Fact]
	public void Adopting_twice_is_harmless()
	{
		WriteLegacy(13, ("a", "old-a.mp3", "AAAA"));
		MusicPackStore store = Store();
		store.AdoptLegacyFolder();
		store.AdoptLegacyFolder();

		Assert.Single(store.FilesOnPhone());
	}

	[Fact]
	public async Task A_finished_partial_with_the_right_hash_is_moved_into_place_and_raises_Changed_once()
	{
		MusicPackStore store = Store();
		MusicTrackList list = (await store.RefreshListAsync(TestContext.Current.CancellationToken))!;
		MusicListedTrack a = list.Tracks[0];
		Directory.CreateDirectory(store.Folder);
		File.WriteAllText(store.PartialPath(a), "AAAA");
		int changed = 0;
		store.Changed += () => changed++;

		bool ok = await store.PublishAsync(a, TestContext.Current.CancellationToken);

		Assert.True(ok);
		Assert.Equal(1, changed);
		Assert.False(File.Exists(store.PartialPath(a)));
		Assert.Equal(["a"], store.Installed!.ReadyIds);
	}

	[Fact]
	public async Task A_partial_with_the_wrong_hash_is_deleted_and_never_plays()
	{
		MusicPackStore store = Store();
		MusicListedTrack a = (await store.RefreshListAsync(TestContext.Current.CancellationToken))!.Tracks[0];
		File.WriteAllText(store.PartialPath(a), "garbage");

		bool ok = await store.PublishAsync(a, TestContext.Current.CancellationToken);

		Assert.False(ok);
		Assert.False(File.Exists(store.PartialPath(a)));
		Assert.Null(store.Installed);
	}

	[Fact]
	public async Task The_list_is_read_from_the_catalog_and_cached_for_the_next_start()
	{
		MusicPackStore first = Store();
		await first.RefreshListAsync(TestContext.Current.CancellationToken);

		MusicPackStore offline = Store(_ => throw new HttpRequestException("offline"));
		MusicTrackList? cached = await offline.RefreshListAsync(TestContext.Current.CancellationToken);

		Assert.Equal(["a", "b"], cached!.Tracks.Select(t => t.Id));
		Assert.Equal(["c1"], offline.Credits);
	}

	[Fact]
	public async Task A_list_of_another_version_raises_Replaced_with_the_old_and_the_new_manifest()
	{
		await Store().RefreshListAsync(TestContext.Current.CancellationToken);
		(string Old, string New)? seen = null;
		MusicPackStore newer = Store(u => u == CatalogUrl ? Catalog : ListJson("3", ("a", "AAAA")));

		newer.Replaced += (old, now) => seen = (old.Version, now.Version);
		await newer.RefreshListAsync(TestContext.Current.CancellationToken);

		Assert.Equal(("2", "3"), seen);
	}

	[Fact]
	public async Task Files_no_track_wants_are_deleted()
	{
		WriteLegacy(13, ("a", "old-a.mp3", "AAAA"), ("z", "old-z.mp3", "ZZZZ"));
		MusicPackStore store = Store();
		store.AdoptLegacyFolder();
		MusicTrackList list = (await store.RefreshListAsync(TestContext.Current.CancellationToken))!;

		store.Delete(DinoReader.Core.MusicDownloads.MusicDownloadPlan.Build(list.Tracks, store.FilesOnPhone()).Delete);

		Assert.Equal(["old-a.mp3"], store.FilesOnPhone().Select(f => f.Name));
		Assert.False(File.Exists(Path.Combine(store.Folder, "old-z.mp3")));
	}

	[Fact]
	public async Task Stale_partial_files_of_tracks_no_longer_listed_are_deleted()
	{
		MusicPackStore store = Store();
		MusicTrackList list = (await store.RefreshListAsync(TestContext.Current.CancellationToken))!;
		File.WriteAllText(Path.Combine(store.Folder, "gone.m4a.partial"), "x");
		File.WriteAllText(store.PartialPath(list.Tracks[0]), "AA");

		store.DeleteStalePartials(list);

		Assert.False(File.Exists(Path.Combine(store.Folder, "gone.m4a.partial")));
		Assert.True(File.Exists(store.PartialPath(list.Tracks[0])));
	}
}
