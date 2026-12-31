using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// Numbers in the digits a language writes (Slice 237 for the back cover's year; Slice 774 part B for the grown-ups' gate). Numbers are kept and compared in 0-9; only what is shown is written in the language's own ten digits
/// (the text <c>BackCover_Digits</c>).
/// </summary>
public static class NativeDigits
{
    private const string Latin = "0123456789";

    /// <summary><paramref name="text"/> with each digit 0-9 written as the character at that place in <paramref name="digits"/>; unchanged when <paramref name="digits"/> does not hold exactly ten.</summary>
    public static string Shown(string text, string digits) =>
        digits.Length == Latin.Length ? new string([.. text.Select(c => Latin.IndexOf(c) is >= 0 and var at ? digits[at] : c)]) : text;

    /// <summary>The value 0 to 9 of a typed digit of any script (7, ٧, ۷), or null when the character is not one.</summary>
    public static int? ValueOf(char typed) => char.IsDigit(typed) ? CharUnicodeInfo.GetDecimalDigitValue(typed) : null;
}
