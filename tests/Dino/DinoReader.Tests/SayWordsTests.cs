using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 784: <c>say-words.json</c> as check-audio reads it. The cases are the same as in <c>tools/dino/premade-audio/test_say_words.py</c>, which applies the list when a clip is recorded.</summary>
public sealed class SayWordsTests
{
    private const string Half = "\u200c";
    private const string Splash = "شالاپ";
    private const string SplashSaid = "شاآلاپ";
    private const string Plop = "تالاپ";
    private const string PlopSaid = "تاآلاپ";
    private const string Bah = "به";
    private const string BahSaid = "ب\u064eه";
    private const string OlderSaid = "شَلاآپ"; // a spelling the list does not give
    private const string OwnSay = "یه صدای آب!";
    private const string SongVariant = "elevenlabs-song-1a2b3c4d";
    private const string GeminiVariant = "gemini-tts-1a2b3c4d";

    /// <summary>The book text and what is sent; the same text twice means the list leaves it alone.</summary>
    public static TheoryData<string, string> Cases => new()
    {
        { $"{Splash}!", $"{SplashSaid}!" },
        { $"غول، {Splash}{Half}{Splash}، رفت.", $"غول، {SplashSaid}{Half}{SplashSaid}، رفت." },
        { $"{Splash} {Splash} {Splash}!", $"{SplashSaid} {SplashSaid} {SplashSaid}!" },
        { $"{Splash}{Splash}", $"{SplashSaid}{SplashSaid}" },
        { $"{Splash} شلوپ {Plop} تولوپ", $"{SplashSaid} شلوپ {PlopSaid} تولوپ" },
        { "ش\u064eالاپ\u0652!", $"{SplashSaid}!" },
        { $"{Splash}{Half}کنان", $"{SplashSaid}{Half}کنان" },
        { $"{Splash}ی", $"{Splash}ی" },
        { $"ا{Splash}", $"ا{Splash}" },
        { $"{Splash}2", $"{Splash}2" },
        { $"۲{Splash}", $"۲{Splash}" },
        { $"{Splash}\u0654", $"{Splash}\u0654" },
        { $"{Splash} {Splash}ی", $"{SplashSaid} {Splash}ی" },
        { SplashSaid, SplashSaid },
        { $"{Bah}{Half}{Bah}، چه خوب!", $"{BahSaid}{Half}{BahSaid}، چه خوب!" },
        { $"{Bah} {Bah}!", $"{BahSaid} {BahSaid}!" },
        { $"{Bah}{Bah}!", $"{BahSaid}{BahSaid}!" },
        { $"{Bah} {Bah} {Bah}!", $"{BahSaid} {BahSaid} {BahSaid}!" },
        { "ب\u0650ه ب\u0650ه!", $"{BahSaid} {BahSaid}!" },
        { $"{BahSaid}{Half}{BahSaid}!", $"{BahSaid}{Half}{BahSaid}!" },
        { $"رفت {Bah} خونه.", $"رفت {Bah} خونه." },
        { $"{Bah} ب\u064eهرام گفت", $"{Bah} ب\u064eهرام گفت" },
        { $"{Bah} بهت گفتم", $"{Bah} بهت گفتم" },
        { $"{Bah} {Bah}{Half}زودی", $"{Bah} {Bah}{Half}زودی" },
        { $"رو{Half}{Bah} {Bah} خونه", $"رو{Half}{Bah} {Bah} خونه" },
        { $"{Bah} {Bah} {Bah}{Half}زودی", $"{BahSaid} {BahSaid} {Bah}{Half}زودی" },
        { $"{Bah}، {Bah} خونه", $"{Bah}، {Bah} خونه" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void AListedWord_IsMatchedWhole_AndACorrectedLineIsLeftAlone(string text, string said)
    {
        SayWords words = SayWords.For("fa");

        Assert.Equal(said, words.Apply(text));
        Assert.Equal(said, words.Apply(said));
    }

    [Fact]
    public void AnotherLanguage_HasNoWords() => Assert.Equal(Splash, SayWords.For("ar").Apply(Splash));

    [Theory]
    [InlineData(Splash, null, GeminiVariant, true)]
    [InlineData(Splash, "", GeminiVariant, true)]
    [InlineData(Splash, SplashSaid, GeminiVariant, false)]
    [InlineData(Splash, OlderSaid, GeminiVariant, true)] // the list's spelling has changed since
    [InlineData(Splash, OwnSay, GeminiVariant, false)] // the cast's own say
    [InlineData(Splash, "یه صدای دیگه!", GeminiVariant, true)] // neither the list nor the cast asked for it
    [InlineData("سلام", Splash, GeminiVariant, true)] // what was sent is judged, not the book text
    [InlineData("سلام", "درود", GeminiVariant, false)]
    [InlineData(Splash, null, SongVariant, false)]
    [InlineData(null, Splash, GeminiVariant, false)]
    [InlineData("سلام", null, GeminiVariant, false)]
    public void AClipRecordedWithAListedWord_IsAProblem_AsAnEntryAndAsASpokenLine(string? text, string? say, string variant, bool wrong)
    {
        SayWords words = SayWords.For("fa");
        ManifestEntry[] entries = [new(7, "hash", text, "a.m4a", say, variant)];
        var spoken = new Dictionary<string, ManifestSpoken> { ["title"] = new("title", "hash", "t.m4a", say, text, variant) };
        var ownSays = new HashSet<string> { OwnSay, Splash }; // a cast say that itself holds a listed word never passes

        List<string> ofEntry = words.Problems(entries, null, ownSays).ToList();
        List<string> ofSpoken = words.Problems([], spoken, ownSays).ToList();

        Assert.Equal(wrong, ofEntry.Any(p => p.Contains("position 7")));
        Assert.Equal(wrong, ofSpoken.Any(p => p.Contains("the title line")));
    }

    private const string KeptVariant = "gemini-tts-1a2b3c4d-kept-9f8e7d6c";
    private const string AcceptedClip = "a.m4a";

    [Theory]
    [InlineData(Splash, SplashSaid, "Hali", GeminiVariant, AcceptedClip, false, true)] // the voice said a word that has a kept recording in its voice
    [InlineData(Splash, null, "Hali", GeminiVariant, AcceptedClip, false, true)]
    [InlineData("سلام", SplashSaid, "Hali", GeminiVariant, AcceptedClip, false, true)] // what was sent holds it
    [InlineData(Splash, SplashSaid, "Cleo", GeminiVariant, AcceptedClip, false, false)] // another voice has no recording
    [InlineData(Splash, SplashSaid, null, GeminiVariant, AcceptedClip, false, false)] // an older manifest names no voice
    [InlineData(Splash, SplashSaid, "Hali", KeptVariant, AcceptedClip, false, false)] // cut in from the kept recording
    [InlineData(Splash, SplashSaid, "Hali", GeminiVariant, AcceptedClip, true, false)] // a clip the owner accepted earlier
    [InlineData(Splash, SplashSaid, "Hali", GeminiVariant, "b.m4a", true, true)] // another clip than the accepted one
    [InlineData(Splash, SplashSaid, "Hali", SongVariant, AcceptedClip, false, false)]
    [InlineData("سلام", null, "Hali", GeminiVariant, AcceptedClip, false, false)]
    [InlineData($"{Bah} {Bah}!", null, "Hali", GeminiVariant, AcceptedClip, false, false)] // a word with no recording at all
    [InlineData(Plop, PlopSaid, "Hali", GeminiVariant, AcceptedClip, false, true)]
    public void AClipOfAVoiceWithAKeptRecording_MustBeCutInFromIt_AsAnEntryAndAsASpokenLine(string? text, string? say, string? voice, string variant, string clip, bool accept, bool wrong)
    {
        SayWords words = SayWords.For("fa");
        ManifestEntry[] entries = [new(7, "hash", text, clip, say, variant, voice)];
        var spoken = new Dictionary<string, ManifestSpoken> { ["title"] = new("title", "hash", clip, say, text, variant, voice) };
        IReadOnlySet<string> accepted = accept ? new HashSet<string> { AcceptedClip } : new HashSet<string>();

        bool ofEntry = words.Problems(entries, null, new HashSet<string>(), accepted).Any(p => p.Contains("kept recording"));
        bool ofSpoken = words.Problems([], spoken, new HashSet<string>(), accepted).Any(p => p.Contains("kept recording"));

        Assert.Equal(wrong, ofEntry);
        Assert.Equal(wrong, ofSpoken);
    }

    [Theory]
    [InlineData(Splash, Splash)] // the cast's own say holds the book spelling; the kept clip is still right
    [InlineData(Splash, OwnSay)]
    [InlineData(Splash, null)]
    public void AJoinedKeptClip_IsNeverAWrongSay(string text, string? say)
    {
        SayWords words = SayWords.For("fa");
        ManifestEntry[] entries = [new(7, "hash", text, "a.m4a", say, KeptVariant, "Hali")];

        Assert.Empty(words.Problems(entries, null, new HashSet<string>(), new HashSet<string>()));
    }

    [Fact]
    public void ABookWhoseClipsTheVoiceRecorded_FailsTheCheck_AndPassesOnceTheyAreCutIn()
    {
        using var folder = new TempFolder();
        Story story = SplashStory();

        WriteManifest(folder.Path, story, Listed, "Hali", GeminiVariant);
        List<string> problems = AudioAlignment.LanguageProblems("toy", story, "fa", folder.Path).ToList();
        WriteManifest(folder.Path, story, Listed, "Hali", KeptVariant);

        Assert.Contains(problems, p => p.Contains("kept recording") && p.Contains("position 0"));
        Assert.Empty(AudioAlignment.LanguageProblems("toy", story, "fa", folder.Path));
    }

    [Fact]
    public void TheAcceptedRecord_ListsItsClipsByBookAndLanguage_AndAMissingOrMalformedOneThrows()
    {
        using var folder = new TempFolder();
        string path = Path.Combine(folder.Path, "accepted.json");
        File.WriteAllText(path, """{"toy/fa":["a.m4a","b.m4a"]}""");

        Assert.Equal(["a.m4a", "b.m4a"], SayWords.AcceptedClips("toy", "fa", path).Order());
        Assert.Empty(SayWords.AcceptedClips("toy", "ar", path));
        Assert.Equal(2, SayWords.AcceptedClips("hans-in-luck", "fa").Count); // the shipped record is there and readable
        foreach (string bad in new[] { "", "[]", """{"toy/fa":"a.m4a"}""", """{"toy/fa":[""]}""" })
        {
            File.WriteAllText(path, bad);
            Assert.ThrowsAny<Exception>(() => SayWords.AcceptedClips("toy", "fa", path));
        }

        Assert.ThrowsAny<Exception>(() => SayWords.AcceptedClips("toy", "fa", Path.Combine(folder.Path, "none.json")));
    }

    [Fact]
    public void AManifestWithItsSayAndVariant_IsReadWithBoth()
    {
        ManifestEntry entry = Assert.Single(AudioAlignment.ReadEntries("""{"entries":[{"index":0,"hash":"h","clip":"a.m4a","text":"x","say":"y","variant":"v"}]}"""));
        ManifestSpoken title = AudioAlignment.ReadSpoken("""{"spoken":{"title":{"hash":"h","clip":"t.m4a","text":"x","say":"y","variant":"v"}}}""")!["title"];

        Assert.Equal(("x", "y", "v"), (entry.Text, entry.Say, entry.Variant));
        Assert.Equal(("x", "y", "v"), (title.Text, title.Say, title.Variant));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"fa":null}""")]
    [InlineData("""{"fa":[{"word":"x"}]}""")]
    [InlineData("""{"fa":[{"word":"","say":"y"}]}""")]
    [InlineData("""{"fa":[{"word":"x","say":"y","onlyRepeated":"yes"}]}""")]
    [InlineData("""{"fa":[{"word":"x","say":"y","recordings":{"Hali":{}}}]}""")]
    [InlineData("""{"fa":[{"word":"x","say":"y","recordings":{"Hali":null}}]}""")]
    [InlineData("""{"fa":[{"word":"x","say":"y","recordings":{"Hali":{"one":"a.m4a","many":[""]}}}]}""")]
    public void AMissingOrMalformedList_Throws_SoTheCheckReportsAToolError(string? content)
    {
        using var folder = new TempFolder();
        string path = Path.Combine(folder.Path, "say-words.json");
        if (content is not null)
        {
            File.WriteAllText(path, content);
        }

        Assert.ThrowsAny<Exception>(() => SayWords.For("fa", path));
    }

    [Fact]
    public void ABookRecordedBeforeTheList_Fails_AndPassesOnceEveryClipAndTheTitleAreRecordedAgain()
    {
        using var folder = new TempFolder();
        Story story = SplashStory();

        WriteManifest(folder.Path, story, text => text);
        string problem = Assert.Single(AudioAlignment.LanguageProblems("toy", story, "fa", folder.Path));
        WriteManifest(folder.Path, story, Listed);

        Assert.Contains("say-words.json", problem);
        Assert.Contains("position 0", problem);
        Assert.Contains("the title line", problem);
        Assert.Empty(AudioAlignment.LanguageProblems("toy", story, "fa", folder.Path));
    }

    [Fact]
    public void AClipSentInASpellingTheListNoLongerGives_Fails()
    {
        using var folder = new TempFolder();
        Story story = SplashStory();

        WriteManifest(folder.Path, story, text => text.Replace(Splash, OlderSaid));
        List<string> problems = AudioAlignment.LanguageProblems("toy", story, "fa", folder.Path).ToList();

        Assert.Contains(problems, p => p.Contains("say-words.json") && p.Contains("position 0"));
    }

    [Theory]
    [InlineData("fa", true)]
    [InlineData("ar", false)]
    public void ALineSentAsTheCastsOwnSay_Passes_OnlyWithASayOfThatLanguage(string castLanguage, bool passes)
    {
        using var folder = new TempFolder();
        Story story = SplashStory();
        string audio = CastWith(folder.Path, new { lines = new[] { new { speaker = (string?)null, source = "x", say = OwnSay, lang = castLanguage } } });

        WriteManifest(audio, story, text => text == $"{Splash}!" ? OwnSay : Listed(text));

        Assert.Contains(AudioAlignment.ReadEntries(ManifestIn(audio)), e => e.Say == OwnSay);
        Assert.Equal(passes, !AudioAlignment.LanguageProblems("toy", story, "fa", audio).Any());
    }

    [Fact]
    public void ATitleSentAsTheCastsOwnSay_Passes()
    {
        using var folder = new TempFolder();
        Story story = SplashStory();
        string audio = CastWith(folder.Path, new { spoken = new[] { new { kind = "title", say = OwnSay, lang = "fa" } } });

        WriteManifest(audio, story, text => text == story.Title ? OwnSay : Listed(text));

        Assert.Equal(OwnSay, AudioAlignment.ReadSpoken(ManifestIn(audio))!["title"].Say);
        Assert.Empty(AudioAlignment.LanguageProblems("toy", story, "fa", audio));
    }

    private static Story SplashStory() =>
        new(StoryIds.New(), $"{Splash} تو آب", "fa", DateTimeOffset.UnixEpoch, [new StoryPage($"{Splash}! یه قورباغه پرید تو آب.")], [], CoverStyle.Colour, 0, string.Empty);

    /// <summary>A book folder with this cast; returns its <c>audio/fa</c> folder.</summary>
    private static string CastWith(string book, object cast)
    {
        File.WriteAllText(Path.Combine(book, "audio-cast.json"), JsonSerializer.Serialize(cast));
        return Directory.CreateDirectory(Path.Combine(book, "audio", "fa")).FullName;
    }

    private static string Listed(string text) => SayWords.For("fa").Apply(text);

    private static string ManifestIn(string folder) => File.ReadAllText(Path.Combine(folder, PremadeAudio.ManifestFile));

    /// <summary>The manifest the generator writes for the story: <c>say</c> only where what <paramref name="sent"/> gives for a text is not the text.</summary>
    private static void WriteManifest(string folder, Story story, Func<string, string> sent, string? voice = null, string variant = GeminiVariant)
    {
        SentenceListing listing = SentenceDump.Build("toy", story, "fa");
        Dictionary<string, object> Clip(string text)
        {
            var entry = new Dictionary<string, object> { ["hash"] = PremadeAudio.HashOf(text), ["clip"] = "a.m4a", ["text"] = text, ["variant"] = variant };
            if (voice is not null)
            {
                entry["voice"] = voice;
            }

            if (sent(text) != text)
            {
                entry["say"] = sent(text);
            }

            return entry;
        }

        var entries = listing.Sentences.Select(s => new Dictionary<string, object>(Clip(s.Text)) { ["index"] = s.Index });
        var manifest = new { version = 3, language = "fa", entries, spoken = listing.Spoken!.ToDictionary(line => line.Kind, line => Clip(line.Text)) };
        File.WriteAllText(Path.Combine(folder, "a.m4a"), "clip");
        File.WriteAllText(Path.Combine(folder, PremadeAudio.ManifestFile), JsonSerializer.Serialize(manifest));
    }

    private sealed class TempFolder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("dino-say-words").FullName;

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
