using System.Globalization;
using System.Text;

namespace DinoReader.Core;

/// <summary>
/// Slice 646 item 2: how a credit line "label：name" wraps. A Japanese or Chinese name has no spaces, so a label may break it between any two characters; a word joiner between the name's characters
/// keeps one name on one line. The joiner goes between text elements (a base and its combining mark, a variation selector or a joined emoji stay one element), never next to a space, and never after
/// a list comma (、 ， ,), the only place a break is wanted, so a line with several writers still wraps between them; a name is never split inside, so と and 和 get no special rule. Lines with no full-width colon are unchanged.
/// </summary>
public static class CreditLineWrap
{
    public const char WordJoiner = '\u2060';
    public const char FullWidthColon = '\uFF1A';

    private static readonly HashSet<string> BreakAfter = ["、", "，", ","]; // only after a list comma: と and 和 are ordinary characters inside names (ひとし, 大和)

    /// <summary>The line with a word joiner between the characters of each name; the label before the colon and the line itself are otherwise untouched. Safe to apply twice.</summary>
    public static string KeepNameTogether(string line)
    {
        int colon = line.IndexOf(FullWidthColon);
        if (colon < 0 || colon == line.Length - 1)
        {
            return line;
        }

        var joined = new StringBuilder(line.Length * 2);
        string? previous = null;
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(line[(colon + 1)..]);
        while (elements.MoveNext())
        {
            string element = (string)elements.Current;
            if (previous is not null && JoinerBetween(previous, element))
            {
                joined.Append(WordJoiner);
            }

            joined.Append(element);
            previous = element;
        }

        return line[..(colon + 1)] + joined;
    }

    private static bool JoinerBetween(string before, string after) =>
        !IsBlank(before) && !IsBlank(after) && before[0] != WordJoiner && after[0] != WordJoiner && !BreakAfter.Contains(before);

    private static bool IsBlank(string element) => element.All(char.IsWhiteSpace);

    /// <summary>The runs of a shown line that cannot break inside: glued by a word joiner, otherwise one text element each (a space ends a run).</summary>
    public static IReadOnlyList<string> Units(string shown)
    {
        var units = new List<string>();
        var current = new StringBuilder();
        bool glued = false;
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(shown);
        while (elements.MoveNext())
        {
            string element = (string)elements.Current;
            if (element[0] == WordJoiner)
            {
                glued = true;
                continue;
            }

            if (current.Length > 0 && (!glued || IsBlank(element)))
            {
                units.Add(current.ToString());
                current.Clear();
            }

            if (!IsBlank(element))
            {
                current.Append(element);
            }

            glued = false;
        }

        if (current.Length > 0)
        {
            units.Add(current.ToString());
        }

        return units;
    }

    /// <summary>How many lines the shown text takes in a room of the given width: its runs packed greedily, a run wider than the room breaking anyway (emergency break).</summary>
    public static int WrappedLineCount(string shown, double availableWidth, Func<string, double> widthOf)
    {
        int lines = 1;
        double used = 0;
        foreach (string unit in Units(shown))
        {
            double width = widthOf(unit);
            if (width > availableWidth)
            {
                int extra = (int)Math.Ceiling(width / availableWidth) - 1;
                lines += extra + (used > 0 ? 1 : 0);
                used = width - extra * availableWidth;
            }
            else if (used + width > availableWidth)
            {
                lines++;
                used = width;
            }
            else
            {
                used += width;
            }
        }

        return lines;
    }
}
