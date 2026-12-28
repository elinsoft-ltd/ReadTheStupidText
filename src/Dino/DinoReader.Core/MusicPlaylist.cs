namespace DinoReader.Core;

/// <summary>Slice 484: what happens when a background-music track ends.</summary>
public enum MusicMode
{
	/// <summary>The next ticked track in the playlist, wrapping to the first (the default).</summary>
	PlayNext,

	/// <summary>The one chosen track again.</summary>
	RepeatSame,
}

/// <summary>
/// Slice 484: the parents' playlist rules for the background music, pure (no player, no storage). The order starts as the owner's order from the music pack; a parent can reorder it,
/// leave tracks out (at least one stays ticked), choose the one track to repeat, and switch between the two modes. Switching the mode touches neither the order nor the ticks, so switching
/// back brings the playlist back as it was. Every list a caller passes in is reconciled with the pack's tracks first: a track the pack no longer has is dropped, a new one is added at the end.
/// Slice 619: the parent's own tracks share the list and the order (a new one goes to the top). With "Only mine" every rule here sees only those; Dino's keep their places for later.
/// </summary>
public sealed class MusicPlaylist
{
	private const char Separator = ',';

	private readonly IReadOnlyList<string> _defaultOrder;
	private readonly HashSet<string> _own;
	private readonly List<string> _all;
	private readonly HashSet<string> _off;
	private readonly MusicChoice _choice;
	private string _repeatTrack;
	private HashSet<string>? _ready;

	/// <param name="defaultOrder">Dino's tracks in the owner's order; empty when the music pack is not on the phone.</param>
	/// <param name="ownTracks">The parent's own track ids, newest first.</param>
	/// <param name="readyTracks">Slice 656b: Dino's track ids already on the phone; null means all of them are. A track not ready keeps its slot and its tick but is skipped when playing.</param>
	public MusicPlaylist(IReadOnlyList<string> defaultOrder, IEnumerable<string>? savedOrder = null, IEnumerable<string>? offTracks = null, string? repeatTrack = null, MusicMode mode = MusicMode.PlayNext, IReadOnlyList<string>? ownTracks = null, MusicChoice choice = MusicChoice.DinoAndMine, IEnumerable<string>? readyTracks = null)
	{
		SetReady(readyTracks);
		_defaultOrder = defaultOrder;
		_own = [.. ownTracks ?? []];
		_choice = choice;
		_all = Reconcile(defaultOrder, savedOrder, ownTracks ?? []);
		_off = [.. (offTracks ?? []).Where(_all.Contains)];
		KeepOneTicked();
		_repeatTrack = repeatTrack is not null && _all.Contains(repeatTrack) ? repeatTrack : Order.FirstOrDefault(IsOn) ?? string.Empty;
		Mode = mode;
	}

	/// <summary>Whether a track ending plays the next one or the same one again.</summary>
	public MusicMode Mode { get; private set; }

	/// <summary>The track ids as shown, in the parents' order (ticked or not): every track, or only the parent's own with "Only mine".</summary>
	public IReadOnlyList<string> Order => [.. _all.Where(IsShown)];

	/// <summary>The order to save: the shown tracks and the hidden ones in their places.</summary>
	public IReadOnlyList<string> SavedOrder => _all;

	/// <summary>The ids of the tracks left out of the playlist, hidden ones included.</summary>
	public IReadOnlyCollection<string> OffTracks => _off;

	/// <summary>The one track "Repeat the same" plays (empty only when there are no tracks). A chosen track that is hidden or gone gives way to the first ticked one.</summary>
	public string RepeatTrack => IsShown(_repeatTrack) ? _repeatTrack : Order.FirstOrDefault(IsOn) ?? string.Empty;

	/// <summary>The chosen track to save: kept while "Only mine" hides it.</summary>
	public string SavedRepeatTrack => _repeatTrack;

	/// <summary>How many of the shown tracks are ticked.</summary>
	public int OnCount => Order.Count(IsOn);

	public bool IsOn(string id) => IsShown(id) && !_off.Contains(id);

	/// <summary>Slice 656b (decision 6): whether the track can play now: ticked, shown and on the phone (the parent's own tracks always are).</summary>
	public bool IsPlayable(string id) => IsOn(id) && IsReady(id);

	/// <summary>Slice 656b: sets which of Dino's tracks are on the phone (null: all of them). A track that arrives later plays at its saved place; order and ticks do not change.</summary>
	public void SetReady(IEnumerable<string>? readyTracks) => _ready = readyTracks is null ? null : [.. readyTracks];

	private bool IsReady(string id) => _ready is null || _own.Contains(id) || _ready.Contains(id);

	private string? FirstPlayable() => Order.FirstOrDefault(IsPlayable);

	/// <summary>Ticks or unticks a track. Refused (false) when it would leave no shown track ticked, or the id is not in the list.</summary>
	public bool TrySetOn(string id, bool on)
	{
		if (!IsShown(id))
		{
			return false;
		}

		if (on)
		{
			_off.Remove(id);
			return true;
		}

		if (_off.Contains(id))
		{
			return true;
		}

		if (OnCount <= 1)
		{
			return false; // the last ticked track cannot be switched off
		}

		_off.Add(id);
		return true;
	}

	/// <summary>Slice 724 part D: <see cref="TrySetOn"/>, but true only when the track's tick really changed (a press that asks for the state it already has, or the last ticked track, is no change).</summary>
	public bool TryChangeOn(string id, bool on)
	{
		bool was = IsOn(id);
		return TrySetOn(id, on) && IsOn(id) != was;
	}

