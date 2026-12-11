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
		ShelfTilePlan plan = ShelfTileEdit.Plan(Ids(20), Ids(20), ShelfTileEdit.MaxEvents);
		Assert.Equal(ShelfEditKind.Keep, plan.Kind);
		Assert.Empty(plan.Steps);
	}

	[Fact]
	public void A_state_change_of_one_tile_keeps_the_list_because_the_ids_are_the_same()
	{
		Assert.Equal(ShelfEditKind.Keep, ShelfTileEdit.Plan(Ids(20), Ids(20), ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void Twenty_same_ids_with_nine_changed_tiles_is_a_keep_with_no_list_event()
	{
		// the nine changed tiles are replaced in place by the caller; they never reach the plan
		ShelfTilePlan plan = ShelfTileEdit.Plan(Ids(20), Ids(20), ShelfTileEdit.MaxEvents);
		Assert.Equal(ShelfEditKind.Keep, plan.Kind);
		Assert.Empty(plan.Steps);
	}

	[Fact]
	public void Two_removed_of_twenty_is_an_edit_whatever_number_of_tiles_changed()
	{
		string[] shown = Ids(20);
		string[] built = [.. shown.Skip(2)];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built, ShelfTileEdit.MaxEvents);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(2, plan.Steps.Count);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void Eight_removed_of_twenty_is_one_reset()
	{
		string[] shown = Ids(20);
		string[] built = [.. shown.Where((_, i) => i % 5 < 3)];
		Assert.Equal(12, built.Length);
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(shown, built, ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void Eight_added_back_is_one_reset()
	{
		string[] built = Ids(20);
		string[] shown = [.. built.Take(12)];
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(shown, built, ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void One_added_in_the_middle_is_one_insert_at_its_place()
	{
		string[] shown = Ids(5);
		string[] built = ["b00", "b01", "new", "b02", "b03", "b04"];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built, ShelfTileEdit.MaxEvents);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal([new ShelfTileStep(true, 2)], plan.Steps);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void One_removed_and_two_added_apply_to_the_built_order()
	{
		string[] shown = ["a", "b", "c", "d"];
		string[] built = ["x", "a", "c", "d", "y"];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built, ShelfTileEdit.MaxEvents);
		Assert.Equal(ShelfEditKind.Edit, plan.Kind);
		Assert.Equal(3, plan.Steps.Count);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void Two_removed_go_from_the_highest_index_down()
	{
		string[] shown = ["a", "b", "c", "d"];
		string[] built = ["b", "d"];
		ShelfTilePlan plan = ShelfTileEdit.Plan(shown, built, ShelfTileEdit.MaxEvents);
		Assert.Equal([new ShelfTileStep(false, 2), new ShelfTileStep(false, 0)], plan.Steps);
		Assert.Equal(built, Apply(shown, built, plan));
	}

	[Fact]
	public void A_moved_book_is_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(["a", "b", "c"], ["b", "a", "c"], ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void A_repeated_id_is_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(["a", "b"], ["a", "a", "b"], ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void Empty_to_twenty_is_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan([], Ids(20), ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void Twenty_to_empty_is_a_reset()
	{
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(Ids(20), [], ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void Empty_to_empty_keeps()
	{
		Assert.Equal(ShelfEditKind.Keep, ShelfTileEdit.Plan([], [], ShelfTileEdit.MaxEvents).Kind);
	}

	[Fact]
	public void The_limit_decides_between_edit_and_reset()
	{
		string[] shown = Ids(6);
		string[] built = [.. shown.Take(4)];
		Assert.Equal(ShelfEditKind.Edit, ShelfTileEdit.Plan(shown, built, 2).Kind);
		Assert.Equal(ShelfEditKind.Reset, ShelfTileEdit.Plan(shown, built, 1).Kind);
	}
}
