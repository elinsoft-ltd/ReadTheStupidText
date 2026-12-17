using System.Text;
using DinoReader.Core;
using DinoReader.Core.MusicDownloads;

namespace DinoReader.Tests;

/// <summary>Slice 656c C2 to C4: the queue downloads in list order, shows each track's state, pauses for books and resumes with one Range request, and retries a failed track without giving up.</summary>
public sealed class MusicDownloadQueueTests : IDisposable
{
	private const string CatalogUrl = "https://h/packs.json";
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(20);
	private readonly string _root = Path.Combine(Path.GetTempPath(), "music-queue-" + Guid.NewGuid().ToString("N"));
	private DateTimeOffset _now = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	// Fetches "from where the partial stopped" like the real fetcher: a call records the bytes the partial held when it began.
	private sealed class FakeFetcher(Dictionary<string, string> bodies) : IMusicTrackFetcher
	{
		public List<(string Id, long Have)> Calls { get; } = [];

		public HashSet<string> Failing { get; } = [];

		public string? GateTrack { get; set; }

		public TaskCompletionSource HalfWritten { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		public string? CorruptTrack { get; set; }

		public string? StallTrack { get; set; }

		public bool WrapCancelInIo { get; set; }

		public async Task FetchTrackAsync(MusicListedTrack track, string partialPath, IProgress<long> bytesSoFar, CancellationToken cancel)
		{
			long have = File.Exists(partialPath) ? new FileInfo(partialPath).Length : 0;
			Calls.Add((track.Id, have));
			if (track.Id == StallTrack)
			{
				throw new OperationCanceledException("the 60 s stall token"); // a plain cancellation the queue's own tokens did not raise
			}

			if (Failing.Contains(track.Id))
			{
				throw new HttpRequestException("offline");
			}

			byte[] body = Encoding.UTF8.GetBytes(track.Id == CorruptTrack ? "corrupt" : bodies[track.Id]);
			Directory.CreateDirectory(Path.GetDirectoryName(partialPath)!);
			if (track.Id == GateTrack && have == 0)
			{
				await File.WriteAllBytesAsync(partialPath, body[..(body.Length / 2)], cancel);
				bytesSoFar.Report(body.Length / 2);
				HalfWritten.TrySetResult();
				try
				{
					await Task.Delay(Timeout.Infinite, cancel); // the book download starts here: the pause cancels this
				}
				catch (OperationCanceledException ex) when (WrapCancelInIo)
				{
					throw new IOException("the read was canceled", ex); // the stream layers surface a cancelled read like this
				}
			}

			await using var file = new FileStream(partialPath, FileMode.Append, FileAccess.Write);
			await file.WriteAsync(body.AsMemory((int)have), cancel);
			bytesSoFar.Report(body.Length);
		}
	}

	private static Dictionary<string, string> Bodies() => new() { ["a"] = "AAAAAAAA", ["b"] = "BBBBBBBB", ["c"] = "CCCCCCCC" };

	private MusicPackStore Store() => new(_root, (url, _) => Task.FromResult(url == CatalogUrl ? MusicPackStoreTests.Catalog : MusicPackStoreTests.ListJson("2", ("a", "AAAAAAAA"), ("b", "BBBBBBBB"), ("c", "CCCCCCCC"))), CatalogUrl, _ => { });

	private MusicDownloadQueue Queue(MusicPackStore store, FakeFetcher fetcher, BookDownloadSignal? books = null, IReadOnlyList<string>? saved = null, List<string>? log = null) =>
		new(store, fetcher, books ?? new BookDownloadSignal(), () => saved ?? [], () => _now, line => log?.Add(line), settle: TimeSpan.Zero);

	[Fact]
	public async Task Tracks_download_one_at_a_time_in_list_order_and_end_Ready()
	{
		var fetcher = new FakeFetcher(Bodies());
		MusicPackStore store = Store();
		MusicDownloadQueue queue = Queue(store, fetcher);

		bool failures = await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.False(failures);
		Assert.Equal(["a", "b", "c"], fetcher.Calls.Select(c => c.Id));
		Assert.All(["a", "b", "c"], id => Assert.True(queue.StateOf(id).IsReady));
		Assert.Equal(["a", "b", "c"], store.Installed!.ReadyIds.Order());
	}

