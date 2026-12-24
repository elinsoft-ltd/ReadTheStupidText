using System.Text.Encodings.Web;
using System.Text.Json;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.BookBuilder;

/// <summary>One piece the app reads aloud: its position, the highlighted sentence it sits in, the text as spoken, who says it (Slice 246 A2). <c>Sound</c> is never set by the dump now (Slice 255).</summary>
internal sealed record SpokenSentence(int Index, int Sentence, string Text, string Source, string? Speaker, bool Narrator, bool Sound = false);

/// <summary>One of the lines the narrator says around the book (Slice 485): <c>Kind</c> is the manifest's <c>spoken</c> key (title, ending, nowStory), <c>Text</c> the sentence as the app hashes it.</summary>
internal sealed record SpokenBookLine(string Kind, string Text, bool Narrator = true);

/// <summary>The sentences of one book in one reading language, and the three spoken lines (title, ending, now-story) the narrator says around it.</summary>
internal sealed record SentenceListing(string Book, string Language, IReadOnlyList<SpokenSentence> Sentences, IReadOnlyList<SpokenBookLine>? Spoken = null);

/// <summary>
/// <c>dump-sentences &lt;stem&gt; --lang &lt;code&gt; [--out &lt;file&gt;]</c> (Slice 246 A2): prints every piece the app reads aloud for a store book in a language, from the same code the app
/// reads with (<see cref="StoryPieces.Of"/>, <see cref="StorySentences"/>, <see cref="BundledTranslations.Lookup"/>), so clip N of the pre-made audio is piece N of the read and
/// the clip's <c>Sentence</c> is the highlight. The text is the displayed translation (plain: the <c>speak:&lt;lang&gt;</c> table is for the on-device voice only); a piece with no
/// letter or digit says nothing and is left out; a piece the language has no translation for is spoken as the source text, as the app does with no engine. The animal sounds the app adds after some lines of animal characters
/// are not listed: the app plays a bundled real recording for them (Slice 255), so no clip is rendered for them.
/// </summary>
internal static class SentenceDump
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static int Run(string? stem, string? language, string? outPath)
    {
        if (stem is null || language is null)
        {
            Console.Error.WriteLine("dump-sentences needs a book and --lang <code>, e.g. dump-sentences three-little-pigs --lang fa");
            return 1;
        }

        string json = JsonSerializer.Serialize(Build(stem, StoryOf(stem), language), Options);
        if (outPath is null)
        {
            Console.Out.WriteLine(json);
            return 0;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, json);
        Console.WriteLine($"wrote {outPath}");
        return 0;
    }

    /// <summary>Where a book's story comes from: its story.md, or the one picture book supported (Good Enough, pages from lines.json).</summary>
    internal enum DumpSource { StoryMd, GoodEnoughPictureBook }

    // The decision alone, so it is testable without a book folder: a story.md book is a text book; with no story.md only Good Enough is supported, anything else cannot be dumped.
    internal static DumpSource SourceOf(string stem, bool hasStoryMd)
    {
        if (hasStoryMd)
        {
            return DumpSource.StoryMd;
        }

        if (stem != StarterBuilder.GoodEnoughStem)
        {
            throw new InvalidOperationException($"dump-sentences: book '{stem}' has no story.md and is not the known picture book '{StarterBuilder.GoodEnoughStem}'; it cannot be dumped.");
        }

        return DumpSource.GoodEnoughPictureBook;
    }

    // A text book is built as the store builds it; Good Enough (no story.md, pages from lines.json, Slice 256) as the starter builder packs it, with its line boxes,
    // so the break map and the sentence index match what the app reads. Only Good Enough is supported as a picture book.
    internal static Story StoryOf(string stem)
    {
        if (SourceOf(stem, Books.Folder(stem).Text is not null) == DumpSource.StoryMd)
        {
            return StoreBuilder.Build(Books.SpecOf(stem));
        }

        Story? built = null;
        StarterBuilder.InScratchAsync(async library => built = StarterBuilder.WithTranslations(await StarterBuilder.BuildGoodEnoughAsync(library), stem)).GetAwaiter().GetResult();
        return built!;
    }

    public static SentenceListing Build(string book, Story story, string language)
    {
        LanguageRules rules = LanguageRules.For(UiLanguage.Resolve(story.Language));
        LineBreakMap breaks = story.BreakMap();
        IReadOnlyList<SentenceSpan> spans = StorySentences.Build(story.Text, rules, breaks);
        AttributionResult resolved = StoryCast.Resolve(new SpeakerAttributor(rules).Attribute(story.Text, new StorySegmenter(rules).Split(story.Text, breaks)), story.Cast);
        IReadOnlyList<SplitSegment> source = StoryPieces.Split(story, resolved, spans, 0);
        string key = BundledTranslations.Key(language);
        (IReadOnlyList<SplitSegment> spoken, IReadOnlyList<SplitSegment> sources, IReadOnlyList<int> highlights) = SpeakerFirstOrder(story, source, spans, key);
        var sentences = new List<SpokenSentence>(); // no animal sounds: the app plays a bundled recording for them (Slice 255), so there is nothing to render
        for (int i = 0; i < spoken.Count; i++)
        {
            if (PremadeAudio.IsSpoken(spoken[i].Segment.Text))
            {
                sentences.Add(Spoken(story, spoken[i], sources[i].Segment.Text, highlights[i], sentences.Count));
            }
        }

        return new SentenceListing(book, key, sentences, SpokenLines(story, book, key));
    }

    // Slice 485: the exact texts the app hashes at playback (StoryVoicing.PremadeSource): the shelf title in the reading language (ShelfTitleChoice.TitleIn, as StoryTranslator.ShelfTitle
    // picks it for a language the book can be read in), and StoryEndingLine's ending and now-story sentences around it. The renderer records them with ClipManifest.set_spoken.
    internal static IReadOnlyList<SpokenBookLine> SpokenLines(Story story, string book, string language)
    {
        // The app's own call (StoryTranslator.ShelfTitle) on the installed copy, which has a SourceId the builder's story lacks; the dump is made for the language the book is read in, so picked == main.
        string title = ShelfTitleChoice.For(story with { SourceId = story.SourceId ?? book }, language, language, ShippedTitles.ForBook);
        return
        [
            new SpokenBookLine(PremadeAudio.SpokenKeyOf(SpokenLine.Title), title),
            new SpokenBookLine(PremadeAudio.SpokenKeyOf(SpokenLine.Ending), StoryEndingLine.Ending(language, title)),
            new SpokenBookLine(PremadeAudio.SpokenKeyOf(SpokenLine.NowStory), StoryEndingLine.NowStory(language, title)),
        ];
    }

    // The pieces as the app speaks them: the displayed translation of each, joined speaker first in Persian and Arabic by the same code the app runs as it translates (SpeakerFirst.Join, Slice 280).
    // The text of a joined tag is the one it was translated as (its colon is display only), so its clip is the one it already has. The source texts follow the new order unchanged,
    // so each spoken piece still names the story piece it translates.
    private static (IReadOnlyList<SplitSegment> Spoken, IReadOnlyList<SplitSegment> Sources, IReadOnlyList<int> Highlights) SpeakerFirstOrder(
        Story story, IReadOnlyList<SplitSegment> source, IReadOnlyList<SentenceSpan> spans, string key)
    {
        IReadOnlyList<SplitSegment> translated = source.Select(p => p with { Segment = p.Segment with { Text = BundledTranslations.Lookup(story, key, p.Segment.Text) ?? p.Segment.Text } }).ToList();
        // The app's own decision (SpeakerFirst.Regroups): offline it translates through the book's table only when the table covers every piece (StoryTranslator.Applies).
        bool usesTable = BundledTranslations.Has(story, key) && BundledTranslations.IsComplete(story, key);
        // A tag whose translation holds an action part (Slice 491) is two pieces, saying and action, each its own clip, whether or not the read is regrouped (the app splits the marker always);
        // the story's own pieces are repeated in step so a spoken piece still names the piece it translates.
        (translated, source) = SpeakerFirst.ExpandActions(translated, source);
        if (!SpeakerFirst.Regroups(key, story.Language, usesTable))
        {
            return (translated, source, source.Select(p => StorySentences.IndexAt(spans, p.Segment.SourceStart)).ToList());
        }

        return (SpeakerFirst.Join(translated, key, story.Language, story.Text, spans, story.PageStarts()), SpeakerFirst.JoinedSourceOrder(source, key, story.Text, spans, story.PageStarts()), SpeakerFirst.HighlightSentences(source, key, story.Text, spans, story.PageStarts()));
    }

    private static string? SpeakerName(Story story, string? id) =>
        id is null ? null : story.Cast.FirstOrDefault(m => m.CharacterId == id)?.Name ?? id;

    // The highlight is the sentence the piece is shown under: the one holding its SourceStart, and for a regrouped line the one sentence that shows the whole line (SpeakerFirst.HighlightSentences), so the saved sentence numbers never go backwards (the live read keeps its own mark forward, HighlightMarks).
    private static SpokenSentence Spoken(Story story, SplitSegment piece, string source, int sentence, int index) =>
        new(index, sentence, piece.Segment.Text, source, SpeakerName(story, piece.Segment.CharacterId), piece.Segment.CharacterId is null);
}
