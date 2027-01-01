using System.ComponentModel;
using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 755 9a, 9b: puts a page's view into the boxes layer so that, on a turn from one picture page to another, the old page stays until the
/// new picture is loaded (or 300 ms are over) and the two change in one call. One code path for Android, iOS and Windows. The rules are Core's <see cref="PageSwap"/>.
/// One instance lives in the <see cref="ReadingSurface"/> and goes to every renderer it creates, so it outlives a relayout (9b). The old view is never moved to another parent (that would load its picture again); it takes no touch, is out of the accessibility tree
/// and is removed on the swap. The new view is drawn with Opacity 0 meanwhile: loading does not depend on opacity.
/// </summary>
public sealed class PagePictureSwap
{
	private readonly PageSwap _rules = new();
	private readonly Stopwatch _clock = Stopwatch.StartNew();
	private readonly List<(Image Image, PropertyChangedEventHandler Handler)> _watched = [];
	private View? _current;
	private View? _old;
	private Size _layout;
	private int _page;

	/// <summary>A new book: forgets the page shown and any pending swap (the next page is drawn at once). The layer is emptied by that draw.</summary>
	public void Forget()
	{
		Unwatch();
		_rules.Forget();
		_current = null;
		_old = null;
		_layout = default;
	}

	/// <summary>The reading mode changed (Slice 822): the first page drawn after it keeps the old page until its picture is there, also when the card changes size a lot.</summary>
	public void ModeChanged() => _rules.MarkModeChange();

	/// <summary>The layout that followed a mode change was adopted: the mark is spent, so a later rotation swaps at once again.</summary>
	public void ModeChangeDrawn() => _rules.EndModeChange();

	/// <summary>Empties the layer at once (a page out of range, or a page the renderer does not draw).</summary>
	public void Clear(AbsoluteLayout layer)
	{
		Unwatch();
		_rules.Finish();
		layer.Children.Clear();
		_current = null;
		_old = null;
	}

	/// <summary>Puts <paramref name="content"/> in the layer for <paramref name="page"/>. <paramref name="layout"/> is the card size the page was laid out for.</summary>
	public void Show(AbsoluteLayout layer, View content, int page, Size layout)
	{
		List<Image> images = ImagesOf(content);
		bool mine = _current is not null && layer.Children.Contains(_current);
		Unwatch();
		if (!mine)
		{
			_rules.EndModeChange(); // nothing of ours is on screen to keep
		}

		LayoutChange change = mine ? PageSwap.Classify(_layout.Width, _layout.Height, layout.Width, layout.Height) : LayoutChange.Far;
		bool keep = _rules.Begin(page, images.Count > 0, change, _clock.ElapsedMilliseconds);
		int generation = _rules.Generation;
		if (keep)
		{
			Listen(layer, images, generation); // before the add: on iOS a file picture loads inside it (Slice 755 9c)
		}

		Arrange(layer, content, keep);
		_layout = layout;
		_page = page;
		if (keep)
		{
			EndAdd(layer, generation);
		}
		else
		{
			Log(0, PageSwapReason.AtOnce);
		}
	}

	private void Arrange(AbsoluteLayout layer, View content, bool keep)
	{
		if (keep && _old is not null)
		{
			layer.Children.Remove(_current!); // a quick second turn: the page still on screen stays, the hidden one between is dropped
		}
		else if (keep)
		{
			_old = _current;
		}
		else
		{
			layer.Children.Clear();
			_old = null;
		}

		if (keep)
		{
			Retire(_old!);
			content.Opacity = 0;
		}

		_current = content;
		layer.Children.Add(content);
	}

	private static void Retire(View old)
	{
		old.InputTransparent = true;
		if (old is Layout layout)
		{
			layout.CascadeInputTransparent = true;
		}

		AutomationProperties.SetIsInAccessibleTree(old, false);
		AutomationProperties.SetExcludedWithChildren(old, true); // Slice 769 B1: the old page's words and picture too, for the 300 ms it stays; the view is removed on the swap
	}

	private void Listen(AbsoluteLayout layer, List<Image> images, int generation)
	{
		_rules.StartAdd(images.Count);
		for (int i = 0; i < images.Count; i++)
		{
			Image image = images[i];
			int number = i;
			PropertyChangedEventHandler handler = (_, e) =>
			{
				if (e.PropertyName == Image.IsLoadingProperty.PropertyName)
				{
					OnImage(layer, image, number, generation);
				}
			};
			image.PropertyChanged += handler;
			_watched.Add((image, handler));
			if (image.IsLoading)
			{
				OnImage(layer, image, number, generation);
			}
		}
	}

	// Every picture loaded during the add: swap now that it has returned, with no timer. Otherwise wait for the pictures or the limit.
	private void EndAdd(AbsoluteLayout layer, int generation)
	{
		if (_rules.EndAdd(generation) is { } reason)
		{
			Swap(layer, reason);
			return;
		}

		if (!layer.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(_rules.RemainingMilliseconds(_clock.ElapsedMilliseconds)), () => OnTick(layer, generation)))
		{
			_rules.Finish();
			Swap(layer, PageSwapReason.Limit); // no dispatcher to wait with: never hold the old page
		}
	}

	private void OnImage(AbsoluteLayout layer, Image image, int number, int generation)
	{
		if (_rules.OnPicture(generation, number, image.IsLoading) is { } reason)
		{
			Swap(layer, reason);
		}
	}

	private void OnTick(AbsoluteLayout layer, int generation)
	{
		if (_rules.Expire(generation) is { } reason)
		{
			Swap(layer, reason);
		}
	}

	// Words and picture change together: the new view shows and the old one goes in the same call.
	private void Swap(AbsoluteLayout layer, PageSwapReason reason)
	{
		Unwatch();
		if (_current is not null)
		{
			_current.Opacity = 1;
		}

		if (_old is not null)
		{
			layer.Children.Remove(_old);
			_old = null;
		}

		Log(_rules.ElapsedMilliseconds(_clock.ElapsedMilliseconds), reason);
	}

	private void Unwatch()
	{
		foreach ((Image image, PropertyChangedEventHandler handler) in _watched)
		{
			image.PropertyChanged -= handler;
		}

		_watched.Clear();
	}

	private static List<Image> ImagesOf(View root)
	{
		var found = new List<Image>();
		Collect(root, found);
		return found;
	}

	private static void Collect(IVisualTreeElement element, List<Image> found)
	{
		if (element is Image image)
		{
			found.Add(image);
			return;
		}

		foreach (IVisualTreeElement child in element.GetVisualChildren())
		{
			Collect(child, found);
		}
	}

	[Conditional("DEBUG")]
	private void Log(long milliseconds, PageSwapReason reason)
	{
#if DEBUG
		string by = reason switch { PageSwapReason.Loaded => "loaded", PageSwapReason.Limit => "limit", _ => "at-once" };
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(FormattableString.Invariant($"[Reading] page picture shown page={_page + 1} after={milliseconds} by={by}"));
#endif
	}
}
