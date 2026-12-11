using DinoReader.Core;

namespace DinoReader.Tests;

public class ShelfTileEditTests
{
	private static string[] Ids(int count, int from = 0) => [.. Enumerable.Range(from, count).Select(i => $"b{i:D2}")];

	// Applies the plan the way the gallery does, so a test checks the end state, not only the step list.
	private static List<string> Apply(IReadOnlyList<string> shown, IReadOnlyList<string> built, ShelfTilePlan plan)
	{
		List<string> list = [.. shown];
		foreach (ShelfTileStep step in plan.Steps)
		{
			if (step.Insert)
			{
				list.Insert(step.Index, built[step.Index]);
			}
			else
			{
				list.RemoveAt(step.Index);
			}
		}

		return list;
	}

	[Fact]
	public void The_same_list_changes_nothing()
	{
		ShelfTilePlan plan = ShelfTileEdit.Plan(Ids(20), Ids(20));
		Assert.Equal(ShelfEditKind.Keep, plan.Kind);
		Assert.Empty(plan.Steps);
	}

	[Fact]
	public void A_state_change_of_one_tile_keeps_the_list_because_the_ids_are_the_same()
	{
		Assert.Equal(ShelfEditKind.Keep, ShelfTileEdit.Plan(Ids(20), Ids(20)).Kind);
	}

	[Fact]
	public void Twenty_same_ids_with_nine_changed_tiles_is_a_keep_with_no_list_event()
	{
		// the nine changed tiles are replaced in place by the caller; they never reach the plan
		ShelfTilePlan plan = ShelfTileEdit.Plan(Ids(20), Ids(20));
		Assert.Equal(ShelfEditKind.Keep, plan.Kind);
		Assert.Empty(plan.Steps);
	}

	[Fact]
	public void Two_removed_of_twenty_is_an_edit_whatever_number_of_tiles_changed()
	{
		string[] shown = Ids(20);
		string[] built = [.. shown.Skip(2)];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(2, plan.Steps.Count);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void Eight_removed_of_twenty_is_an_edit_with_eight_removes_from_the_highest_index_down()
	{
		string[] shown = Ids(20);
		string[] built = [.. shown.Where((_, i) => i % 5 < 3)];
		Assert.Equal(12, built.Length);
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(8, plan.Steps.Count);
		Assert.All(plan.Steps, step => Assert.False(step.Insert));
		Assert.Equal(plan.Steps.Select(step => step.Index).OrderByDescending(i => i), plan.Steps.Select(step => step.Index));
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void Eight_added_back_is_an_edit_with_eight_inserts_from_the_lowest_index_up()
	{
		string[] built = Ids(20);
		string[] shown = [.. built.Take(12)];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(8, plan.Steps.Count);
		Assert.All(plan.Steps, step => Assert.True(step.Insert));
		Assert.Equal(plan.Steps.Select(step => step.Index).Order(), plan.Steps.Select(step => step.Index));
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void One_added_in_the_middle_is_one_insert_at_its_place()
	{
		string[] shown = Ids(5);
		string[] built = ["b00", "b01", "new", "b02", "b03", "b04"];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal([new ShelfTileStep(true, 2)], plan.Steps);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void One_removed_and_two_added_apply_to_the_built_order()
	{
		string[] shown = ["a", "b", "c", "d"];
		string[] built = ["x", "a", "c", "d", "y"];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(3, plan.Steps.Count);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void Two_removed_go_from_the_highest_index_down()
	{
		string[] shown = ["a", "b", "c", "d"];
		string[] built = ["b", "d"];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built);
		Assert.Equal([new ShelfTileStep(false, 2), new ShelfTileStep(false, 0)], plan.Steps);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void A_moved_book_is_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(["a", "b", "c"], ["b", "a", "c"]).Kind);
	}

	[Fact]
	public void A_repeated_id_is_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(["a", "b"], ["a", "a", "b"]).Kind);
	}

	[Fact]
	public void Empty_to_twenty_is_an_edit_with_twenty_inserts()
	{
		string[] built = Ids(20);
		ShelfTilePlan plan = ShelfTileEdit.Plan([], built);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(20, plan.Steps.Count);
		Assert.Equal(built, Apply([], built, plan));
	}

	[Fact]
	public void Twenty_to_empty_is_an_edit_with_twenty_removes()
	{
		string[] shown = Ids(20);
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, []);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(20, plan.Steps.Count);
		Assert.Empty(Apply(shown, [], plan));
	}

	[Fact]
	public void Empty_to_empty_keeps()
	{
		Assert.Equal(ShelfEditKind.Keep, ShelfTileEdit.Plan([], []).Kind);
	}

	[Fact]
	public void A_reordered_shelf_with_other_books_added_is_still_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(Ids(20), [.. Ids(25).Reverse()]).Kind);
	}
}
