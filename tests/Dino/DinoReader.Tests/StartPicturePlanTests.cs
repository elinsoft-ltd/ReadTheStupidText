using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 764 item 6: the picture that shows while the Windows app loads: its place, its files, its dots, when it goes, and that it is the first thing <c>Main</c> does.</summary>
public class StartPicturePlanTests
{
    private static readonly PixelRect FullHd = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(96, 620, 300)]
    [InlineData(144, 930, 450)]
    [InlineData(192, 1240, 600)]
    [InlineData(0, 620, 300)]
    public void It_takes_the_displays_scale(int dpi, int width, int height)
    {
        PixelRect place = StartPicturePlan.Place(FullHd, dpi);
        Assert.Equal((width, height), (place.Width, place.Height));
    }

    [Fact]
    public void It_stands_in_the_middle_of_the_work_area_of_any_display()
    {
        Assert.Equal(new PixelRect(650, 370, 620, 300), StartPicturePlan.Place(FullHd, 96));
        Assert.Equal(new PixelRect(-1270, 470, 620, 300), StartPicturePlan.Place(new PixelRect(-1920, 100, 1920, 1040), 96));
    }

    [Fact]
    public void It_gets_smaller_with_the_same_shape_when_the_display_is_too_small()
    {
        PixelRect place = StartPicturePlan.Place(new PixelRect(0, 0, 1024, 728), 192);
        Assert.Equal((0, 1024), (place.X, place.Width));
        Assert.Equal(495, place.Height);
    }

    [Theory]
    [InlineData(96, "SplashScreen.scale-100.png")]
    [InlineData(120, "SplashScreen.scale-125.png")]
    [InlineData(168, "SplashScreen.scale-200.png")]
    [InlineData(480, "SplashScreen.scale-400.png")]
    public void The_first_file_is_the_smallest_one_that_is_sharp(int dpi, string expected) =>
        Assert.Equal(expected, StartPicturePlan.PictureFiles(dpi)[0]);

    [Fact]
    public void Every_file_is_tried_and_every_file_is_in_the_package()
    {
        string assets = Path.Combine(AppFolder(), "Platforms", "Windows", "Assets");
        string[] shipped = [.. Directory.GetFiles(assets, "SplashScreen.*").Select(file => Path.GetFileName(file)).Order()];
        Assert.Equal(shipped, StartPicturePlan.PictureFiles(144).Order());
        Assert.Equal(["150", "200", "400", "125", "100"], StartPicturePlan.PictureFiles(144).Select(name => name.Split('-', '.')[2]));
    }

    [Theory]
    [InlineData(620, 300)]
    [InlineData(1240, 600)]
    [InlineData(200, 97)]
    public void The_dots_are_centred_apart_and_inside_the_picture(int width, int height)
    {
        IReadOnlyList<PixelRect> dots = StartPicturePlan.Dots(width, height);
        Assert.Equal(StartPicturePlan.DotCount, dots.Count);
        Assert.All(dots, dot => Assert.True(dot.X >= 0 && dot.X + dot.Width <= width && dot.Y >= 0 && dot.Y + dot.Height <= height));
        Assert.True(dots[0].X + dots[0].Width < dots[1].X && dots[1].X + dots[1].Width < dots[2].X);
        Assert.InRange(dots[0].X - (width - dots[2].X - dots[2].Width), -1, 1);
    }

    [Fact]
    public void The_dots_take_turns() =>
        Assert.Equal([0, 1, 2, 0, 1], Enumerable.Range(0, 5).Select(StartPicturePlan.ActiveDot));

    [Theory]
    [InlineData(59.9, false)]
    [InlineData(60, true)]
    public void It_goes_after_a_minute_at_the_latest(double seconds, bool expired) =>
        Assert.Equal(expired, StartPicturePlan.HasExpired(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(944, 650, true)]
    [InlineData(-1, -1, false)]
    [InlineData(944, 0, false)]
    public void It_goes_when_the_first_page_has_a_size(double width, double height, bool laidOut) =>
        Assert.Equal(laidOut, StartPicturePlan.IsLaidOut(width, height));

    [Fact]
    public void A_window_is_asked_to_close_once()
    {
        var life = new StartPictureLife();
        Assert.True(life.TryOpen(42));
        Assert.Equal(42, life.AskClose());
        Assert.Equal(0, life.AskClose());
    }

    [Fact]
    public void A_start_that_ended_before_the_window_existed_never_shows_it()
    {
        var life = new StartPictureLife();
        Assert.Equal(0, life.AskClose());
        Assert.False(life.TryOpen(42));
        Assert.Equal(0, life.AskClose());
        Assert.Equal(StartPictureDetail.NoPicture, life.Detail);
    }

    [Theory]
    [InlineData(false, false, "no_picture")]
    [InlineData(false, true, "no_picture")]
    [InlineData(true, false, "picture")]
    [InlineData(true, true, "picture_expired")]
    public void The_start_count_says_what_the_picture_did(bool shown, bool expired, string detail) =>
        Assert.Equal(detail, StartPictureDetail.Of(shown, expired));

    [Fact]
    public void A_picture_on_screen_until_the_first_layout_reads_the_same_before_and_after_its_close()
    {
        var life = new StartPictureLife();
        Assert.Equal(StartPictureDetail.NoPicture, life.Detail); // no window was ever made (creation failed, or the mutex was taken)
        life.TryOpen(42);
        Assert.Equal(StartPictureDetail.Picture, life.Detail);
        life.AskClose();
        Assert.Equal(StartPictureDetail.Picture, life.Detail);
        life.Expire(); // a timer turn that was still queued behind the close
        Assert.Equal(StartPictureDetail.Picture, life.Detail);
    }

    [Fact]
    public void A_picture_its_limit_closed_stays_expired()
    {
        var life = new StartPictureLife();
        life.TryOpen(42);
        life.Expire();
        life.AskClose();
        Assert.Equal(StartPictureDetail.Expired, life.Detail);
    }

    [Fact]
    public void The_limit_is_noted_before_the_window_goes()
    {
        string picture = File.ReadAllText(Path.Combine(AppFolder(), "Platforms", "Windows", "StartPicture.cs"));
        Assert.Matches(@"HasExpired\(Shown\.Elapsed\)\)\s*\{\s*Life\.Expire\(\);\s*DestroyWindow\(window\);", picture);
        Assert.Contains("internal static string Detail => Life.Detail;", picture);
    }

    [Fact]
    public void Main_shows_it_before_anything_of_the_Windows_App_SDK_and_always_takes_it_away()
    {
        string program = File.ReadAllText(Path.Combine(AppFolder(), "Platforms", "Windows", "Program.cs"));
        string main = program[program.IndexOf("public static void Main()", StringComparison.Ordinal)..program.IndexOf("private static void RunApp()", StringComparison.Ordinal)];
        Assert.Contains("StartPicture.Show();", main);
        Assert.Matches(@"finally\s*\{\s*StartPicture\.Close\(\);", main);
        Assert.DoesNotContain("WinRT", main);
        Assert.DoesNotContain("SingleInstanceHost", main); // its types would be loaded before Main's first line runs
        Assert.Contains("[MethodImpl(MethodImplOptions.NoInlining)]", main);
    }

    [Fact]
    public void The_step_marks_are_never_in_a_store_build()
    {
        string marks = File.ReadAllText(Path.Combine(AppFolder(), "Platforms", "Windows", "StartMarks.cs"));
        int methods = marks.Split("internal static void ").Length - 1;
        Assert.Equal(methods, marks.Split("[Conditional(\"DEBUG\"), Conditional(\"DINO_TEST_BOOKS\")]").Length - 1);
    }

    // Slice 794: without this line the VM check could not tell a second start that was taken over from one that died by itself. Here because this class runs whenever the app's source changes.
    [Fact]
    public void The_first_process_writes_that_it_took_a_second_start_over_and_the_VM_check_requires_it()
    {
        string host = File.ReadAllText(Path.Combine(AppFolder(), "Platforms", "Windows", "SingleInstanceHost.cs"));
        string check = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "tools", "desktop-vm", "checks", "dino-force-end.ps1"));

        Assert.Contains("owner.Activated += (_, _) => TakeOverSecondStart();", host);
        Assert.Contains("WindowTrace.Write(SingleInstanceRules.TakenOverLine);", host);
        Assert.Contains($"$TakenOverLine = '{SingleInstanceRules.TakenOverLine}'", check);
        Assert.Contains("(Get-TakenOverCount $Package) -gt $before", check);
    }

    private static string AppFolder() => Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
}
