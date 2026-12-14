using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 619: the parent's own music on disk: what is copied, what is refused (and that nothing of it stays), removing and cleaning.</summary>
public sealed class OwnMusicStoreTests : IDisposable
{
	private const int Seconds = 95;

	private readonly string _folder = Path.Combine(Path.GetTempPath(), "own-music-" + Guid.NewGuid().ToString("N"));
	private string? _saved;

	private OwnMusicStore Store => new(_folder, () => _saved, value => _saved = value);

	public void Dispose()
	{
		if (Directory.Exists(_folder))
		{
			Directory.Delete(_folder, recursive: true);
		}
	}

	private static Func<Task<Stream>> Bytes(long count) => () => Task.FromResult<Stream>(new MemoryStream(new byte[count]));

	private static Task<int?> Plays(string path) => Task.FromResult<int?>(Seconds);

	private static Task<int?> CannotPlay(string path) => Task.FromResult<int?>(null);

	private Task<OwnMusicRefusal?> Add(string name, long bytes = 10, Func<string, Task<int?>>? secondsOf = null) =>
		Store.AddAsync(name, Bytes(bytes), secondsOf ?? Plays, TestContext.Current.CancellationToken);

	private string[] Files() => Directory.Exists(_folder) ? Directory.GetFiles(_folder) : [];

	[Fact]
	public async Task An_added_file_is_copied_and_listed_first_with_its_name_and_length()
	{
		Assert.Null(await Add("first.mp3"));
		Assert.Null(await Add("Lullaby.M4A"));

		OwnMusicStore store = Store;
		Assert.Equal(["Lullaby", "first"], store.Tracks.Select(track => track.Name));
		Assert.All(store.Tracks, track => Assert.Equal(Seconds, track.Seconds));
		Assert.True(File.Exists(store.PathOf(store.Tracks[0].Id)));
		Assert.Equal(2, Files().Length);
	}

	[Fact]
	public async Task A_file_over_the_size_limit_is_refused_and_nothing_is_kept()
	{
		Assert.Equal(OwnMusicRefusal.TooBig, await Add("big.wav", OwnMusic.MaxBytes + 1));

		Assert.Empty(Store.Tracks);
		Assert.Empty(Files());
	}

	[Fact]
	public async Task A_file_the_player_cannot_open_is_refused_and_nothing_is_kept()
	{
		Assert.Equal(OwnMusicRefusal.CantPlay, await Add("broken.mp3", secondsOf: CannotPlay));

		Assert.Empty(Store.Tracks);
		Assert.Empty(Files());
	}

	[Fact]
	public async Task A_file_that_cannot_be_read_is_refused_and_nothing_is_kept()
	{
		OwnMusicRefusal? refusal = await Store.AddAsync("gone.mp3", () => throw new IOException("gone"), Plays, TestContext.Current.CancellationToken);

		Assert.Equal(OwnMusicRefusal.CantPlay, refusal);
		Assert.Empty(Files());
	}

	[Fact]
	public async Task Another_kind_of_file_is_refused()
	{
		Assert.Equal(OwnMusicRefusal.WrongKind, await Add("song.ogg"));
		Assert.Empty(Files());
	}

	[Fact]
	public async Task No_more_than_the_limit_can_be_added()
	{
		for (int i = 0; i < OwnMusic.MaxTracks; i++)
		{
			Assert.Null(await Add($"track{i}.mp3"));
		}

		Assert.Equal(OwnMusicRefusal.Full, await Add("one-more.mp3"));
		Assert.Equal(OwnMusic.MaxTracks, Store.Tracks.Count);
	}

	[Fact]
	public async Task Cancelling_keeps_nothing()
	{
		using CancellationTokenSource cancel = new();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Store.AddAsync("song.mp3", Bytes(10), _ =>
		{
			cancel.Cancel();
			return Task.FromResult<int?>(Seconds);
		}, cancel.Token));

		Assert.Empty(Store.Tracks);
		Assert.Empty(Files());
	}

	[Fact]
	public async Task Removing_deletes_the_copy_and_the_row()
	{
		await Add("first.mp3");
		await Add("second.mp3");

		Store.Remove(Store.Tracks[0].Id);

		Assert.Equal(["first"], Store.Tracks.Select(track => track.Name));
		Assert.Single(Files());
	}

	[Fact]
	public async Task Losing_the_last_track_by_remove_or_clean_says_the_list_is_empty()
	{
		int emptied = 0;
		OwnMusicStore store = new(_folder, () => _saved, value => _saved = value, () => emptied++);
		await Add("first.mp3");
		await Add("second.mp3");

		store.Remove(store.Tracks[0].Id);
		Assert.Equal(0, emptied);
		store.Remove(store.Tracks[0].Id);
		Assert.Equal(1, emptied);

		await Add("third.mp3");
		File.Delete(store.PathOf(store.Tracks[0].Id)!);
		store.Clean();
		Assert.Equal(2, emptied);
	}

	[Fact]
	public async Task Cleaning_drops_rows_without_a_copy_and_copies_without_a_row()
	{
		await Add("first.mp3");
		await Add("second.mp3");
		File.Delete(Store.PathOf(Store.Tracks[0].Id)!);
		string stray = Path.Combine(_folder, "stray.mp3.part");
		await File.WriteAllBytesAsync(stray, [1], TestContext.Current.CancellationToken);

		Store.Clean();

		Assert.Equal(["first"], OwnMusic.Decode(_saved).Select(track => track.Name));
		Assert.False(File.Exists(stray));
		Assert.Single(Files());
	}
}
