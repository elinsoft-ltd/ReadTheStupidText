using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Playlists;

/// <summary>
/// Slice 598 (mock Main): the Playlists tab of the grown-ups' corner. The "Background music list" row, the lock-screen switch (phones only, decision 22), one card per playlist (the built-in "All books on the shelf"
/// first) with a round Play button, and a dashed "New playlist". It is redrawn through one <see cref="LatestWinsQueue{TRequest}"/>, and the grown-up mode is checked again after every await.
/// </summary>
internal sealed class PlaylistsTab : ContentView, ICornerTabView
{
	public const string LockScreenCardKey = "dino.playlists.lockScreenCard";

	private const double CardRadius = 18;
	private const double IconTile = 48;
	private const double CoverWidth = 34;
	private const double CoverHeight = 44;
	private const double PlayDiameter = 52;
	private const int MaxCovers = 5;
	private const double DisabledOpacity = 0.4;
	private const string CardIdPrefix = "PlaylistCard";
	private static readonly string[] Tints = ["#DFF0DA", "#E3E0FF", "#FFE3D6", "#FFF1C9", "#D9ECFA", "#FADCEB"];
	private const string BrandPurple = "#5B57E8";
	private const string Dashed = "#C9C2EA";

	private readonly PlaylistStore _store;
	private readonly IStoryLibrary _library;
	private readonly BookSales _sales;
	private readonly ShelfAudioPacks _packs;
	private const double PagePadding = 16;
	private readonly VerticalStackLayout _body = new() { Spacing = 12, Padding = new Thickness(0, 4, 0, 24), HorizontalOptions = LayoutOptions.Center };
	private readonly ScrollView _list;
	private string? _dragging;
	private readonly LatestWinsQueue<bool> _redraw;
	private Func<IReadOnlyList<Story>> _shelf = () => [];
	private bool _appeared;
	private Page? _owner;
	private ICornerSubPage? _open;
	private bool _editorOpen;
	private Size _window;

	public PlaylistsTab(PlaylistStore store, IStoryLibrary library, BookSales sales, ShelfAudioPacks packs)
	{
		_store = store;
		_library = library;
		_sales = sales;
		_packs = packs;
		_redraw = new LatestWinsQueue<bool>((a, b) => a | b, RedrawAsync, ReportFailure);
		_list = new ScrollView { Content = _body };
		Content = _list;
	}

	/// <summary>The Play button of a card was pressed (item 4 starts the queue).</summary>
	public event Action<Playlist>? PlayRequested;

	/// <summary>The "Background music list" row was pressed.</summary>
	public event Action? MusicListRequested;

	/// <summary>The gallery gives the shelf as the grown-up sees it (in the shelf's order, lapsed books included).</summary>
	public void Attach(Func<IReadOnlyList<Story>> shelf) => _shelf = shelf;

	/// <summary>The gallery page that owns the tab: a hosted sub-page (the music list) needs it.</summary>
	public void Attach(Page owner) => _owner = owner;

	/// <summary>True while the music list page is shown in place of the playlists.</summary>
	public bool SubPageOpen => _open is not null;

	/// <summary>True while the playlist editor is shown: Back closes it first (the draft is dropped, as its own Back does).</summary>
	public bool EditorOpen => _editorOpen;

	/// <summary>Raised when the music list page opens or closes (the gallery lays the corner out again).</summary>
	public event Action? SubPageChanged;

	public void ApplyShape(double contentWidth) => _body.WidthRequest = Math.Max(0, Math.Min(contentWidth - (2 * PagePadding), SettingsLayout.MaxContentWidth));

	/// <summary>The window's size, for the hosted music page that arranges itself by it.</summary>
	public void ApplyWindow(double windowWidth, double windowHeight)
	{
		_window = new Size(windowWidth, windowHeight);
		_open?.HostShape(windowWidth, windowHeight);
	}

