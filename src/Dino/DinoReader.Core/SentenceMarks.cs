namespace DinoReader.Core;

/// <summary>Where a sentence stands against the one being read.</summary>
public enum SentenceMark
{
    /// <summary>Nothing is being read.</summary>
    None,
    Read,
    Current,
    Coming,
}

/// <summary>The open book's word marks (Slice 444 B8, mock DI5): the app colours each sentence of the page from its mark.</summary>
public static class SentenceMarks
{
    /// <summary>The mark of <paramref name="sentence"/> while <paramref name="marked"/> to <paramref name="lastMarked"/> are being read (-1 marked for none; a lastMarked below marked means that one sentence).</summary>
    public static SentenceMark Of(int sentence, int marked, int lastMarked)
    {
        if (marked < 0)
        {
            return SentenceMark.None;
        }

        if (sentence < marked)
        {
            return SentenceMark.Read;
        }

        return sentence <= Math.Max(marked, lastMarked) ? SentenceMark.Current : SentenceMark.Coming;
    }

    /// <summary>The sentences to mark while <paramref name="current"/> is read: all of the parent's recording that covers it (a clip always plays from its own start), else that one sentence.</summary>
    public static (int Marked, int LastMarked) BeingRead(int current, (int First, int Last)? recorded) =>
        recorded is { } clip ? (clip.First, clip.Last) : (current, current);

    /// <summary>The first marked sentence at or after <paramref name="pageFirst"/>, for scrolling to it: a recording that began on an earlier page counts from the page's first sentence; null when nothing marked is there.</summary>
    public static int? FirstMarkedFrom(int pageFirst, int marked, int lastMarked)
    {
        int first = Math.Max(pageFirst, marked);
        return Of(first, marked, lastMarked) == SentenceMark.Current ? first : null;
    }
}
