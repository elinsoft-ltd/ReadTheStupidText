using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Stories the tests start from.</summary>
internal static class TestStories
{
    /// <summary>An English story with no title, page or cast; a test adds what it needs with <c>with</c>.</summary>
    public static Story Empty(string id) =>
        new(id, string.Empty, "en", DateTimeOffset.UnixEpoch, [], [], CoverStyle.FirstPage, 0, string.Empty, TranslateToMyLanguage: true);
}
