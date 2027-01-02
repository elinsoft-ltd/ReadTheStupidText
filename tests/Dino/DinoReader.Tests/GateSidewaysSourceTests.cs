using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 830 part B batch 2: where the sideways lock moves its parts and recomputes the foot's bound (source reads: the app heads are not built here).</summary>
public sealed class GateSidewaysSourceTests
{
    private static readonly string App = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([App, .. parts]));

    [Fact]
    public void The_gate_moves_its_foot_only_after_the_layout_pass()
    {
        string page = Read("GatePage.xaml.cs");
        Assert.Contains("Dispatcher.Dispatch(SettleFoot)", page);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(page, @"\.Remove\(CardFootScroll\)").Count); // only SettleFoot moves it
    }

    [Fact]
    public void The_gate_recomputes_the_foot_bound_on_every_size_and_from_the_measured_words()
    {
        string page = Read("GatePage.xaml.cs");
        Assert.Contains("RefreshFootBound(); // every size", page);
        Assert.Contains("CardHead.SizeChanged += OnCreaseMeasureChanged", page);
        Assert.Contains("GateLayout.ShortFootRoomFor(", page);
    }

    [Fact]
    public void The_passcode_page_gives_the_sideways_left_column_its_own_scroll_and_moves_parts_after_the_pass()
    {
        string page = Read("Lock", "PasscodeMakePage.cs");
        Assert.Contains("Dispatcher.Dispatch(ArrangeForCurrent)", page);
        Assert.Contains("_leftScroll.Content = _leftStack", page);
    }

    [Fact]
    public void The_keys_and_Back_are_tight_buttons()
    {
        Assert.Contains("local:TightButton x:Name=\"CardBack\"", Read("GatePage.xaml"));
        string keys = Read("GatePage.xaml.cs");
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(keys, @"new TightButton").Count);
    }
}
