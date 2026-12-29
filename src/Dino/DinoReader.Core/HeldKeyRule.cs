namespace DinoReader.Core;

/// <summary>
/// Slice 750 P2 (Windows): whether the keyboard hook swallows a key event. A repeat of a one-shot key (Space, Enter, Esc, the context key, Right on Settings) never acts on a page, whether or not the router used the first
/// press: an Enter that only pressed a focused button was not used, and its repeats would otherwise act on the next page (a held Enter on Continue of the listen step pressed Record on the voice step). A text field keeps its
/// key repeat, unless the router used the first press there.
/// </summary>
public static class HeldKeyRule
{
    public static bool SwallowRepeat(bool isRepeat, bool oneShot, bool usedByRouter, bool textFieldFocused) =>
        isRepeat && oneShot && (usedByRouter || !textFieldFocused);
}
