namespace DinoReader.Tests;

/// <summary>
/// Slice 704 part A1: the wiring of the grown-up lock's touch watchers (Slice 691). The pages and platform heads are MAUI, UIKit and WinUI code this test project does not build, so their source is read;
/// the lock's own rules are in <see cref="LockClockAreaTests"/>. The class name starts with <c>UiUsage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class UiUsageLockWiringTests
{
    [Fact]
    public void The_grown_up_modes_flag_for_a_preview_is_reset_on_enter_and_leave()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GrownUpMode.cs");

        Assert.Contains("_previewOnTop = false", SourceText.BodyOf(source, "Enter"));
        Assert.Contains("_previewOnTop = false", SourceText.BodyOf(source, "Leave"));
    }

    [Fact]
    public void Typing_counts_only_in_a_focused_field_and_the_log_is_debug_only()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GrownUpTouch.cs");

        Assert.Contains("IsFocused: true", SourceText.BodyOf(source, "TypedIn"));
        Assert.Contains("TypedIn(", SourceText.BodyOf(source, "RegisterTyping"));
        Assert.Contains("[System.Diagnostics.Conditional(\"DEBUG\")]\n\tprivate static void Log", source.Replace("\r\n", "\n"));
    }

    [Fact]
    public void The_ios_watcher_fails_only_when_no_finger_remains_and_attaches_once_per_window()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs");

        string finish = SourceText.BodyOf(source, "FinishWhenNoFingerRemains");
        Assert.Contains("AllTouches", finish);
        Assert.Contains("UIGestureRecognizerState.Failed", finish);
        Assert.DoesNotContain("Failed", SourceText.BodyOf(source, "TouchesEnded"));
        string watch = SourceText.BodyOf(source, "WatchTouches");
        Assert.Contains("_watchedWindow", watch);
        Assert.Contains("no window", watch);
        Assert.Contains("WatchTouches(", SourceText.BodyOf(source, "ObserveSceneStates"));
    }

    [Fact]
    public void A_lost_pointer_capture_is_an_up_only_when_the_pointer_left_the_screen()
    {
        string hook = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs"), "HookPointer");
        int lost = hook.IndexOf("PointerCaptureLostEvent", StringComparison.Ordinal);

        Assert.True(lost > 0);
        Assert.Contains("IsInContact", hook[lost..]);
        Assert.DoesNotContain("PointerCaptureLostEvent, up", hook);
    }
}
