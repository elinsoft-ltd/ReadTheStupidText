namespace DinoReader.Core;

/// <summary>
/// How a character's voice is shaped on top of the voice that speaks it (Slice 113, Decision 117): a fixed
/// pitch shift and pace. A closed set (Slice 116 added Squeaky, Grumpy, Whisper and Giant for the storyteller characters). <see cref="Storyteller"/> is the narrator's own flavour: never guessed
/// or offered to a parent as a choice for a character. RTST never uses flavours (Slice 129: they live here, and reach the shared engine as an <c>IVoicedAudioTransform</c>).
/// </summary>
public enum VoiceFlavour
{
    Normal,
    Small,
    Big,
    Bouncy,
    Sleepy,
    Storyteller,
    Squeaky,
    Grumpy,
    Whisper,
    Giant,

    /// <summary>A sheep's or goat's bleat (Slice 117): the voice a little higher with a faint wobble. Only the animal sound uses it; never guessed or offered.</summary>
    Bleat,

    /// <summary>A lamb's or kid's bleat: <see cref="Bleat"/>, higher.</summary>
    BleatLamb,

    /// <summary>Slice 144: a bright, quick voice a little above normal. Only the Farsi roster uses it, to give its few voices more distinct characters; never picked from the menu.</summary>
    Chirpy,

    /// <summary>Slice 144: a soft, slightly lifted, unhurried voice for a whispery little one (Farsi roster only; never picked from the menu).</summary>
    Hushed,

    /// <summary>Slice 144: a slightly low, easy voice for a calm, sleepy animal (Farsi roster only; not a young-sounding one).</summary>
    Mellow,

    /// <summary>Slice 144: a lifted, lively voice (Farsi roster only).</summary>
    Perky,

    /// <summary>Slice 144: a gentle, simple voice a touch above normal and unhurried, for a calm little one (Farsi roster only; not counted as young-sounding).</summary>
    Gentle,
}

/// <summary>Which <see cref="VoiceFlavour"/>s may be picked and which a stored cast may hold.</summary>
public static class VoiceFlavours
{
    /// <summary>The flavours a parent can pick for a character, in menu order (the narrator's Storyteller is not one).</summary>
    public static IReadOnlyList<VoiceFlavour> Pickable { get; } =
        [VoiceFlavour.Normal, VoiceFlavour.Small, VoiceFlavour.Big, VoiceFlavour.Bouncy, VoiceFlavour.Sleepy];

    /// <summary>Every flavour a storyteller character may carry and a stored cast may hold (Slice 116): all but the narrator's own Storyteller.</summary>
    public static IReadOnlyList<VoiceFlavour> Assignable { get; } =
        [.. Pickable, VoiceFlavour.Squeaky, VoiceFlavour.Grumpy, VoiceFlavour.Whisper, VoiceFlavour.Giant, VoiceFlavour.Chirpy, VoiceFlavour.Hushed, VoiceFlavour.Mellow, VoiceFlavour.Perky, VoiceFlavour.Gentle];
}
