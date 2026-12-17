using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Dispatching;

namespace DinoReader;

/// <summary>
/// Slice 598 item 8: the preview player under the music list (decisions 24-31): the track's name and "Preview · N of 10", a draggable bar with elapsed and total time, and previous,
/// back 10 s, play and pause, ahead 10 s and next. A 250 ms clock moves the bar while the page is up; it stops with the page, and so does the preview.
/// </summary>
public sealed partial class MusicSettingsPage
{
	public const string PreviewBarId = "MusicPreviewBar";
	public const string PreviewPlayId = "MusicPreviewPlay";
	public const string PreviewPreviousId = "MusicPreviewPrevious";
	public const string PreviewNextId = "MusicPreviewNext";
	public const string PreviewBackId = "MusicPreviewBack";
	public const string PreviewAheadId = "MusicPreviewAhead";
	public const string PreviewSliderId = "MusicPreviewSlider";
	public const string PreviewTitleId = "MusicPreviewTitle";

	private const double SmallButton = 44;
	private const double BigButton = 52;
	private const string PreviousPath = "M18 5l-9 7 9 7zM6 5v14";
	private const string NextPath = "M6 5l9 7-9 7zM18 5v14";
	private const string BackTenPath = "M4 12a8 8 0 1 0 2.5-5.8M4 4v4h4";
	private const string AheadTenPath = "M20 12a8 8 0 1 1-2.5-5.8M20 4v4h-4";
	private static readonly TimeSpan ClockStep = TimeSpan.FromMilliseconds(250);

	private readonly Label _previewTitle = new() { FontSize = 14, FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1, VerticalOptions = LayoutOptions.Center, AutomationId = PreviewTitleId };
	private readonly Label _previewPlace = new() { FontSize = 12, TextColor = DinoTokens.Get(DinoTokens.Body), VerticalOptions = LayoutOptions.Center };
	private readonly Label _elapsed = new() { FontSize = 12, TextColor = DinoTokens.Get(DinoTokens.Body), VerticalOptions = LayoutOptions.Center };
	private readonly Label _total = new() { FontSize = 12, TextColor = DinoTokens.Get(DinoTokens.Body), VerticalOptions = LayoutOptions.Center };
	private readonly Slider _bar = new() { Minimum = 0, Maximum = 1, AutomationId = PreviewSliderId, MinimumTrackColor = DinoTokens.Get(DinoTokens.Brand), MaximumTrackColor = Color.FromArgb("#E8E2F6"), ThumbColor = DinoTokens.Get(DinoTokens.Brand) };
	private readonly Border _playButton = new() { AutomationId = PreviewPlayId };
	private Border? _previewBar;
	private IDispatcherTimer? _clock;
	private Window? _window;
	private bool _scrubbing;

