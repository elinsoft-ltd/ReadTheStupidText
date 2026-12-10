using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>
/// The Background music sub-page of Settings (Slice 484, mock MU2): the on/off switch, the loudness slider (the middle mark is Dino's level), what happens when a track ends
/// (play the next one, or repeat one) and the playlist (tick, reorder, reset). Everything is saved at once under <see cref="MusicSettings"/>. With the switch off the controls
/// are dimmed and disabled. The music pack is fetched when the page opens and the pack is not there yet (a wait with its own label and a Cancel).
/// </summary>
public sealed class MusicSettingsPage : SettingsSubPage
{
	public const string SwitchId = "MusicSwitch";
	public const string LoudnessId = "MusicLoudness";
	public const string ModeNextId = "MusicModeNext";
	public const string ModeRepeatId = "MusicModeRepeat";
	public const string ResetId = "MusicReset";
	public const string TrackIdPrefix = "MusicTrack_";
	public const string RowId = "SettingsMusicRow";
	private const string NotePath = "M9 18V5.5l11-2V16M9 18a2.5 2.5 0 1 1-5 0a2.5 2.5 0 1 1 5 0M20 16a2.5 2.5 0 1 1-5 0a2.5 2.5 0 1 1 5 0";
	private static readonly Color TileFill = Color.FromArgb("#ECE7FF");

	private const double CardRadius = 18;
	private const double CardPadding = 14;
	private const double TitleSize = 15;
	private const double HelperSize = 12.5;
	private const double DimmedOpacity = 0.45;
	private const double RowHeight = 46;
	private const double TickSize = 22;
	private const double HandleSize = 44;
	private const double SegmentHeight = 40;
	private const double SliderHeight = 44;
	private const double MidMarkHeight = 14;
	private const string TickPath = "M5 12.5l4.5 4.5L19 7.5";
	private const string HandlePath = "M5 8h14M5 12h14M5 16h14";
	private const string ResetPath = "M3 12a9 9 0 1 0 3-6.7M3 4v5h5";
	private const string VolumeLowPath = "M11 5L6 9H2v6h4l5 4V5zM15.5 8.5a5 5 0 0 1 0 7";
	private const string VolumeHighPath = "M11 5L6 9H2v6h4l5 4V5zM15.5 8.5a5 5 0 0 1 0 7M19 5a9 9 0 0 1 0 14";
	private static readonly Color SegmentTrack = Color.FromArgb("#F3EFE6");
	private static readonly Color OffTrackInk = Color.FromArgb("#8a8399");
	private static readonly Color LinkInk = Color.FromArgb("#4a46d6");

	private readonly MusicPackStore _pack;
	private readonly BackgroundMusic _music;
	private readonly ToggleSwitch _switch;
	private readonly VerticalStackLayout _controls = new() { Spacing = 10 };
	private readonly VerticalStackLayout _packArea = new() { Spacing = 10 };
	private MusicPlaylist? _playlist;
	private string? _dragging;
	private CancellationTokenSource? _fetch;
	private bool _failed; // the last music download failed (not cancelled, not skipped)

	public MusicSettingsPage(MusicPackStore pack, BackgroundMusic music)
		: base(AppResources.Music_Title)
	{
		_pack = pack;
		_music = music;
		_switch = new ToggleSwitch { IsOn = MusicSettings.On, AccessibleName = AppResources.Music_SwitchTitle, AutomationId = SwitchId, VerticalOptions = LayoutOptions.Center };
		_switch.Toggled += (_, _) =>
		{
			UiUsage.NoteGrownUp(); // a switch is a grown-up tap: the lock's 30 seconds start again
			OnSwitched();
		}; // no-tap-count: the music's own switch, saved at once and logged by the music
		Body.Children.Add(SwitchCard());
		_controls.Children.Add(LoudnessCard());
		_controls.Children.Add(_packArea);
		Body.Children.Add(_controls);
		ApplyOn();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_pack.Changed += OnPackChanged;
		RenderPack();
		if (_pack.Installed is null && MusicSettings.On)
		{
			StartFetch();
		}
	}

	protected override void OnDisappearing()
	{
		_pack.Changed -= OnPackChanged;
		base.OnDisappearing();
	}

	private void OnPackChanged() => MainThread.BeginInvokeOnMainThread(RenderPack);

	private void OnSwitched()
	{
		MusicSettings.On = _switch.IsOn;
		ApplyOn();
		_music.SettingsChanged();
		if (_switch.IsOn && _pack.Installed is null)
		{
			RenderPack();
			StartFetch();
		}
	}

