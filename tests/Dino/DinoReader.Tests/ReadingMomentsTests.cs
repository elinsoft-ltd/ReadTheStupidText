using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 552: the source of the reading screen, now split by feature under <c>Reading/</c>; the tests that pin wiring on the source read the pieces together through this.</summary>
internal static class ReadingSources
{
	private static string AppFolder => Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");

	/// <summary>ReadingSession.cs and every <c>Reading/ReadingSession.*.cs</c> partial file.</summary>
	public static string Session() =>
		File.ReadAllText(Path.Combine(AppFolder, "ReadingSession.cs")) + Environment.NewLine +
		string.Join(Environment.NewLine, Directory.GetFiles(Path.Combine(AppFolder, "Reading"), "ReadingSession.*.cs").Order(StringComparer.Ordinal).Select(File.ReadAllText));

	/// <summary>ReadingPage.xaml.cs and the page's feature files under <c>Reading/</c> (not the session's).</summary>
	public static string Page() =>
		File.ReadAllText(Path.Combine(AppFolder, "ReadingPage.xaml.cs")) + Environment.NewLine +
		string.Join(Environment.NewLine, Directory.GetFiles(Path.Combine(AppFolder, "Reading"), "*.cs").Where(f => !Path.GetFileName(f).StartsWith("ReadingSession.", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(File.ReadAllText));

	public static int Lines(string relativeToApp) => File.ReadAllLines(Path.Combine(AppFolder, relativeToApp)).Length;
}

public class ReadingMomentsTests
{
	[Fact]
	public void A_moment_runs_its_listeners_in_the_order_they_subscribed()
	{
		var moments = new ReadingMoments();
		var seen = new List<string>();
		moments.Subscribe(ReadingMoment.BookOpened, () => seen.Add("first"));
		moments.Subscribe(ReadingMoment.BookOpened, () => seen.Add("second"));

		moments.Raise(ReadingMoment.BookOpened);

		Assert.Equal(["first", "second"], seen);
	}

	[Fact]
	public void A_moment_runs_only_its_own_listeners()
	{
		var moments = new ReadingMoments();
		var seen = new List<ReadingMoment>();
		moments.Subscribe(ReadingMoment.BookFinished, () => seen.Add(ReadingMoment.BookFinished));
		moments.Subscribe(ReadingMoment.PageLeft, () => seen.Add(ReadingMoment.PageLeft));

		moments.Raise(ReadingMoment.PageLeft);

		Assert.Equal([ReadingMoment.PageLeft], seen);
	}

	[Fact]
	public void A_moment_nobody_listens_to_does_nothing()
	{
		new ReadingMoments().Raise(ReadingMoment.WindowStopped);
	}

	[Fact]
	public void A_listener_that_was_disposed_is_not_run_again_and_disposing_twice_is_harmless()
	{
		var moments = new ReadingMoments();
		int runs = 0;
		IDisposable subscription = moments.Subscribe(ReadingMoment.PageShown, () => runs++);
		moments.Raise(ReadingMoment.PageShown);

		subscription.Dispose();
		subscription.Dispose();
		moments.Raise(ReadingMoment.PageShown);

		Assert.Equal(1, runs);
	}

	[Fact]
	public void A_listener_that_unsubscribes_itself_does_not_skip_the_next_one()
	{
		var moments = new ReadingMoments();
		var seen = new List<string>();
		IDisposable? first = null;
		first = moments.Subscribe(ReadingMoment.WindowResumed, () =>
		{
			seen.Add("first");
			first!.Dispose();
		});
		moments.Subscribe(ReadingMoment.WindowResumed, () => seen.Add("second"));

		moments.Raise(ReadingMoment.WindowResumed);
		moments.Raise(ReadingMoment.WindowResumed);

		Assert.Equal(["first", "second", "second"], seen);
	}

	[Fact]
	public void A_listener_that_throws_is_not_swallowed()
	{
		var moments = new ReadingMoments();
		moments.Subscribe(ReadingMoment.PieceAudioFinished, () => throw new InvalidOperationException("boom"));

		Assert.Throws<InvalidOperationException>(() => moments.Raise(ReadingMoment.PieceAudioFinished));
	}

	// Slice 552: the two hub files stay small, so the next reading feature adds a file under Reading/ and not another cluster here.
	[Fact]
	public void The_reading_page_stays_under_1200_lines_and_the_session_under_500()
	{
		Assert.True(ReadingSources.Lines("ReadingPage.xaml.cs") < 1200, "ReadingPage.xaml.cs: put a new feature in its own file under Reading/");
		Assert.True(ReadingSources.Lines("ReadingSession.cs") < 500, "ReadingSession.cs: put a new feature in its own partial file under Reading/");
	}
}