	public void Appearing()
	{
		_appeared = true;
		_store.Changed -= OnStoreChanged; // never twice
		_store.Changed += OnStoreChanged;
		_packs.Changed -= OnDoorsChanged;
		_packs.Changed += OnDoorsChanged; // Slice 801: a sound that landed or failed opens or closes a book, so the counts are read again
		Refresh();
		_open?.HostAppearing();
	}

	public void Disappearing()
	{
		_appeared = false;
		CloseEditor(); // an unsaved edit is dropped when the tab goes away (the lock included)
		CloseSubPage();
		_store.Changed -= OnStoreChanged;
		_packs.Changed -= OnDoorsChanged;
	}

	/// <summary>Slice 598 item 8: the music list page takes the tab's place (the same hosting path as the Settings tab's sub-pages).</summary>
	public void ShowMusic(ICornerSubPage page)
	{
		if (_open is not null || _owner is null)
		{
			return;
		}

		_open = page;
		Content = page.HostIn(_owner, CloseSubPageAsync);
		page.HostShape(_window.Width, _window.Height);
		if (_appeared)
		{
			page.HostAppearing();
		}

		PlaylistLog.Write("music list opened");
		SubPageChanged?.Invoke();
	}

	/// <summary>Back from the music list to the playlists; false when the list is showing.</summary>
	public async Task<bool> GoBackAsync()
	{
		if (_editorOpen)
		{
			CloseEditor();
			return true;
		}

		if (_open is not { } page)
		{
			return false;
		}

		await page.HostBackAsync();
		return true;
	}

	private Task CloseSubPageAsync()
	{
		CloseSubPage();
		return Task.CompletedTask;
	}

	private void CloseSubPage()
	{
		if (_open is not { } page)
		{
			return;
		}

		_open = null;
		try
		{
			page.HostDisappearing(); // the preview stops here
		}
		finally
		{
			Content = _list;
			PlaylistLog.Write("music list closed");
			SubPageChanged?.Invoke();
		}
	}

	public void Refresh() => _ = _redraw.Request(true);

	/// <summary>Opens the editor for <paramref name="playlist"/>, or for a new playlist when null (mock Edit, screen 2).</summary>
	private async Task OpenEditorAsync(Playlist? playlist)
	{
		PlaylistState? state = await _store.TryLoadAsync();
		IReadOnlyList<Story> stories = _shelf();
		if (!_appeared || state is null)
		{
			return; // the tab went away while the file loaded, or the file could not be read: an editor opened on a guess would save over it
		}

		List<ShelfEntry> shelf = ShelfOf(stories);
		Playlist draft =playlist ?? PlaylistRules.Create(string.Empty, state.Playlists, () => Guid.NewGuid().ToString("N"));
		if (playlist is { IsBuiltIn: true })
		{
			draft = state.WithBuiltIn(AppResources.Playlists_AllBooksName, shelf).First(p => p.IsBuiltIn);
		}

		var editor = new PlaylistEditor(_store, _library, stories, shelf, draft, playlist is null);
		editor.Closed += CloseEditor;
		await MainThread.InvokeOnMainThreadAsync(() =>
		{
			Content = editor;
			_editorOpen = true;
		});
		PlaylistLog.Write($"editor opened for '{draft.Id}' new={playlist is null}");
	}

	private void CloseEditor()
	{
		_editorOpen = false;
		MainThread.BeginInvokeOnMainThread(() =>
		{
			if (_open is null)
			{
				Content = _list;
			}
		});
	}

	private void OnStoreChanged() => Refresh();

	private void OnDoorsChanged(object? sender, EventArgs e) => Refresh();

	// Slice 801: a closed book is not counted as playable, and asking costs nothing: no sound is fetched and no Cancel is lifted.
	private List<ShelfEntry> ShelfOf(IReadOnlyList<Story> stories) =>
		[.. stories.Select(story => new ShelfEntry(story.Id, _sales.IsLocked(story), _packs.IsClosed(story)))];