	private void StartFetch() => _ = BackgroundWork.Run(FallbackArea.Pack, FetchAsync, FallbackReason.PackFailed);

	// Off: the controls are dimmed and take no touch; nothing is lost.
	private void ApplyOn()
	{
		_controls.Opacity = _switch.IsOn ? 1 : DimmedOpacity;
		_controls.InputTransparent = !_switch.IsOn;
	}

	private static Border Card(View content) => new()
	{
		BackgroundColor = Colors.White,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = CardRadius },
		Padding = CardPadding,
		Content = content,
	};

	private static Label Title(string text) => new() { Text = text, FontSize = TitleSize, FontAttributes = FontAttributes.Bold };

	private static Label Helper(string text) => new() { Text = text, FontSize = HelperSize, TextColor = DinoTokens.Get(DinoTokens.Body) };

	private Border SwitchCard()
	{
		var text = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { OwnScript.InOwnScript(Title(AppResources.Music_SwitchTitle)), OwnScript.InOwnScript(Helper(AppResources.Music_SwitchSub)) } };
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12 };
		row.Add(text, 0);
		row.Add(_switch, 1);
		return Card(row);
	}

	private Border LoudnessCard()
	{
		var slider = new Slider
		{
			Minimum = 0,
			Maximum = 1,
			Value = MusicSettings.Loudness,
			HeightRequest = SliderHeight,
			AutomationId = LoudnessId,
			MinimumTrackColor = DinoTokens.Get(DinoTokens.Brand),
			MaximumTrackColor = DinoTokens.Get(DinoTokens.BrandTint),
			ThumbColor = DinoTokens.Get(DinoTokens.Brand),
		};
		SemanticProperties.SetDescription(slider, AppResources.Music_LoudnessTitle);
		var host = new ContentView { Content = SliderWithMark(slider) };
		WireSlider(slider, host);
		var line = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
		line.Add(StrokeIcon(VolumeLowPath), 0);
		line.Add(host, 1);
		line.Add(StrokeIcon(VolumeHighPath), 2);
		var column = new VerticalStackLayout { Spacing = 8, Children = { OwnScript.InOwnScript(Title(AppResources.Music_LoudnessTitle)), line, OwnScript.InOwnScript(Helper(AppResources.Music_LoudnessHelper)) } };
		return Card(column);
	}

	// The thin mark in the middle of the track is Dino's level; it sits under the slider and takes no touch.
	private static Grid SliderWithMark(Slider slider)
	{
		var mark = new BoxView { WidthRequest = 2, HeightRequest = MidMarkHeight, Color = DinoTokens.Get(DinoTokens.Muted), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		AutomationProperties.SetIsInAccessibleTree(mark, false);
		return new Grid { Children = { mark, slider } };
	}

	// The slider sits in a ContentView so the Unloaded subscription is on a MauiView, never on the slider itself (Slice 274: iOS KVO crash). The volume follows the thumb while it moves; the choice is saved once it settles.
	private static void WireSlider(Slider slider, ContentView host)
	{
		bool dragging = false;
		BackgroundMusic? music = null;
		slider.ValueChanged += (_, e) =>
		{
			UiUsage.NoteGrownUp(); // a drag is a grown-up tap: the lock's 30 seconds start again while the thumb moves
			music ??= IPlatformApplication.Current?.Services.GetService<BackgroundMusic>();
			music?.SetLoudness(e.NewValue);
			if (!dragging)
			{
				MusicSettings.Loudness = e.NewValue;
			}
		};
		slider.DragStarted += (_, _) => dragging = true;
		slider.DragCompleted += (_, _) =>
		{
			dragging = false;
			UiUsage.NoteGrownUp();
			MusicSettings.Loudness = slider.Value;
		};
		host.Unloaded += (_, _) =>
		{
			if (dragging)
			{
				dragging = false;
				MusicSettings.Loudness = slider.Value;
			}
		};
	}

	/// <summary>
	/// The Settings "Listening" row (Slice 484, mock MU1): a 34 px tinted tile with a note, "Background music", a line under it (the whole playlist, or the track on repeat) and On/Off with a chevron.
	/// </summary>
	internal static Grid ListRow(MusicPackStore pack, BusyGuard busy, Func<Task> open)
	{
		bool on = MusicSettings.On;
		var end = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { new Label { Text = SettingsRows.OnOff(on), FontSize = 14.5, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Muted), VerticalOptions = LayoutOptions.Center }, SettingsRows.Chevron() } };
		Grid row = SettingsRows.BuyRow(AppResources.Music_Title, on ? StateLine(pack) : null, end, open, busy, RowId);
		View text = row.Children.OfType<VerticalStackLayout>().First();
		row.Children.Remove(text);
		var tile = new Border { WidthRequest = 34, HeightRequest = 34, BackgroundColor = TileFill, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 }, VerticalOptions = LayoutOptions.Center, Content = StrokeIcon(NotePath, 18, DinoTokens.Get(DinoTokens.Brand)) };
		var wrapper = new HorizontalStackLayout { Spacing = 12, VerticalOptions = LayoutOptions.Center, Children = { tile, text } };
		AutomationProperties.SetIsInAccessibleTree(wrapper, false);
		row.Insert(0, wrapper);
		Grid.SetColumn(wrapper, 1);
		return row;
	}

	private static string? StateLine(MusicPackStore pack)
	{
		if (pack.Installed is not { } installed)
		{
			return null;
		}

		MusicPlaylist playlist = MusicSettings.Playlist(installed.Manifest);
		if (playlist.Mode == MusicMode.RepeatSame)
		{
			return installed.Track(playlist.RepeatTrack)?.Title;
		}

		return AppResources.Format(AppResources.Music_WholePlaylist, playlist.OnCount);
	}

	private static Path StrokeIcon(string data, double size = 20, Color? color = null) => new()
	{
		Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(data)!,
		Stroke = new SolidColorBrush(color ?? DinoTokens.Get(DinoTokens.Muted)),
		StrokeThickness = 1.8,
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		Aspect = Stretch.Uniform,
		WidthRequest = size,
		HeightRequest = size,
		VerticalOptions = LayoutOptions.Center,
		InputTransparent = true,
	};

	// What is under the loudness card: the pack's wait or failure while it is not there, else the "when a track ends" card and the playlist (or the track to repeat).
	private void RenderPack()
	{
		_packArea.Children.Clear();
		if (_pack.Installed is not { } installed)
		{
			_playlist = null;
			if (_fetch is not null)
			{
				_packArea.Children.Add(WaitCard());
			}
			else if (_failed)
			{
				_packArea.Children.Add(FailedCard());
			}

			return;
		}

		_playlist = MusicSettings.Playlist(installed.Manifest);
		_packArea.Children.Add(ModeCard());
		_packArea.Children.Add(_playlist.Mode == MusicMode.RepeatSame ? RepeatCard(installed) : PlaylistCard(installed));
	}

	private Border WaitCard()
	{
		var cancel = new Label { Text = AppResources.Common_Cancel, FontSize = HelperSize, FontAttributes = FontAttributes.Bold, TextColor = LinkInk, VerticalOptions = LayoutOptions.Center };
		Taps.AddTap(cancel, () => { _fetch?.Cancel(); return Task.CompletedTask; }); // no-tap-count: stops the music download the page started
		var row = new HorizontalStackLayout { Spacing = 12, Children = { new ActivityIndicator { IsRunning = true, Color = DinoTokens.Get(DinoTokens.Brand), VerticalOptions = LayoutOptions.Center }, OwnScript.InOwnScript(Helper(AppResources.Music_Getting)), cancel } };
		return Card(row);
	}

	// The failure text only shows after a real failed try, with a Retry beside it; a pack that was never tried (switch off, a cancel) shows nothing.
	private Border FailedCard()
	{
		var retry = new Label { Text = AppResources.StoryLanguages_Retry, FontSize = HelperSize, FontAttributes = FontAttributes.Bold, TextColor = LinkInk, VerticalOptions = LayoutOptions.Center };
		Taps.AddTap(retry, () => { StartFetch(); return Task.CompletedTask; }); // no-tap-count: tries the music download again
		return Card(new VerticalStackLayout { Spacing = 8, Children = { OwnScript.InOwnScript(Helper(AppResources.Music_GetFailed)), retry } });
	}

	private async Task FetchAsync()
	{
		if (_fetch is not null)
		{
			return;
		}

		_fetch = new CancellationTokenSource();
		_failed = false;
		RenderPack();
		try
		{
			MusicInstall result = await _pack.EnsureAsync(_fetch.Token);
			_failed = result is MusicInstall.Failed or MusicInstall.NotFound;
		}
		finally
		{
			_fetch.Dispose();
			_fetch = null;
			RenderPack();
		}
	}

	private Border ModeCard()
	{
		var next = Segment(AppResources.Music_ModeNext, _playlist!.Mode == MusicMode.PlayNext, ModeNextId, MusicMode.PlayNext);
		var repeat = Segment(AppResources.Music_ModeRepeat, _playlist.Mode == MusicMode.RepeatSame, ModeRepeatId, MusicMode.RepeatSame);
		var segments = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 4, Padding = 4 };
		segments.Add(next, 0);
		segments.Add(repeat, 1);
		var track = new Border { BackgroundColor = SegmentTrack, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = segments };
		return Card(new VerticalStackLayout { Spacing = 10, Children = { OwnScript.InOwnScript(Title(AppResources.Music_ModeTitle)), track } });
	}

	private Border Segment(string text, bool selected, string automationId, MusicMode mode)
	{
		var label = OwnScript.InOwnScript(new Label { Text = text, FontSize = 14, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center, TextColor = DinoTokens.Get(DinoTokens.Ink) });
		var segment = new Border
		{
			HeightRequest = SegmentHeight,
			AutomationId = automationId,
			BackgroundColor = selected ? Colors.White : Colors.Transparent,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 11 },
			Padding = new Thickness(6, 0),
			Content = label,
		};
		if (selected)
		{
			segment.Shadow = new Shadow { Brush = Brush.Black, Opacity = 0.12f, Radius = 3, Offset = new Point(0, 1) };
		}

		SemanticProperties.SetDescription(segment, text);
		Taps.AddTap(segment, () => ChooseMode(mode)); // no-tap-count: a music setting, saved at once
		return segment;
	}

	private Task ChooseMode(MusicMode mode)
	{
		if (_playlist is null || _playlist.Mode == mode)
		{
			return Task.CompletedTask;
		}

		_playlist.SetMode(mode);
		Save();
		RenderPack();
		return Task.CompletedTask;
	}

	private void Save()
	{
		if (_playlist is not null)
		{
			MusicSettings.Save(_playlist);
			_music.SettingsChanged();
		}
	}

	private Border PlaylistCard(MusicInstalled installed)
	{
		var column = new VerticalStackLayout { Spacing = 0 };
		column.Children.Add(PlaylistHeader());
		foreach (string id in _playlist!.Order)
		{
			if (installed.Track(id) is { } track)
			{
				column.Children.Add(PlaylistRow(track));
			}
		}

		return Card(column);
	}

	private Grid PlaylistHeader()
	{
		var reset = new HorizontalStackLayout { Spacing = 6, AutomationId = ResetId, VerticalOptions = LayoutOptions.Center, Children = { StrokeIcon(ResetPath, 16), new Label { Text = AppResources.Music_Reset, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = LinkInk, VerticalOptions = LayoutOptions.Center } } };
		SemanticProperties.SetDescription(reset, AppResources.Music_Reset);
		Taps.AddTap(reset, () => { _playlist!.Reset(); Save(); RenderPack(); return Task.CompletedTask; }); // no-tap-count: a music setting, saved at once
		var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 10, Padding = new Thickness(0, 0, 0, 6) };
		header.Add(OwnScript.InOwnScript(Title(AppResources.Music_PlaylistTitle)), 0);
		header.Add(reset, 1);
		return header;
	}

	private Grid PlaylistRow(MusicTrack track)
	{
		bool on = _playlist!.IsOn(track.Id);
		var row = Row(track, on ? DinoTokens.Get(DinoTokens.Ink) : OffTrackInk);
		var tick = Tick(on);
		SemanticProperties.SetDescription(tick, AppResources.Format(AppResources.Music_TickTrack, track.Title));
		tick.AutomationId = TrackIdPrefix + track.Id;
		Taps.AddTap(tick, () => ToggleTrack(track.Id, !on)); // no-tap-count: a music setting, saved at once
		row.Add(tick, 0);
		row.Add(Handle(track), 2);
		return row;
	}

	private Task ToggleTrack(string id, bool on)
	{
		if (_playlist!.TrySetOn(id, on))
		{
			Save();
		}

		RenderPack();
		return Task.CompletedTask;
	}

	private static Grid Row(MusicTrack track, Color ink)
	{
		var row = new Grid
		{
			HeightRequest = RowHeight,
			ColumnDefinitions = [new ColumnDefinition(new GridLength(HandleSize)), new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(HandleSize))],
		};
		var name = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { new Label { Text = track.Title, FontSize = 14.5, TextColor = ink }, new Label { Text = Length(track.Seconds), FontSize = HelperSize, TextColor = ink == OffTrackInk ? ink : DinoTokens.Get(DinoTokens.Body) } } };
		AutomationProperties.SetIsInAccessibleTree(name, false);
		row.Add(name, 1);
		var line = new BoxView { HeightRequest = 1, Color = DinoTokens.Get(DinoTokens.Hairline), VerticalOptions = LayoutOptions.Start, InputTransparent = true };
		row.Add(line, 0);
		Grid.SetColumnSpan(line, 3);
		return row;
	}

	private static string Length(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

	private static Grid Tick(bool on)
	{
		var box = new Border
		{
			WidthRequest = TickSize,
			HeightRequest = TickSize,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			StrokeShape = new RoundRectangle { CornerRadius = 7 },
			StrokeThickness = on ? 0 : 2,
			Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.CheckEmpty)),
			BackgroundColor = on ? DinoTokens.Get(DinoTokens.Brand) : Colors.Transparent,
			InputTransparent = true,
		};
		if (on)
		{
			box.Content = new Path { Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(TickPath)!, Stroke = new SolidColorBrush(Colors.White), StrokeThickness = 2.4, StrokeLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Aspect = Stretch.Uniform, Margin = 4 };
		}

		return new Grid { WidthRequest = HandleSize, Children = { box } };
	}

	// The handle is the drag source and the row is where it drops. A drag that never lands changes nothing.
	private Grid Handle(MusicTrack track)
	{
		var handle = new Grid { WidthRequest = HandleSize, Children = { StrokeIcon(HandlePath, 18) } };
		handle.HorizontalOptions = LayoutOptions.Center;
		SemanticProperties.SetDescription(handle, AppResources.Format(AppResources.Music_MoveTrack, track.Title));
		var drag = new DragGestureRecognizer { CanDrag = true };
		drag.DragStarting += (_, _) => _dragging = track.Id;
		handle.GestureRecognizers.Add(drag);
		var drop = new DropGestureRecognizer { AllowDrop = true };
		drop.Drop += (_, _) => DropOn(track.Id);
		handle.GestureRecognizers.Add(drop);
		return handle;
	}

	private void DropOn(string targetId)
	{
		string? moved = _dragging;
		_dragging = null;
		if (moved is null || _playlist is null)
		{
			return;
		}

		int from = IndexOf(moved);
		int to = IndexOf(targetId);
		if (from >= 0 && to >= 0 && _playlist.Move(from, to))
		{
			Save();
			RenderPack();
		}
	}

	private int IndexOf(string id)
	{
		for (int i = 0; i < _playlist!.Order.Count; i++)
		{
			if (_playlist.Order[i] == id)
			{
				return i;
			}
		}

		return -1;
	}

	// "Repeat the same": the list is a pick of one track (a ring, no ticks, no drag, no reset).
	private Border RepeatCard(MusicInstalled installed)
	{
		var column = new VerticalStackLayout { Spacing = 0 };
		column.Children.Add(new Label { Text = AppResources.Music_RepeatTitle, FontSize = TitleSize, FontAttributes = FontAttributes.Bold, Padding = new Thickness(0, 0, 0, 6) });
		foreach (string id in _playlist!.Order)
		{
			if (installed.Track(id) is { } track)
			{
				column.Children.Add(RepeatRow(track));
			}
		}

		return Card(column);
	}

	private Grid RepeatRow(MusicTrack track)
	{
		bool picked = _playlist!.RepeatTrack == track.Id;
		var row = Row(track, DinoTokens.Get(DinoTokens.Ink));
		row.BackgroundColor = picked ? DinoTokens.Get(DinoTokens.SelectedRow) : Colors.Transparent;
		row.AutomationId = TrackIdPrefix + track.Id;
		row.Add(Radio(picked), 0);
		SemanticProperties.SetDescription(row, AppResources.Format(AppResources.Music_PickTrack, track.Title));
		Taps.AddTap(row, () => PickRepeat(track.Id)); // no-tap-count: a music setting, saved at once
		return row;
	}

	private Task PickRepeat(string id)
	{
		if (_playlist!.TrySetRepeatTrack(id))
		{
			Save();
			RenderPack();
		}

		return Task.CompletedTask;
	}

	private static Grid Radio(bool picked)
	{
		var ring = new Border
		{
			WidthRequest = TickSize,
			HeightRequest = TickSize,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			StrokeShape = new RoundRectangle { CornerRadius = TickSize / 2 },
			StrokeThickness = picked ? 2.5 : 2,
			Stroke = new SolidColorBrush(picked ? DinoTokens.Get(DinoTokens.Brand) : DinoTokens.Get(DinoTokens.CheckEmpty)),
			InputTransparent = true,
		};
		if (picked)
		{
			ring.Content = new BoxView { WidthRequest = 11, HeightRequest = 11, CornerRadius = 5.5, Color = DinoTokens.Get(DinoTokens.Brand), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		}

		return new Grid { WidthRequest = HandleSize, Children = { ring } };
	}
}
