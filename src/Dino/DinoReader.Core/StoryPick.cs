namespace DinoReader.Core;

/// <summary>
/// Slice 698 B5: the rules of the child's story-language pick, apart from where it is stored: what is read as the pick, what a save changes, and
/// when a pick is forgotten. The app's <c>StoryLanguages</c> hands it the preferences' read, write and remove; the language set is read at every call
/// (the app language and the side languages can change while the app runs).
/// </summary>
public sealed class StoryPick
{
    private readonly Func<StoryLanguageSet> _set;
    private readonly Func<string?> _read;
    private readonly Action<string> _write;
    private readonly Action _remove;

    public StoryPick(Func<StoryLanguageSet> set, Func<string?> read, Action<string> write, Action remove)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(remove);
        _set = set;
        _read = read;
        _write = write;
        _remove = remove;
    }

    /// <summary>Raised after <see cref="Set"/> really changed the effective pick, with the new language.</summary>
    public event Action<string>? Changed;

    /// <summary>The saved pick, the app language when none or when it left the set.</summary>
    public string Reading() => _set().Reading(_read());

    /// <summary>Saves <paramref name="language"/>; tells every subscriber once when the effective pick changed, nobody when it did not.</summary>
    public void Set(string language)
    {
        string before = Reading();
        _write(UiLanguage.Resolve(language));
        string after = Reading();
        if (!string.Equals(before, after, StringComparison.Ordinal))
        {
            Changed?.Invoke(after);
        }
    }

    /// <summary>Forgets the saved pick when it is not in <paramref name="set"/> (the side languages were just saved).</summary>
    public void ForgetIfLeft(StoryLanguageSet set)
    {
        if (!set.Contains(_read()))
        {
            _remove();
        }
    }
}
