using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>The marker behind the sentence being read on the first run's listen step (Slice 701 part B, board i8_O3).</summary>
public sealed class SentenceMarkerTests
{
    [Fact]
    public void Pieces_on_one_line_become_one_box_in_either_writing_direction()
    {
        MarkerBox first = new(60, 10, 30, 20), second = new(20, 10, 40, 20); // right to left: the next piece lies to the left

        Assert.Equal([new MarkerBox(20, 10, 70, 20)], SentenceMarker.PerLine([first, second]));
    }

    [Fact]
    public void Every_wrapped_line_keeps_its_own_box()
    {
        MarkerBox first = new(50, 0, 100, 20), second = new(0, 27, 80, 20);

        Assert.Equal([first, second], SentenceMarker.PerLine([first, second]));
    }

    [Fact]
    public void The_fill_is_the_boards_halo_round_the_words_with_its_corners()
    {
        Assert.Equal(new MarkerBox(6, 16, 108, 28), SentenceMarker.WithHalo(new MarkerBox(10, 20, 100, 20)));
        Assert.Equal(12, SentenceMarker.Corner); // the board's 8 corner, grown by the 4 halo
    }

    [Fact]
    public void The_listen_step_draws_its_marker_behind_the_words_and_colours_no_text_background()
    {
        string listen = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "OnboardingListenPage.cs"));

        Assert.Contains("new SentenceMarkerView(_text, Color.FromArgb(Highlight))", listen);
        Assert.Contains("Children = { _marker, _text }", listen); // the marker first, so it lies under the words
        Assert.Contains("_marker.Mark(markStart, markLength)", listen);
        Assert.DoesNotContain("BackgroundColor = Color.FromArgb(Highlight)", listen);
    }
}
