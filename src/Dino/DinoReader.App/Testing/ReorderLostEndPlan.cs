#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>Slice 788: the words of the Windows test package's <c>reorder-lost-end.request</c> (<c>on</c> or <c>off</c>) and of the trace lines its hook writes. Plain .NET, linked into the tests.</summary>
internal static class ReorderLostEndPlan
{
    internal const string On = "on";
    internal const string Off = "off";

    /// <summary>The name in the trace of the drop on the grid (MAUI's <c>Drop</c>).</summary>
    internal const string DropEvent = "drop";

    /// <summary>The name in the trace of the end of the system drag (MAUI's <c>DropCompleted</c>).</summary>
    internal const string DropCompletedEvent = "drop-completed";

    /// <summary>True for <c>on</c>, false for <c>off</c> (any case, spaces and line ends around it ignored), null for anything else.</summary>
    internal static bool? Parse(string text) => text.Trim().ToLowerInvariant() switch
    {
        On => true,
        Off => false,
        _ => null,
    };

    internal static string StartLine(string hook, int spot) => $"HOOK {hook} drag start {spot}";

    internal static string DroppedLine(string hook, string endEvent) => $"HOOK {hook} dropped {endEvent}";
}
#endif