	[Fact]
	public async Task The_parents_saved_order_downloads_first()
	{
		var fetcher = new FakeFetcher(Bodies());

		await Queue(Store(), fetcher, saved: ["c", "a"]).RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.Equal(["c", "a", "b"], fetcher.Calls.Select(c => c.Id));
	}

	[Fact]
	public async Task A_track_state_moves_through_Downloading_in_5_percent_steps_to_Ready()
	{
		var fetcher = new FakeFetcher(Bodies());
		MusicDownloadQueue queue = Queue(Store(), fetcher);
		List<TrackDownloadState> seen = [];
		queue.TrackChanged += id =>
		{
			if (id == "a")
			{
				seen.Add(queue.StateOf("a"));
			}
		};

		await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.Equal(TrackDownloadKind.Downloading, seen.First().Kind);
		Assert.True(seen.Last().IsReady);
		Assert.All(seen.Where(s => s.Kind == TrackDownloadKind.Downloading), s => Assert.Equal(0, s.Percent % 5));
	}

	[Fact]
	public async Task Files_already_on_the_phone_are_not_downloaded_again()
	{
		string legacy = Path.Combine(_root, "dino-music-v13");
		Directory.CreateDirectory(legacy);
		File.WriteAllText(Path.Combine(legacy, "x.mp3"), "AAAAAAAA");
		File.WriteAllText(Path.Combine(legacy, "music.json"), $$"""{"version":"13","tracks":[{"id":"a","file":"x.mp3","order":1,"sha256":"{{MusicPackStoreTests.Sha("AAAAAAAA")}}"}]}""");
		var fetcher = new FakeFetcher(Bodies());

		await Queue(Store(), fetcher).RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.Equal(["b", "c"], fetcher.Calls.Select(c => c.Id));
	}

