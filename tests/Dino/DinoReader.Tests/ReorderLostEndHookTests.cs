using System.Text.RegularExpressions;
using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>Slice 788: the Windows test package's <c>reorder-lost-end</c> hook: its request's words, that it ignores a drag's ends only while it is on, and that a store build can never hold it.</summary>
public sealed class ReorderLostEndHookTests : IDisposable
{
    private const string App = "src/Dino/DinoReader.App/";
    private const string Constant = "DINO_TEST_BOOKS";
    private readonly List<string> _trace = [];

    public ReorderLostEndHookTests() => ReorderLostEndHook.Trace = _trace.Add;

    public void Dispose()
    {
        ReorderLostEndHook.Apply(ReorderLostEndPlan.Off);
        ReorderLostEndHook.Trace = null;
    }

    [Theory]
    [InlineData("on", true)]
    [InlineData(" ON\r\n", true)]
    [InlineData("off", false)]
    [InlineData("Off\n", false)]
    [InlineData("", null)]
    [InlineData("on off", null)]
    [InlineData("yes", null)]
    public void The_request_is_on_or_off_and_nothing_else(string text, bool? expected)
    {
        Assert.Equal(expected, ReorderLostEndPlan.Parse(text));
    }

    [Fact]
    public void Off_ignores_no_end_and_writes_nothing()
    {
        ReorderLostEndHook.NoteStart(2);

        Assert.False(ReorderLostEndHook.DropsEnd(ReorderLostEndPlan.DropEvent));
        Assert.False(ReorderLostEndHook.DropsEnd(ReorderLostEndPlan.DropCompletedEvent));
        Assert.Empty(_trace);
    }

    [Fact]
    public void On_ignores_both_ends_and_writes_the_lines_the_check_reads_until_it_is_off()
    {
        Assert.Equal("ok on", ReorderLostEndHook.Apply("on"));
        ReorderLostEndHook.NoteStart(2);
        Assert.True(ReorderLostEndHook.DropsEnd(ReorderLostEndPlan.DropEvent));
        Assert.True(ReorderLostEndHook.DropsEnd(ReorderLostEndPlan.DropCompletedEvent));
        Assert.Equal(
            ["HOOK reorder-lost-end drag start 2", "HOOK reorder-lost-end dropped drop", "HOOK reorder-lost-end dropped drop-completed"],
            _trace);

        Assert.Equal("ok off", ReorderLostEndHook.Apply("off"));
        Assert.False(ReorderLostEndHook.DropsEnd(ReorderLostEndPlan.DropEvent));
    }

    [Fact]
    public void An_unknown_request_changes_nothing()
    {
        ReorderLostEndHook.Apply("on");

        Assert.StartsWith("failed ", ReorderLostEndHook.Apply("maybe"), StringComparison.Ordinal);
        Assert.True(ReorderLostEndHook.DropsEnd(ReorderLostEndPlan.DropEvent));
    }

    [Fact]
    public void The_hook_and_its_request_file_are_compiled_only_into_test_packages()
    {
        foreach (string file in (string[])["Testing/ReorderLostEndHook.cs", "Platforms/Windows/FullShelfRequest.cs"])
        {
            string source = SourceText.Read(App + file).Trim();
            Assert.StartsWith($"#if {Constant}", source, StringComparison.Ordinal);
            Assert.EndsWith("#endif", source, StringComparison.Ordinal);
        }

        string project = SourceText.Read(App + "DinoReader.App.csproj");
        Match defined = Assert.Single(Regex.Matches(project, @"<PropertyGroup Condition=""(?<when>[^""]*)"">\s*<DefineConstants>[^<]*" + Constant));
        Assert.Equal("'$(Configuration)' == 'Debug' Or '$(DinoTestBooks)' == 'true'", defined.Groups["when"].Value);
    }

    [Fact]
    public void Every_use_in_the_reorder_view_sits_inside_the_constant()
    {
        string view = SourceText.Read(App + "ShelfReorderView.cs");
        string withoutTestCode = Regex.Replace(view, @"^#if " + Constant + @"\r?\n.*?^#endif", string.Empty, RegexOptions.Multiline | RegexOptions.Singleline);

        Assert.Equal(3, Regex.Count(view, @"ReorderLostEndHook\."));
        Assert.DoesNotContain("ReorderLostEnd", withoutTestCode, StringComparison.Ordinal);
        Assert.Contains("DropsEnd(Testing.ReorderLostEndPlan.DropCompletedEvent)", SourceText.BodyOf(view, "AttachGestures"), StringComparison.Ordinal);
        Assert.Contains("ReorderLostEndHook.NoteStart(", SourceText.BodyOf(view, "StartDrag"), StringComparison.Ordinal);
    }
}