	private async Task<bool> RedrawAsync(bool _)
	{
		PlaylistState state = await _store.LoadAsync();
		IReadOnlyList<Story> stories = _shelf();
		if (!_appeared)
		{
			return false; // the tab went away while the file loaded
		}

		await MainThread.InvokeOnMainThreadAsync(() => Build(state, stories));
		return true;
	}

	private void Build(PlaylistState state, IReadOnlyList<Story> stories)
	{
		if (!_appeared)
		{
			return;
		}

		List<ShelfEntry> shelf = ShelfOf(stories);
		_body.Children.Clear();
		_body.Children.Add(new Label { Text = AppResources.Playlists_Sub, FontSize = 14, TextColor = DinoTokens.Get(DinoTokens.Body) });
		_body.Children.Add(MusicListRow());
		if (LockScreenRowShown)
		{
			_body.Children.Add(LockScreenRow());
		}

		int index = 0;
		foreach (Playlist playlist in state.WithBuiltIn(AppResources.Playlists_AllBooksName, shelf))
		{
			_body.Children.Add(Card(playlist, shelf, stories, index++));
		}

		_body.Children.Add(NewPlaylistButton());
	}

	/// <summary>No lock-screen row on Windows (decision 22).</summary>
	private static bool LockScreenRowShown => DeviceInfo.Platform != DevicePlatform.WinUI;

