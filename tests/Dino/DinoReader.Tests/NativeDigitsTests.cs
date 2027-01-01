using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 774 part B: a number is kept in 0-9 and shown in the language's own digits, on the gate's pad and field and on the back cover.</summary>
public class NativeDigitsTests
{
    private const string Farsi = "۰۱۲۳۴۵۶۷۸۹";
    private const string Arabic = "٠١٢٣٤٥٦٧٨٩";

    [Theory]
    [InlineData("0123456789", "171", "171")]
    [InlineData(Farsi, "171", "۱۷۱")]
    [InlineData(Arabic, "84", "٨٤")]
    [InlineData(Farsi, "", "")]
    [InlineData("012", "84", "84")] // a broken strings file: 0-9 stay
    public void A_number_is_shown_in_the_languages_digits(string digits, string text, string shown) => Assert.Equal(shown, NativeDigits.Shown(text, digits));

    [Fact]
    public void Every_digit_of_every_script_reads_back_as_its_value()
    {
        foreach (string digits in new[] { "0123456789", Farsi, Arabic })
        {
            for (int value = 0; value < digits.Length; value++)
            {
                Assert.Equal(value, NativeDigits.ValueOf(digits[value]));
            }
        }
    }

    [Theory]
    [InlineData('a')]
    [InlineData(' ')]
    [InlineData('\0')]
    [InlineData('²')]
    [InlineData('⌫')]
    public void Anything_else_is_no_digit(char typed) => Assert.Null(NativeDigits.ValueOf(typed));
}
