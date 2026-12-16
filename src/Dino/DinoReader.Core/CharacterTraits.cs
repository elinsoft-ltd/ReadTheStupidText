using Sirous.Reading.Domain.Reading;

namespace DinoReader.Core;

/// <summary>How old a character is (Slice 156, Decision 161). A closed set: a book's author picks one.</summary>
public enum CharacterAge
{
    Baby,
    Child,
    Young,
    Adult,
    Old,
}

/// <summary>What a character is when it is not an animal that has a sound (Slice 156): a person or a fantasy kind. An animal story character's kind is its <see cref="CastMember.Animal"/> (Slice 152), never a second field here;
/// <see cref="Fox"/> is the one animal with no sound word (<see cref="AnimalKind"/> has none), so a fox needs a kind.</summary>
public enum CharacterBeing
{
    Person,
    Pirate,
    Knight,
    Jester,
    Troll,
    Giant,
    Dragon,
    Fairy,
    Witch,
    Robot,
    Fox,
}

/// <summary>How a character's voice should sound (Slice 156): plain words, so an author can say "a squawky seagull" without naming an engine voice.</summary>
public enum VoiceQuality
{
    Squawky,
    Squeaky,
    Bouncy,
    Gruff,
    Soft,
    Booming,
    Sleepy,
    Sly,
    Bold,
    Warm,
    Whispery,
    Bright,
}

/// <summary>
/// A character's traits as a book's author states them (Slice 156, Decision 161): <see cref="Age"/>, what it is
/// (<see cref="Being"/>, null for an animal, whose kind is <see cref="CastMember.Animal"/>) and its <see cref="Qualities"/>. The gender is the cast member's own. Every part is optional, so
/// <c>schemaVersion</c> stays 1.
/// </summary>
public sealed record CharacterTraits(CharacterAge? Age = null, CharacterBeing? Being = null, IReadOnlyList<VoiceQuality>? Qualities = null)
{
    /// <summary>Equal when the age, kind and the qualities (in order) are equal, so a stored cast compares by value.</summary>
    public bool Equals(CharacterTraits? other) =>
        other is not null && Age == other.Age && Being == other.Being && (Qualities ?? []).SequenceEqual(other.Qualities ?? []);

    public override int GetHashCode() => HashCode.Combine(Age, Being, (Qualities ?? []).Count);
}
