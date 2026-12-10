using System.Text.RegularExpressions;

namespace ReadTheStupidText.Tests;

/// <summary>One hand-started piece of background work: where it is and what it is.</summary>
internal sealed record AsyncFinding(int Line, string Kind);

/// <summary>
/// Slice 554: finds the background work that is started by hand in a C# source text: <c>async void</c> and a discarded task
/// (<c>_ = ...Async(...)</c>, <c>_ = Task.Run(...)</c>). An <c>async void</c> that only awaits <c>BackgroundWork.Run</c>, or that carries
/// <c>// event-handler: &lt;reason&gt;</c> on its line or the line above, is not counted. Reuses the lexer of <see cref="FallbackGuardScanner"/> so
/// words in comments and strings are never read as code.
/// </summary>
internal static class AsyncGuardScanner
{
    internal const string AsyncVoidKind = "async void";
    internal const string DiscardedTaskKind = "discarded task";

    private static readonly Regex AsyncVoid = new(@"\basync\s+void\b", RegexOptions.Compiled);

    // `_ = ` (not `==`, not part of a longer name) whose right side, up to the `;`, calls an *Async method or starts a Task.
    // `_ = BackgroundWork.Run(...)` is the tracked runner itself (the discard only silences CS4014 in an async method).
    private static readonly Regex DiscardedTask = new(
        @"(?<![\w.])_\s*=(?![=>])(?!\s*BackgroundWork\.)[^;{}]*?(?:\w+Async\s*\(|\bTask\s*\.\s*(?:Run|Delay|Factory)\b)", RegexOptions.Compiled);

    private static readonly Regex Marker = new(@"//\s*event-handler:[ \t]*\S", RegexOptions.Compiled);

    private const string RunCall = "await BackgroundWork.Run(";

    public static IReadOnlyList<AsyncFinding> Scan(string source)
    {
        var masked = FallbackGuardScanner.Mask(source);
        var lines = source.Split('\n');
        var findings = new List<AsyncFinding>();
        foreach (Match match in AsyncVoid.Matches(masked))
        {
            var line = LineOf(source, match.Index);
            if (!HasMarker(lines, line) && !OnlyAwaitsRun(masked, match.Index + match.Length))
            {
                findings.Add(new AsyncFinding(line, AsyncVoidKind));
            }
        }

        foreach (Match match in DiscardedTask.Matches(masked))
        {
            findings.Add(new AsyncFinding(LineOf(source, match.Index), DiscardedTaskKind));
        }

        return findings.OrderBy(f => f.Line).ToList();
    }

    public static int Count(string source) => Scan(source).Count;

    private static bool HasMarker(string[] lines, int line)
    {
        return Marker.IsMatch(lines[line - 1]) || (line >= 2 && Marker.IsMatch(lines[line - 2]));
    }

    // The body after the signature is one or more `await BackgroundWork.Run(...);` statements and nothing else.
    private static bool OnlyAwaitsRun(string masked, int from)
    {
        var open = masked.IndexOf('{', from);
        var arrow = masked.IndexOf("=>", from, StringComparison.Ordinal);
        var semicolon = masked.IndexOf(';', from);
        if (open < 0 || (arrow >= 0 && arrow < open) || (semicolon >= 0 && semicolon < open))
        {
            return false;
        }

        var i = open + 1;
        var statements = 0;
        while (true)
        {
            i = SkipSpace(masked, i);
            if (i < masked.Length && masked[i] == '}')
            {
                return statements > 0;
            }

            if (string.CompareOrdinal(masked, i, RunCall, 0, RunCall.Length) != 0)
            {
                return false;
            }

            var close = MatchingParen(masked, i + RunCall.Length - 1);
            if (close < 0)
            {
                return false;
            }

            i = SkipSpace(masked, close + 1);
            if (i >= masked.Length || masked[i] != ';')
            {
                return false;
            }

            i++;
            statements++;
        }
    }

    private static int MatchingParen(string text, int open)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '(')
            {
                depth++;
            }
            else if (text[i] == ')' && --depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    private static int SkipSpace(string text, int i)
    {
        while (i < text.Length && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        return i;
    }

    private static int LineOf(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index && i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }
}
