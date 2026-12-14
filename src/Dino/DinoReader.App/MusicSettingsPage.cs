using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;
using Path =Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>
/// The background music list (Slice 484, redrawn for Slice 598 item 8, mock Music): opened from the "Background music list" button on the Playlists tab. One list for every playlist
/// (each playlist turns the music on or off itself): the loudness slider, what happens when a track ends (play the next one, or repeat one), the tracks (play, tick, reorder, reset)
/// and the credit lines, with a preview player at the bottom. Everything is saved at once under <see cref="MusicSettings"/>. The music pack is fetched when the page opens and the pack
/// is not there yet (a wait with its own label and a Cancel). The preview stops when the page is left and when the app goes to the background.
/// Slice 619 (mocks OwnMusic, OnlyMine): the parent's own music is added to the same list (up to <see cref="OwnMusic.MaxTracks"/> files, each with a "Yours" tag and a remove button),
/// and "Which music" picks Dino's and the parent's, or only the parent's; own tracks need no pack.
/// </summary>
public sealed partial class MusicSettingsPage : SettingsSubPage
{
	public const string LoudnessId = "MusicLoudness";
	public const string ModeNextId = "MusicModeNext";
	public const string ModeRepeatId = "MusicModeRepeat";
	public const string ResetId = "MusicReset";
	public const string TrackIdPrefix = "MusicTrack_";
	public const string TrackPlayPrefix = "MusicPlay_";
	public const string ChoiceAllId = "MusicChoiceAll";
	public const string ChoiceMineId = "MusicChoiceMine";
	public const string AddOwnId = "MusicAddOwn";
	public const string RemovePrefix = "MusicRemove_";

	private const double CardRadius = 14;
	private const double HelperSize = 12.5;
	private const double RowHeight = 46;
	private const double PlaylistRowHeight = 38;
	private const double TickSize = 22;
	private const double HandleSize = 44;
	private const double SegmentHeight = 36;
	private const double SliderHeight = 36;
	private const double MidMarkHeight = 14;
	private const double PlayButtonSize = 32;
	private const double SmallCellWidth = 36;
	private const string TickPath = "M5 12l5 5 9-10";
	private const string HandlePath = "M9 6h.01M15 6h.01M9 12h.01M15 12h.01M9 18h.01M15 18h.01";
	private const string PlayPath = "M8 5l11 7-11 7z";
	private const string PausePath = "M9 5v14M15 5v14";
	private const string VolumePath = "M11 5L6 9H2v6h4l5 4V5zM15.5 8.5a5 5 0 0 1 0 7M19 5a9 9 0 0 1 0 14";
	private const string UploadPath = "M12 16V4M7 9l5-5 5 5M5 20h14";
	private const string RemovePath = "M6 6l12 12M18 6L6 18";
	private const double AddButtonHeight = 48;
	private const double RemoveButtonSize = 28;
	private const double DisabledOpacity = 0.45;
	private static readonly Color OffTrackInk = Color.FromArgb("#8a8399");