	[Fact]
	public async Task A_book_download_pauses_the_track_which_keeps_its_partial_and_resumes_with_one_ranged_call()
	{
		var books = new BookDownloadSignal();
		var fetcher = new FakeFetcher(Bodies()) { GateTrack = "a" };
		List<string> log = [];
		MusicPackStore store = Store();
		MusicDownloadQueue queue = Queue(store, fetcher, books, log: log);
		Task<bool> pass = Task.Run(() => queue.RunPassAsync(true, false, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
		await fetcher.HalfWritten.Task.WaitAsync(Wait, TestContext.Current.CancellationToken);

		IDisposable book = books.Begin();
		await WaitUntilAsync(() => log.Any(l => l.Contains("paused for a book")));
		Assert.Equal(TrackDownloadKind.Waiting, queue.StateOf("a").Kind);
		Assert.Single(fetcher.Calls); // nothing else started while the book downloads
		book.Dispose();
		await pass.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.Equal([("a", 0L), ("a", 4L), ("b", 0L), ("c", 0L)], fetcher.Calls); // the resume began at the 4 bytes the partial kept: the one Range request
		Assert.True(queue.StateOf("a").IsReady);
	}

	[Fact]
	public async Task A_pause_for_books_that_surfaces_as_an_IOException_is_still_a_pause_not_a_failure()
	{
		var books = new BookDownloadSignal();
		var fetcher = new FakeFetcher(Bodies()) { GateTrack = "a", WrapCancelInIo = true };
		List<string> log = [];
		MusicDownloadQueue queue = Queue(Store(), fetcher, books, log: log);
		Task<bool> pass = Task.Run(() => queue.RunPassAsync(true, false, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
		await fetcher.HalfWritten.Task.WaitAsync(Wait, TestContext.Current.CancellationToken);

		IDisposable book = books.Begin();
		await WaitUntilAsync(() => log.Any(l => l.Contains("paused for a book")));
		Assert.Equal(TrackDownloadKind.Waiting, queue.StateOf("a").Kind);
		book.Dispose();
		bool failures = await pass.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.False(failures);
		Assert.True(queue.StateOf("a").IsReady);
	}

	[Fact]
	public void A_listener_that_throws_never_reaches_the_book_download_that_raised_the_signal()
	{
		var books = new BookDownloadSignal();
		books.Changed += () => throw new ObjectDisposedException("the music pause source");

		IDisposable book = books.Begin();
		book.Dispose();

		Assert.False(books.Busy);
	}

	[Fact]
	public async Task A_throwing_event_subscriber_is_logged_and_never_ends_the_queue()
	{
		var fetcher = new FakeFetcher(Bodies());
		List<string> log = [];
		MusicDownloadQueue queue = Queue(Store(), fetcher, log: log);
		queue.TrackChanged += _ => throw new InvalidOperationException("page gone");
		queue.PassStarted += () => throw new InvalidOperationException("page gone");
		queue.PassFinished += () => throw new InvalidOperationException("page gone");
		using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		Task run = Task.Run(() => queue.RunAsync(stop.Token), TestContext.Current.CancellationToken);

		await WaitUntilAsync(() => queue.StateOf("c").IsReady);
		queue.NetworkBack();
		await WaitUntilAsync(() => log.Count(l => l.Contains("an event handler failed")) > 3);
		await stop.CancelAsync();
		await run.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.True(queue.StateOf("a").IsReady);
		Assert.True(queue.StateOf("b").IsReady);
	}

	[Fact]
	public async Task Any_exception_in_a_pass_is_logged_and_the_queue_goes_on()
	{
		var fetcher = new FakeFetcher(Bodies());
		int orderReads = 0;
		List<string> log = [];
		var queue = new MusicDownloadQueue(Store(), fetcher, new BookDownloadSignal(), () => orderReads++ == 0 ? throw new ArgumentException("bad file name") : [], () => _now, line => log.Add(line), settle: TimeSpan.Zero);
		using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		Task run = Task.Run(() => queue.RunAsync(stop.Token), TestContext.Current.CancellationToken);

		await WaitUntilAsync(() => log.Any(l => l.Contains("the pass failed")));
		queue.NetworkBack();
		await WaitUntilAsync(() => queue.StateOf("c").IsReady);
		await stop.CancelAsync();
		await run.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.Equal(["a", "b", "c"], fetcher.Calls.Select(c => c.Id));
	}

	[Fact]
	public async Task A_track_never_starts_while_a_book_download_runs()
	{
		var books = new BookDownloadSignal();
		var fetcher = new FakeFetcher(Bodies());
		IDisposable book = books.Begin();
		Task<bool> pass = Task.Run(() => Queue(Store(), fetcher, books).RunPassAsync(true, false, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

		await Task.Delay(600, TestContext.Current.CancellationToken);
		Assert.Empty(fetcher.Calls);
		book.Dispose();
		await pass.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.Equal(3, fetcher.Calls.Count);
	}

	[Fact]
	public async Task A_failed_track_shows_RetryLater_and_the_others_still_download()
	{
		var fetcher = new FakeFetcher(Bodies());
		fetcher.Failing.Add("a");
		MusicDownloadQueue queue = Queue(Store(), fetcher);

		bool failures = await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.True(failures);
		Assert.Equal(TrackDownloadKind.RetryLater, queue.StateOf("a").Kind);
		Assert.Equal(_now + MusicRetryRule.Interval, queue.StateOf("a").NextTry);
		Assert.True(queue.StateOf("b").IsReady);
		Assert.True(queue.StateOf("c").IsReady);
	}

	[Fact]
	public async Task A_stalled_download_is_a_failed_try_not_a_crash_of_the_queue()
	{
		var fetcher = new FakeFetcher(Bodies()) { StallTrack = "a" };
		MusicDownloadQueue queue = Queue(Store(), fetcher);

		bool failures = await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.True(failures);
		Assert.Equal(TrackDownloadKind.RetryLater, queue.StateOf("a").Kind);
		Assert.True(queue.StateOf("b").IsReady);
		Assert.True(queue.StateOf("c").IsReady);
	}

	[Fact]
	public async Task Cancel_from_the_notification_stops_the_running_track_and_the_rest_wait_for_the_next_trigger()
	{
		var fetcher = new FakeFetcher(Bodies()) { GateTrack = "a" };
		MusicDownloadQueue queue = Queue(Store(), fetcher);
		Task<bool> pass = Task.Run(() => queue.RunPassAsync(true, false, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
		await fetcher.HalfWritten.Task.WaitAsync(Wait, TestContext.Current.CancellationToken);

		queue.CancelFromNotification();
		bool failures = await pass.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.True(failures);
		Assert.Equal(TrackDownloadKind.RetryLater, queue.StateOf("a").Kind);
		Assert.Single(fetcher.Calls); // b and c never started
	}

	[Fact]
	public async Task A_file_error_in_one_pass_does_not_end_the_queue()
	{
		var fetcher = new FakeFetcher(Bodies());
		int orderReads = 0;
		List<string> log = [];
		var queue = new MusicDownloadQueue(Store(), fetcher, new BookDownloadSignal(), () => orderReads++ == 0 ? throw new IOException("disk full") : [], () => _now, line => log.Add(line), settle: TimeSpan.Zero);
		using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		Task run = Task.Run(() => queue.RunAsync(stop.Token), TestContext.Current.CancellationToken);

		await WaitUntilAsync(() => log.Any(l => l.Contains("the pass failed")));
		queue.NetworkBack();
		await WaitUntilAsync(() => queue.StateOf("c").IsReady);
		await stop.CancelAsync();
		await run.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.Equal(["a", "b", "c"], fetcher.Calls.Select(c => c.Id));
	}

	[Fact]
	public async Task A_throwing_PassStarted_subscriber_does_not_leave_Running_set_or_end_the_queue()
	{
		var fetcher = new FakeFetcher(Bodies());
		List<string> log = [];
		var queue = new MusicDownloadQueue(Store(), fetcher, new BookDownloadSignal(), () => [], () => _now, line => log.Add(line), settle: TimeSpan.Zero);
		int starts = 0;
		queue.PassStarted += () =>
		{
			if (starts++ == 0)
			{
				throw new InvalidOperationException("subscriber failed");
			}
		};
		using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		Task run = Task.Run(() => queue.RunAsync(stop.Token), TestContext.Current.CancellationToken);

		await WaitUntilAsync(() => log.Any(l => l.Contains("an event handler failed")));
		await WaitUntilAsync(() => !queue.Running);
		queue.NetworkBack();
		await WaitUntilAsync(() => starts >= 2);
		await stop.CancelAsync();
		await run.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.False(queue.Running);
	}

	[Fact]
	public async Task A_failed_track_is_tried_again_on_app_start_on_network_back_and_after_an_hour_but_not_before()
	{
		var fetcher = new FakeFetcher(Bodies());
		fetcher.Failing.Add("a");
		MusicDownloadQueue queue = Queue(Store(), fetcher);
		await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);
		int tries = fetcher.Calls.Count(c => c.Id == "a");

		_now += TimeSpan.FromMinutes(10);
		await queue.RunPassAsync(false, false, TestContext.Current.CancellationToken);
		Assert.Equal(tries, fetcher.Calls.Count(c => c.Id == "a")); // too early: no new try

		await queue.RunPassAsync(false, true, TestContext.Current.CancellationToken);
		Assert.Equal(tries + 1, fetcher.Calls.Count(c => c.Id == "a")); // the network came back

		_now += MusicRetryRule.Interval;
		await queue.RunPassAsync(false, false, TestContext.Current.CancellationToken);
		Assert.Equal(tries + 2, fetcher.Calls.Count(c => c.Id == "a")); // an hour after the last try

		await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);
		Assert.Equal(tries + 3, fetcher.Calls.Count(c => c.Id == "a")); // the app opened

		fetcher.Failing.Clear();
		_now += MusicRetryRule.Interval;
		await queue.RunPassAsync(false, false, TestContext.Current.CancellationToken);
		Assert.True(queue.StateOf("a").IsReady); // it never gave up
	}

	[Fact]
	public async Task A_finished_file_with_the_wrong_hash_is_deleted_and_shows_RetryLater()
	{
		var fetcher = new FakeFetcher(Bodies()) { CorruptTrack = "b" };
		MusicPackStore store = Store();
		MusicDownloadQueue queue = Queue(store, fetcher);

		await queue.RunPassAsync(true, false, TestContext.Current.CancellationToken);

		Assert.Equal(TrackDownloadKind.RetryLater, queue.StateOf("b").Kind);
		Assert.False(File.Exists(Path.Combine(store.Folder, "b.m4a.partial")));
		Assert.DoesNotContain("b", store.Installed!.ReadyIds);
	}

	[Fact]
	public async Task Music_plays_from_the_ready_tracks_and_skips_the_rest()
	{
		var fetcher = new FakeFetcher(Bodies());
		fetcher.Failing.Add("b");
		MusicPackStore store = Store();
		await Queue(store, fetcher).RunPassAsync(true, false, TestContext.Current.CancellationToken);

		var playlist = new MusicPlaylist(store.Installed!.Manifest.DefaultOrder, readyTracks: store.Installed.ReadyIds);

		Assert.Equal(["a", "c"], playlist.Order.Where(playlist.IsPlayable));
	}

	[Fact]
	public async Task A_pass_that_waits_for_a_book_download_is_Running_and_the_card_waits_not_fails()
	{
		var books = new BookDownloadSignal();
		var fetcher = new FakeFetcher(Bodies());
		MusicDownloadQueue queue = Queue(Store(), fetcher, books);
		IDisposable book = books.Begin();
		Task<bool> pass = Task.Run(() => queue.RunPassAsync(true, false, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
		await Task.Delay(300, TestContext.Current.CancellationToken);

		// the finding's scenario: an earlier pass ended, a new one waits for books, no track has a state yet
		Assert.Empty(fetcher.Calls);
		Assert.Equal(MusicPackCard.Wait, MusicDownloadQueue.CardFor(true, false, firstPassDone: true, running: true));
		book.Dispose();
		await pass.WaitAsync(Wait, TestContext.Current.CancellationToken);
	}

	[Fact]
	public async Task Running_is_true_for_the_whole_guarded_pass_and_false_after()
	{
		var books = new BookDownloadSignal();
		MusicDownloadQueue queue = Queue(Store(), new FakeFetcher(Bodies()), books);
		IDisposable book = books.Begin();
		using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		var started = new TaskCompletionSource();
		queue.PassStarted += () => started.TrySetResult();
		Task run = queue.RunAsync(cts.Token);
		await started.Task.WaitAsync(Wait, TestContext.Current.CancellationToken);

		Assert.True(queue.Running);
		Assert.False(queue.FirstPassDone);
		book.Dispose();
		await WaitUntilAsync(() => queue.FirstPassDone);
		Assert.False(queue.Running);
		await cts.CancelAsync();
		await run.WaitAsync(Wait, TestContext.Current.CancellationToken);
	}

	[Theory]
	[InlineData(false, false, true, false, MusicPackCard.None)]
	[InlineData(true, true, true, false, MusicPackCard.None)]
	[InlineData(true, false, false, false, MusicPackCard.Wait)]
	[InlineData(true, false, true, true, MusicPackCard.Wait)]
	[InlineData(true, false, true, false, MusicPackCard.Failed)]
	public void The_card_is_one_pure_rule_over_the_queue_state(bool dinoAndMine, bool installed, bool firstPassDone, bool running, MusicPackCard expected)
	{
		Assert.Equal(expected, MusicDownloadQueue.CardFor(dinoAndMine, installed, firstPassDone, running));
	}

	private static async Task WaitUntilAsync(Func<bool> done)
	{
		DateTime end = DateTime.UtcNow + Wait;
		while (!done() && DateTime.UtcNow < end)
		{
			await Task.Delay(20, TestContext.Current.CancellationToken);
		}

		Assert.True(done(), "the condition was not reached in time");
	}
}
