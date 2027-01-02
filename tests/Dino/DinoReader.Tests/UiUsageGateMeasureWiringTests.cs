using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part D: every switch between the lock's screens is measured again. On the iPhone a way filled during a layout pass kept the sheet at the height it had without it, its parts drawn on top of each other.
/// The page is MAUI code this test project does not build, so its source is read. The class name starts with <c>UiUsage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class UiUsageGateMeasureWiringTests
{
    private const string Folder = "src/Dino/DinoReader.App/";

    [Theory]
    [InlineData("GatePage.xaml.cs", "ShowCardStep")] // hold and sum, and every door change
    [InlineData("GatePage.Ways.cs", "PlaceWay")] // face, face failed, passcode, the phone's code, also when the size arrives late
    [InlineData("GatePage.Ways.cs", "ShowPasscodeLine")] // wrong and wait
    public void A_switch_of_screens_is_measured_again(string file, string method) =>
        Assert.Contains("MeasureAgain();", SourceText.BodyOf(SourceText.Read(Folder + file), method));

    [Fact]
    public void Every_swapped_part_is_measured_again_up_to_the_page_after_the_current_layout_pass()
    {
        string body = SourceText.BodyOf(SourceText.Read(Folder + "GatePage.Ways.cs"), "MeasureAgain");
        string[] hosts = Regex.Matches(SourceText.Read(Folder + "GatePage.xaml"), "<ContentView x:Name=\"(\\w+)\"").Select(m => m.Groups[1].Value).ToArray();

        Assert.NotEmpty(hosts);
        Assert.All(hosts.Concat(["HoldStep", "QuestionStep", "CardBody"]), part => Assert.Matches($@"\b{part}\b", body));
        Assert.Contains("Dispatcher.Dispatch(", body);
        Assert.Contains("element = view.Parent", body);
        Assert.Contains("((IView)view).InvalidateMeasure();", body);
    }
}