	private readonly MusicPackStore _pack;
	private readonly BackgroundMusic _music;
	private readonly MusicPreview _preview;
	private readonly VerticalStackLayout _packArea = new() { Spacing = 10 };
	private readonly ContentView _choiceArea = new();
	private readonly ExternalActivityGuard _external;
	private readonly GrownUpMode _grownUp;
	private WaitController? _wait;
	private readonly Label _loudWord = new() { FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Body), VerticalOptions = LayoutOptions.Center };
	private MusicPlaylist? _playlist;
	private string? _dragging;
	private CancellationTokenSource? _fetch;
	private bool _failed; // the last music download failed (not cancelled, not skipped)

	public MusicSettingsPage(MusicPackStore pack, BackgroundMusic music, MusicPreview preview, ExternalActivityGuard external, GrownUpMode grownUp)
		: base(AppResources.Music_Title)
	{
		_pack = pack;
		_music = music;
		_preview = preview;
		_external = external;
		_grownUp = grownUp;
		Body.Children.Add(OwnScript.InOwnScript(new Label { Text = AppResources.Music_Subtitle, FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Body) }));
		Body.Children.Add(_choiceArea);
		Body.Children.Add(LoudnessCard());
		Body.Children.Add(_packArea);
		AddFooter(BuildPreviewBar());
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_pack.Changed += OnPackChanged;
		_preview.Changed += OnPreviewChanged;
		MusicSettings.Own.Clean();
		StartPreviewClock();
		RenderPack();
		FetchIfDinosWanted();
	}

	// Dino's pack is downloaded only while its tracks are part of the choice: "Only mine" works without it, and its wait would not show.
	private void FetchIfDinosWanted()
	{
		if (MusicSettings.Choice == MusicChoice.DinoAndMine && _pack.Installed is null)
		{
			StartFetch();
		}
	}

	protected override void OnDisappearing()
	{
		_pack.Changed -= OnPackChanged;
		_preview.Changed -= OnPreviewChanged;
		StopPreviewClock();
		_preview.Stop(); // decision 31: leaving the page stops the preview
		base.OnDisappearing();
	}

	// The pack can arrive while the page is open: the preview bar only shows once there is a list, so it is refreshed with the list.
	private void OnPackChanged() => MainThread.BeginInvokeOnMainThread(() =>
	{
		RenderPack();
		UpdatePreviewBar();
	});

	private void OnPreviewChanged() => MainThread.BeginInvokeOnMainThread(() =>
	{
		RenderPack();
		UpdatePreviewBar();
	});

	private void StartFetch() => _ = BackgroundWork.Run(FallbackArea.Pack, FetchAsync, FallbackReason.PackFailed);

	private static Border Card(View content, Thickness? padding = null) => new()
	{
		BackgroundColor = Colors.White,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = CardRadius },
		Padding = padding ?? new Thickness(14, 10),
		Content = content,
	};

	private static Label Helper(string text) => new() { Text = text, FontSize = HelperSize, TextColor = DinoTokens.Get(DinoTokens.Body) };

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
			MaximumTrackColor = Color.FromArgb("#E8E2F6"),
			ThumbColor = DinoTokens.Get(DinoTokens.Brand),
		};
		SemanticProperties.SetDescription(slider, AppResources.Music_LoudnessTitle);
		var host = new ContentView { Content = SliderWithMark(slider) };
		WireSlider(slider, host);
		ShowLoudWord(slider.Value);
		var head = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
		head.Add(OwnScript.InOwnScript(new Label { Text = AppResources.Music_LoudnessTitle, FontSize = 14, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center }), 0);
		head.Add(_loudWord, 1);
		var line = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
		line.Add(StrokeIcon(VolumePath), 0);
		line.Add(host, 1);
		return Card(new VerticalStackLayout { Spacing = 4, Children = { head, line } });
	}

	private void ShowLoudWord(double position) => _loudWord.Text = MusicPreviewRules.WordFor(position) switch
	{
		LoudnessWord.Quiet => AppResources.Music_Quiet,
		LoudnessWord.Loud => AppResources.Music_Loud,
		_ => AppResources.Music_Medium,
	};

	// The thin mark in the middle of the track is Dino's level; it sits under the slider and takes no touch.
	private static Grid SliderWithMark(Slider slider)
	{
		var mark = new BoxView { WidthRequest = 2, HeightRequest = MidMarkHeight, Color = DinoTokens.Get(DinoTokens.Muted), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		AutomationProperties.SetIsInAccessibleTree(mark, false);
		return new Grid { Children = { mark, slider } };
	}

	// The slider sits in a ContentView so the Unloaded subscription is on a MauiView, never on the slider itself (Slice 274: iOS KVO crash). The volume follows the thumb while it moves (the music and the preview alike); the choice is saved once it settles.
	private void WireSlider(Slider slider, ContentView host)
	{
		bool dragging = false;
		slider.ValueChanged += (_, e) =>
		{
			UiUsage.NoteGrownUp(); // a drag is a grown-up tap: the lock's 30 seconds start again while the thumb moves
			_music.SetLoudness(e.NewValue);
			_preview.SetLoudness(e.NewValue);
			ShowLoudWord(e.NewValue);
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

	private static Path StrokeIcon(string data, double size = 20, Color? color = null, double thickness = 1.8, Color? fill = null) => new()
	{
		Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(data)!,
		Stroke = new SolidColorBrush(color ?? DinoTokens.Get(DinoTokens.Muted)),
		Fill = new SolidColorBrush(fill ?? Colors.Transparent),
		StrokeThickness = thickness,
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		Aspect = Stretch.Uniform,
		WidthRequest = size,
		HeightRequest = size,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
		InputTransparent = true,
	};

	// The "Which music" pill, then under the loudness card: the pack's wait or failure while it is wanted and not there, the "when a track ends" card, the add button and its helper,
	// the list (or the track to repeat), and Reset and the credits of Dino's music when Dino's is in the list.
	private void RenderPack()
	{
		_choiceArea.Content = ChoiceCard();
		_packArea.Children.Clear();
		MusicInstalled? installed = _pack.Installed;
		bool dinos = MusicSettings.Choice == MusicChoice.DinoAndMine;
		if (dinos && installed is null)
		{
			AddPackState();
		}

		_playlist = MusicSettings.Playlist(installed?.Manifest);
		bool hasTracks = _playlist.Order.Count > 0;
		if (hasTracks)
		{
			_packArea.Children.Add(ModeCard());
		}

		_packArea.Children.Add(AddButton());
		_packArea.Children.Add(OwnHelper());
		if (hasTracks)
		{
			_packArea.Children.Add(_playlist.Mode == MusicMode.RepeatSame ? RepeatCard() : PlaylistCard());
		}

		if (dinos && installed is not null)
		{
			if (_playlist.Mode != MusicMode.RepeatSame)
			{
				_packArea.Children.Add(ResetLink());
			}

			AddCredits(installed);
		}
	}

	private void AddPackState()
	{
		if (_fetch is not null)
		{
			_packArea.Children.Add(WaitCard());
		}
		else if (_failed)
		{
			_packArea.Children.Add(FailedCard());
		}
	}

	// A list row's track: one of the parent's own, or one of the pack's; null when it is gone.
	private MusicTrack? TrackFor(string id)
	{
		if (!OwnMusic.IsOwn(id))
		{
			return _pack.Installed?.Track(id);
		}

		return MusicSettings.Own.Track(id) is { } own ? new MusicTrack(own.Id, own.Name, string.Empty, own.File, own.Seconds, string.Empty, 0) : null;
	}

	// "Which music": the same pill as "When a track ends". "Only mine" is greyed while there is no own track.
	private VerticalStackLayout ChoiceCard()
	{
		MusicChoice choice = MusicSettings.Choice;
		var all = Segment(AppResources.Music_DinoAndMine, choice == MusicChoice.DinoAndMine, ChoiceAllId, () => ChooseChoice(MusicChoice.DinoAndMine));
		var mine = Segment(AppResources.Music_OnlyMine, choice == MusicChoice.OnlyMine, ChoiceMineId, () => ChooseChoice(MusicChoice.OnlyMine));
		if (MusicSettings.Own.Tracks.Count == 0)
		{
			mine.Opacity = DisabledOpacity;
			mine.IsEnabled = false;
		}

		return Pill(AppResources.Music_Which, all, mine);
	}

	private Task ChooseChoice(MusicChoice choice)
	{
		if (MusicSettings.Choice == choice || (choice == MusicChoice.OnlyMine && MusicSettings.Own.Tracks.Count == 0))
		{
			return Task.CompletedTask;
		}

		MusicSettings.Choice = choice;
		_preview.Stop();
		_preview.DropUnlessListed(MusicSettings.Playlist(_pack.Installed?.Manifest).Order); // the bar follows the choice
		_music.SettingsChanged();
		FetchIfDinosWanted();

		RenderPack();
		UpdatePreviewBar();
		return Task.CompletedTask;
	}

	// "Add your own music" with "N of 5"; greyed and inert when the five are there.
	private Border AddButton()
	{
		int count = MusicSettings.Own.Tracks.Count;
		Color brand = DinoTokens.Get(DinoTokens.Brand);
		var content = new HorizontalStackLayout
		{
			Spacing = 8,
			HorizontalOptions = LayoutOptions.Center,
			Children =
			{
				StrokeIcon(UploadPath, 20, brand),
				OwnScript.InOwnScript(new Label { Text = AppResources.Music_AddOwn, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = brand, VerticalOptions = LayoutOptions.Center }),
				new Label { Text = AppResources.Format(AppResources.Music_OwnCount, count, OwnMusic.MaxTracks), FontSize = 13, TextColor = DinoTokens.Get(DinoTokens.Body), VerticalOptions = LayoutOptions.Center },
			},
		};
		var button = new Border
		{
			HeightRequest = AddButtonHeight,
			AutomationId = AddOwnId,
			BackgroundColor = Color.FromArgb("#ECE7FF"),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = CardRadius },
			Padding = new Thickness(10, 0),
			Content = content,
		};
		SemanticProperties.SetDescription(button, AppResources.Music_AddOwn);
		if (count >= OwnMusic.MaxTracks)
		{
			button.Opacity = DisabledOpacity;
			button.IsEnabled = false;
		}

		Taps.AddTap(button, AddOwnAsync); // no-tap-count: a grown-up adds a file of their own, nothing about it is counted
		return button;
	}

	private static Label OwnHelper() => OwnScript.InOwnScript(new Label { Text = AppResources.Format(AppResources.Music_OwnHelper, OwnMusic.MaxTracks), FontSize = 12, TextColor = DinoTokens.Get(DinoTokens.Body), HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, -4, 0, 0) });

	private Task AddOwnAsync() => Busy.RunAsync(async () =>
	{
		if (MusicSettings.Own.Tracks.Count >= OwnMusic.MaxTracks)
		{
			return;
		}

		try
		{
			PickedMusic? picked = await OwnMusicPicker.PickAsync(_external, AppResources.Music_AddOwn);
			if (picked is not null && _grownUp.IsGrownUp)
			{
				await CopyOwnAsync(picked);
			}
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the grown-up pressed Cancel; nothing was added
			TraceOwn("add cancelled");
		}
		catch (Exception ex)
		{
			// no-fallback: the grown-up is told the file was not added; nothing of it is kept
			TraceOwn($"add failed: {ex.GetType().Name}");
			if (_grownUp.IsGrownUp)
			{
				await AlertAsync(AppResources.Music_Title, AppResources.Music_CantPlay, AppResources.Common_Ok);
			}
		}
	});

	private async Task CopyOwnAsync(PickedMusic picked)
	{
		if (_wait is null)
		{
			WaitOverlay overlay = DinoWait.OverPage();
			AddOverlay(overlay);
			_wait = new WaitController(overlay);
		}

		// The lock waits while a cloud file is fetched and copied, as it does while the picker is open.
		OwnMusicRefusal? refusal = await LockHolds.WhileAsync("own music copy", () => _wait.RunAsync(WaitStage.GettingFile, AppResources.Music_Copying, true,
			token => Task.Run(() => MusicSettings.Own.AddAsync(picked.FileName, () => picked.Open(token), MusicPlayer.SecondsOfAsync, token), token)));
		TraceOwn($"add: {refusal?.ToString() ?? "added"}");
		if (refusal is null)
		{
			_music.SettingsChanged();
		}

		if (!_grownUp.IsGrownUp)
		{
			return;
		}

		if (refusal is { } why)
		{
			await AlertAsync(AppResources.Music_Title, RefusalLine(why), AppResources.Common_Ok);
			return;
		}

		RenderPack();
		UpdatePreviewBar();
	}

	private static string RefusalLine(OwnMusicRefusal refusal) => refusal switch
	{
		OwnMusicRefusal.Full => AppResources.Format(AppResources.Music_Full, OwnMusic.MaxTracks),
		OwnMusicRefusal.WrongKind => AppResources.Music_WrongKind,
		OwnMusicRefusal.TooBig => AppResources.Format(AppResources.Music_TooBig, OwnMusic.MaxMegabytes),
		_ => AppResources.Music_CantPlay,
	};

	private Task RemoveOwnAsync(MusicTrack track) => Busy.RunAsync(async () =>
	{
		if (_window?.Page is not { } page
			|| !await LockHolds.WhileAsync("alert", () => page.DisplayAlertAsync(AppResources.Music_RemoveAsk, track.Title, AppResources.Music_Remove, AppResources.Common_Cancel))
			|| !_grownUp.IsGrownUp)
		{
			return;
		}

		if (_preview.Track == track.Id)
		{
			_preview.Stop();
		}

		bool wasOnlyMine = MusicSettings.Choice == MusicChoice.OnlyMine;
		_music.RemoveOwn(track.Id);
		RenderPack();
		_preview.DropUnlessListed(_playlist!.Order);
		UpdatePreviewBar();
		if (wasOnlyMine)
		{
			FetchIfDinosWanted(); // removing the last own track switched back to "Dino's and mine"
		}
	});

	[System.Diagnostics.Conditional("DEBUG")]
	private static void TraceOwn(string line)
	{
		System.Diagnostics.Debug.WriteLine($"[Music] own {line}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Music] own {line}"); // Slice 619: a device check reads which branch an added file took
#endif
	}

	private Border WaitCard()
	{
		var cancel = new Label { Text = AppResources.Common_Cancel, FontSize = HelperSize, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Brand), VerticalOptions = LayoutOptions.Center };
		Taps.AddTap(cancel, () => { _fetch?.Cancel(); return Task.CompletedTask; }); // no-tap-count: stops the music download the page started
		var row = new HorizontalStackLayout { Spacing = 12, Children = { new ActivityIndicator { IsRunning = true, Color = DinoTokens.Get(DinoTokens.Brand), VerticalOptions = LayoutOptions.Center }, OwnScript.InOwnScript(Helper(AppResources.Music_Getting)), cancel } };
		return Card(row);
	}

	// The failure text only shows after a real failed try, with a Retry beside it; a pack that was never tried (a cancel) shows nothing.
	private Border FailedCard()
	{
		var retry = new Label { Text = AppResources.StoryLanguages_Retry, FontSize = HelperSize, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Brand), VerticalOptions = LayoutOptions.Center };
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

	// "When a track ends": a small label over a white pill with two segments, the chosen one filled with the brand colour.
	private VerticalStackLayout ModeCard()
	{
		var next = Segment(AppResources.Music_ModeNext, _playlist!.Mode == MusicMode.PlayNext, ModeNextId, () => ChooseMode(MusicMode.PlayNext));
		var repeat = Segment(AppResources.Music_ModeRepeat, _playlist.Mode == MusicMode.RepeatSame, ModeRepeatId, () => ChooseMode(MusicMode.RepeatSame));
		return Pill(AppResources.Music_ModeTitle, next, repeat);
	}

	// A small label over a white pill with two segments.
	private static VerticalStackLayout Pill(string title, Border first, Border second)
	{
		var segments = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 4 };
		segments.Add(first, 0);
		segments.Add(second, 1);
		var pill = Card(segments, new Thickness(4));
		return new VerticalStackLayout { Spacing = 6, Children = { OwnScript.InOwnScript(Helper(title)), pill } };
	}

	private static Border Segment(string text, bool selected, string automationId, Func<Task> choose)
	{
		var label = OwnScript.InOwnScript(new Label { Text = text, FontSize = 14, FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center, TextColor = selected ? Colors.White : DinoTokens.Get(DinoTokens.Body) });
		var segment = new Border
		{
			HeightRequest = SegmentHeight,
			AutomationId = automationId,
			BackgroundColor = selected ? DinoTokens.Get(DinoTokens.Brand) : Colors.Transparent,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 10 },
			Padding = new Thickness(6, 0),
			Content = label,
		};
		SemanticProperties.SetDescription(segment, text);
		Taps.AddTap(segment, choose); // no-tap-count: a music setting, saved at once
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

	private Border PlaylistCard()
	{
		var column = new VerticalStackLayout { Spacing = 0 };
		foreach (string id in _playlist!.Order)
		{
			if (TrackFor(id) is { } track)
			{
				column.Children.Add(PlaylistRow(track));
			}
		}

		return Card(column, new Thickness(14, 2));
	}

	// "Reset to Dino's list": a centred link under the list.
	private Label ResetLink()
	{
		var reset = new Label { Text = AppResources.Music_Reset, AutomationId = ResetId, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Brand), HorizontalOptions = LayoutOptions.Center, Padding = new Thickness(0, 6) };
		SemanticProperties.SetDescription(reset, AppResources.Music_Reset);
		Taps.AddTap(reset, () => { _playlist!.Reset(); Save(); RenderPack(); return Task.CompletedTask; }); // no-tap-count: a music setting, saved at once
		return reset;
	}

	// The pack's credit lines (the Tri-Tachyon line among them), centred under the list.
	private void AddCredits(MusicInstalled installed)
	{
		foreach (string credit in installed.Manifest.Credits)
		{
			_packArea.Children.Add(new Label { Text = credit, FontSize = 11, TextColor = DinoTokens.Get(DinoTokens.Body), HorizontalTextAlignment = TextAlignment.Center });
		}
	}

	// One track: a play button (plays it even when unticked), the tick, the name, for an own track its remove button, its length and the drag handle. The playing row is tinted and its button shows a pause.
	private Grid PlaylistRow(MusicTrack track)
	{
		bool on = _playlist!.IsOn(track.Id);
		bool playing = _preview.Track == track.Id && _preview.IsPlaying;
		var row = new Grid
		{
			HeightRequest = PlaylistRowHeight,
			ColumnSpacing = 6,
			BackgroundColor = playing ? DinoTokens.Get(DinoTokens.SelectedRow) : Colors.Transparent,
			ColumnDefinitions = [new ColumnDefinition(new GridLength(PlayButtonSize)), new ColumnDefinition(new GridLength(TickSize + 8)), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(new GridLength(SmallCellWidth))],
		};
		var line = new BoxView { HeightRequest = 1, Color = DinoTokens.Get(DinoTokens.Hairline), VerticalOptions = LayoutOptions.End, InputTransparent = true };
		row.Add(line, 0);
		Grid.SetColumnSpan(line, 6);
		row.Add(RowPlayButton(track, playing), 0);
		row.Add(RowTick(track, on), 1);
		if (OwnMusic.IsOwn(track.Id))
		{
			row.Add(OwnName(track, on), 2);
			row.Add(RemoveButton(track), 3);
		}
		else
		{
			row.Add(RowName(track, on), 2);
		}

		row.Add(RowLength(track, on), 4);
		row.Add(Handle(track), 5);
		return row;
	}

	private static Grid OwnName(MusicTrack track, bool on) => WithYoursTag(OwnScript.InOwnScript(RowName(track, on)));

	// An own track's name with the "Yours" tag right after it. The grid is not stretched, so the name takes what it needs and truncates only when the cell is full.
	private static Grid WithYoursTag(Label name)
	{
		var tag = new Border
		{
			BackgroundColor = Color.FromArgb("#FFF0EA"),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 7 },
			Padding = new Thickness(6, 1),
			VerticalOptions = LayoutOptions.Center,
			Content = new Label { Text = AppResources.Music_Yours, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#A4462A") },
		};
		var cell = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 6, HorizontalOptions = LayoutOptions.Start };
		cell.Add(name, 0);
		cell.Add(tag, 1);
		return cell;
	}

	private Border RemoveButton(MusicTrack track)
	{
		var button = new Border
		{
			WidthRequest = RemoveButtonSize,
			HeightRequest = RemoveButtonSize,
			BackgroundColor = Colors.Transparent,
			StrokeThickness = 0,
			VerticalOptions = LayoutOptions.Center,
			AutomationId = RemovePrefix + track.Id,
			Content = StrokeIcon(RemovePath, 16, DinoTokens.Get(DinoTokens.Body), 2.2),
		};
		SemanticProperties.SetDescription(button, AppResources.Format(AppResources.Music_RemoveTrack, track.Title));
		Taps.AddTap(button, () => RemoveOwnAsync(track)); // no-tap-count: a grown-up removes a file of their own, nothing about it is counted
		return button;
	}

	private Border RowPlayButton(MusicTrack track, bool playing)
	{
		Color brand = DinoTokens.Get(DinoTokens.Brand);
		var button = new Border
		{
			WidthRequest = PlayButtonSize,
			HeightRequest = PlayButtonSize,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = PlayButtonSize / 2 },
			BackgroundColor = playing ? brand : Color.FromArgb("#ECE7FF"),
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Center,
			AutomationId = TrackPlayPrefix + track.Id,
			Content = playing ? StrokeIcon(PausePath, 16, Colors.White, 2.4) : StrokeIcon(PlayPath, 14, brand, 1.8, brand),
		};
		SemanticProperties.SetDescription(button, AppResources.Format(playing ? AppResources.Music_PauseTrack : AppResources.Music_TickTrack, track.Title));
		Taps.AddTap(button, () => { _preview.PlayOrToggle(track.Id); return Task.CompletedTask; }); // no-tap-count: previews a track, nothing is saved
		return button;
	}

	private Grid RowTick(MusicTrack track, bool on)
	{
		var tick = Tick(on);
		SemanticProperties.SetDescription(tick, AppResources.Format(AppResources.Music_UseTrack, track.Title));
		tick.AutomationId = TrackIdPrefix + track.Id;
		Taps.AddTap(tick, () => ToggleTrack(track.Id, !on)); // no-tap-count: a music setting, saved at once
		return tick;
	}

	private static Label RowName(MusicTrack track, bool on)
	{
		var name = new Label { Text = track.Title, FontSize = 14, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1, VerticalOptions = LayoutOptions.Center, TextColor = on ? DinoTokens.Get(DinoTokens.Ink) : OffTrackInk };
		AutomationProperties.SetIsInAccessibleTree(name, false);
		return name;
	}

	private static Label RowLength(MusicTrack track, bool on)
	{
		var length = new Label { Text = MusicPreviewRules.Clock(track.Seconds), FontSize = 12, VerticalOptions = LayoutOptions.Center, TextColor = on ? DinoTokens.Get(DinoTokens.Body) : OffTrackInk };
		AutomationProperties.SetIsInAccessibleTree(length, false);
		return length;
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

	// The "repeat the same" rows: name and length with a ring to pick one.
	private static Grid Row(MusicTrack track, Color ink)
	{
		var row = new Grid
		{
			HeightRequest = RowHeight,
			ColumnDefinitions = [new ColumnDefinition(new GridLength(HandleSize)), new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(HandleSize))],
		};
		var title = new Label { Text = track.Title, FontSize = 14.5, TextColor = ink };
		View titleLine = title;
		if (OwnMusic.IsOwn(track.Id))
		{
			title.LineBreakMode = LineBreakMode.TailTruncation;
			title.MaxLines = 1;
			titleLine = WithYoursTag(OwnScript.InOwnScript(title));
		}

		var name = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { titleLine, new Label { Text = MusicPreviewRules.Clock(track.Seconds), FontSize = HelperSize, TextColor = ink == OffTrackInk ? ink : DinoTokens.Get(DinoTokens.Body) } } };
		AutomationProperties.SetIsInAccessibleTree(name, false);
		row.Add(name, 1);
		var line = new BoxView { HeightRequest = 1, Color = DinoTokens.Get(DinoTokens.Hairline), VerticalOptions = LayoutOptions.Start, InputTransparent = true };
		row.Add(line, 0);
		Grid.SetColumnSpan(line, 3);
		return row;
	}

	private static Grid Tick(bool on)
	{
		var box = new Border
		{
			WidthRequest = TickSize,
			HeightRequest = TickSize,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			StrokeShape = new RoundRectangle { CornerRadius = 6 },
			StrokeThickness = on ? 0 : 2,
			Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.CheckEmpty)),
			BackgroundColor = on ? DinoTokens.Get(DinoTokens.Brand) : Colors.Transparent,
			InputTransparent = true,
		};
		if (on)
		{
			box.Content = new Path { Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(TickPath)!, Stroke = new SolidColorBrush(Colors.White), StrokeThickness = 2.4, StrokeLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Aspect = Stretch.Uniform, Margin = 4 };
		}

		return new Grid { WidthRequest = TickSize + 8, Children = { box } };
	}

	// The handle is the drag source and the row is where it drops. A drag that never lands changes nothing.
	private Grid Handle(MusicTrack track)
	{
		var handle = new Grid { WidthRequest = SmallCellWidth, Children = { StrokeIcon(HandlePath, 20, null, 3) } };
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
			UpdatePreviewBar(); // "N of 10" follows the drag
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
	private Border RepeatCard()
	{
		var column = new VerticalStackLayout { Spacing = 0 };
		column.Children.Add(new Label { Text = AppResources.Music_RepeatTitle, FontSize = 15, FontAttributes = FontAttributes.Bold, Padding = new Thickness(0, 6) });
		foreach (string id in _playlist!.Order)
		{
			if (TrackFor(id) is { } track)
			{
				column.Children.Add(OwnMusic.IsOwn(track.Id) ? WithRemove(RepeatRow(track), track) : RepeatRow(track));
			}
		}

		return Card(column, new Thickness(14, 4));
	}

	// The remove button lies over the row's empty right column, beside the row and not inside it, so its tap never picks the track.
	private Grid WithRemove(Grid row, MusicTrack track)
	{
		var remove = RemoveButton(track);
		remove.HorizontalOptions = LayoutOptions.End;
		remove.Margin = new Thickness(0, 0, (HandleSize - RemoveButtonSize) / 2, 0);
		return new Grid { Children = { row, remove } };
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