	/// <summary>Moves the track at <paramref name="from"/> so it ends at <paramref name="to"/> (both indexes in <see cref="Order"/>); out-of-range indexes change nothing.</summary>
	public bool Move(int from, int to)
	{
		IReadOnlyList<string> shown = Order;
		if (from < 0 || from >= shown.Count || to < 0 || to >= shown.Count || from == to)
		{
			return false;
		}

		int target = _all.IndexOf(shown[to]);
		_all.Remove(shown[from]);
		_all.Insert(target, shown[from]);
		return true;
	}

	/// <summary>Chooses the track "Repeat the same" plays; false when the id is not in the list or the track is not on the phone yet (Slice 656d).</summary>
	public bool TrySetRepeatTrack(string id)
	{
		if (!IsShown(id) || !IsReady(id))
		{
			return false;
		}

		_repeatTrack = id;
		return true;
	}

	/// <summary>Switches the mode; the order, the ticks and the repeat track stay as they are.</summary>
	public void SetMode(MusicMode mode) => Mode = mode;

	/// <summary>"Reset to Dino's list": the parent's own tracks stay at the top, then Dino's in the owner's order, every track ticked. The mode and the repeat track are not part of the list and stay.</summary>
	public void Reset()
	{
		List<string> own = [.. _all.Where(_own.Contains)];
		_all.Clear();
		_all.AddRange(own);
		_all.AddRange(_defaultOrder.Distinct());
		_off.Clear();
	}

	/// <summary>The track a book starts with: the first ticked track (Play the next one) or the chosen track (Repeat the same). Null when there are no tracks.</summary>
	public string? First() => Mode == MusicMode.RepeatSame ? RepeatPlayable() : FirstPlayable();

	/// <summary>The track the preview bar names: the previewed one while the list still shows it, else the first ticked one; null when there are no tracks.</summary>
	public string? PreviewTrack(string? previewed) => previewed is not null && IsShown(previewed) ? previewed : FirstPlayable();

	/// <summary>The track after <paramref name="endedId"/> ended: the same one with Repeat the same; else the next ticked track in the order, skipping the ones left out and wrapping to the first. An id not in the list starts from the beginning.</summary>
	public string? NextAfter(string? endedId)
	{
		if (Mode == MusicMode.RepeatSame)
		{
			return RepeatPlayable();
		}

		List<string> shown = [.. Order];
		int at = endedId is null ? -1 : shown.IndexOf(endedId);
		for (int step = 1; step <= shown.Count; step++)
		{
			string candidate = shown[(at + step + shown.Count) % shown.Count];
			if (IsPlayable(candidate))
			{
				return candidate;
			}
		}

		return null;
	}

	/// <summary>The saved form of a list of ids (kept in one preference value).</summary>
	public static string Encode(IEnumerable<string> ids) => string.Join(Separator, ids);

	/// <summary>The ids in a saved value; empty for no value.</summary>
	public static IReadOnlyList<string> Decode(string? saved) => string.IsNullOrEmpty(saved) ? [] : saved.Split(Separator, StringSplitOptions.RemoveEmptyEntries);

	private bool IsShown(string id) =>
		_all.Contains(id) && (_own.Contains(id) || (_choice == MusicChoice.DinoAndMine && _defaultOrder.Contains(id)));

	// a saved state with every track left out is never kept: at least one shown track stays ticked
	private void KeepOneTicked()
	{
		IReadOnlyList<string> shown = Order;
		if (shown.Count > 0 && shown.All(_off.Contains))
		{
			_off.ExceptWith(shown);
		}
	}

	// own tracks the parent never ordered go to the top, new pack tracks to the end. Without the pack, Dino's saved ids are kept (hidden), so its order survives
	private static List<string> Reconcile(IReadOnlyList<string> defaultOrder, IEnumerable<string>? saved, IReadOnlyList<string> own)
	{
		List<string> order = [];
		foreach (string id in saved ?? [])
		{
			bool known = own.Contains(id) || (OwnMusic.IsOwn(id) ? false : defaultOrder.Count == 0 || defaultOrder.Contains(id));
			if (known && !order.Contains(id))
			{
				order.Add(id);
			}
		}

		order.InsertRange(0, [.. own.Where(id => !order.Contains(id)).Distinct()]);
		order.AddRange(defaultOrder.Where(id => !order.Contains(id)).Distinct());
		return order;
	}

	/// <summary>
	/// Slice 655: the order to save when the music pack moves to a newer version. A saved order the parent never changed (its Dino ids, those the old pack holds, are the old default order, the
	/// ones missing at the end allowed) follows the new pack's default order: its Dino slots are filled with the new default in turn, so the parent's own ids keep their places.
	/// A real reorder is returned as it was.
	/// </summary>
	public static IReadOnlyList<string> RebaseOnNewPack(IReadOnlyList<string> saved, IReadOnlyList<string> oldDefault, IReadOnlyList<string> newDefault)
	{
		bool IsOldDino(string id) => !OwnMusic.IsOwn(id) && oldDefault.Contains(id);
		List<string> dino = [.. saved.Where(IsOldDino)];
		if (!dino.SequenceEqual(oldDefault.Take(dino.Count)))
		{
			return saved;
		}

		Queue<string> next = new(newDefault);
		return [.. saved.SelectMany(id => !IsOldDino(id) ? [id] : next.TryDequeue(out string? fresh) ? [fresh] : Array.Empty<string>())];
	}

	// the chosen repeat track while it is on the phone, else the first track that can play (never waits for a download)
	private string? RepeatPlayable() => NullIfEmpty(RepeatTrack) is { } repeat && IsReady(repeat) ? repeat : FirstPlayable();

	private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;
}
