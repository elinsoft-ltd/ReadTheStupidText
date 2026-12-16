using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 606: a lock change notifies the tile instead of replacing it (item c), and neighbouring removes are one list change (item d).</summary>
public class ShelfTileChangeTests
{
	private static string[] Ids(int count) => [.. Enumerable.Range(0, count).Select(i => $"b{i:D2}")];

	[Fact]
	public void A_book_with_no_old_key_is_new_and_left_alone()
	{
		Assert.Equal(TileChange.None, ShelfTileKeys.Compare(null, "s", null, "c"));
	}

	[Fact]
	public void The_same_keys_change_nothing()
	{
		Assert.Equal(TileChange.None, ShelfTileKeys.Compare("s", "s", "c", "c"));
	}

	[Fact]
	public void Only_the_corner_key_differing_is_a_notify_not_a_replace()
	{
		Assert.Equal(TileChange.CornerOnly, ShelfTileKeys.Compare("s", "s", "False|False", "True|True"));
	}

	[Fact]
	public void A_changed_shown_key_replaces_even_when_the_corner_key_also_changed()
	{
		Assert.Equal(TileChange.Replace, ShelfTileKeys.Compare("s1", "s2", "c1", "c2"));
		Assert.Equal(TileChange.Replace, ShelfTileKeys.Compare("s1", "s2", "c", "c"));
	}

	[Fact]
	public void The_corner_key_is_kept_out_of_the_shown_key_and_names_the_lock()
	{
		string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "StoryTile.cs"));
		int shownStart = source.IndexOf("public string ShownKey", StringComparison.Ordinal);
		string shownKey = source[shownStart..source.IndexOf(");", shownStart, StringComparison.Ordinal)];
		string cornerKey = source[source.IndexOf("public string CornerKey", StringComparison.Ordinal)..source.IndexOf("public static StoryTile From(", StringComparison.Ordinal)];

		Assert.DoesNotContain("ShowMore", shownKey);
		Assert.DoesNotContain("Mode.IsGrownUp", shownKey);
		Assert.Contains("ShowMore", cornerKey);
		Assert.Contains("Mode.IsGrownUp", cornerKey);
	}

	[Fact]
	public void Range_remove_is_on_for_ios_only()
	{
		string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "ShelfTileSync.cs"));

		Assert.Contains("#if DEBUG", source);
		Assert.Matches(@"#if DEBUG\s+private static readonly DevicePlatform RangeRemovePlatform = DevicePlatform\.iOS;\s+#else\s+private static readonly DevicePlatform RangeRemovePlatform = DevicePlatform\.Unknown;\s+#endif", source);
		Assert.Contains("RangeRemoveIsSafe => DeviceInfo.Platform == RangeRemovePlatform;", source);
		Assert.DoesNotContain("RangeRemoveIsSafe => false", source);
	}

	[Fact]
	public void Eight_neighbouring_removes_are_one_run()
	{
		ShelfTilePlan plan = ShelfTileEdit.Plan(Ids(20), [.. Ids(20).Take(12)]);

		Assert.Equal([new ShelfRemoveRun(12, 8)], ShelfTileEdit.RemoveRuns(plan));
	}

	[Fact]
	public void Separate_removes_are_separate_runs_highest_first()
	{
		string[] built = [.. Ids(10).Where(id => id is not ("b02" or "b03" or "b07"))];

		IReadOnlyList<ShelfRemoveRun> runs = ShelfTileEdit.RemoveRuns(ShelfTileEdit.Plan(Ids(10), built));

		Assert.Equal([new ShelfRemoveRun(7, 1), new ShelfRemoveRun(2, 2)], runs);
	}

	[Fact]
	public void The_runs_applied_in_order_leave_the_built_list()
	{
		string[] shown = Ids(12);
		string[] built = [.. shown.Where(id => id is not ("b00" or "b01" or "b05" or "b06" or "b07" or "b11"))];
		List<string> list = [.. shown];

		foreach (ShelfRemoveRun run in ShelfTileEdit.RemoveRuns(ShelfTileEdit.Plan(shown, built)))
		{
			list.RemoveRange(run.Start, run.Count);
		}

		Assert.Equal(built, list);
	}

	[Fact]
	public void A_plan_with_no_removes_has_no_runs()
	{
		Assert.Empty(ShelfTileEdit.RemoveRuns(ShelfTilePlan.KeepAll));
		Assert.Empty(ShelfTileEdit.RemoveRuns(ShelfTileEdit.Plan(Ids(3), Ids(5))));
	}

	private static string RepoRoot()
	{
		string? dir = AppContext.BaseDirectory;
		while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
		{
			dir = Path.GetDirectoryName(dir);
		}

		return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
	}
}
