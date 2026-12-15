using System.IO.Compression;
using System.Security.Cryptography;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 655: an installed music pack is replaced when the catalog lists a higher version; a failed download keeps the old one.</summary>
public sealed class MusicPackUpdateTests : IDisposable
{
	private readonly string _dir = Path.Combine(Path.GetTempPath(), "music-pack-update-" + Guid.NewGuid().ToString("N"));
	private string Root => Path.Combine(_dir, "root");
	private string OwnFolder => Path.Combine(Root, "own-music");

	public void Dispose()
	{
		if (Directory.Exists(_dir))
		{
			Directory.Delete(_dir, recursive: true);
		}
	}

	private sealed class ZipFetcher(string zip, bool fail = false) : IAudioPackFetcher
	{
		public int Calls { get; private set; }

		public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel)
		{
			Calls++;
			if (fail)
			{
				throw new HttpRequestException("offline");
			}

			File.Copy(zip, toPath, overwrite: true);
			return Task.CompletedTask;
		}
	}

	// A music pack zip: dino-music/music.json plus one .m4a per track id, in that order.
	private string MakeZip(string version, params string[] ids)
	{
		string path = Path.Combine(_dir, $"dino-music-{version}.zip");
		Directory.CreateDirectory(_dir);
		File.Delete(path);
		using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
		{
			string tracks = string.Join(",", ids.Select((id, i) => $$"""{"id":"{{id}}","file":"{{id}}.m4a","order":{{i + 1}}}"""));
			Write(zip, "dino-music/music.json", $$"""{"version":"{{version}}","tracks":[{{tracks}}]}""");
			foreach (string id in ids)
			{
				Write(zip, $"dino-music/{id}.m4a", id);
			}
		}

		return path;
	}

	private static void Write(ZipArchive zip, string name, string text)
	{
		using var writer = new StreamWriter(zip.CreateEntry(name).Open());
		writer.Write(text);
	}

	private static string Catalog(string zip, string version) =>
		$$"""[{"id":"dino-music","kind":"music","version":"{{version}}","url":"https://x/{{version}}.zip","sha256":"{{Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip)))}}"}]""";

	private MusicPackStore Store(string catalog, IAudioPackFetcher fetcher) => new(Root, _dir, fetcher, _ => Task.FromResult(catalog), _ => { });

	private async Task<MusicPackStore> InstalledV1Async()
	{
		string v1 = MakeZip("1", "esta-tarde", "dunes");
		var first = Store(Catalog(v1, "1"), new ZipFetcher(v1));
		Assert.Equal(MusicInstall.Installed, await first.EnsureAsync(CancellationToken.None));
		Directory.CreateDirectory(OwnFolder);
		File.WriteAllText(Path.Combine(OwnFolder, "mine.mp3"), "mine");
		return first;
	}

	[Fact]
	public async Task A_newer_catalog_version_replaces_the_pack_and_keeps_the_own_music_folder()
	{
		await InstalledV1Async();
		string v2 = MakeZip("2", "dunes", "dust");
		var fetcher = new ZipFetcher(v2);
		var store = Store(Catalog(v2, "2"), fetcher);

		Assert.Equal("1", store.Installed?.Manifest.Version);
		Assert.Equal(MusicInstall.Installed, await store.UpdateAsync(CancellationToken.None));

		Assert.Equal("2", store.Installed?.Manifest.Version);
		Assert.Equal(["dunes", "dust"], store.Installed?.Manifest.DefaultOrder);
		Assert.False(Directory.Exists(Path.Combine(Root, "dino-music-v1")));
		Assert.True(File.Exists(Path.Combine(OwnFolder, "mine.mp3")));
	}

	[Fact]
	public async Task An_update_raises_Replaced_with_both_manifests_before_Changed()
	{
		await InstalledV1Async();
		string v2 = MakeZip("2", "dunes", "dust");
		var store = Store(Catalog(v2, "2"), new ZipFetcher(v2));
		var seen = new List<string>();
		store.Replaced += (old, now) => seen.Add($"replaced {old.Version}>{now.Version}");
		store.Changed += () => seen.Add("changed");

		await store.UpdateAsync(CancellationToken.None);

		Assert.Equal(["replaced 1>2", "changed"], seen);
	}

	[Fact]
	public async Task The_same_version_downloads_nothing()
	{
		await InstalledV1Async();
		string v1 = MakeZip("1", "esta-tarde", "dunes");
		var fetcher = new ZipFetcher(v1);

		Assert.Equal(MusicInstall.AlreadyInstalled, await Store(Catalog(v1, "1"), fetcher).UpdateAsync(CancellationToken.None));
		Assert.Equal(0, fetcher.Calls);
	}

	[Fact]
	public async Task A_failed_download_keeps_the_old_pack_playing()
	{
		await InstalledV1Async();
		string v2 = MakeZip("2", "dunes");
		var store = Store(Catalog(v2, "2"), new ZipFetcher(v2, fail: true));

		Assert.Equal(MusicInstall.Failed, await store.UpdateAsync(CancellationToken.None));

		Assert.Equal("1", store.Installed?.Manifest.Version);
		Assert.True(File.Exists(store.Installed!.PathOf("esta-tarde")));
	}

	[Fact]
	public async Task A_catalog_that_cannot_be_read_keeps_the_old_pack()
	{
		await InstalledV1Async();
		var store = new MusicPackStore(Root, _dir, new ZipFetcher("none"), _ => throw new HttpRequestException("offline"), _ => { });

		Assert.Equal(MusicInstall.Failed, await store.UpdateAsync(CancellationToken.None));
		Assert.Equal("1", store.Installed?.Manifest.Version);
	}
}
