namespace DinoReader.Core;

/// <summary>
/// Slice 754 B: the purchase proof of a request for a book's files. The book is looked up in the known listing (the live one, else the saved one the shop shows while the list cannot load),
/// and settings that were never read count as "books are sold" (<see cref="BookAccess.AssumeSold"/>): the Worker ignores a proof while it sells nothing. Pure.
/// </summary>
public static class StoreFileProof
{
    /// <summary>The proof header for <paramref name="uri"/>, or null when it is not a book's file, no listing names the book, the book is not sold or no proof is held.</summary>
    /// <param name="uri">The request's address.</param>
    /// <param name="listed">The known listing's entry for a book id; asked only for a book's file.</param>
    /// <param name="configKnown">Whether the remote settings have been read.</param>
    /// <param name="paidBooksOn">Whether they say books are sold.</param>
    /// <param name="proofs">The proofs held, by product id.</param>
    /// <param name="store">The store that issued them.</param>
    public static string? HeaderFor(Uri uri, Func<string, StoreItem?> listed, bool configKnown, bool paidBooksOn, IReadOnlyDictionary<string, string> proofs, string store) =>
        BookIdOf(uri) is { } id && listed(id) is { } item
            ? BookAccess.ProofHeader(BookAccess.AssumeSold(configKnown, paidBooksOn), item, proofs, store)
            : null;

    // /api/stories/<id>/download|audio|listen
    private static string? BookIdOf(Uri uri)
    {
        string[] parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 4 && parts[3] is "download" or "audio" or "listen" ? parts[2] : null;
    }
}
