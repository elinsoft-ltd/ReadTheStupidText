using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 720 D3: a pack fetched for a book whose text is behind is kept only when it was made for the text the phone holds.
public sealed class PackFitTests
{
    private const string PageOne = "Anna woke early. She found a boat.";
    private const string PageTwo = "They sailed all day.";

    private static readonly Dictionary<string, string> Swedish = new()
    {
        ["Boat"] = "Båten", ["Anna woke early."] = "Anna vaknade tidigt.", ["She found a boat."] = "Hon hittade en båt.", ["They sailed all day."] = "De seglade hela dagen.",
    };

    private static Story Book(IReadOnlyDictionary<string, string>? swedish = null) =>
        StarterBuilder.Build("0123456789abcdef0123456789abcdef", "Boat", PageOne + "\n---\n" + PageTwo, 1) with
        {
            Translations = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["sv"] = swedish ?? Swedish },
        };

    private static PremadeAudio Pack(IEnumerable<string> texts, params int[] holes) => PremadeAudio.Parse(JsonSerializer.Serialize(new
    {
        version = PremadeAudio.ManifestVersion,
        book = "b",
        language = "sv",
        entries = texts.Select((text, index) => new { index, hash = PremadeAudio.HashOf(text), clip = $"{index}.m4a" }).Where(entry => !holes.Contains(entry.index)),
    }));

    private static async Task<IReadOnlyList<string>> PhoneAsync(string language, Story? book = null) =>
        (await PackFit.PhoneTextsAsync(book ?? Book(), language, CancellationToken.None))!;

    [Theory]
    [InlineData("sv", "Hon hittade en båt.")]
    [InlineData("en-GB", "She found a boat.")]
    public async Task A_pack_made_for_the_phones_own_words_fits(string language, string line)
    {
        IReadOnlyList<string> phone = await PhoneAsync(language);

        Assert.Contains(line, phone);
        Assert.True(PackFit.Fits(Pack(phone), phone));
    }

    [Fact]
    public async Task A_pack_with_one_line_changed_added_or_removed_does_not_fit()
    {
        IReadOnlyList<string> phone = await PhoneAsync("sv");

        Assert.False(PackFit.Fits(Pack(phone.Select((text, i) => i == 1 ? text + " Ny." : text)), phone));
        Assert.False(PackFit.Fits(Pack(phone.Prepend("En ny rad.")), phone));
        Assert.False(PackFit.Fits(Pack(phone.Append("En ny rad.")), phone));
        Assert.False(PackFit.Fits(Pack(phone.Skip(1)), phone));
        Assert.False(PackFit.Fits(Pack(phone.SkipLast(1)), phone));
    }

    [Fact]
    public async Task A_piece_the_pack_never_had_a_clip_for_is_no_mismatch()
    {
        IReadOnlyList<string> phone = await PhoneAsync("sv");

        Assert.True(PackFit.Fits(Pack(phone, holes: 1), phone));
    }

    [Fact]
    public async Task A_language_the_phone_has_no_whole_table_for_fits_no_pack()
    {
        Story holed = Book(Swedish.Where(pair => pair.Key != "They sailed all day.").ToDictionary());

        Assert.Null(await PackFit.PhoneTextsAsync(Book(), "fr", CancellationToken.None));
        Assert.Null(await PackFit.PhoneTextsAsync(holed, "sv", CancellationToken.None));
        Assert.False(PackFit.Fits(Pack(Swedish.Values), null));
    }

    // The texts the pack maker is given (the sentence dump) are the texts the phone checks against, also where a language is read in another order (fa) or the book is read as written (en).
    [Theory]
    [InlineData("three-little-pigs", "en")]
    [InlineData("three-little-pigs", "fa")]
    [InlineData("three-little-pigs", "sv")]
    [InlineData("gingerbread-man", "en")]
    [InlineData("gingerbread-man", "fa")]
    [InlineData("gingerbread-man", "ja")]
    [InlineData("gingerbread-man", "de")]
    public async Task A_pack_made_from_the_sentence_dump_fits_the_same_book_on_the_phone(string stem, string language)
    {
        Story book = StoreBuilder.Build(Books.SpecOf(stem));
        var dump = SentenceDump.Build(stem, book, language).Sentences.Select(sentence => sentence.Text).ToList();

        IReadOnlyList<string> phone = await PhoneAsync(language, book);

        Assert.Equal(dump, phone);
        Assert.True(PackFit.Fits(Pack(dump), phone));
    }
}

// Slice 720 D3: a pack that did not fit is not fetched again until the pack version or the phone's text changes.
public sealed class PackRejectionsTests
{
    [Fact]
    public void Exactly_the_pack_version_and_the_text_that_did_not_fit_are_held()
    {
        PackRejections noted = PackRejections.None.With("ABC", "sv-SE", 3, "5/6/2");

        Assert.True(noted.Holds("abc", "sv", 3, "5/6/2"));
        Assert.False(noted.Holds("abc", "sv", 4, "5/6/2"));
        Assert.False(noted.Holds("abc", "sv", 3, "6/6/2"));
        Assert.False(noted.Holds("abc", "fa", 3, "5/6/2"));
        Assert.False(noted.Holds("other", "sv", 3, "5/6/2"));
        Assert.False(PackRejections.None.Holds("abc", "sv", 3, "5/6/2"));
    }

    [Fact]
    public void What_was_saved_is_read_back_and_a_later_note_replaces_the_earlier_one()
    {
        PackRejections noted = PackRejections.None.With("a", "sv", 3, "5/6/2").With("b", "fa", 1, "1/1/2").With("a", "sv", 4, "5/6/2");

        PackRejections read = PackRejections.Parse(noted.Serialize());

        Assert.True(read.Holds("a", "sv", 4, "5/6/2"));
        Assert.False(read.Holds("a", "sv", 3, "5/6/2"));
        Assert.True(read.Holds("b", "fa", 1, "1/1/2"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("junk\n\n|")]
    public void An_unreadable_note_holds_nothing(string? saved) =>
        Assert.False(PackRejections.Parse(saved).Holds("a", "sv", 3, "5/6/2"));
}
