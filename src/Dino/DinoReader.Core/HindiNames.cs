using System.Text.RegularExpressions;

namespace DinoReader.Core;

/// <summary>
/// Reads who speaks in one Hindi story (Slice 664). Hindi has no capitals and puts the listener as close to the verb as the speaker
/// (शेर खरगोश से बोला), so a speaker is read by grammar, never by place: the word before ने (शेर ने कहा), or an unmarked noun this story is known
/// to be about when the verb takes no ने (शेर बोला). It prefers no name to a wrong one: a pronoun, a group, a noun with a postposition, a denial
/// (नहीं बोला) and a word nothing vouches for all give none.
/// </summary>
internal sealed class HindiNames
{
    private const int MaxWordsAfterVerb = 3;
    private const int ClausesBack = 2;
    private const int MaxWordsBesideName = 2;
    private const int MinTagged = 2;
    private const double PairShare = 0.6;
    private const int SizeFamily = 1;
    private const string HavingDone = "कर";

    private static readonly Regex Pieces = new(
        @"(?<w>[\p{L}\p{M}\p{N}\u200C\u200D]+(?:-[\p{L}\p{M}\p{N}\u200C\u200D]+)*)|(?<b>[^\s\p{L}\p{M}\p{N}]|\n)", RegexOptions.CultureInvariant);

    private readonly Dictionary<string, string> _shown = [];
    private readonly HashSet<string> _known = [];
    private readonly Dictionary<string, int> _words = [];
    private readonly Dictionary<(string, string), int> _pairs = [];
    private readonly Dictionary<string, Dictionary<(int Family, string Kind), string>> _contrasts = [];
    private readonly Dictionary<string, (int Male, int Female)> _genders = [];

    public HindiNames(string story)
    {
        List<Clause> clauses = Read(story);
        clauses.ForEach(Count);
        clauses.ForEach(NoteAgents);
        NoteTagged(clauses);
        clauses.ForEach(NoteContrasts);
        clauses.ForEach(NoteGender);
    }

    private readonly record struct Word(string Text, string Key);

    private sealed record Clause(List<Word> Words, bool AfterAnd, Clause? Previous);

    private readonly record struct Phrase(int Start, int End, string Name, bool MayBeRespected);

    /// <summary>Who a clause is about: a name, nobody (another clause may say), or somebody this reader must not guess.</summary>
    private readonly record struct Subject(string? Name, bool Blocked = false, bool Marked = false);

    private readonly record struct FoundVerb(int Start, int End, HindiVerb Verb);

    private static readonly Subject Nobody = new(null);
    private static readonly Subject Unsayable = new(null, Blocked: true);

    /// <summary>The speaker named by the sentence right after a quote (“…,” शेर बोला), or null.</summary>
    public string? After(string sentence)
    {
        List<Clause> clauses = Read(sentence);
        for (int i = 0; i < Math.Min(clauses.Count, 2); i++)
        {
            if (VerbIn(clauses[i], last: false, reactions: false) is not { } verb) continue;
            Subject own = SpeakerIn(clauses[i], verb);
            if (i == 0 || own.Blocked) return own.Name;
            Subject before = SubjectOf(clauses[0], clauses[0].Words.Count, verb.Verb);
            if (own.Name is null) return before.Name;
            // “…” शेर मुड़ा, खरगोश बोला: two people did something; which of them spoke before is not said.
            return before is { Name: null, Blocked: false } ? own.Name : null;
        }

        return null;
    }

    /// <summary>The speaker named by the unfinished sentence right before a quote (शेर ने कहा, “…”), or null.</summary>
    public string? Before(string sentence)
    {
        List<Clause> clauses = Read(sentence);
        if (clauses.Count == 0 || VerbIn(clauses[^1], last: true, reactions: true) is not { } verb) return null;
        if (clauses[^1].Words.Count - verb.End > MaxWordsAfterVerb) return null;
        Subject subject = SpeakerIn(clauses[^1], verb);
        for (int i = clauses.Count - 2; i >= Math.Max(0, clauses.Count - 1 - ClausesBack) && subject is { Name: null, Blocked: false }; i--)
        {
            subject = SubjectOf(clauses[i], clauses[i].Words.Count, verb.Verb);
        }

        return subject.Name;
    }

