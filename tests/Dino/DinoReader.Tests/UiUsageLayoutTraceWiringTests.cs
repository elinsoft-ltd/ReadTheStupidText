namespace DinoReader.Tests;

/// <summary>
/// Slice 704 part A6: the wiring of the Debug layout trace and the Store's settled line (Slice 690), in code the test project does not build (the pages are MAUI): the rules themselves are in
/// <c>LayoutPassTallyTests</c> and <c>LayoutSourceTallyTests</c>. The class name starts with <c>UiUsage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class UiUsageLayoutTraceWiringTests
{
	private const string Trace = "src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs";
	private const string Gallery = "src/Dino/DinoReader.App/GalleryPage.xaml.cs";
	private const string AllBooks = "src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs";

	[Fact]
	public void The_settled_line_keeps_its_exact_text_because_flows_wait_for_it()
	{
		string source = SourceText.Read(Gallery);

		Assert.Contains("$\"[Layout] tab settled tab={watch}\"", source);
		Assert.Contains("chrome={(_chrome.IsRail ? \"rail\" : \"bar\")}", source);
	}

	[Fact]
	public void A_settled_watch_has_a_token_so_one_tab_writes_one_line()
	{
		string note = SourceText.BodyOf(SourceText.Read(Gallery), "NoteTabSettled");

		Assert.Contains("int token = ++_settledToken;", note);
		Assert.Contains("() => _settledToken == token", note);
		Assert.DoesNotContain("_settledWatch == watch);", note.Replace("if (_settledWatch == watch)", string.Empty)); // the closure no longer compares the name
	}

	[Fact]
	public void Leaving_the_page_forgets_the_watch_so_a_later_visit_writes_the_line_again()
	{
		string source = SourceText.Read(Gallery);
		string forget = SourceText.BodyOf(source, "ForgetTabSettled");
		string disappearing = SourceText.BodyOf(source, "OnDisappearing");

		Assert.Contains("_settledWatch = null;", forget);
		Assert.Contains("_settledToken++;", forget);
		Assert.Contains("ForgetTabSettled();", disappearing);
		Assert.True(disappearing.IndexOf("#if DEBUG", StringComparison.Ordinal) < disappearing.IndexOf("ForgetTabSettled();", StringComparison.Ordinal)); // Debug only
	}

	[Fact]
	public void Both_callers_name_their_own_page_and_the_store_one_too()
	{
		Assert.Contains("NoteWhenSettled(Dispatcher, this, $\"[Layout] tab settled", SourceText.Read(Gallery));
		Assert.Contains("NoteWhenSettled(Dispatcher, this, \"[AllBooks] settled\"", SourceText.Read(AllBooks));
	}

	[Fact]
	public void The_last_event_time_and_count_are_per_page_and_the_check_is_the_pure_one()
	{
		string source = SourceText.Read(Trace);

		Assert.DoesNotContain("static long _lastEventMs", source);
		Assert.Contains("ConditionalWeakTable<Page, PageEvents>", source);
		Assert.Contains("new SettledCheck(", SourceText.BodyOf(source, "NoteWhenSettled"));
		Assert.Contains("SettledVerdict.GaveUp", source);
		Assert.Contains("[Layout] settled gave up", source);
	}

	[Fact]
	public void The_source_counts_start_afresh_each_burst_and_the_tree_is_walked_once_per_burst()
	{
		string source = SourceText.Read(Trace);

		Assert.Contains("tally.Burst != burst", SourceText.BodyOf(source, "Count"));
		Assert.Contains("TakeTop()", SourceText.BodyOf(source, "Count"));
		string sources = SourceText.BodyOf(source, "NoteSources");
		Assert.Contains("walked.Burst != burst", sources);
		Assert.True(sources.IndexOf("walked.Burst != burst", StringComparison.Ordinal) < sources.IndexOf("WatchDescendants(", StringComparison.Ordinal));
	}

	[Fact]
	public void The_trace_stays_out_of_release()
	{
		string source = SourceText.Read(Trace).Replace("\r\n", "\n");

		Assert.StartsWith("#if DINO_STALL_SPANS", source);
		Assert.True(source.IndexOf("#if DEBUG\n\tprivate static readonly ConditionalWeakTable<Page, LayoutPassTally>", StringComparison.Ordinal) > 0);
		Assert.True(source.IndexOf("NoteWhenSettled", StringComparison.Ordinal) > source.IndexOf("#if DEBUG\n\tprivate static readonly ConditionalWeakTable", StringComparison.Ordinal)); // inside the Debug block
	}

	[Fact]
	public void The_cover_grid_comment_sits_above_the_cover_handler_not_above_the_debug_measure_block()
	{
		string source = SourceText.Read(Gallery).Replace("\r\n", "\n");
		int comment = source.IndexOf("// The grid this is raised on holds the cover alone", StringComparison.Ordinal);

		Assert.True(comment > 0);
		Assert.StartsWith("// The grid this is raised on", source[comment..]);
		Assert.Contains("private void OnTileCoverSizeChanged(", source[comment..(comment + 600)]);
	}
}
