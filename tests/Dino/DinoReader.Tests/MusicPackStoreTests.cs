namespace DinoReader.Tests;

/// <summary>Slice 484: the music pack folders on disk, read newest first by their number.</summary>
public sealed class MusicPackStoreTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "music-pack-store-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	private void WritePack(int version)
	{
		string folder = Path.Combine(_root, $"dino-music-v{version}");
		Directory.CreateDirectory(folder);
		File.WriteAllText(Path.Combine(folder, "a.mp3"), "x");
		File.WriteAllText(Path.Combine(folder, "music.json"), $$"""{"version":"{{version}}","tracks":[{"id":"a","file":"a.mp3","order":1}]}""");
	}

	private MusicPackStore Store() => new(_root, _root, null!, _ => Task.FromResult(""), _ => { });

	[Fact]
	public void Version_10_wins_over_version_9_when_the_old_folder_could_not_be_deleted()
	{
		WritePack(9);
		WritePack(10);

		Assert.Equal("10", Store().Installed?.Manifest.Version);
	}
}