    /// <summary>Who the last sentence of a stretch of narration is about (खरगोश हँसा।), or null.</summary>
    public string? LastSubject(string narration, LanguageRules rules)
    {
        List<Clause>? last = narration.Split(rules.SentenceTerminators.ToCharArray()).Select(Read).LastOrDefault(c => c.Count > 0);
        return last is null ? null : SubjectOf(last[0], last[0].Words.Count, default).Name;
    }

    /// <summary>The gender a name's title, the name list or the verbs it is the subject of give (दादी सीगल, शेर आया, लोमड़ी बोली).</summary>
    public Gender GenderOf(string name)
    {
        Gender listed = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => HindiWords.TableGender(Devanagari.Fold(w))).FirstOrDefault(g => g != Gender.Unknown);
        if (listed != Gender.Unknown) return listed;
        (int male, int female) = _genders.GetValueOrDefault(Devanagari.Fold(name));
        if (male == female) return Gender.Unknown;
        return male > female ? Gender.Male : Gender.Female;
    }

    private Subject SpeakerIn(Clause clause, FoundVerb verb)
    {
        if (clause.Words.Take(verb.Start).Any(w => HindiWords.Negations.Contains(w.Key))) return Unsayable;
        Subject subject = SubjectOf(clause, verb.Start, verb.Verb, ownVerb: true);
        return subject is { Name: null, Blocked: false } ? AfterVerb(clause, verb) : subject;
    }

    // कहा शेर ने, बोला शेर: only when the name is marked with ने, or is all that follows the verb.
    private Subject AfterVerb(Clause clause, FoundVerb verb)
    {
        int count = clause.Words.Count;
        if (verb.Start > 0 || verb.End == count) return Nobody;
        int agent = clause.Words.FindIndex(verb.End, w => w.Key == HindiWords.Agent);
        if (agent > verb.End && PhraseAt(clause, HeadBefore(clause, agent), changedForm: true) is { } marked)
        {
            return marked.Start == verb.End ? new Subject(marked.Name, Marked: true) : Unsayable;
        }

        if (agent >= 0 || verb.Verb.NeedsAgent) return Unsayable;
        List<Phrase> bare = Unmarked(clause, verb.End, count, verb.Verb);
        bool isAll = bare.Count == 1 && bare[0].Start == verb.End && bare[0].End == count;
        return isAll && !(verb.Verb.Respect && !bare[0].MayBeRespected) ? new Subject(bare[0].Name) : Unsayable;
    }

    /// <summary>The subject among the first <paramref name="end"/> words of a clause, for a verb in that clause (<paramref name="ownVerb"/>) or in a later one.</summary>
    private Subject SubjectOf(Clause clause, int end, HindiVerb verb, bool ownVerb = false)
    {
        if (ownVerb) end = BeforeStress(clause, end);
        int agent = clause.Words.Take(end).ToList().FindLastIndex(w => w.Key == HindiWords.Agent);
        if (agent == 0) return Unsayable;
        if (agent > 0) return WithAgent(clause, agent, end, verb, ownVerb);
        if (HasPronounSubject(clause, 0, end)) return Unsayable;
        // शेर आया तो टिंकू बोला
        int joiner0 = LastJoiner(clause, 0, end);
        if (ownVerb && IsNewName(clause, joiner0 + 1, end)) return Unsayable;
        // शेर आया और टिंकू तो बोला, … टिंकू फिर से बोला: after और the name opens its clause, and तो or फिर only stress it.
        if (ownVerb && clause.AfterAnd && joiner0 == 1 && AllNever(clause, 2, end) && !LooksLikePastVerb(clause.Words[0].Key) && IsNewName(clause, 0, 1)) return Unsayable;
        List<Phrase> phrases = Unmarked(clause, 0, end, verb);
        // शेर आया तो चूहा बोला: the first noun belongs to what happened before.
        int joiner = phrases.Count > 1 ? LastJoiner(clause, 0, phrases[^1].Start) : -1;
        if (phrases.Count < 2 || joiner < phrases[0].End) return Pick(clause, phrases, verb);
        return ownVerb ? Beside(clause, end, phrases, verb) : Opening(clause, joiner + 1, end, verb);
    }

    // शेर आया तो टिंकू तो बोला: the second तो only stresses the name.
    private static int BeforeStress(Clause clause, int end) =>
        end >= 3 && clause.Words[end - 1].Key == HindiWords.Then && clause.Words[end - 3].Key == HindiWords.Then ? end - 1 : end;

    private static int LastJoiner(Clause clause, int from, int end)
    {
        int joiner = clause.Words.Take(end).ToList().FindLastIndex(w => HindiWords.Joiners.Contains(w.Key));
        return joiner >= from ? joiner : -1;
    }

    // The only word of a part, not shaped like a verb form and never heard of: somebody this reader cannot name.
    private bool IsNewName(Clause clause, int from, int end)
    {
        List<string> written = clause.Words.Take(end).Skip(from).Select(w => w.Key).Where(k => !HindiWords.Particles.Contains(k)).ToList();
        List<string> keys = AfterSound(BeforeManner(written));
        return keys is [var key] && MayBeSubject(key) && !IsKnown(Direct(key)) && HindiWords.EndingGender(key) == Gender.Unknown
            && !HindiWords.VerbForms.Any(f => key.EndsWith(f, StringComparison.Ordinal));
    }

    // टिंकू हँसकर बोला: how it was done does not make the name two words. In खूब हँसकर both words say how, so it stays as written.
    private static List<string> BeforeManner(List<string> keys)
    {
        int count = keys.Count;
        while (count > 1 && HindiWords.Manners.Contains(keys[count - 1])) count--;
        return count == 1 && IsHow(keys[0]) ? keys : keys.GetRange(0, count);
    }

    // काँव-काँव करता कौआ बोला: a name after a sound somebody is making.
    private static List<string> AfterSound(List<string> keys) =>
        keys is [var sound, var doing, var name] && sound.Contains('-') && HindiWords.Making.Contains(doing) && !IsHow(name) ? [name] : keys;

    private static bool IsHow(string key) => key.Contains('-') || HindiWords.Degrees.Contains(key);

    // दहाड़ा फिर बोला: the single word is a verb (a past form ends in ा, ी, े, ए, ई, ीं), not a name.
    private static bool LooksLikePastVerb(string key) => new[] { "ा", "ी", "े", "ए", "ई", "ीं", "ईं" }.Any(e => key.EndsWith(e, StringComparison.Ordinal));

    private static bool AllNever(Clause clause, int from, int end) => Enumerable.Range(from, Math.Max(0, end - from)).All(i => HindiWords.Never.Contains(clause.Words[i].Key));

    // A ने phrase names who says कहा. For another verb it stays the subject unless a later part shows its own (… तो चूहा चिल्लाया).
    private Subject WithAgent(Clause clause, int agent, int end, HindiVerb verb, bool ownVerb)
    {
        if (HasOtherAgent(clause, agent, end)) return Unsayable;
        if (ownVerb && verb.NeedsAgent) return ByAgent(clause, agent);
        // ने तो is only stress, so a joining word starts a part from the second word on.
        int joiner = LastJoiner(clause, agent + 2, end);
        if (joiner < 0 && !ownVerb) return ByAgent(clause, agent);
        int part = joiner < 0 ? agent + 1 : joiner + 1;
        if (HasPronounSubject(clause, part, end)) return Unsayable;
        List<Phrase> named = Unmarked(clause, part, end, verb);
        if (named.Count > 0) return ownVerb ? Beside(clause, end, named, verb) : Opening(clause, part, end, verb);
        if (!ownVerb) return ByAgent(clause, agent);
        // Beside बोला, an unmarked thing the ने subject acted on may be who is meant (पंजा उठाया तो चिल्लाया). An earlier part ends in its own verb.
        bool isClear = !IsNewName(clause, part, end) && OnlyAsides(clause, agent + 1, joiner < 0 ? end : joiner - 1);
        return isClear ? ByAgent(clause, agent) : Unsayable;
    }

    private Subject ByAgent(Clause clause, int agent) =>
        PhraseAt(clause, HeadBefore(clause, agent), changedForm: true) is { } marked && !IsGroup(clause, marked)
            ? new Subject(marked.Name, Marked: true)
            : Unsayable;

    // उसने, उन्होंने: somebody else did what comes after the named one's action.
    private static bool HasOtherAgent(Clause clause, int agent, int end) => clause.Words.Take(end).Skip(agent + 1)
        .Any(w => w.Key.EndsWith(HindiWords.Agent, StringComparison.Ordinal) && HindiWords.SubjectPronouns.Contains(w.Key));

    // The noun that starts the words from <paramref name="from"/> on, with nothing but openers before it.
    private Subject Opening(Clause clause, int from, int end, HindiVerb verb)
    {
        List<Phrase> phrases = Unmarked(clause, from, end, verb);
        bool opens = phrases.Count > 0 && clause.Words.Take(phrases[0].Start).Skip(from)
            .All(w => IsFiller(w) && !HindiWords.SubjectPronouns.Contains(w.Key));
        return opens ? Pick(clause, [phrases[0]], verb) : Unsayable;
    }

    // The last noun, when only asides stand between it and the verb: any other word there (पकड़ा, देखा) may make it what was acted on.
    private Subject Beside(Clause clause, int end, List<Phrase> phrases, HindiVerb verb)
    {
        if (phrases.Count == 0) return Unsayable;
        Phrase last = phrases[^1];
        bool isPair = phrases.Count > 1 && phrases[^2].End == last.Start;
        return !isPair && OnlyAsides(clause, last.End, end) ? Pick(clause, [last], verb) : Unsayable;
    }

    // ज़ोर से, शेर से, चूहे को, हँसकर, भी: words that leave the noun before them the subject.
    private static bool OnlyAsides(Clause clause, int from, int end) => Enumerable.Range(from, Math.Max(0, end - from)).All(i =>
        !HindiWords.SubjectPronouns.Contains(clause.Words[i].Key)
        && (HindiWords.Never.Contains(clause.Words[i].Key) || clause.Words[i].Key.EndsWith(HavingDone, StringComparison.Ordinal)
            || (KeyAfter(clause, i) is { } next && HindiWords.Postpositions.Contains(next))));

    private Subject Pick(Clause clause, List<Phrase> phrases, HindiVerb verb)
    {
        if (phrases.Count == 0) return Nobody;
        // भाई बहन बोले: two nouns side by side are two people.
        if (phrases.Zip(phrases.Skip(1)).Any(p => p.First.End == p.Second.Start)) return Unsayable;
        List<Phrase> fitting = phrases.Where(p => !Disagrees(p, verb)).ToList();
        if (fitting.Count == 0 || (fitting.Count > 1 && !Opens(clause, fitting[0]))) return Unsayable;
        Phrase phrase = fitting[0];
        if (IsGroup(clause, phrase)) return Unsayable;
        // शेर बोले: "the lions said", unless the word is one people speak of with respect (दादी बोलीं, राजा बोले).
        return verb.Respect && !phrase.MayBeRespected ? Unsayable : new Subject(phrase.Name);
    }

    private static bool Opens(Clause clause, Phrase phrase) => clause.Words.Take(phrase.Start).All(IsFiller);

    private static bool IsFiller(Word word) => HindiWords.Never.Contains(word.Key) && !HindiWords.Postpositions.Contains(word.Key);

    private static bool Disagrees(Phrase phrase, HindiVerb verb)
    {
        if (verb.Speaker == Gender.Unknown) return false;
        Gender listed = HindiWords.TableGender(Devanagari.Fold(phrase.Name.Split(' ')[^1]));
        return listed != Gender.Unknown && listed != verb.Speaker;
    }

    private static bool HasPronounSubject(Clause clause, int from, int end)
    {
        for (int i = from; i < end; i++)
        {
            if (!HindiWords.SubjectPronouns.Contains(clause.Words[i].Key)) continue;
            // यह सुनकर शेर बोला: "this" is what was heard, not who spoke.
            if (KeyAfter(clause, i) is not { } next || !(HindiWords.Takes.Contains(next) || HindiWords.Postpositions.Contains(next))) return true;
        }

        return false;
    }

    // तीनों सूअर, or the last of a list joined by और (शेर और चूहा बोले).
    private bool IsGroup(Clause clause, Phrase phrase)
    {
        for (int i = phrase.Start - 1; i >= 0 && IsFiller(clause.Words[i]); i--)
        {
            if (HindiWords.Many.Contains(clause.Words[i].Key)) return true;
        }

        if (!clause.AfterAnd || phrase.Start > 0 || clause.Previous is not { } previous) return false;
        string last = previous.Words[^1].Key;
        return IsKnown(Direct(last)) || (previous.Words.Count == 1 && !HindiWords.Never.Contains(last));
    }

    /// <summary>The known nouns between two places of a clause that no postposition follows, left to right.</summary>
    private List<Phrase> Unmarked(Clause clause, int from, int end, HindiVerb verb)
    {
        var found = new List<Phrase>();
        for (int i = end - 1; i >= from; i--)
        {
            string key = clause.Words[i].Key;
            // The changed form (गधे of गधा) only stands before a postposition or for several.
            if (!IsKnown(Direct(key)) || (key.EndsWith('े') && Direct(key) != key)) continue;
            if (PhraseAt(clause, i, verb.Respect) is not { } phrase) continue;
            if (KeyAfter(clause, i) is not { } next || !(HindiWords.Postpositions.Contains(next) || HindiWords.Takes.Contains(next) || next == HindiWords.Agent)) found.Insert(0, phrase);
            i = phrase.Start;
        }

        return found;
    }

    private static string? KeyAfter(Clause clause, int index)
    {
        int next = index + 1;
        while (next < clause.Words.Count && HindiWords.Particles.Contains(clause.Words[next].Key)) next++;
        return next < clause.Words.Count ? clause.Words[next].Key : null;
    }

    private static int HeadBefore(Clause clause, int agent)
    {
        int head = agent - 1;
        while (head > 0 && HindiWords.Particles.Contains(clause.Words[head].Key)) head--;
        return head;
    }

    /// <summary>The name whose last word is at <paramref name="head"/>: one word, a pair (दादी सीगल), with छोटा or बड़ा when the story tells two apart by it.</summary>
    private Phrase? PhraseAt(Clause clause, int head, bool changedForm)
    {
        if (!Nameable(clause.Words[head].Key)) return null;
        string key = Direct(clause.Words[head].Key);
        int start = head;
        string name = Shown(key);
        bool respected = HindiWords.Respected.Contains(key);
        if (head > 0 && Joins(clause.Words[head - 1].Key, clause.Words[head].Key))
        {
            string left = Direct(clause.Words[--start].Key);
            name = $"{Shown(left)} {name}";
            respected |= HindiWords.Respected.Contains(left);
        }

        if (start > 0 && ContrastOf(clause.Words[start - 1].Key, key, changedForm) is { } contrast)
        {
            start--;
            name = $"{contrast} {name}";
        }

        return new Phrase(start, head + 1, name, respected);
    }

    private bool Joins(string leftKey, string headKey)
    {
        if (!Nameable(leftKey)) return false;
        string left = Direct(leftKey), head = Direct(headKey);
        // An unknown word before an animal is an adjective (चालाक लोमड़ी); other unknown pairs are one name when the story keeps them together.
        if (!HindiWords.IsListed(left)) return !HindiWords.IsKind(head) && GoTogether(leftKey, headKey);
        if (HindiWords.IsKind(left) && HindiWords.IsKind(head)) return false;
        if (HindiWords.IsTitle(left) && HindiWords.IsTitle(head)) return HindiWords.Kin.Contains(left) != HindiWords.Kin.Contains(head);
        return HindiWords.IsListed(head) || HindiWords.IsTitle(left) || GoTogether(leftKey, headKey);
    }

    private bool GoTogether(string left, string right)
    {
        int together = _pairs.GetValueOrDefault((left, right));
        return together >= MinTagged && together >= PairShare * _words.GetValueOrDefault(left);
    }

    private string? ContrastOf(string adjective, string head, bool changedForm)
    {
        if (!HindiWords.Contrasts.TryGetValue(adjective, out var contrast) || !_contrasts.TryGetValue(head, out var kinds)) return null;
        // पहले शेर बोला is "first the lion spoke", not "the first lion".
        if (!changedForm && adjective.EndsWith('े')) return null;
        return kinds.Keys.Count(k => k.Family == contrast.Family) >= 2 ? kinds.GetValueOrDefault(contrast) : null;
    }

    private bool IsKnown(string key) => HindiWords.IsListed(key) || _known.Contains(key);

    private string Shown(string key) => HindiWords.ListedSpelling(key) ?? _shown.GetValueOrDefault(key, key);

    /// <summary>The form a word has on its own: गधे ने is गधा, दादीजी is दादी. Kept as written when nothing shows the other form.</summary>
    private string Direct(string key)
    {
        if (key.EndsWith(HindiWords.Honorific, StringComparison.Ordinal) && HindiWords.IsTitle(key[..^HindiWords.Honorific.Length])) return key[..^HindiWords.Honorific.Length];
        if (key.Length < 2) return key;
        string[] others = key[^1] switch
        {
            'े' => [key[..^1] + "ा"],
            'ए' => [key[..^1] + "आ", key[..^1] + "या"],
            _ => [],
        };
        // The word lists hold several animals in both forms (चूहा, चूहे), so the listed form on its own comes first.
        if (others.FirstOrDefault(HindiWords.IsListed) is { } listed) return listed;
        return HindiWords.IsListed(key) ? key : others.FirstOrDefault(_words.ContainsKey) ?? key;
    }

    private static bool Nameable(string key)
    {
        if (key.Length < 2 || char.IsDigit(key[0])) return false;
        if (HindiWords.Never.Contains(key) || HindiWords.Takes.Contains(key) || HindiWords.Verbs.ContainsKey(key)) return false;
        // बच्चों ने: more than one.
        if (key.EndsWith("ों", StringComparison.Ordinal) || key.EndsWith("ओं", StringComparison.Ordinal)) return false;
        return !key.Contains('-') || !key.Split('-').All(HindiWords.IsListed);
    }

    // Before बोला an unknown word is as often how it was said, so the shapes of "having done" and "while doing" are out.
    private static bool MayBeSubject(string key) =>
        Nameable(key) && !key.EndsWith(HavingDone, StringComparison.Ordinal) && !key.EndsWith("ते", StringComparison.Ordinal) && !key.EndsWith("के", StringComparison.Ordinal);

    private void Count(Clause clause)
    {
        for (int i = 0; i < clause.Words.Count; i++)
        {
            Word word = clause.Words[i];
            _shown.TryAdd(word.Key, word.Text);
            _words[word.Key] = _words.GetValueOrDefault(word.Key) + 1;
            if (i > 0) _pairs[(clause.Words[i - 1].Key, word.Key)] = _pairs.GetValueOrDefault((clause.Words[i - 1].Key, word.Key)) + 1;
        }
    }

    private void NoteAgents(Clause clause)
    {
        for (int i = 1; i < clause.Words.Count; i++)
        {
            if (clause.Words[i].Key != HindiWords.Agent) continue;
            string key = clause.Words[HeadBefore(clause, i)].Key;
            if (Nameable(key)) _known.Add(Direct(key));
        }
    }

    // “…” टिंकू बोला: one such tag may be an adverb, so the word must come twice, or be spoken of elsewhere (टिंकू को).
    private void NoteTagged(List<Clause> clauses)
    {
        var tagged = new Dictionary<string, int>();
        foreach (Clause clause in clauses)
        {
            if (VerbIn(clause, last: false, reactions: false) is not { Verb.NeedsAgent: false } verb || verb.Start == 0) continue;
            int head = HeadBefore(clause, verb.Start);
            string key = clause.Words[head].Key;
            if (!MayBeSubject(key) || head > MaxWordsBesideName || HasPronounSubject(clause, 0, verb.Start) || Unmarked(clause, 0, verb.Start, default).Count > 0) continue;
            tagged[key] = tagged.GetValueOrDefault(key) + 1;
        }

        foreach ((string key, int times) in tagged)
        {
            if (times >= MinTagged || HindiWords.OfPeople.Any(p => _pairs.ContainsKey((key, p)))) _known.Add(key);
        }
    }

    private void NoteContrasts(Clause clause)
    {
        for (int i = 1; i < clause.Words.Count; i++)
        {
            string head = Direct(clause.Words[i].Key);
            Word left = clause.Words[i - 1];
            if (!IsKnown(head)) continue;
            // पापा भालू and नन्हा भालू are told apart as छोटा and बड़ा are.
            if (HindiWords.Contrasts.TryGetValue(left.Key, out var contrast)) NoteContrast(head, contrast, left.Text);
            else if (HindiWords.Kin.Contains(left.Key)) NoteContrast(head, (SizeFamily, left.Key), left.Text);
        }
    }

    private void NoteContrast(string head, (int Family, string Kind) contrast, string adjective)
    {
        if (!_contrasts.TryGetValue(head, out var kinds)) _contrasts[head] = kinds = [];
        kinds.TryAdd(contrast, adjective.EndsWith('े') ? adjective[..^1] + "ा" : adjective);
    }

    private void NoteGender(Clause clause)
    {
        if (clause.Words.Count < 2) return;
        FoundVerb? verb = VerbIn(clause, last: true, reactions: true);
        Gender gender = verb?.Verb.Speaker ?? HindiWords.EndingGender(clause.Words[^1].Key);
        if (gender == Gender.Unknown) return;
        Subject subject = SubjectOf(clause, verb?.Start ?? clause.Words.Count - 1, new HindiVerb(gender), ownVerb: true);
        // With ने the verb agrees with what was done, not with who did it (शेर ने रोटी खाई).
        if (subject.Name is null || subject.Marked) return;
        string key = Devanagari.Fold(subject.Name);
        (int male, int female) = _genders.GetValueOrDefault(key);
        _genders[key] = gender == Gender.Male ? (male + 1, female) : (male, female + 1);
    }

    private static FoundVerb? VerbIn(Clause clause, bool last, bool reactions)
    {
        FoundVerb? found = null;
        for (int i = 0; i < clause.Words.Count; i++)
        {
            if (VerbAt(clause, i) is not { } verb || (verb.Verb.Reaction && (!reactions || verb.End < clause.Words.Count))) continue;
            found = verb;
            if (!last) break;
            i = verb.End - 1;
        }

        return found;
    }

    private static FoundVerb? VerbAt(Clause clause, int i)
    {
        string? next = i + 1 < clause.Words.Count ? clause.Words[i + 1].Key : null;
        if (next is not null && HindiWords.TwoWordVerb(clause.Words[i].Key, next) is { } pair) return new FoundVerb(i, i + 2, pair);
        if (!HindiWords.Verbs.TryGetValue(clause.Words[i].Key, out HindiVerb verb)) return null;
        return next is not null && HindiWords.UnmakesVerb(next) ? null : new FoundVerb(i, i + 1, verb);
    }

    private static List<Clause> Read(string text)
    {
        var clauses = new List<Clause>();
        var words = new List<Word>();
        bool afterAnd = false;
        foreach (Match piece in Pieces.Matches(text))
        {
            string key = Devanagari.Fold(piece.Value);
            bool isWord = piece.Groups["w"].Success, joins = isWord && HindiWords.Conjunctions.Contains(key);
            if (isWord && !joins)
            {
                words.Add(new Word(piece.Value, key));
                continue;
            }

            Close();
            afterAnd = joins && HindiWords.And.Contains(key);
        }

        Close();
        return clauses;

        void Close()
        {
            if (words.Count == 0) return;
            clauses.Add(new Clause(words, afterAnd, clauses.Count > 0 ? clauses[^1] : null));
            words = [];
        }
    }
}
