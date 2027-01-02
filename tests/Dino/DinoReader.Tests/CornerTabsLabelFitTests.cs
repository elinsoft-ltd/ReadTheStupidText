using System.Xml.Linq;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 704e E4: the bottom bar cut "Çalma listeleri" off. The shrink size is the pure <see cref="LabelFit"/> (Slice 750 T2); CornerTabs is MAUI code the test project cannot load, so its wiring is read from the source.</summary>
public class CornerTabsLabelFitTests
{
    private static string Source() => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "CornerTabs.cs"));

    [Theory]
    [InlineData("root.SizeChanged += (_, _) =>")]
    [InlineData("FitBarLabel(i);")]
    [InlineData("FitBarLabel(LockIndex);")]
    public void A_bar_label_is_fitted_after_layout_and_after_its_words_change(string call) => Assert.Contains(call, Source());

    [Theory]
    [InlineData("WatchRailLabel(i, label);")]
    [InlineData("WatchRailLabel(LockIndex, _lockLabel);")]
    [InlineData("LineBreakMode = LineBreakMode.WordWrap, MaxLines = RailLabelLines")]
    public void A_side_menu_label_wraps_to_two_lines_and_is_fitted_when_its_own_width_is_known(string text) => Assert.Contains(text, Source()); // Slice 821 item 2

    [Fact]
    public void The_lock_tip_is_asked_again_when_a_row_grows_and_is_judged_by_the_rows_real_heights() // Slice 821
    {
        string source = Source().ReplaceLineEndings("\n");

        Assert.Contains("FitBarLabel(i);\n\t\t\t\tAskTipFitAfterArrange(rowHeightChanged: true);", source);
        Assert.Contains("_roots[0].Height, _roots[1].Height, _roots[2].Height, _roots[3].Height", source);
        Assert.Contains("_roots[LockIndex].Height", source);
    }

    // Slice 821: a turn from one landscape to the other keeps the window's size and moves only the insets, so OnSizeAllocated never sees it. The menu's resize asks for the shelf's shape again.
    [Theory]
    [InlineData("_tabs.SizeChanged += (_, _) => ReapplyShapeIfLeftInsetMoved();")]
    [InlineData("if (_chromeBuilt && SideInsets.Of(this).Left != _shapedLeftInset)")]
    [InlineData("_shapedLeftInset = SideInsets.Of(this).Left;")]
    public void The_side_menu_follows_a_turn_that_moves_only_the_left_inset(string wiring) =>
        Assert.Contains(wiring, File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "GalleryPage.xaml.cs")));

    // Slice 821: the widths measured on the attached label in the Windows VM (2027-01-02), bold, drawn with the system's text size at 225%: size 16 to 8 halves the font but takes only a fifth off the word.
    private static readonly Dictionary<(string Word, double Size), double> DrawnAt225 = new()
    {
        [("Playlists", 16)] = 114, [("Playlists", 15.5)] = 113, [("Playlists", 13.7)] = 107, [("Playlists", 12)] = 102, [("Playlists", 8)] = 92,
        [("Unlocked", 16)] = 122, [("Unlocked", 15.5)] = 121, [("Unlocked", 13.7)] = 115, [("Unlocked", 12)] = 110, [("Unlocked", 8)] = 99,
    };

    private const double UnlockedRoom = 112; // the unlocked rail's tab words, no hints
    private const double UnlockedLockRoom = 106; // its lock word
    private const double HintWidth = 74; // the locked rail at 225%: the words' column is 76 beside a hint 74 wide, a gap of 10
    private const double Gap = 10;

    // Windows' own rule for its text size: small text is enlarged more than large text. Checked against the measured numbers below.
    private static double WindowsDrawnSize(double size, double scale) => size + (scale - 1) * Math.Max(0, 18 - Math.E * Math.Log(size));

    // A stand-in for the attached label: every letter as wide as the widest of its script (measured: at most 0.66 em a letter, 1 em for Chinese, Japanese and Korean).
    private static LabelFit.LineWidth Label(double scale) => (line, size, followSystem) => line.Sum(EmOf) * (followSystem ? WindowsDrawnSize(size, scale) : size);

    private static double EmOf(char letter) => letter >= 0x2E80 ? 1 : 0.7;

    // The real English words: the plain width (63 and 67 at size 16) in proportion to the size, the system's scale on top.
    private static LabelFit.LineWidth Measured(double plainAt16, double scale) => (_, size, followSystem) => plainAt16 / 16 * (followSystem ? WindowsDrawnSize(size, scale) : size);

    private static LabelFit.RailFitResult Fit(LabelFit.LineWidth label, string text, double labelRoom, bool hasHint = false, bool hintShown = false, double hintWidth = HintWidth) =>
        LabelFit.RailFit(full: 16, text, labelRoom, hasHint, hintShown, hintWidth, Gap, label);

    [Fact]
    public void The_stand_in_for_windows_text_size_draws_what_the_vm_measured()
    {
        foreach (((string word, double size), double drawn) in DrawnAt225)
        {
            Assert.InRange(Measured(word == "Playlists" ? 63 : 67, 2.25)(word, size, true), drawn - 2, drawn + 2);
        }
    }

    [Theory]
    [InlineData("Playlists", 63, UnlockedRoom)]
    [InlineData("Unlocked", 67, UnlockedLockRoom)]
    public void At_225_percent_the_unlocked_words_stay_whole_and_are_still_drawn_larger_than_at_100_percent(string word, double plainAt16, double room)
    {
        var label = Measured(plainAt16, 2.25);
        var fit = Fit(label, word, room);
        Assert.False(fit.FollowSystem);
        Assert.True(label(word, fit.FontSize, false) <= room - LabelFit.DefaultSpare);
        Assert.InRange(fit.FontSize, 24, WindowsDrawnSize(16, 2.25)); // the size as drawn: nearly the 29 the system asked for
    }

    [Theory]
    [InlineData("Playlists", 63, UnlockedRoom)]
    [InlineData("Unlocked", 67, UnlockedLockRoom)]
    public void At_100_percent_the_words_keep_their_size_and_follow_the_system(string word, double plainAt16, double room) =>
        Assert.Equal(new LabelFit.RailFitResult(true, false, 16, true), Fit(Measured(plainAt16, 1), word, room));

    public static TheoryData<string, double> LanguagesAndScales()
    {
        var data = new TheoryData<string, double>();
        foreach (string language in UiLanguage.Supported)
        {
            foreach (double scale in new[] { 1, 1.3, 1.75, 2.25 })
            {
                data.Add(language, scale);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LanguagesAndScales))]
    public void No_word_of_any_app_language_breaks_at_any_text_size(string language, double scale)
    {
        var label = Label(scale);
        foreach (string name in SideMenuNames(language))
        {
            AssertWhole(label, name, UnlockedRoom, Fit(label, name, UnlockedRoom));
            AssertWhole(label, name, UnlockedLockRoom, Fit(label, name, UnlockedLockRoom));
            var locked = Fit(label, name, 76, hasHint: true, hintShown: true);
            AssertWhole(label, name, locked.ShowHint ? 76 : 76 + HintWidth + Gap, locked);
        }
    }

    private static void AssertWhole(LabelFit.LineWidth label, string name, double room, LabelFit.RailFitResult fit)
    {
        Assert.True(fit.Known);
        double width(string line) => label(line, fit.FontSize, fit.FollowSystem);
        Assert.All(name.Split(' '), word => Assert.True(width(word) <= room, $"{word} breaks: {width(word)} in {room} at {fit.FontSize}"));
        Assert.True(GreedyLines(name, width, room) <= LabelFit.RailLines, $"{name} needs more lines than it has at {fit.FontSize}");
        Assert.True(fit.FontSize >= 6, $"{name} at {fit.FontSize}"); // with every letter as wide as the widest: still no dust
    }

    // How a label wraps: a word goes on the line while it fits.
    private static int GreedyLines(string text, Func<string, double> width, double room)
    {
        int lines = 1;
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line.Length == 0 ? word : $"{line} {word}";
            (lines, line) = width(longer) <= room || line.Length == 0 ? (lines, longer) : (lines + 1, word);
        }

        return lines;
    }

    private static string[] SideMenuNames(string language) =>
    [
        Text("AppResources", "Corner_TabBooks", language), Text("Features/Playlists", "Playlists_Title", language), Text("AppResources", "Store_Title", language),
        Text("AppResources", "Settings_Title", language), Text("AppResources", "Lock_Locked", language), Text("AppResources", "Lock_Unlocked", language),
    ];

    private static string Text(string set, string key, string language)
    {
        string file = language == UiLanguage.English ? $"{set}.resx" : $"{set}.{language}.resx";
        string path = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", file);
        return XDocument.Load(path).Descendants("data").Single(d => (string?)d.Attribute("name") == key).Element("value")!.Value;
    }

    [Fact]
    public void A_guess_that_measures_too_wide_goes_down_until_it_fits()
    {
        // A font that is wider than its share at every size but the smallest ones: the first guess (from the plain width) is too wide.
        double Stubborn(string line, double size, bool followSystem) => followSystem ? 200 : 60 + 3 * size;
        var fit = Fit(Stubborn, "Playlists", 90);
        Assert.True(Stubborn("Playlists", fit.FontSize, false) <= 89);
        Assert.True(Stubborn("Playlists", fit.FontSize + 0.3, false) > 80); // and it does not stop far below
        Assert.True(Fit((_, _, _) => 500, "Playlists", 90).FontSize >= 1); // a label that never narrows ends the search
    }

    [Fact]
    public void A_name_needs_the_narrowest_column_in_which_it_wraps_to_two_lines()
    {
        Assert.Equal(4, LabelFit.RailNeed("Aaaa Bbbb", line => line.Length)); // a line each
        Assert.Equal(8, LabelFit.RailNeed("Abcdefgh Ij", line => line.Length)); // the long word is the need
        Assert.Equal(12, LabelFit.RailNeed("Listas de reproducción", line => line.Length)); // "Listas de" over the long word, never three lines
        Assert.Equal(9, LabelFit.RailNeed("Bookshelf", line => line.Length)); // one word cannot split
    }

    [Theory]
    [InlineData("Books", 44, true)] // measured plain widths at size 16; drawn at 225%: 79
    [InlineData("Store", 40, true)] // 72
    [InlineData("Settings", 59, false)] // 106: 0.75 of it is wider than the 75 beside the hint
    [InlineData("Playlists", 63, false)]
    public void At_225_percent_the_locked_rail_keeps_the_hint_only_beside_a_word_that_fits(string word, double plainAt16, bool hint)
    {
        var label = Measured(plainAt16, 2.25);
        var fit = Fit(label, word, 76, hasHint: true, hintShown: true);
        Assert.Equal(hint, fit.ShowHint);
        Assert.Equal(!hint || word == "Store", fit.FollowSystem); // without the hint the row has room for the word at full size
        Assert.Equal(fit, Fit(label, word, 76 + HintWidth + Gap, hasHint: true, hintShown: false)); // the same row seen with the hint hidden: it cannot flip back and forth
    }

    [Theory]
    [InlineData(0, 76, 74)] // the label has no width yet
    [InlineData(63, 0, 74)] // the column has no width yet
    [InlineData(63, 76, 0)] // the hint was never measured: 0 is "not known", never "fits"
    public void A_measurement_of_zero_is_not_known_yet_and_never_means_it_fits(double plainAt16, double labelRoom, double hintWidth) =>
        Assert.Equal(new LabelFit.RailFitResult(false, true, 16, true), Fit(Measured(plainAt16, 1), "Locked", labelRoom, hasHint: true, hintShown: true, hintWidth)); // the hint stays as it is

    [Theory]
    [InlineData("(label.Text, label.FontSize, label.FontAutoScalingEnabled) = (name, fit.FontSize, fit.FollowSystem);")] // the measuring leaves nothing behind
    [InlineData("return label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;")]
    public void The_side_menu_measures_its_own_attached_label_and_puts_the_words_back(string text) => Assert.Contains(text, Source());

    [Theory]
    [InlineData("root.MinimumHeightRequest = Math.Max(_sizes.TabHeight, RailLockHeight);")]
    [InlineData("row.Children[2] as Label")]
    [InlineData("DesktopTips.Set(_hits[i], show ? label.Text ?? \"\" : $\"{label.Text} ({hint.Text})\");")] // a hidden hint keeps its tooltip; a returned hint or a new label text resets it (batch 3b review #1)
    public void The_lock_row_grows_with_its_words_and_the_hint_gives_way(string text) => Assert.Contains(text, Source()); // Slice 821 F1, F2

    [Fact]
    public void A_label_that_fits_keeps_its_full_size()
    {
        Assert.Equal(12, LabelFit.SizeFor(12, natural: 60, room: 60));
        Assert.Equal(12, LabelFit.SizeFor(12, natural: 40, room: 80));
    }

    [Fact]
    public void A_wider_label_shrinks_in_proportion_with_one_unit_spare_and_rounds_down_to_a_tenth()
    {
        // 12 * (79 - 1) / 100 = 9.36 -> 9.3
        Assert.Equal(9.3, LabelFit.SizeFor(12, natural: 100, room: 79), 6);
        Assert.Equal(11.1, LabelFit.SizeFor(12, natural: 100, room: 94), 6);
    }

    [Fact]
    public void The_shrink_stops_at_the_floor_and_the_tail_truncation_takes_over()
    {
        double floor = Math.Floor(12 * LabelFit.FloorShare * 10) / 10;

        Assert.Equal(floor, LabelFit.SizeFor(12, natural: 400, room: 50), 6); // a long word in a narrow column
        Assert.Equal(floor, LabelFit.SizeFor(12, natural: 100, room: 1), 6);
        Assert.True(LabelFit.SizeFor(12, natural: 100, room: 80) >= floor);
    }

    [Theory]
    [InlineData(0, 50, 50)]
    [InlineData(12, 0, 50)]
    [InlineData(12, 50, 0)]
    [InlineData(12, double.NaN, 50)]
    public void Nothing_measured_yet_leaves_the_size_alone(double full, double natural, double room) =>
        Assert.Equal(full, LabelFit.SizeFor(full, natural, room));

    [Fact]
    public void The_stacked_labels_own_spare_is_used()
    {
        Assert.Equal(7.8, LabelFit.SizeFor(10, natural: 60, room: 50, spare: 3), 6); // 10 * 47 / 60 = 7.83
    }

    [Fact]
    public void The_bar_fits_only_while_its_handler_is_there_and_fits_again_when_it_arrives()
    {
        string source = Source();
        Assert.Contains("HandlerChanged += (_, _) => FitAllBarLabels();", source);
        int guard = source.IndexOf("if (Handler is null)", source.IndexOf("private void FitBarLabel(int i)", StringComparison.Ordinal), StringComparison.Ordinal);
        int read = source.IndexOf("label.FontSize = _sizes.TabLabel;", StringComparison.Ordinal);
        Assert.True(guard > 0 && guard < read);
    }

    [Fact]
    public void The_bar_line_and_background_run_edge_to_edge_and_only_the_items_clear_a_side_inset()
    {
        string source = Source();
        Assert.Contains(": new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container);", source);
        Assert.Contains("SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None),", source);
    }

    [Fact]
    public void The_full_width_bar_gets_its_home_bar_inset_back_after_the_shelf_edges_walk()
    {
        string source = Source();
        int apply = source.IndexOf("ShelfEdges.Apply(this, edgeToEdge: true);", StringComparison.Ordinal);
        int restore = source.IndexOf("SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container); // after Apply", StringComparison.Ordinal);
        Assert.True(apply >= 0 && restore > apply);
    }

    private static string GalleryFile(string file) => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file));

    // Slice 830 C1: the word probe was added to the page's Grid from ConfigureTitles, which runs inside an arrange pass ("Collection was modified" on the first layout). It is declared in the XAML now.
    [Fact]
    public void The_shelfs_word_probe_is_declared_in_the_xaml_and_handed_over_in_the_constructor()
    {
        Assert.Contains("x:Name=\"WordProbeLabel\"", GalleryFile("GalleryPage.xaml"));
        Assert.Contains("FitTitleLabel.WordProbe = WordProbeLabel;", GalleryFile("GalleryPage.xaml.cs"));
    }

    [Fact]
    public void Configuring_the_titles_never_changes_the_pages_children()
    {
        string source = GalleryFile("GalleryPage.xaml.cs").ReplaceLineEndings("\n");
        int start = source.IndexOf("private void ConfigureTitles()", StringComparison.Ordinal);
        string body = source[start..source.IndexOf("private void OnTitleProbeSizeChanged", start, StringComparison.Ordinal)];

        Assert.DoesNotContain("GalleryRoot.Add", body);
        Assert.DoesNotContain("new Label", body);
    }
}
