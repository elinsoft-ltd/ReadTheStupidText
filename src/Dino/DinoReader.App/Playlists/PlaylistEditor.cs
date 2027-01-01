using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Playlists;

/// <summary>
/// Slice 598 (mock Edit): create or edit one playlist. Name, the Background music switch, "Read in this order" with its "n of m will play" line, numbered rows (cover, title, remove, drag handle; a book that is
/// not on the shelf now is greyed and dashed and still movable and removable), "Add books from the shelf" and "Save playlist". The built-in "All books on the shelf" gets the cut-down screen: only its music.
/// Nothing is written until Save; Back throws the changes away. It lives inside <see cref="PlaylistsTab"/>, so leaving the tab (the lock included) closes it.
/// </summary>
internal sealed class PlaylistEditor : ContentView
{
	private const double Radius = 16;
	private const double CoverWidth = 34;
	private const double CoverHeight = 44;
	private const double HandleSize = 40;
	private const double SkippedOpacity = 0.55;
	private const string HandlePath = "M5 8h14 M5 12h14 M5 16h14";
	private const string BrandPurple = "#5B57E8";
	private const string Dashed = "#C9C2EA";

	private readonly PlaylistStore _store;
	private readonly IStoryLibrary _library;
	private readonly IReadOnlyList<Story> _stories;
	private readonly IReadOnlyList<ShelfEntry> _shelf;
	private readonly bool _isNew;
	private readonly VerticalStackLayout _body = new() { Spacing = 12, Padding = new Thickness(0, 4, 0, 24) };
	private Playlist _draft;
	private Button? _save;
	private bool _picking;
	private string? _dragging;

	public PlaylistEditor(PlaylistStore store, IStoryLibrary library, IReadOnlyList<Story> stories, IReadOnlyList<ShelfEntry> shelf, Playlist draft, bool isNew)
	{
		_store = store;
		_library = library;
		_stories = stories;
		_shelf = shelf;
		_draft = draft;
		_isNew = isNew;
		Content = new ScrollView { Content = _body };
		Rebuild();
	}

	/// <summary>The editor is finished (saved, deleted or backed out of): the tab shows its list again.</summary>
	public event Action? Closed;

	private void Rebuild()
	{
		_body.Children.Clear();
		_body.Children.Add(Header());
		if (_draft.IsBuiltIn)
		{
			_body.Children.Add(new Label { Text = AppResources.Playlists_AllBooksNote, FontSize = 14, TextColor = DinoTokens.Get(DinoTokens.Body) });
			_body.Children.Add(MusicRow());
			_body.Children.Add(SaveButton());
			return;
		}

		_body.Children.Add(NameField());
		_body.Children.Add(MusicRow());
		_body.Children.Add(OrderSection());
		_body.Children.Add(AddBooksSection());
		_body.Children.Add(SaveButton());
		if (!_isNew)
		{
			_body.Children.Add(DeleteButton());
		}
	}

