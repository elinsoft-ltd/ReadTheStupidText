using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 719: small review findings in the reading rules, one test per finding.</summary>
public class SmallFindings719RulesTests
{
    [Fact]
    public void The_app_and_the_worker_take_the_same_number_of_languages()
    {
        string source = File.ReadAllText(Path.Combine(Books.RepoRoot(), "worker", "stories.ts"));
        int worker = int.Parse(Regex.Match(source, @"^export const MAX_LANGUAGES_PER_MAP = (\d+);", RegexOptions.Multiline).Groups[1].Value);

        Assert.Equal(worker, StoreCatalog.MaxTitleLanguages);
        Assert.Equal(worker, StoreCatalog.MaxAudioLanguages);
    }

    [Theory]
    [InlineData("야옹야옹!", AnimalKind.Cat, true)]
    [InlineData("음매음매!", AnimalKind.Cow, true)]
    [InlineData("음매!", AnimalKind.Sheep, false)] // a cow's sound
    public void A_Korean_animal_sound_said_twice_in_one_word_counts(string line, AnimalKind kind, bool says) =>
        Assert.Equal(says, AnimalSounds.SaysIt(line, kind, "ko"));

    [Theory]
    [InlineData("토끼들, 지훈이와 서윤이가 웃었어요.")]
    [InlineData("토끼들, 지훈이랑 서윤이가 웃었어요.")]
    public void Two_Korean_names_joined_by_a_particle_share_the_animal(string text)
    {
        Character[] cast = [new("a", "지훈", Gender.Male, 10), new("b", "서윤", Gender.Female, 10)];

        IReadOnlyDictionary<string, AnimalKind> guess = AnimalGuess.Guess(cast, text, "ko");

        Assert.Equal(AnimalKind.Rabbit, guess["a"]);
        Assert.Equal(AnimalKind.Rabbit, guess["b"]);
    }

    [Fact]
    public void A_page_break_is_found_like_a_look_through_every_page_start()
    {
        IReadOnlyList<int>?[] books = [null, [], [0], [0, 10, 20, 30, 40], [0, 10, 10, 35], [0, 5, 6, 7]];
        foreach (IReadOnlyList<int>? starts in books)
        {
            for (int end = 0; end < 45; end++)
            {
                for (int start = end; start < 45; start++)
                {
                    SplitSegment[] pieces = [Piece(0, end), Piece(start, 50)];
                    bool expected = starts is not null && starts.Any(p => p > end && p <= start);
                    Assert.Equal(expected, SpeakerFirst.PageBreakBetween(pieces, 0, 1, starts));
                }
            }
        }
    }

    private static SplitSegment Piece(int start, int end) => new(new Segment(SegmentKind.Narration, string.Empty, start, end), 0);
}
