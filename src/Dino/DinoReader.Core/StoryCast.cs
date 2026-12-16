using Sirous.Reading.Domain.Reading;

namespace DinoReader.Core;

/// <summary>What a book's author decided for a character (Slice 156): the suggested roster id and the traits.</summary>
public sealed record AuthoredVoice(string? SuggestedVoice, CharacterTraits? Traits);

/// <summary>Turns a story's characters into stored cast members and resolves their attribution. Dino's audio is pre-made (Slice 246), so a member carries no engine voice.</summary>
public static class StoryCast
{
    /// <summary>
    /// One member per character, with no voice and no flavour (a book is read from its pre-made clips, Slice 663). A character a grown-up
    /// edited stays edited. The animal setting (Slice 125) is kept from the stored member; <paramref name="animals"/> names the animals a book's builder decided for characters that have none stored.
    /// </summary>
    public static IReadOnlyList<CastMember> ToMembers(
        IReadOnlyList<Character> characters, IReadOnlyList<CastMember>? stored = null,
        IReadOnlyDictionary<string, AnimalKind>? animals = null,
        IReadOnlyDictionary<string, AuthoredVoice>? authored = null) =>
        characters
            .Select(c => (new CastMember(c.Id, c.Name, c.Gender, string.Empty, WasEdited(stored, c.Id))
                with { Animal = AnimalOf(stored, animals, c.Id), NotAnimal = NotAnimalIn(stored, c.Id) })
                .WithAuthored(StoredAuthored(stored, c.Id) ?? (authored is not null && authored.TryGetValue(c.Id, out AuthoredVoice? a) ? a : null)))
            .ToList();

    // The book's suggestion and traits stay with the member whatever voice the caster gave it (Slice 156): they are book data, like the animal.
    private static AuthoredVoice? StoredAuthored(IReadOnlyList<CastMember>? stored, string characterId) =>
        stored?.FirstOrDefault(m => m.CharacterId == characterId) is { HasAuthoredVoice: true } m ? new AuthoredVoice(m.SuggestedVoice, m.Traits) : null;

    private static CastMember WithAuthored(this CastMember member, AuthoredVoice? authored) =>
        authored is null ? member : member with { SuggestedVoice = authored.SuggestedVoice, Traits = authored.Traits };

    private static AnimalKind? AnimalOf(IReadOnlyList<CastMember>? stored, IReadOnlyDictionary<string, AnimalKind>? animals, string characterId)
    {
        return stored?.FirstOrDefault(m => m.CharacterId == characterId)?.Animal
            ?? (animals is not null && animals.TryGetValue(characterId, out AnimalKind kind) ? kind : null);
    }

    private static bool NotAnimalIn(IReadOnlyList<CastMember>? stored, string characterId)
    {
        return stored?.Any(m => m.CharacterId == characterId && m.NotAnimal) == true;
    }

    private static bool WasEdited(IReadOnlyList<CastMember>? stored, string characterId) =>
        stored?.Any(m => m.CharacterId == characterId && m.Edited) == true;

    /// <summary>
    /// The attribution as the story reads it: an edited character's stored gender in place of the guessed one, so a recast keeps it. So does a character whose book described it (traits, Slice 156) with a known gender: that
    /// is the author's decision. A bare voice suggestion decides nothing about gender.
    /// Merges a book saved before Slice 151 are ignored: those names have their own voices again.
    /// </summary>
    public static AttributionResult Resolve(AttributionResult raw, IReadOnlyList<CastMember> stored)
    {
        var edited = stored.Where(m => m.Edited || (m.Traits is not null && m.Gender != Gender.Unknown)).DistinctBy(m => m.CharacterId).ToDictionary(m => m.CharacterId, m => m.Gender);
        return raw with
        {
            Characters = raw.Characters.Select(c => edited.TryGetValue(c.Id, out Gender g) ? c with { Gender = g } : c).ToList(),
        };
    }
}
