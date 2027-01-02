using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

// Slice 838: source checks for the parts that only a device shows. They are a part of SonosLinkWiringTests so that the repo's list of source-reading tests (dino-scanners) already runs them.
public sealed partial class SonosLinkWiringTests
{
    // Part D: the transport row's tooltips are taken away while the preview-end pop-up is open and put back when it closes (Windows).
    [Fact]
    public void The_transport_tooltips_go_while_the_preview_end_sheet_is_open()
    {
        string preview = App("Reading", "ReadingPage.Preview.cs");
        Assert.Contains("Transport.SetTipsHidden(true);", Body(preview, "private void OpenEndSheet"));
        Assert.Contains("Transport.SetTipsHidden(false);", Body(preview, "private void CloseEndSheet"));
        Assert.Single(Regex.Matches(preview, @"\bsheet\.Close\(\)|_endSheet\.Close\(\)")); // the one close path: every dismissal goes through CloseEndSheet
    }

    [Fact]
    public void The_transport_row_keeps_its_tooltip_words_and_clears_them_with_a_null_text()
    {
        string row = App("TransportRow.cs");
        Assert.DoesNotContain("DesktopTips.Set(_", row.Replace("DesktopTips.Set(button, text, key);", string.Empty)); // every tip goes through Tip
        Assert.Contains("DesktopTips.Clear(button);", row);
        Assert.Contains("DesktopTips.Set(button, text, key);", row);
        string clear = Body(App("DinoKeyTarget.cs"), "public static void Clear(BindableObject element)");
        Assert.Contains("if (!IsWindows)", clear); // off Windows nothing changes
        Assert.Contains("ToolTipProperties.SetText(element, null!);", clear);
    }

    // Part C (1): the shell asks for one new measure after the pass that set its columns and rows, dispatched and never synchronous.
    [Fact]
    public void The_language_shell_asks_for_a_dispatched_measure_after_placing()
    {
        string shell = App("OnboardingShell.cs");
        string wrapper = Body(shell, "public void PlaceLanguages(");
        Assert.Contains("PlaceLanguagesNow(shape, fits);", wrapper);
        Assert.Contains("AskForMeasureAfterPass();", wrapper);

        string ask = Body(shell, "private void AskForMeasureAfterPass");
        Assert.Contains("_measureAsked", ask); // one waiting request, so a pass that places again cannot pile them up
        int dispatch = ask.IndexOf("dispatcher.Dispatch(", StringComparison.Ordinal);
        Assert.True(dispatch > 0);
        Assert.DoesNotContain("InvalidateMeasure();", ask[..dispatch]);
        Assert.Contains("InvalidateMeasure();", ask[dispatch..]);
    }

    // Part C (2): a shell not wider than tall is still upright after a turn: it counts as not sized, so the room comes from the window.
    [Fact]
    public void A_shell_still_upright_after_a_turn_gives_no_room_of_its_own()
    {
        string shapeIn = Body(App("OnboardingSteps.Languages.cs"), "public static OnboardingShape ShapeIn(");

        Assert.Contains("bool sized = shell.Width > 0 && shell.Width > shell.Height;", shapeIn);
        Assert.Contains("sized ? null : WindowSideInsets()", shapeIn);
        Assert.Contains("sized ? shell.Width : 0, sized ? shell.Height : 0", shapeIn);
    }

    // Part E: the generic catch counts `failed` once per staged book and version, and a delete takes the marker away before the empty-folder check.
    [Fact]
    public void A_swap_that_keeps_failing_is_counted_once()
    {
        string source = App("StagedBookUpdates.cs");
        int generic = source.IndexOf("swap failed, entry kept for the next apply", StringComparison.Ordinal);
        Assert.True(generic > 0);
        string tail = source[generic..];
        tail = tail[..tail.IndexOf("RestoreForcedVersion(string id)", StringComparison.Ordinal)];
        Assert.Contains("if (ReportedFailures.ClaimFirst(entry.Path))", tail);
        Assert.True(tail.IndexOf("ClaimFirst", StringComparison.Ordinal) < tail.IndexOf("ReportApply(entry, BookUpdateResult.Failed)", StringComparison.Ordinal));
        Assert.Contains("DinoFallbacks.Report(FallbackArea.Store, FallbackReason.UpdateCheckFailed);", tail); // the fallback line stays

        string stage = source[source.IndexOf("File.Copy(file, part, overwrite: true);", StringComparison.Ordinal)..];
        stage = stage[..stage.IndexOf("/// <summary>Slice 641", StringComparison.Ordinal)];
        Assert.True(stage.IndexOf("ReportedFailures.Delete(target);", StringComparison.Ordinal) is > 0 and var before
            && before < stage.IndexOf("File.Move(part, target, overwrite: true);", StringComparison.Ordinal)); // review 1: a package staged afresh takes the old marker away
        Assert.Contains("ReportedFailures.Delete(older);", stage);

        string delete = Body(source,"private static void DeleteEntry(Entry entry)");
        Assert.True(delete.IndexOf("ReportedFailures.Delete(entry.Path);", StringComparison.Ordinal) is > 0 and var at
            && at < delete.IndexOf("Directory.EnumerateFileSystemEntries(folder)", StringComparison.Ordinal));
    }

    // Part F: one sentence above Connect says to press it only for a connect the person started; it goes with the Connect button and takes the page's direction.
    [Fact]
    public void The_sonos_page_says_to_connect_only_for_your_own_request()
    {
        string xaml = App("SonosLinkPage.xaml");
        int label = xaml.IndexOf("x:Name=\"OwnSonosLabel\"", StringComparison.Ordinal);
        int button = xaml.IndexOf("x:Name=\"ConnectButton\"", StringComparison.Ordinal);
        Assert.True(label > 0 && label < button, "the sentence stands above ConnectButton");
        Assert.Contains("AppResources.SonosPlus_OwnSonos", xaml);
        string code = App("SonosLinkPage.xaml.cs");
        Assert.Contains("OfferLabel, OwnSonosLabel, ErrorLabel", Body(code, "private void DirectTexts"));
        string phoneOnly = Body(code, "private void ShowPhoneOnly");
        Assert.Contains("ConnectButton.IsVisible = false;", phoneOnly);
        Assert.Contains("OwnSonosLabel.IsVisible = false;", phoneOnly);
        Assert.Contains("public static string SonosPlus_OwnSonos => GetFrom(SonosPlusSet);", App("Resources", "Strings", "AppResources.SonosPlus.cs"));
    }

    [Fact]
    public void Every_language_has_the_sonos_own_request_sentence_and_the_english_one_is_as_briefed()
    {
        string folder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features");
        string[] languages = ["ar", "da", "de", "es", "fa", "fi", "fr", "hi", "it", "ja", "ko", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk", "zh"];
        Assert.Equal(21, languages.Length); // the 22 files are these and the neutral one
        foreach (string file in languages.Select(code => $"SonosPlus.{code}.resx").Append("SonosPlus.resx"))
        {
            Assert.Contains("name=\"SonosPlus_OwnSonos\"", File.ReadAllText(Path.Combine(folder, file)));
        }

        Assert.Contains("<value>Only connect if you asked for this yourself, just now, in your own Sonos app.</value>", File.ReadAllText(Path.Combine(folder, "SonosPlus.resx")));
    }
}
