namespace DinoReader.Core.MusicDownloads;

/// <summary>Slice 656b: a music file on the phone, with its sha256 (the packs-13 folder's files are matched by sha, whatever they are called).</summary>
public sealed record PhoneMusicFile(string Name, string Sha256);

/// <summary>
/// Slice 656b: what the queue does with the track list and the files already on the phone, pure. <see cref="Fetch"/> is the tracks to download in the order they download (decision 5),
/// <see cref="Delete"/> the files no track wants any more (decision 8), <see cref="Ready"/> the tracks already on the phone (matched by sha256).
/// </summary>
public sealed record MusicDownloadPlan(IReadOnlyList<MusicListedTrack> Fetch, IReadOnlyList<string> Delete, IReadOnlyList<MusicListedTrack> Ready)
{
	/// <summary>
	/// Plans from the track list, the files on the phone and the parent's saved order. A track is Ready when a file with its sha256 is there; the rest are fetched, the saved order first
	/// (ids it does not know are ignored), then the others in the list's own order. A file whose sha256 no track has (removed or changed) is deleted, as is a second copy of the same sha256.
	/// </summary>
	public static MusicDownloadPlan Build(IReadOnlyList<MusicListedTrack> tracks, IReadOnlyList<PhoneMusicFile> onPhone, IReadOnlyList<string>? savedOrder = null)
	{
		List<MusicListedTrack> ordered = InDownloadOrder(tracks, savedOrder);
		HashSet<string> have = new(onPhone.Select(f => f.Sha256), StringComparer.OrdinalIgnoreCase);
		HashSet<string> wanted = new(tracks.Select(t => t.Sha256), StringComparer.OrdinalIgnoreCase);
		return new MusicDownloadPlan(
			[.. ordered.Where(t => !have.Contains(t.Sha256))],
			FilesToDelete(tracks, onPhone, wanted),
			[.. ordered.Where(t => have.Contains(t.Sha256))]);
	}

	private static List<MusicListedTrack> InDownloadOrder(IReadOnlyList<MusicListedTrack> tracks, IReadOnlyList<string>? savedOrder)
	{
		List<MusicListedTrack> byList = [.. tracks.OrderBy(t => t.Order)];
		List<MusicListedTrack> first = [.. (savedOrder ?? []).Distinct().Select(id => byList.Find(t => t.Id == id)).OfType<MusicListedTrack>()];
		return [.. first, .. byList.Where(t => !first.Contains(t))];
	}

	private static List<string> FilesToDelete(IReadOnlyList<MusicListedTrack> tracks, IReadOnlyList<PhoneMusicFile> onPhone, HashSet<string> wanted)
	{
		Dictionary<string, string> kept = new(StringComparer.OrdinalIgnoreCase);
		foreach (PhoneMusicFile f in onPhone.Where(f => wanted.Contains(f.Sha256)))
		{
			bool named = tracks.Any(t => string.Equals(t.Sha256, f.Sha256, StringComparison.OrdinalIgnoreCase) && t.File == f.Name);
			if (named || !kept.ContainsKey(f.Sha256)) kept[f.Sha256] = kept.ContainsKey(f.Sha256) && !named ? kept[f.Sha256] : f.Name;
		}
		return [.. onPhone.Where(f => !wanted.Contains(f.Sha256) || kept[f.Sha256] != f.Name).Select(f => f.Name)];
	}
}
