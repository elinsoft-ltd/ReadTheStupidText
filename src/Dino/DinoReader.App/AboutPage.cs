using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>
/// The About &amp; updates sub-page of Settings (Slice 172, mock frame 84): <see cref="VersionCard"/> (the "Show the intro again" row of Slice 155 went with the old
/// intro, Slice 362). The card is built again whenever the page appears or a fetched config changes
/// (Slice 132), so the "A new version is ready" row follows the config while the page is open.
/// </summary>
public sealed class AboutPage : SettingsSubPage
{
	private readonly AppConfigClient _config;
	private readonly IServiceProvider _services;
	private View? _card;
	private View? _credits;

	public AboutPage(AppConfigClient config, IServiceProvider services)
		: base(AppResources.Settings_About)
	{
		_config = config;
		_services = services;
		Unloaded += (_, _) => _config.Changed -= OnConfigChanged;
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_config.Changed += OnConfigChanged;
		ShowVersionCard();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_config.Changed -= OnConfigChanged;
	}

	private void OnConfigChanged(object? sender, EventArgs e) => ShowVersionCard();

	private void ShowVersionCard()
	{
		if (_card is not null)
		{
			Body.Children.Remove(_card);
		}

		_card = VersionCard.Build(_config, Busy); // Slice 362, Decision 5: "Show the intro again" is gone, there is no replay of the onboarding
		Body.Children.Add(_card);
		ShowMusicCredits();
	}

	// Slice 484 item 8: the music pack's credit lines, shown once the pack is on the phone (nothing when it is not, or lists none).
	private void ShowMusicCredits()
	{
		if (_credits is not null)
		{
			Body.Children.Remove(_credits);
			_credits = null;
		}

		var credits = _services.GetService<MusicPackStore>()?.Credits; // Slice 656c: the credits come from the track list
		if (credits is null || credits.Count == 0)
		{
			return;
		}

		var lines = new VerticalStackLayout { Spacing = 6 };
		lines.Add(OwnScript.InOwnScript(new Label { Text = AppResources.Music_CreditsTitle, FontSize = 15, FontAttributes = FontAttributes.Bold }));
		foreach (string credit in credits)
		{
			lines.Add(new Label { Text = credit, FontSize = 12.5, TextColor = DinoTokens.Get(DinoTokens.Body) });
		}

		_credits = new Border { BackgroundColor = Colors.White, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 }, Padding = 14, Content = lines, AutomationId = "AboutMusicCredits" };
		Body.Children.Add(_credits);
	}
}
