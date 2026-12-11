using DinoReader.Core;

namespace DinoReader.Tests;

public class BigShelfPlanTests
{
    private static readonly string[] Originals =
    [
        "a02c0731b7ac475a896e9184f3575e7b",
        "6eff8d779a9542fcafa76ae58ba1e96b",
        "e2fb7f5de4ab4c4eb8bd2bb97c91accc",
        "1f0f0cb207b244368b7aef26028f4ac5",
    ];

    [Fact]
    public void The_default_shelf_has_sixteen_tiles_and_half_of_them_are_sold()
    {
        IReadOnlyList<BigShelfTile> tiles = BigShelfPlan.For(Originals, BigShelfPlan.DefaultTiles);

        Assert.Equal(16, tiles.Count);
        Assert.Equal(8, tiles.Count(t => t.Sold));
    }

    [Fact]
    public void An_odd_count_rounds_the_sold_tiles_up_so_at_least_half_are_sold()
    {
        IReadOnlyList<BigShelfTile> tiles = BigShelfPlan.For(Originals, 17);

        Assert.Equal(9, tiles.Count(t => t.Sold));
    }

    [Fact]
    public void Every_tile_has_its_own_valid_book_id_and_copies_the_test_book_in_turn()
    {
        IReadOnlyList<BigShelfTile> tiles = BigShelfPlan.For(Originals, 40);

        Assert.Equal(40, tiles.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(tiles, t => Assert.True(StoryIds.IsValid(t.Id)));
        for (int i = 0; i < tiles.Count; i++)
        {
            Assert.Equal(i % 4, tiles[i].SourceIndex);
            Assert.StartsWith(Originals[i % 4][..30], tiles[i].Id, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_copy_id_ends_in_the_index_as_two_hex_digits()
    {
        Assert.Equal("a02c0731b7ac475a896e9184f3575e0f", BigShelfPlan.CopyId(Originals[0], 15));
        Assert.Equal("a02c0731b7ac475a896e9184f3575e10", BigShelfPlan.CopyId(Originals[0], 16));
    }

    [Theory]
    [InlineData(null, 16)]
    [InlineData("", 16)]
    [InlineData("many", 16)]
    [InlineData("2", 4)]
    [InlineData("24", 24)]
    [InlineData("500", 64)]
    public void The_tile_count_argument_is_held_between_four_and_sixty_four(string? text, int expected) =>
        Assert.Equal(expected, BigShelfPlan.ParseTiles(text));

    [Fact]
    public void A_count_outside_the_range_is_held_in_it_and_no_books_give_no_tiles()
    {
        Assert.Equal(64, BigShelfPlan.For(Originals, 1000).Count);
        Assert.Equal(4, BigShelfPlan.For(Originals, 0).Count);
        Assert.Empty(BigShelfPlan.For([], 16));
    }
}