	private Border BuildPreviewBar()
	{
		_bar.DragStarted += (_, _) => _scrubbing = true;
		_bar.DragCompleted += (_, _) =>
		{
			_scrubbing = false;
			_preview.SeekFraction(_bar.Value); // no-tap-count: moves the preview only, nothing is saved
		};
		SemanticProperties.SetDescription(_bar, AppResources.Music_Title);
		var titleRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
		titleRow.Add(_previewTitle, 0);
		titleRow.Add(_previewPlace, 1);
		var barRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
		barRow.Add(_elapsed, 0);
		barRow.Add(_bar, 1);
		barRow.Add(_total, 2);
		_previewBar = new Border
		{
			AutomationId = PreviewBarId,
			IsVisible = false,
			Margin = new Thickness(16, 8, 16, 14),
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 18 },
			Padding = new Thickness(14, 10),
			Shadow = new Shadow { Brush = Brush.Black, Opacity = 0.08f, Radius = 12, Offset = new Point(0, -2) },
			Content = new VerticalStackLayout { Spacing = 6, Children = { titleRow, barRow, PreviewButtons() } },
		};
		return _previewBar;
	}

	private HorizontalStackLayout PreviewButtons()
	{
		Color cream = Color.FromArgb("#F3EFE6");
		Color ink = DinoTokens.Get(DinoTokens.Ink);
		_playButton.WidthRequest = BigButton;
		_playButton.HeightRequest = BigButton;
		_playButton.StrokeThickness = 0;
		_playButton.StrokeShape = new RoundRectangle { CornerRadius = BigButton / 2 };
		_playButton.BackgroundColor = DinoTokens.Get(DinoTokens.Brand);
		Taps.AddTap(_playButton, () => { _preview.Toggle(); return Task.CompletedTask; }); // no-tap-count: previews a track, nothing is saved
		return new HorizontalStackLayout
		{
			Spacing = 14,
			HorizontalOptions = LayoutOptions.Center,
			Children =
			{
				RoundButton(StrokeIcon(PreviousPath, 20, ink, 2, ink), cream, PreviewPreviousId, AppResources.Music_PreviousTrack, () => _preview.Step(-1)),
				RoundButton(TenIcon(BackTenPath, ink), cream, PreviewBackId, AppResources.Music_Back10, () => _preview.Jump(-MusicPreviewRules.JumpSeconds)),
				_playButton,
				RoundButton(TenIcon(AheadTenPath, ink), cream, PreviewAheadId, AppResources.Music_Ahead10, () => _preview.Jump(MusicPreviewRules.JumpSeconds)),
				RoundButton(StrokeIcon(NextPath, 20, ink, 2, ink), cream, PreviewNextId, AppResources.Music_NextTrack, () => _preview.Step(1)),
			},
		};
	}

	private static Border RoundButton(View icon, Color fill, string automationId, string description, Action press)
	{
		var button = new Border
		{
			WidthRequest = SmallButton,
			HeightRequest = SmallButton,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = SmallButton / 2 },
			BackgroundColor = fill,
			AutomationId = automationId,
			Content = icon,
		};
		SemanticProperties.SetDescription(button, description);
		Taps.AddTap(button, () => { press(); return Task.CompletedTask; }); // no-tap-count: moves the preview only, nothing is saved
		return button;
	}

	// A circular arrow with "10" in it (back or ahead by ten seconds).
	private static Grid TenIcon(string path, Color ink)
	{
		var ten = new Label { Text = "10", FontSize = 7.5, FontAttributes = FontAttributes.Bold, TextColor = ink, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		return new Grid { Children = { StrokeIcon(path, 24, ink, 2), ten } };
	}

	private void StartPreviewClock()
	{
		if (_clock is null && Application.Current?.Dispatcher is { } dispatcher)
		{
			_clock = dispatcher.CreateTimer();
			_clock.Interval = ClockStep;
			_clock.Tick += (_, _) => OnClockTick();
		}

		_clock?.Start();
		if (_window is null && Application.Current?.Windows.FirstOrDefault() is { } window)
		{
			_window = window;
			_window.Stopped += OnWindowStopped;
		}

		UpdatePreviewBar();
	}

	private void StopPreviewClock()
	{
		_clock?.Stop();
		if (_window is not null)
		{
			_window.Stopped -= OnWindowStopped;
			_window = null;
		}
	}

	// The app went to the background: the preview stops (decision 31).
	private void OnWindowStopped(object? sender, EventArgs e) => _preview.Stop();

	private void OnClockTick()
	{
		if (_preview.IsPlaying)
		{
			UpdatePreviewBar();
		}
	}

	private void UpdatePreviewBar()
	{
		if (_previewBar is null)
		{
			return;
		}

		_previewBar.IsVisible = _playlist is { } list && list.Order.Any(OnPhone); // Slice 619: own tracks show it with no pack; Slice 656d: shown while any listed track is on the phone (a row's play button can preview an unticked one), never before
		if (!_previewBar.IsVisible)
		{
			return;
		}

		// The previewed track while the list shows it, else the one the play button would start (the first ticked).
		string? shown = _playlist!.PreviewTrack(_preview.Track);
		MusicTrack? track = shown is null ? null : TrackFor(shown);
		bool previewed = shown is not null && shown == _preview.Track;
		double length = previewed ? _preview.LengthSeconds : track?.Seconds ?? 0;
		double position = previewed ? _preview.PositionSeconds : 0;
		_previewTitle.Text = track?.Title ?? string.Empty;
		_previewPlace.Text = AppResources.Format(AppResources.Music_PreviewPlace, MusicPreviewRules.Place(_playlist.Order, shown), _playlist.Order.Count);
		_elapsed.Text = MusicPreviewRules.Clock(position);
		_total.Text = MusicPreviewRules.Clock(length);
		if (!_scrubbing)
		{
			_bar.Value = MusicPreviewRules.Fraction(position, length);
		}

		ShowPlayIcon(_preview.IsPlaying);
	}

	private void ShowPlayIcon(bool playing)
	{
		Color white = Colors.White;
		_playButton.Content = playing ? StrokeIcon(PausePath, 22, white, 2.4) : StrokeIcon(PlayPath, 20, white, 1.8, white);
		SemanticProperties.SetDescription(_playButton, playing ? AppResources.Reading_Pause : AppResources.Reading_Play);
	}
}
