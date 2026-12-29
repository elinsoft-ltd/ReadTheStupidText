using DinoReader.Core;
using DinoReader.Core.MusicDownloads;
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
	private const double PlaylistStatusRowHeight = 54;
	public const string TrackStatusPrefix = "MusicStatus_";
	public const string ListStatusId = "MusicListStatus";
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
	private readonly MusicDownloadQueue _queue;
	private readonly Dictionary<string, RowStatus> _rowStatus = [];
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

	public MusicSettingsPage(MusicPackStore pack, MusicDownloadQueue queue, BackgroundMusic music, MusicPreview preview, ExternalActivityGuard external, GrownUpMode grownUp)
		: base(AppResources.Music_Title)
	{
		_pack = pack;
		_queue = queue;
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
		_queue.TrackChanged += OnQueueChanged;
		_queue.PassStarted += OnPassChanged;
		_queue.PassFinished += OnPassChanged;
		_preview.Changed += OnPreviewChanged;
#if DEBUG
		MusicDownloadTestHold.Changed += OnTestHoldChanged;
#endif
		MusicSettings.Own.Clean();
		StartPreviewClock();
		RenderPack(); // Slice 656c: the tracks download from app start (MusicDownloadQueue); Slice 656d: the page shows every track of the list with its state and never starts a download
	}

	protected override void OnDisappearing()
	{
		_pack.Changed -= OnPackChanged;
		_queue.TrackChanged -= OnQueueChanged;
		_queue.PassStarted -= OnPassChanged;
		_queue.PassFinished -= OnPassChanged;
		_preview.Changed -= OnPreviewChanged;
#if DEBUG
		MusicDownloadTestHold.Changed -= OnTestHoldChanged;
#endif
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

	// The queue reports every 5% step: a row's own status line follows in place; the list is redrawn only when a track becomes playable or stops being so.
	private void OnQueueChanged(string trackId) => MainThread.BeginInvokeOnMainThread(() => RefreshRow(trackId));

	private void RefreshRow(string trackId)
	{
		if (!_rowStatus.TryGetValue(trackId, out RowStatus? row) || row is null)
		{
			return;
		}

		TrackDownloadState shown = RowStateOf(trackId);
		if (MusicRowRules.CanPlay(shown) != row.CanPlay)
		{
			RenderPack();
			UpdatePreviewBar();
			return;
		}

		if (row.Label is not null)
		{
			row.Label.Text = StatusText(shown);
		}
	}

	// One listed track's status line (null once it is on the phone) and whether it plays now.
	private sealed record RowStatus(Label? Label, bool CanPlay);

#if DEBUG
	private void OnTestHoldChanged() => MainThread.BeginInvokeOnMainThread(() =>
	{
		RenderPack();
		UpdatePreviewBar();
	});
#endif

	// Whether a track's file is on the phone (the parent's own tracks always are).
	private bool OnPhone(string trackId) => OwnMusic.IsOwn(trackId) || _pack.Installed?.ReadyIds.Contains(trackId) == true;

	// What the row shows now: on the phone, else the queue's state (a Debug test hook can stand in for it).
	private TrackDownloadState RowStateOf(string trackId)
	{
		bool onPhone = _pack.Installed?.ReadyIds.Contains(trackId) == true;
#if DEBUG
		if (!onPhone && MusicDownloadTestHold.Override(trackId) is { } fake)
		{
			return fake; // Slice 656d test hook: a fake percent for a track that is not on the phone
		}
#endif
		return MusicRowRules.Shown(onPhone, _queue.StateOf(trackId));
	}

	private static string StatusText(TrackDownloadState shown) => shown.Kind switch
	{
		TrackDownloadKind.Downloading => AppResources.Format(AppResources.Music_RowDownloading, shown.Percent),
		TrackDownloadKind.RetryLater => AppResources.Music_RowRetry,
		TrackDownloadKind.Waiting => AppResources.Music_RowWaiting,
		_ => string.Empty,
	};

	private void OnPreviewChanged() => MainThread.BeginInvokeOnMainThread(() =>
	{
		RenderPack();
		UpdatePreviewBar();
	});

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
		_rowStatus.Clear();
		MusicInstalled? installed = ListedMusic();
		bool dinos = MusicSettings.Choice == MusicChoice.DinoAndMine;
		_playlist = MusicSettings.Playlist(installed);
		bool hasTracks = _playlist.Order.Count > 0;
		if (ListCard(dinos && installed is null) is { } listCard)
		{
			_packArea.Children.Add(listCard);
		}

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

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Music] rows listed={_playlist.Order.Count} dino={_rowStatus.Count} playable={_rowStatus.Count(r => r.Value.CanPlay)}"); // Slice 656d: a device check reads what the page showed
#endif
	}

	// Slice 656d: every track of the list, on the phone or not (the track list, or the adopted old manifest); null while no list is known. Tracks not on the phone are not in ReadyIds.
	private MusicInstalled? ListedMusic() => _pack.Installed ?? (_pack.Known is { } known ? new MusicInstalled(_pack.Folder, known, new HashSet<string>(), []) : null);

	// Slice 656d: while no track list is known (a fresh phone offline, or the first read still running) there are no rows, so a card says what the page waits for: the list, or that it could not be read and is tried again.
	private Border? ListCard(bool noList)
	{
		MusicPackCard wanted = MusicDownloadQueue.CardFor(noList, false, _queue.FirstPassDone, _queue.Running);
		if (wanted == MusicPackCard.None)
		{
			return null;
		}

		var text = new Label { Text = wanted == MusicPackCard.Wait ? AppResources.Music_ListWaiting : AppResources.Music_ListFailed, FontSize = 14, TextColor = DinoTokens.Get(DinoTokens.Body), VerticalOptions = LayoutOptions.Center, AutomationId = ListStatusId };
		var line = new HorizontalStackLayout { Spacing = 10 };
		if (wanted == MusicPackCard.Wait)
		{
			line.Children.Add(new ActivityIndicator { IsRunning = true, Color = DinoTokens.Get(DinoTokens.Brand), VerticalOptions = LayoutOptions.Center, WidthRequest = 24, HeightRequest = 24 });
		}

		line.Children.Add(text);
		return Card(line);
	}

	// The queue's pass began or ended: with no list known the wait or failure card follows it (with a list the rows carry the state).
	private void OnPassChanged() => MainThread.BeginInvokeOnMainThread(() =>
	{
		if (ListedMusic() is null)
		{
			RenderPack();
			UpdatePreviewBar();
		}
	});

	// A list row's track: one of the parent's own, or one of the pack's (on the phone or not); null when it is gone.
	private MusicTrack? TrackFor(string id)
	{
		if (!OwnMusic.IsOwn(id))
		{
			return ListedMusic()?.Manifest.Tracks.FirstOrDefault(t => t.Id == id);
		}

		return MusicSettings.Own.Track(id) is { } own ? new MusicTrack(own.Id, own.Name, string.Empty, own.File, own.Seconds, string.Empty, 0) : null;
	}

	// Slice 656d (D2): "Only mine" is greyed only while no track at all is on the phone (an own track, or a Ready one of Dino's).
	private bool AnyTrackOnPhone() => MusicSettings.Own.Tracks.Count > 0 || _pack.Installed is not null;

	// "Which music": the same pill as "When a track ends".
	private VerticalStackLayout ChoiceCard()
	{
		MusicChoice choice = MusicSettings.Choice;
		var all = Segment(AppResources.Music_DinoAndMine, choice == MusicChoice.DinoAndMine, ChoiceAllId, UiSettings.MusicChoice, UiSettings.MusicChoiceOf(false), () => ChooseChoice(MusicChoice.DinoAndMine));
		var mine = Segment(AppResources.Music_OnlyMine, choice == MusicChoice.OnlyMine, ChoiceMineId, UiSettings.MusicChoice, UiSettings.MusicChoiceOf(true), () => ChooseChoice(MusicChoice.OnlyMine));
		if (!AnyTrackOnPhone())
		{
			mine.Opacity = DisabledOpacity;
			mine.IsEnabled = false;
		}

		return Pill(AppResources.Music_Which, all, mine);
	}

	private bool ChooseChoice(MusicChoice choice)
	{
		if (MusicSettings.Choice == choice || (choice == MusicChoice.OnlyMine && !AnyTrackOnPhone()))
		{
			return false;
		}

		MusicSettings.Choice = choice;
		_preview.Stop();
		_preview.DropUnlessListed(MusicSettings.Playlist(ListedMusic()).Order); // the bar follows the choice
		_music.SettingsChanged();
		RenderPack();
		UpdatePreviewBar();
		return true;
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

		Taps.AddTap(button, AddOwnAsync); // Slice 724 part D: UiUsage.Setting(MusicOwn) is called in CopyOwnAsync once a file was really added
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
			UiUsage.Setting(UiSettings.MusicOwn, UiSettings.OwnMusicChanges[0]); // Slice 724 part D: only that a file of their own was chosen, never its name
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

		_music.RemoveOwn(track.Id);
		UiUsage.Setting(UiSettings.MusicOwn, UiSettings.OwnMusicChanges[1]); // Slice 724 part D
		RenderPack();
		_preview.DropUnlessListed(_playlist!.Order);
		UpdatePreviewBar();
	});

	[System.Diagnostics.Conditional("DEBUG")]
	private static void TraceOwn(string line)
	{
		System.Diagnostics.Debug.WriteLine($"[Music] own {line}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Music] own {line}"); // Slice 619: a device check reads which branch an added file took
#endif
	}

	// "When a track ends": a small label over a white pill with two segments, the chosen one filled with the brand colour.
	private VerticalStackLayout ModeCard()
	{
		var next = Segment(AppResources.Music_ModeNext, _playlist!.Mode == MusicMode.PlayNext, ModeNextId, UiSettings.MusicMode, UiSettings.MusicModeOf(false), () => ChooseMode(MusicMode.PlayNext));
		var repeat = Segment(AppResources.Music_ModeRepeat, _playlist.Mode == MusicMode.RepeatSame, ModeRepeatId, UiSettings.MusicMode, UiSettings.MusicModeOf(true), () => ChooseMode(MusicMode.RepeatSame));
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

	private static Border Segment(string text, bool selected, string automationId, string setting, string value, Func<bool> choose)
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
		Taps.AddTap(segment, () =>
		{
			if (choose())
			{
				UiUsage.Setting(setting, value); // Slice 724 part D: the closed-list value, only when the choice changed
			}

			return Task.CompletedTask;
		});
		return segment;
	}

	private bool ChooseMode(MusicMode mode)
	{
		if (_playlist is null || _playlist.Mode == mode)
		{
			return false;
		}

		_playlist.SetMode(mode);
		Save();
		RenderPack();
		return true;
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
		Taps.AddTap(reset, () => { _playlist!.Reset(); Save(); RenderPack(); UiUsage.Setting(UiSettings.MusicPlaylist, UiSettings.Reset); return Task.CompletedTask; }); // Slice 724 part D
		return reset;
	}

	// The pack's credit lines (the Tri-Tachyon line among them), centred under the list.
	private void AddCredits(MusicInstalled installed)
	{
		foreach (string credit in _pack.Credits)
		{
			_packArea.Children.Add(new Label { Text = credit, FontSize = 11, TextColor = DinoTokens.Get(DinoTokens.Body), HorizontalTextAlignment = TextAlignment.Center });
		}
	}

	// One track: a play button (plays it even when unticked), the tick, the name, for an own track its remove button, its length and the drag handle. The playing row is tinted and its button shows a pause.
	private Grid PlaylistRow(MusicTrack track)
	{
		bool on = _playlist!.IsOn(track.Id);
		TrackDownloadState shown = OwnMusic.IsOwn(track.Id) ? TrackDownloadState.Ready : RowStateOf(track.Id);
		bool canPlay = MusicRowRules.CanPlay(shown);
		bool playing = canPlay && _preview.Track == track.Id && _preview.IsPlaying;
		var row = new Grid
		{
			HeightRequest = canPlay ? PlaylistRowHeight : PlaylistStatusRowHeight,
			ColumnSpacing = 6,
			BackgroundColor = playing ? DinoTokens.Get(DinoTokens.SelectedRow) : Colors.Transparent,
			ColumnDefinitions = [new ColumnDefinition(new GridLength(PlayButtonSize)), new ColumnDefinition(new GridLength(TickSize + 8)), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(new GridLength(SmallCellWidth))],
		};
		var line = new BoxView { HeightRequest = 1, Color = DinoTokens.Get(DinoTokens.Hairline), VerticalOptions = LayoutOptions.End, InputTransparent = true };
		row.Add(line, 0);
		Grid.SetColumnSpan(line, 6);
		row.Add(RowPlayButton(track, playing, canPlay), 0);
		row.Add(RowTick(track, on), 1);
		if (OwnMusic.IsOwn(track.Id))
		{
			row.Add(OwnName(track, on), 2);
			row.Add(RemoveButton(track), 3);
		}
		else
		{
			row.Add(DinoNameCell(track, on, shown), 2);
		}

		View length = RowLength(track, on);
		length.Opacity = canPlay ? 1 : DisabledOpacity;
		row.Add(length, 4);
		row.Add(Handle(track), 5); // Slice 656d (decision 7): the tick and the handle work on a greyed row, so the order can be set before the download is done
		return row;
	}

	// A track of the list: its name, and under it, while it is not on the phone, its state; the whole cell is greyed (the tick and the handle beside it stay as they are).
	private View DinoNameCell(MusicTrack track, bool on, TrackDownloadState shown)
	{
		bool canPlay = MusicRowRules.CanPlay(shown);
		Label name = RowName(track, on);
		if (canPlay)
		{
			_rowStatus[track.Id] = new RowStatus(null, true);
			return name;
		}

		var status = new Label { Text = StatusText(shown), FontSize = HelperSize, TextColor = DinoTokens.Get(DinoTokens.Body), LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1, AutomationId = TrackStatusPrefix + track.Id }; // readable by a flow: its text is the state
		_rowStatus[track.Id] = new RowStatus(status, false);
		return new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Opacity = DisabledOpacity, Children = { name, OwnScript.InOwnScript(status) } };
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
		Taps.AddTap(button, () => RemoveOwnAsync(track)); // Slice 724 part D: UiUsage.Setting(MusicOwn) is called in RemoveOwnAsync once the file is removed
		return button;
	}

	private Border RowPlayButton(MusicTrack track, bool playing, bool canPlay)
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
		if (!canPlay)
		{
			button.Opacity = DisabledOpacity; // Slice 656d: a track still downloading is greyed, and its play button does nothing
			button.IsEnabled = false;
		}

		Taps.AddTap(button, () => { if (canPlay) { _preview.PlayOrToggle(track.Id); } return Task.CompletedTask; }); // no-tap-count: previews a track, nothing is saved
		return button;
	}

	private Grid RowTick(MusicTrack track, bool on)
	{
		var tick = Tick(on);
		SemanticProperties.SetDescription(tick, AppResources.Format(AppResources.Music_UseTrack, track.Title));
		tick.AutomationId = TrackIdPrefix + track.Id;
		Taps.AddTap(tick, () =>
		{
			if (ToggleTrack(track.Id, !on, out bool changed) && changed)
			{
				UiUsage.Setting(UiSettings.MusicTrack, UiSettings.OnOff(!on)); // Slice 724 part D: never which track
			}

			return Task.CompletedTask;
		});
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

	private bool ToggleTrack(string id, bool on) => ToggleTrack(id, on, out _);

	// Slice 724 part D: "changed" is whether the tick really moved; a press that asks for the state the track already has is not counted.
	private bool ToggleTrack(string id, bool on, out bool changed)
	{
		changed = _playlist!.TryChangeOn(id, on);
		if (changed)
		{
			Save();
		}

		RenderPack();
		return changed;
	}

	// The "repeat the same" rows: name and length with a ring to pick one.
	private static Grid Row(MusicTrack track, Color ink, Label? status = null)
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
		if (status is not null)
		{
			name.Children.Add(status);
			row.HeightRequest = PlaylistStatusRowHeight + 6;
		}
		else
		{
			AutomationProperties.SetIsInAccessibleTree(name, false);
		}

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
		TrackDownloadState shown = OwnMusic.IsOwn(track.Id) ? TrackDownloadState.Ready : RowStateOf(track.Id);
		bool canPlay = MusicRowRules.CanPlay(shown);
		Label? status = canPlay ? null : new Label { Text = StatusText(shown), FontSize = HelperSize, TextColor = DinoTokens.Get(DinoTokens.Body), AutomationId = TrackStatusPrefix + track.Id };
		var row = Row(track, DinoTokens.Get(DinoTokens.Ink), status);
		_rowStatus[track.Id] = new RowStatus(status, canPlay);
		row.BackgroundColor = picked ? DinoTokens.Get(DinoTokens.SelectedRow) : Colors.Transparent;
		if (!canPlay)
		{
			row.Opacity = DisabledOpacity; // Slice 656d: a track not on the phone is greyed and cannot be the repeat track
			row.IsEnabled = false;
		}

		row.AutomationId = TrackIdPrefix + track.Id;
		row.Add(Radio(picked), 0);
		SemanticProperties.SetDescription(row, AppResources.Format(AppResources.Music_PickTrack, track.Title));
		Taps.AddTap(row, () =>
		{
			if (PickRepeat(track.Id))
			{
				UiUsage.Setting(UiSettings.MusicRepeatTrack, UiSettings.Picked); // Slice 724 part D: the track is never named
			}

			return Task.CompletedTask;
		});
		return row;
	}

	private bool PickRepeat(string id)
	{
		bool changed = _playlist!.TrySetRepeatTrack(id);
		if (changed)
		{
			Save();
			RenderPack();
		}

		return changed;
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
