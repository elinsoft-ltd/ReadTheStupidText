using DinoReader.Core;
using Sirous.Reading.Application.Images;

namespace DinoReader.Tests;

public class StatusBarIconsTests
{
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void Ink_under_the_bar_always_gets_light_icons(bool ink, bool lightBackground, bool expectedDark) =>
        Assert.Equal(expectedDark, StatusBarIcons.UseDarkIcons(ink, lightBackground));

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)] // a rail has no header on top
    [InlineData(false, false, false)] // the kids' shelf
    [InlineData(false, true, false)]
    public void Ink_runs_under_the_bar_only_in_the_corner_with_a_header(bool grownUp, bool rail, bool expected) =>
        Assert.Equal(expected, StatusBarIcons.InkUnderBar(grownUp, rail));

    [Fact]
    public void The_corner_page_is_ink_dark_so_its_icons_are_light_whatever_the_flag()
    {
        const double inkLuminance = 0.02; // Dino ink is far below the 0.179 crossover
        bool ink = StatusBarIcons.InkUnderBar(grownUp: true, rail: false);

        Assert.False(StatusBarIcons.UseDarkIcons(ink, lightBackground: inkLuminance > 0.179));
        Assert.False(StatusBarIcons.UseDarkIcons(inkUnderBar: false, lightBackground: inkLuminance > 0.179));
    }

    [Theory]
    [InlineData(0, 0, 0, 0, false)]
    [InlineData(1, 1, 1, 1, true)]
    [InlineData(0, 1, 0, 0.7152, true)]
    [InlineData(0, 0, 1, 0.0722, false)]
    [InlineData(0.5, 0.5, 0.5, 0.21404, true)]
    public void Luminance_is_the_wcag_one(double red, double green, double blue, double expected, bool light)
    {
        double luminance = StatusBarIcons.RelativeLuminance(red, green, blue);

        Assert.Equal(expected, luminance, 4);
        Assert.Equal(light, StatusBarIcons.IsLight(luminance));
    }

    // Slice 794: over the preview's end page the icons follow the part of the picture behind the bar, not the whole picture.
    [Fact]
    public void Only_the_part_of_the_picture_behind_the_bar_counts()
    {
        PixelImage picture = Picture(4, 10, (_, y) => y < 2 ? White : Black);

        Assert.Equal(1, StatusBarIcons.LuminanceUnderBar(picture, (0, 0, 400, 1000), 400, 200), 6);
        Assert.Equal(0.5, StatusBarIcons.LuminanceUnderBar(picture, (0, 0, 400, 1000), 400, 400), 6);
        Assert.Equal(0, StatusBarIcons.LuminanceUnderBar(picture, (0, -200, 400, 1000), 400, 100), 6); // its light top is cropped away above the screen
    }

    [Fact]
    public void Picture_cropped_at_the_sides_does_not_count()
    {
        PixelImage picture = Picture(10, 2, (x, _) => x is < 2 or > 7 ? Black : White);

        Assert.Equal(1, StatusBarIcons.LuminanceUnderBar(picture, (-200, 0, 1000, 200), 600, 50), 6);
        Assert.Equal(0.6, StatusBarIcons.LuminanceUnderBar(picture, (0, 0, 1000, 200), 1000, 50), 6);
    }

    [Theory]
    [InlineData(0, 0)] // no bar: the top row answers
    [InlineData(1000, 5000)] // a bar larger than the picture
    [InlineData(-5, -5)]
    public void Any_bar_size_reads_inside_the_picture(double width, double height)
    {
        PixelImage picture = Picture(3, 3, (_, _) => White);

        Assert.Equal(1, StatusBarIcons.LuminanceUnderBar(picture, (0, 0, 300, 300), width, height), 6);
        Assert.Equal(1, StatusBarIcons.LuminanceUnderBar(picture, (0, 0, 0, 0), width, height), 6);
    }

    [Fact]
    public void The_pixels_are_read_blue_first()
    {
        PixelImage red = new(1, 1, [0, 0, 255]);

        Assert.Equal(0.2126, StatusBarIcons.LuminanceUnderBar(red, (0, 0, 10, 10), 10, 10), 6);
    }

    private const byte White = 255;
    private const byte Black = 0;

    private static PixelImage Picture(int width, int height, Func<int, int, byte> grey)
    {
        byte[] bgr = [.. from y in Enumerable.Range(0, height) from x in Enumerable.Range(0, width) from channel in Enumerable.Range(0, PixelImage.BytesPerPixel) select grey(x, y)];
        return new PixelImage(width, height, bgr).Validate();
    }
}
