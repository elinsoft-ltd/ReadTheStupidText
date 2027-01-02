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
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(page, @"\.Remove\(CardFoot\)").Count); // only SettleFoot moves it
    }

    [Fact]
    public void The_gate_has_one_scroll_view_per_card_and_per_sheet_and_no_scroll_inside_them()
    {
        string xaml = Read("GatePage.xaml");
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(xaml, @"<ScrollView ").Count); // CardScroll and SheetScroll
        Assert.DoesNotContain("CardFootScroll", xaml);
        string page = Read("GatePage.xaml.cs");
        Assert.Contains("CardScroll.SizeChanged += OnScrollMeasureChanged", page);
        Assert.Contains("GateLayout.Overflows(", page);
    }

    [Fact]
    public void The_passcode_page_has_one_scroll_view_and_moves_parts_after_the_pass()
    {
        string page = Read("Lock", "PasscodeMakePage.cs");
        Assert.Contains("Dispatcher.Dispatch(ArrangeForCurrent)", page);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(page, @"ScrollView \w+ = new\(").Count);
        Assert.DoesNotContain("_leftScroll", page);
    }

    [Fact]
    public void The_ways_stack_when_a_word_would_break_and_the_delete_key_fits_its_word()
    {
        Assert.Contains("GateLayout.WordBreaks(", Read("Lock", "LockWayViews.cs"));
        Assert.Contains("GatePage.FitWordKey(", Read("Lock", "PasscodePad.cs")); // Slice 830 part B batch 4 (H2): fitted from the measured word; GatePage.FitWordKey keeps GateLayout.LineSize as the fallback
        Assert.Contains("GateLayout.LineSize(", Read("GatePage.xaml.cs"));
    }

    [Fact]
    public void The_keys_and_Back_are_tight_buttons()
    {
        Assert.Contains("local:TightButton x:Name=\"CardBack\"", Read("GatePage.xaml"));
        string keys = Read("GatePage.xaml.cs");
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(keys, @"new TightButton").Count);
    }
}
