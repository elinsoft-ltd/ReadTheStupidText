using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 D item 3: the face a bold Store label takes. Android drew the variable Fredoka's Bold attribute as the regular weight, so Latin words take the static SemiBold face with no Bold attribute;
// words with letters Fredoka lacks keep Fredoka plus Bold (the system font that fills in is drawn bold); Vazirmatn keeps its own Bold.
public class UiBoldRulesTests
{
    [Theory]
    [InlineData("Free books")]
    [InlineData("Livres gratuits")]
    [InlineData("Käufe wiederherstellen")] // Latin-1 letters are in the bundled Fredoka
    [InlineData("Kids' favourite · £0.99")]
    [InlineData("")]
    [InlineData(null)]
    public void Latin_text_takes_the_semibold_face(string? text) =>
        Assert.Equal(BoldFace.SemiBold, UiBoldRules.FaceOf(false, text));

    [Theory]
    [InlineData("Книги")] // Cyrillic
    [InlineData("无料の本")] // Chinese and Japanese
    [InlineData("おはなし")]
    [InlineData("Ağaç")] // Latin Extended-A is not in the bundled Fredoka
    [InlineData("Σχολείο")]
    [InlineData("Купити 0.99 £")]
    public void Text_with_letters_fredoka_lacks_keeps_fredoka_bold_for_the_system_fallback(string text) =>
        Assert.Equal(BoldFace.SystemFallback, UiBoldRules.FaceOf(false, text));

    [Theory]
    [InlineData("کتاب‌ها")]
    [InlineData("الكتب")]
    public void Right_to_left_text_keeps_vazirmatn_bold(string text) =>
        Assert.Equal(BoldFace.KeepBold, UiBoldRules.FaceOf(false, text));

    [Fact]
    public void A_label_already_in_vazirmatn_keeps_it_whatever_the_words()
    {
        Assert.Equal(BoldFace.KeepBold, UiBoldRules.FaceOf(true, "Free books"));
        Assert.Equal(BoldFace.KeepBold, UiBoldRules.FaceOf(true, "Книги"));
    }
}
