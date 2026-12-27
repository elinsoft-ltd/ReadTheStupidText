namespace DinoReader.Tests;

/// <summary>
/// Slice 704 part A5: the shelf reorder's half-second hold (Slice 665) in the code the test project does not build (the view is MAUI, the hint is a string file, the phone check is a script), read from source.
/// The class name starts with <c>Reorder</c><c>Usage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class ReorderUsageHoldWiringTests
{
    private const string View = "src/Dino/DinoReader.App/ShelfReorderView.cs";

    [Fact]
    public void An_arrow_key_ends_a_pending_space_hold_before_it_moves_the_focus()
    {
        string handle = SourceText.BodyOf(SourceText.Read(View), "HandleKey");
        int move = handle.IndexOf("MoveByKey(action)", StringComparison.Ordinal);
        int arrows = handle.LastIndexOf("if (action is DinoKeyAction.ReorderLeft", move, StringComparison.Ordinal);

        Assert.True(arrows > 0 && move > arrows);
        Assert.Contains("StopSpaceHold();", handle[arrows..move]); // inside the arrow branch, before the move
    }

    [Fact]
    public void A_completed_hold_does_not_log_the_hold_stopped_line()
    {
        string source = SourceText.Read(View);
        string press = SourceText.BodyOf(source, "PressSpace");

        Assert.Contains("ClearSpaceHold();", press);
        Assert.DoesNotContain("StopSpaceHold();\n\t\t\tDebugLog", press.Replace("\r\n", "\n")); // the Tick handler clears silently
        Assert.DoesNotContain("keyboard hold stopped", SourceText.BodyOf(source, "ClearSpaceHold"));
        Assert.Contains("keyboard hold stopped", SourceText.BodyOf(source, "StopSpaceHold"));
    }

    // The half second in the words of each language (the hint names the hold in every language file, 22 of them).
    private static readonly Dictionary<string, string> HalfSecond = new()
    {
        [""] = "half a second", ["ar"] = "لنصف ثانية", ["da"] = "et halvt sekund", ["de"] = "eine halbe Sekunde", ["es"] = "medio segundo", ["fa"] = "نیم‌ثانیه",
        ["fi"] = "puoli sekuntia", ["fr"] = "une demi-seconde", ["hi"] = "आधे सेकंड", ["it"] = "mezzo secondo", ["ja"] = "0.5秒", ["ko"] = "0.5초",
        ["nb"] = "et halvt sekund", ["nl"] = "een halve seconde", ["pl"] = "pół sekundy", ["pt"] = "meio segundo", ["ro"] = "o jumătate de secundă", ["ru"] = "полсекунды",
        ["sv"] = "en halv sekund", ["tr"] = "yarım saniye", ["uk"] = "пів секунди", ["zh"] = "半秒",
    };

    [Fact]
    public void The_reorder_hint_names_the_hold_in_every_language_file()
    {
        string[] files = SourceText.Files("src/Dino/DinoReader.App/Resources/Strings", "AppResources*.resx");

        Assert.Equal(HalfSecond.Count, files.Length);
        foreach (string file in files)
        {
            string code = Path.GetFileNameWithoutExtension(file).Replace("AppResources", string.Empty).TrimStart('.');
            string value = File.ReadAllText(file).Split("name=\"Gallery_ReorderHint\"")[1].Split("<value>")[1].Split("</value>")[0];

            Assert.True(HalfSecond.ContainsKey(code), $"no expected wording for language '{code}'");
            Assert.Contains(HalfSecond[code], value);
        }
    }

    [Fact]
    public void No_comment_or_header_still_says_a_touch_drags_with_no_hold()
    {
        foreach (string path in new[] { View, "src/Dino/DinoReader.Core/ReorderPan.cs", "tools/phone/checks/reorder-drag.ps1" })
        {
            string text = SourceText.Read(path);
            Assert.DoesNotContain("with no hold", text);
            Assert.DoesNotContain("drags at once, no hold", text);
            Assert.DoesNotContain("# no hold:", text);
        }
    }

    [Fact]
    public void The_quick_swipe_target_is_clamped_and_goes_the_way_there_is_room()
    {
        string script = SourceText.Read("tools/phone/checks/reorder-drag.ps1");
        string target = script.Split("function Get-SwipeTarget")[1].Split("# Slice 665")[0];

        Assert.Contains("$Start - $Delta", target);
        Assert.Contains("[math]::Max($Min, [math]::Min($Max, $target))", target);
        Assert.Contains("Get-SwipeTarget $from.X", script);
        Assert.Contains("Get-SwipeTarget $from.Y", script);
        Assert.DoesNotContain("$from.X + [int]", script);
        Assert.DoesNotContain("$from.Y + [int]", script);
    }
}
