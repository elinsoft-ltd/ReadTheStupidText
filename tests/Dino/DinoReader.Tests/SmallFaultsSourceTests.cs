using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 838: source checks for the parts that only a device shows (C a sideways turn on a language step).</summary>
public class SmallFaultsSourceTests
{
    private static string App(params string[] path) =>
        File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])).ReplaceLineEndings("\n");

    // Part D: the transport row's tooltips are taken away while the preview-end pop-up is open and put back when it closes (Windows).
    [Fact]
    public void The_transport_tooltips_go_while_the_preview_end_sheet_is_open()
    {
        string preview = App("Reading", "ReadingPage.Preview.cs");
        string open = Method(preview, "private void OpenEndSheet");
        string close = Method(preview, "private void CloseEndSheet");
        Assert.Contains("Transport.SetTipsHidden(true);", open);
        Assert.Contains("Transport.SetTipsHidden(false);", close);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(preview, @"\bsheet\.Close\(\)|_endSheet\.Close\(\)")); // the one close path: every dismissal goes through CloseEndSheet
    }

    [Fact]
    public void The_transport_row_keeps_its_tooltip_words_and_clears_them_with_a_null_text()
    {
        string row = App("TransportRow.cs");
        Assert.DoesNotContain("DesktopTips.Set(_", row.Replace("DesktopTips.Set(button, text, key);", string.Empty)); // every tip goes through Tip
        Assert.Contains("DesktopTips.Clear(button);", row);
        Assert.Contains("DesktopTips.Set(button, text, key);", row);
        string clear = Method(App("DinoKeyTarget.cs"), "public static void Clear(BindableObject element)");
        Assert.Contains("if (!IsWindows)", clear); // off Windows nothing changes
        Assert.Contains("ToolTipProperties.SetText(element, null);", clear);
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
        Assert.Contains("OfferLabel, OwnSonosLabel, ErrorLabel", Method(code, "private void DirectTexts"));
        string phoneOnly = Method(code, "private void ShowPhoneOnly");
        Assert.Contains("ConnectButton.IsVisible = false;", phoneOnly);
        Assert.Contains("OwnSonosLabel.IsVisible = false;", phoneOnly);
        Assert.Contains("public static string SonosPlus_OwnSonos => GetFrom(SonosPlusSet);", App("Resources", "Strings", "AppResources.SonosPlus.cs"));
    }

    [Fact]
    public void Every_language_has_the_sentence_and_the_english_one_is_as_briefed()
    {
        string folder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features");
        string[] files = Directory.GetFiles(folder, "SonosPlus*.resx");
        Assert.Equal(22, files.Length);
        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            Assert.Contains("name=\"SonosPlus_OwnSonos\"", text);
        }

        Assert.Contains("<value>Only connect if you asked for this yourself, just now, in your own Sonos app.</value>", File.ReadAllText(Path.Combine(folder, "SonosPlus.resx")));
    }

    private static string Method(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, signature);
        int brace = source.IndexOf('{', start);
        int depth = 0;
        for (int i = brace; i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[start..(i + 1)];
            }
        }

        throw new InvalidOperationException(signature);
    }

    // Part C (1): the shell asks for one new measure after the pass that set its columns and rows, dispatched and never synchronous.
    [Fact]
    public void The_language_shell_asks_for_a_dispatched_measure_after_placing()
    {
        string shell = App("OnboardingShell.cs");
        int at = shell.IndexOf("public void PlaceLanguages(", StringComparison.Ordinal);
        Assert.True(at > 0);
        string wrapper = shell[at..shell.IndexOf("private void AskForMeasureAfterPass", at, StringComparison.Ordinal)];
        Assert.Contains("PlaceLanguagesNow(shape, fits);", wrapper);
        Assert.Contains("AskForMeasureAfterPass();", wrapper);

        string ask = shell[shell.IndexOf("private void AskForMeasureAfterPass", StringComparison.Ordinal)..];
        ask = ask[..ask.IndexOf("private void PlaceLanguagesNow", StringComparison.Ordinal)];
        Assert.Contains("dispatcher.Dispatch(", ask);
        Assert.Contains("_measureAsked", ask); // one waiting request, so a pass that places again cannot pile them up
        string dispatched = ask[ask.IndexOf("dispatcher.Dispatch(", StringComparison.Ordinal)..];
        Assert.Contains("InvalidateMeasure();", dispatched);
        Assert.DoesNotContain("InvalidateMeasure();", ask[..ask.IndexOf("dispatcher.Dispatch(", StringComparison.Ordinal)]);
    }

    // Part C (2): a shell not wider than tall is still upright after a turn: it counts as not sized, so the room comes from the window.
    [Fact]
    public void A_shell_still_upright_after_a_turn_gives_no_room_of_its_own()
    {
        string source = App("OnboardingSteps.Languages.cs");
        string shapeIn = source[source.IndexOf("public static OnboardingShape ShapeIn(", StringComparison.Ordinal)..];
        shapeIn = shapeIn[..shapeIn.IndexOf("private static double? WindowSideInsets", StringComparison.Ordinal)];

        Assert.Contains("bool sized = shell.Width > 0 && shell.Width > shell.Height;", shapeIn);
        Assert.Contains("sized ? null : WindowSideInsets()", shapeIn);
        Assert.Contains("sized ? shell.Width : 0, sized ? shell.Height : 0", shapeIn);
    }
}