	private View Header()
	{
		var back = new Button { Text = "‹  " + AppResources.Playlists_Back, BackgroundColor = Colors.Transparent, TextColor = Color.FromArgb(BrandPurple), FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Start, AutomationId = "PlaylistEditBack" };
		UiUsage.Press(back, UiControls.Back, () => Closed?.Invoke());
		var title = new Label { Text = _draft.IsBuiltIn ? _draft.Name : AppResources.Playlists_EditTitle, FontSize = 22, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink) };
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		return new VerticalStackLayout { Spacing = 4, Children = { back, title } };
	}

	private View NameField()
	{
		var entry = new Entry { Text = _draft.Name, Placeholder = AppResources.Playlists_NameLabel, MaxLength = PlaylistRules.MaxNameLength, AutomationId = "PlaylistEditName", TextColor = DinoTokens.Get(DinoTokens.Ink) };
		entry.TextChanged += (_, e) =>
		{
			_draft = _draft with { Name = e.NewTextValue ?? string.Empty };
			RefreshSaveState();
		}; // no-tap-count: typing, not a tap
		SemanticProperties.SetDescription(entry, AppResources.Playlists_NameLabel);
		return Section(new VerticalStackLayout { Spacing = 2, Children = { SmallLabel(AppResources.Playlists_NameLabel), entry } });
	}

	private View MusicRow()
	{
		var toggle = new Switch { IsToggled = _draft.MusicOn, OnColor = Color.FromArgb(BrandPurple), VerticalOptions = LayoutOptions.Center, AutomationId = "PlaylistEditMusic" };
		toggle.Toggled += (_, e) => _draft = PlaylistRules.SetMusic(_draft, e.Value); // no-tap-count: a Switch, not a Button
		SemanticProperties.SetDescription(toggle, AppResources.Playlists_MusicSwitch);
		var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12 };
		grid.Add(TitleAndSub(AppResources.Playlists_MusicSwitch, AppResources.Playlists_MusicSwitchSub), 0);
		grid.Add(toggle, 1);
		return Section(grid);
	}

	private View OrderSection()
	{
		PlaylistCounts counts = PlaylistRules.Counts(_draft, _shelf);
		var stack = new VerticalStackLayout { Spacing = 8 };
		stack.Children.Add(new Label { Text = AppResources.Playlists_ReadOrder, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink) });
		stack.Children.Add(new Label { Text = AppResources.Format(AppResources.Playlists_WillPlay, counts.Playable, counts.Total), FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Muted), AutomationId = "PlaylistEditWillPlay" });
		int number = 1;
		foreach (PlaylistRow row in PlaylistRules.Rows(_draft, _shelf))
		{
			stack.Children.Add(BookRow(row, number++));
		}

		return stack;
	}

	private View BookRow(PlaylistRow row, int number)
	{
		bool skipped = row.State != BookPlayState.Plays;
		Story? story = _stories.FirstOrDefault(s => s.Id == row.BookId);
		string title = story?.Title ?? row.BookId;
		var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(24), new ColumnDefinition(CoverWidth), new ColumnDefinition(GridLength.Star), new ColumnDefinition(HandleSize), new ColumnDefinition(HandleSize)], ColumnSpacing = 8, Padding = new Thickness(10, 8), AutomationId = "PlaylistEditRow" + number };
		grid.Add(new Label { Text = number.ToString(System.Globalization.CultureInfo.CurrentCulture), FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Muted), VerticalOptions = LayoutOptions.Center }, 0);
		grid.Add(CoverTile(story), 1);
		grid.Add(TitleAndSub(title, row.State == BookPlayState.Skipped ? AppResources.Playlists_NotOnShelf : null), 2); // Slice 801: a closed book is on the shelf; its row is only greyed
		grid.Add(RemoveButton(row.BookId, title, number), 3);
		grid.Add(Handle(row.BookId, title), 4);
		return RowFrame(grid, skipped);
	}

	private static View RowFrame(View content, bool skipped) => new Border
	{
		Content = content,
		BackgroundColor = skipped ? Colors.Transparent : Colors.White,
		Opacity = skipped ? SkippedOpacity : 1,
		StrokeThickness = skipped ? 2 : 0,
		Stroke = Color.FromArgb(Dashed),
		StrokeDashArray = skipped ? [4, 3] : null,
		StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
	};

	private View CoverTile(Story? story)
	{
		string? file = story is null ? null : _library.TryResolveFile(story.Id, story.CoverImageFile);
		View inner = file is null ? new BoxView { Color = DinoTokens.Get(DinoTokens.Sand) } : new Image { Source = ImageSource.FromFile(file), Aspect = Aspect.AspectFill };
		return new Border { Content = inner, WidthRequest = CoverWidth, HeightRequest = CoverHeight, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 } };
	}

	// The id carries the row number, not the book id: a story id is a hash, so a flow could not name it.
	private View RemoveButton(string bookId, string title, int number)
	{
		var remove = new Button { Text = "×", FontSize = 22, BackgroundColor = Colors.Transparent, TextColor = DinoTokens.Get(DinoTokens.Muted), Padding = 0, WidthRequest = HandleSize, HeightRequest = HandleSize, AutomationId = "PlaylistEditRemove" + number };
		SemanticProperties.SetDescription(remove, AppResources.Format(AppResources.Playlists_RemoveBook, title));
		return UiUsage.Press(remove, UiControls.Delete, () =>
		{
			_draft = PlaylistRules.RemoveBook(_draft, bookId);
			Rebuild();
		});
	}

	// The handle is the drag source and the row it is dropped on is the new place. A drag that never lands changes nothing.
	private View Handle(string bookId, string title)
	{
		var handle = new Grid { WidthRequest = HandleSize, HeightRequest = HandleSize, Children = { new Label { Text = "≡", FontSize = 24, TextColor = DinoTokens.Get(DinoTokens.Muted), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } } };
		SemanticProperties.SetDescription(handle, AppResources.Format(AppResources.Playlists_MoveBook, title));
		var drag = new DragGestureRecognizer { CanDrag = true };
		drag.DragStarting += (_, _) => _dragging = bookId; // no-tap-count: a drag, not a tap
		handle.GestureRecognizers.Add(drag);
		var drop = new DropGestureRecognizer { AllowDrop = true };
		drop.Drop += (_, _) => DropOn(bookId); // no-tap-count: a drop, not a tap
		handle.GestureRecognizers.Add(drop);
		return handle;
	}

	private void DropOn(string targetId)
	{
		string? moved = _dragging;
		_dragging = null;
		int slot = _draft.BookIds.ToList().IndexOf(targetId);
		if (moved is null || slot < 0 || moved == targetId)
		{
			return;
		}

		_draft = PlaylistRules.MoveBook(_draft, moved, slot);
		Rebuild();
	}

	private View AddBooksSection()
	{
		var stack = new VerticalStackLayout { Spacing = 8 };
		var add = new Button { Text = "+  " + AppResources.Playlists_AddBooks, BackgroundColor = Colors.Transparent, TextColor = Color.FromArgb(BrandPurple), FontAttributes = FontAttributes.Bold, AutomationId = "PlaylistEditAddBooks" };
		stack.Children.Add(new Border { Content = UiUsage.Press(add, UiControls.Pick, () =>
		{
			_picking = !_picking;
			Rebuild();
		}), StrokeThickness = 2, Stroke = Color.FromArgb(Dashed), StrokeDashArray = [4, 3], StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = Radius } });
		if (_picking)
		{
			stack.Children.Add(PickList());
		}

		return stack;
	}

	private View PickList()
	{
		List<string> addable = PlaylistRules.Addable(_draft, _shelf);
		if (addable.Count == 0)
		{
			return new Label { Text = AppResources.Playlists_NothingToAdd, FontSize = 14, TextColor = DinoTokens.Get(DinoTokens.Muted) };
		}

		var list = new VerticalStackLayout { Spacing = 6 };
		foreach (string id in addable)
		{
			list.Children.Add(PickRow(id));
		}

		return list;
	}

	private View PickRow(string id)
	{
		Story? story = _stories.FirstOrDefault(s => s.Id == id);
		string title = story?.Title ?? id;
		var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(CoverWidth), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10, Padding = new Thickness(10, 8), AutomationId = "PlaylistPick" + id };
		grid.Add(CoverTile(story), 0);
		grid.Add(new Label { Text = title, FontSize = 15, TextColor = DinoTokens.Get(DinoTokens.Ink), VerticalOptions = LayoutOptions.Center }, 1);
		var hit = new Button { BackgroundColor = Colors.Transparent, Text = string.Empty, AutomationId = "PlaylistPickHit" + id };
		SemanticProperties.SetDescription(hit, title);
		grid.Add(UiUsage.Press(hit, UiControls.Pick, () =>
		{
			_draft = PlaylistRules.AddBooks(_draft, [id]);
			Rebuild();
		}));
		Grid.SetColumnSpan(hit, 2);
		return RowFrame(grid, false);
	}

	private View SaveButton()
	{
		var save = new Button { Text = AppResources.Playlists_Save, BackgroundColor = Color.FromArgb(BrandPurple), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, CornerRadius = 26, HeightRequest = 52, AutomationId = "PlaylistEditSave" };
		_save = save;
		RefreshSaveState();
		return UiUsage.Press(save, UiControls.Save, () => BackgroundWork.Run(FallbackArea.Ui, SaveAsync, FallbackReason.TapFailed));
	}

	// The Save button follows the name as it is typed, not only at Rebuild.
	private void RefreshSaveState()
	{
		if (_save is not { } save)
		{
			return;
		}

		save.IsEnabled = PlaylistRules.CanSave(_draft);
		save.Opacity = save.IsEnabled ? 1 : 0.4;
	}

	private async Task SaveAsync()
	{
		if (!PlaylistRules.CanSave(_draft))
		{
			return; // a blank name would be written and dropped on the next launch
		}

		Playlist saved = _draft.IsBuiltIn ? _draft : PlaylistRules.Rename(_draft, _draft.Name);
		if (!await TryUpdateAsync(state => Apply(state, saved)))
		{
			return; // the editor stays open with the draft, and the message told the grown-up
		}

		PlaylistLog.Write($"saved '{saved.Id}' books={saved.BookIds.Count} music={saved.MusicOn}");
		Closed?.Invoke();
	}

	// A file that cannot be written (a scan or a backup holds it, no space) leaves the saved playlists as they were and says so.
	private async Task<bool> TryUpdateAsync(Func<PlaylistState, PlaylistState> change)
	{
		try
		{
			await _store.UpdateAsync(change);
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			// no-fallback: the grown-up is told in a message and the draft stays open to save again
			PlaylistLog.Write($"save failed: {e.GetType().Name}");
			Page? page = Application.Current?.Windows.FirstOrDefault()?.Page;
			if (page is not null)
			{
				await page.DisplayAlertAsync(AppResources.Playlists_Save, AppResources.Playlists_SaveFailed, AppResources.Playlists_Cancel);
			}

			return false;
		}
	}

	private PlaylistState Apply(PlaylistState state, Playlist saved)
	{
		if (saved.IsBuiltIn)
		{
			return state with { AllBooksMusicOn = saved.MusicOn };
		}

		List<Playlist> all = [.. state.Playlists];
		int at = all.FindIndex(p => p.Id == saved.Id);
		if (at >= 0)
		{
			all[at] = saved;
		}
		else
		{
			all.Add(saved);
		}

		return state with { Playlists = all };
	}

	private View DeleteButton()
	{
		var delete = new Button { Text = AppResources.Playlists_Delete, BackgroundColor = Colors.Transparent, TextColor = Color.FromArgb("#C0392B"), FontAttributes = FontAttributes.Bold, AutomationId = "PlaylistEditDelete" };
		return UiUsage.Press(delete, UiControls.Delete, () => BackgroundWork.Run(FallbackArea.Ui, DeleteAsync, FallbackReason.TapFailed));
	}

	private async Task DeleteAsync()
	{
		Page? page = Application.Current?.Windows.FirstOrDefault()?.Page;
		if (page is null || !await page.DisplayAlertAsync(AppResources.Playlists_Delete, AppResources.Format(AppResources.Playlists_DeleteAsk, _draft.Name), AppResources.Playlists_Delete, AppResources.Playlists_Cancel))
		{
			return;
		}

		string id = _draft.Id;
		if (!await TryUpdateAsync(state => state with { Playlists = PlaylistRules.Delete(state.Playlists, id) }))
		{
			return;
		}

		PlaylistLog.Write($"deleted '{id}'");
		Closed?.Invoke();
	}

	private static View Section(View content) => new Border { Content = content, Padding = new Thickness(14, 10), BackgroundColor = Colors.White, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = Radius } };

	private static Label SmallLabel(string text) => new() { Text = text, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Muted) };

	private static View TitleAndSub(string title, string? sub)
	{
		var stack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { new Label { Text = title, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink), LineBreakMode = LineBreakMode.TailTruncation } } };
		if (sub is not null)
		{
			stack.Children.Add(new Label { Text = sub, FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Muted) });
		}

		return stack;
	}
}
