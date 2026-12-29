using DinoReader.Testing;

namespace DinoReader.Tests;

public class OpenRecordPlanTests
{
    [Fact]
    public void The_book_id_is_read_without_the_spaces_around_it()
    {
        Assert.True(OpenRecordPlan.TryReadId(" three-little-pigs ", out string id, out string error));
        Assert.Equal("three-little-pigs", id);
        Assert.Empty(error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void A_missing_id_is_refused_with_a_reason(string text)
    {
        Assert.False(OpenRecordPlan.TryReadId(text, out _, out string error));
        Assert.Equal("open-record failed no id", OpenRecordPlan.Failed(error));
    }

    // The words the Mac script waits for (.github/scripts/ios-sim-duo-inner-shots.sh).
    [Fact]
    public void The_opened_line_names_the_hook_and_the_book() =>
        Assert.Equal("open-record opened three-little-pigs", OpenRecordPlan.Opened("three-little-pigs"));
}
