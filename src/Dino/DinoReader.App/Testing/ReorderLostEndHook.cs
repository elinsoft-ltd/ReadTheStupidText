#if DINO_TEST_BOOKS
namespace DinoReader.Testing;

/// <summary>
/// Slice 788: the Windows test package's way to a system drag whose end never arrives. While it is on, the shelf's reorder view ignores both end events of a drag (<c>Drop</c> and <c>DropCompleted</c>), as when Windows
/// sends neither, and each drag start and each ignored end writes a line, so the desktop check can prove that the drag started and its end was lost. Driven by <c>reorder-lost-end.request</c> (see
/// <c>Platforms/Windows/FullShelfRequest.cs</c>, which also sets <see cref="Trace"/>); off at every app start. Compiled out of store builds.
/// </summary>
internal static class ReorderLostEndHook
{
    internal const string Name = "reorder-lost-end";

    private static volatile bool _on;

    /// <summary>Where the lines go (window-trace.log on Windows); null writes nothing.</summary>
    internal static Action<string>? Trace { get; set; }

    /// <summary>Turns the hook on or off from the request's text; returns <c>ok on</c>, <c>ok off</c> or <c>failed ...</c>.</summary>
    internal static string Apply(string text)
    {
        if (ReorderLostEndPlan.Parse(text) is not { } on)
        {
            return $"failed unknown request {text.Trim()}";
        }

        _on = on;
        return $"ok {(on ? ReorderLostEndPlan.On : ReorderLostEndPlan.Off)}";
    }

    /// <summary>A system drag started on this spot (1-based).</summary>
    internal static void NoteStart(int spot)
    {
        if (_on)
        {
            Trace?.Invoke(ReorderLostEndPlan.StartLine(Name, spot));
        }
    }

    /// <summary>True when the reorder view must ignore this end event of the drag.</summary>
    internal static bool DropsEnd(string endEvent)
    {
        if (!_on)
        {
            return false;
        }

        Trace?.Invoke(ReorderLostEndPlan.DroppedLine(Name, endEvent));
        return true;
    }
}
#endif
