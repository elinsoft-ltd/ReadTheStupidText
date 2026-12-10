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
/// </summary>
public sealed class MusicPlaylist
{
	private const char Separator = ',';

	private readonly IReadOnlyList<string> _defaultOrder;
	private readonly List<string> _order;
	private readonly HashSet<string> _off;
	private string _repeatTrack;

	public MusicPlaylist(IReadOnlyList<string> defaultOrder, IEnumerable<string>? savedOrder = null, IEnumerable<string>? offTracks = null, string? repeatTrack = null, MusicMode mode = MusicMode.PlayNext)
	{
		_defaultOrder = defaultOrder;
		_order = Reconcile(defaultOrder, savedOrder);
		_off = [.. (offTracks ?? []).Where(_order.Contains)];
		if (_order.Count > 0 && _off.Count >= _order.Count)
		{
			_off.Clear(); // a saved state with every track left out is never kept: at least one stays ticked
		}

		_repeatTrack = repeatTrack is not null && _order.Contains(repeatTrack) ? repeatTrack : _order.FirstOrDefault() ?? string.Empty;
		Mode = mode;
	}

	/// <summary>Whether a track ending plays the next one or the same one again.</summary>
	public MusicMode Mode { get; private set; }

	/// <summary>The track ids in the parents' order (every track, ticked or not).</summary>
	public IReadOnlyList<string> Order => _order;

	/// <summary>The ids of the tracks left out of the playlist.</summary>
	public IReadOnlyCollection<string> OffTracks => _off;

	/// <summary>The one track "Repeat the same" plays (empty only when the pack has no tracks).</summary>
	public string RepeatTrack => _repeatTrack;

	/// <summary>How many tracks are ticked.</summary>
	public int OnCount => _order.Count - _off.Count;

	public bool IsOn(string id) => _order.Contains(id) && !_off.Contains(id);

	/// <summary>Ticks or unticks a track. Refused (false) when it would leave no track ticked, or the id is not in the pack.</summary>
	public bool TrySetOn(string id, bool on)
	{
		if (!_order.Contains(id))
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

	/// <summary>Moves the track at <paramref name="from"/> so it ends at <paramref name="to"/> (both indexes in <see cref="Order"/>); out-of-range indexes change nothing.</summary>
	public bool Move(int from, int to)
	{
		if (from < 0 || from >= _order.Count || to < 0 || to >= _order.Count || from == to)
		{
			return false;
		}

		string id = _order[from];
		_order.RemoveAt(from);
		_order.Insert(to, id);
		return true;
	}

	/// <summary>Chooses the track "Repeat the same" plays; false when the id is not in the pack.</summary>
	public bool TrySetRepeatTrack(string id)
	{
		if (!_order.Contains(id))
		{
			return false;
		}

		_repeatTrack = id;
		return true;
	}

	/// <summary>Switches the mode; the order, the ticks and the repeat track stay as they are.</summary>
	public void SetMode(MusicMode mode) => Mode = mode;

	/// <summary>"Reset to Dino's list": the owner's order with every track ticked. The mode and the repeat track are not part of the list and stay.</summary>
	public void Reset()
	{
		_order.Clear();
		_order.AddRange(Reconcile(_defaultOrder, null));
		_off.Clear();
	}

	/// <summary>The track a book starts with: the first ticked track (Play the next one) or the chosen track (Repeat the same). Null when the pack has no tracks.</summary>
	public string? First() => Mode == MusicMode.RepeatSame ? NullIfEmpty(_repeatTrack) : _order.FirstOrDefault(IsOn);

	/// <summary>The track after <paramref name="endedId"/> ended: the same one with Repeat the same; else the next ticked track in the order, skipping the ones left out and wrapping to the first. An id not in the list starts from the beginning.</summary>
	public string? NextAfter(string? endedId)
	{
		if (Mode == MusicMode.RepeatSame)
		{
			return NullIfEmpty(_repeatTrack);
		}

		int at = endedId is null ? -1 : _order.IndexOf(endedId);
		for (int step = 1; step <= _order.Count; step++)
		{
			string candidate = _order[(at + step + _order.Count) % _order.Count];
			if (IsOn(candidate))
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

	private static List<string> Reconcile(IReadOnlyList<string> defaultOrder, IEnumerable<string>? saved)
	{
		List<string> order = [];
		foreach (string id in saved ?? [])
		{
			if (defaultOrder.Contains(id) && !order.Contains(id))
			{
				order.Add(id);
			}
		}

		order.AddRange(defaultOrder.Where(id => !order.Contains(id)));
		return order;
	}

	private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;
}