	private View MusicListRow()
	{
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(16, 0), HeightRequest = 52 };
		row.Add(new IconView { Kind = IconKind.Speech, Size = 22, Color = Color.FromArgb(BrandPurple), VerticalOptions = LayoutOptions.Center }, 0);
		row.Add(new Label { Text = AppResources.Playlists_MusicList, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(BrandPurple), VerticalOptions = LayoutOptions.Center }, 1);
		row.Add(new IconView { Kind = IconKind.Chevron, Size = 14, Color = Color.FromArgb(BrandPurple), VerticalOptions = LayoutOptions.Center }, 2);
		Button hit = UiUsage.Press(Transparent(AppResources.Playlists_MusicList, "PlaylistsMusicList"), UiControls.SettingsRow, () => MusicListRequested?.Invoke());
		row.Add(hit, 0);
		Grid.SetColumnSpan(hit, 3);
		return new Border { Content = row, BackgroundColor = Color.FromArgb("#ECE7FF"), StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 26 } };
	}

	// Item 11: saved, and a playlist that plays right now redraws its lock-screen card at once (on to off removes the media card, off to on brings it back).
	private static void ApplyLockScreenCard(bool on)
	{
		Preferences.Default.Set(LockScreenCardKey, on);
		ReadAloudHost.RaiseSettingChanged();
	}

	private View LockScreenRow()
	{
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(16, 10), AutomationId = "PlaylistsLockScreenRow" };
		row.Add(new IconView { Kind = IconKind.Phone, Size = 22, Color = DinoTokens.Get(DinoTokens.Ink), VerticalOptions = LayoutOptions.Center }, 0);
		row.Add(Stack(AppResources.Playlists_LockScreenTitle, AppResources.Playlists_LockScreenSub), 1);
		var toggle = new Switch { IsToggled = Preferences.Default.Get(LockScreenCardKey, true), OnColor = Color.FromArgb(BrandPurple), VerticalOptions = LayoutOptions.Center, AutomationId = "PlaylistsLockScreenSwitch" };
		toggle.Toggled += (_, e) =>
		{
			UiUsage.Setting(UiSettings.PlaylistLockScreen, UiSettings.OnOff(e.Value)); // Slice 724 part D
			ApplyLockScreenCard(e.Value);
		};
		SemanticProperties.SetDescription(toggle, AppResources.Playlists_LockScreenTitle);
		row.Add(toggle, 2);
		return Card(row);
	}

	private View Card(Playlist playlist, IReadOnlyList<ShelfEntry> shelf, IReadOnlyList<Story> stories, int index)
	{
		PlaylistCounts counts = PlaylistRules.Counts(playlist, shelf);
		var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(14), AutomationId = CardIdPrefix + index };
		grid.Add(IconTileFor(playlist), 0);
		grid.Add(CardText(playlist, counts, stories), 1);
		grid.Add(PlayButton(playlist, counts), 2);
		Button open = UiUsage.Press(Transparent(playlist.Name, CardIdPrefix + "Open" + index), UiControls.Pick, () => BackgroundWork.Run(FallbackArea.Ui, () => OpenEditorAsync(playlist), FallbackReason.TapFailed));
		grid.Add(open, 0);
		Grid.SetColumnSpan(open, 2);
		if (!playlist.IsBuiltIn)
		{
			AllowReorder(grid, playlist.Id);
		}

		return Card(grid);
	}

	// Decision 20: a playlist card is held and dragged onto another card to move it; "All books on the shelf" stays first.
	private void AllowReorder(Grid card, string id)
	{
		var drag = new DragGestureRecognizer { CanDrag = true };
		drag.DragStarting += (_, _) =>
		{
			_dragging = id;
			_dragToken++; // a forget timer from an earlier drag must not clear this one
		};
		drag.DropCompleted += (_, _) =>
		{
			int token = _dragToken;
			Dispatcher.DispatchDelayed(DragForgetAfter, () => ForgetDrag(token));
		}; // a drag that ended outside any card leaves nothing set (the platform may send Drop and DropCompleted in either order, so the Drop gets a moment first)
		card.GestureRecognizers.Add(drag);
		var drop = new DropGestureRecognizer { AllowDrop = true };
		drop.Drop += (_, _) =>
		{
			BackgroundWork.Run(FallbackArea.Ui, () => DropOnAsync(id), FallbackReason.TapFailed);
		};
		card.GestureRecognizers.Add(drop);
	}

	private static readonly TimeSpan DragForgetAfter = TimeSpan.FromSeconds(1);

	private int _dragToken;

	private void ForgetDrag(int token)
	{
		if (token == _dragToken)
		{
			_dragging = null;
		}
	}

	private async Task DropOnAsync(string targetId)
	{
		string? moved = _dragging;
		_dragging = null;
		if (moved is null || moved == targetId)
		{
			return;
		}

		UiUsage.Tap(UiControls.Reorder); // Slice 724 part D: counted once, when the drop is on another card and the order is going to change
		await _store.UpdateAsync(state => state with { Playlists = PlaylistRules.MovePlaylist(state.Playlists, moved, state.Playlists.ToList().FindIndex(p => p.Id == targetId)) });
		PlaylistLog.Write($"moved '{moved}' onto '{targetId}'");
	}

	private View CardText(Playlist playlist, PlaylistCounts counts, IReadOnlyList<Story> stories)
	{
		var name = new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = playlist.Name, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink), LineBreakMode = LineBreakMode.TailTruncation } } };
		if (playlist.IsBuiltIn)
		{
			name.Children.Add(DefaultBadge());
		}

		string sub = playlist.IsBuiltIn && counts.Total == 0 ? AppResources.Playlists_AllBooksSub : SubLine(playlist, counts);
		return new VerticalStackLayout { Spacing = 4, Children = { name, new Label { Text = sub, FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Muted) }, Covers(playlist, stories) } };
	}

	private static string SubLine(Playlist playlist, PlaylistCounts counts)
	{
		List<string> parts = [counts.Total == 1 ? AppResources.Playlists_OneBook : AppResources.Format(AppResources.Playlists_BookCount, counts.Total)];
		if (counts.Skipped > 0)
		{
			parts.Add(AppResources.Format(AppResources.Playlists_SkippedCount, counts.Skipped));
		}

		parts.Add(playlist.MusicOn ? AppResources.Playlists_MusicOn : AppResources.Playlists_MusicOff);
		return string.Join(" · ", parts);
	}

	private View Covers(Playlist playlist, IReadOnlyList<Story> stories)
	{
		var strip = new HorizontalStackLayout { Spacing = -8, Margin = new Thickness(0, 4, 0, 0) };
		foreach (string id in playlist.BookIds.Take(MaxCovers))
		{
			Story? story = stories.FirstOrDefault(s => s.Id == id);
			strip.Children.Add(CoverTile(story));
		}

		return strip;
	}

	private View CoverTile(Story? story)
	{
		string? file = story is null ? null : _library.TryResolveFile(story.Id, story.CoverImageFile);
		View inner = file is null ? new BoxView { Color = DinoTokens.Get(DinoTokens.Sand) } : new Image { Source = ImageSource.FromFile(file), Aspect = Aspect.AspectFill };
		return new Border { Content = inner, WidthRequest = CoverWidth, HeightRequest = CoverHeight, StrokeThickness = 2, Stroke = Colors.White, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 } };
	}

	private static View IconTileFor(Playlist playlist)
	{
		Color tint = Color.FromArgb(Tints[Math.Abs(playlist.IconIndex) % Tints.Length]);
		var icon = new IconView { Kind = IconKind.TabBooks, Size = 26, Color = DinoTokens.Get(DinoTokens.Ink), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		return new Border { Content = icon, WidthRequest = IconTile, HeightRequest = IconTile, BackgroundColor = tint, StrokeThickness = 0, VerticalOptions = LayoutOptions.Start, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 } };
	}

	private static View DefaultBadge() => new Border
	{
		Content = new Label { Text = AppResources.Playlists_DefaultBadge, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#2E7D32") },
		Padding = new Thickness(8, 2),
		BackgroundColor = Color.FromArgb("#DFF0DA"),
		StrokeThickness = 0,
		VerticalOptions = LayoutOptions.Center,
		StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
	};

	private View PlayButton(Playlist playlist, PlaylistCounts counts)
	{
		var play = new Button { WidthRequest = PlayDiameter, HeightRequest = PlayDiameter, CornerRadius = (int)(PlayDiameter / 2), BackgroundColor = DinoTokens.Get(DinoTokens.Coral), Text = "▶", TextColor = Colors.White, Padding = 0, VerticalOptions = LayoutOptions.Center, AutomationId = "PlaylistPlay" + playlist.Id };
		SemanticProperties.SetDescription(play, AppResources.Format(AppResources.Playlists_PlayLabel, playlist.Name));
		play.IsEnabled = !counts.NothingToPlay;
		play.Opacity = counts.NothingToPlay ? DisabledOpacity : 1;
		return UiUsage.Press(play, UiControls.Play, () => PlayRequested?.Invoke(playlist));
	}

	private View NewPlaylistButton()
	{
		var label = new Label { Text = "+  " + AppResources.Playlists_New, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(BrandPurple), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		var grid = new Grid { HeightRequest = 56, Children = { label } };
		Button hit = UiUsage.Press(Transparent(AppResources.Playlists_New, "PlaylistsNew"), UiControls.Pick, () => BackgroundWork.Run(FallbackArea.Ui, () => OpenEditorAsync(null), FallbackReason.TapFailed));
		grid.Add(hit);
		return new Border { Content = grid, StrokeThickness = 2, Stroke = Color.FromArgb(Dashed), StrokeDashArray = [4, 3], StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = CardRadius } };
	}

	private static View Card(View content) => new Border { Content = content, BackgroundColor = Colors.White, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = CardRadius } };

	private static View Stack(string title, string sub) => new VerticalStackLayout
	{
		Spacing = 2,
		VerticalOptions = LayoutOptions.Center,
		Children =
		{
			new Label { Text = title, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink) },
			new Label { Text = sub, FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Muted) },
		},
	};

	private static Button Transparent(string description, string id)
	{
		var hit = new Button { BackgroundColor = Colors.Transparent, Text = string.Empty, AutomationId = id };
		SemanticProperties.SetDescription(hit, description);
		return hit;
	}

	private static void ReportFailure(Exception error)
	{
		PlaylistLog.Write($"redraw failed: {error}");
		DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.LayoutFailed);
	}
}
