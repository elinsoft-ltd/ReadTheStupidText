#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DinoReader;

/// <summary>
/// The Windows twin of the Android and iOS <c>ToggleSwitchAccessibility</c>: MAUI's Border is a plain panel to UI Automation (a Pane that always reads as enabled, with no action), so the switch gets its own panel whose peer is a
/// toggle button: on or off (<see cref="IToggleProvider.ToggleState"/>), enabled or not (the switch's own <c>IsEnabled</c>), its name and AutomationId as MAUI already writes them, and a screen reader's Toggle turns it, never when it is disabled.
/// It is registered for <see cref="ToggleSwitch"/> only (MauiProgram), so every page that uses the switch gets it.
/// </summary>
internal sealed class ToggleSwitchHandler : BorderHandler
{
	protected override ContentPanel CreatePlatformView()
	{
		if (VirtualView is not ToggleSwitch toggle)
		{
			throw new InvalidOperationException($"{nameof(VirtualView)} must be a {nameof(ToggleSwitch)} to create its panel");
		}

		// BorderHandler.SetVirtualView enables the content clip itself, so the base call's EnableContentClip (not visible from here) is not needed.
		return new TogglePanel(toggle) { CrossPlatformLayout = VirtualView };
	}

	/// <summary>Tells the screen reader the switch turned; nothing when it has no panel yet.</summary>
	public static void Announce(ToggleSwitch toggle) => (toggle.Handler?.PlatformView as TogglePanel)?.RaiseToggleChanged();
}

/// <summary>The switch's native panel: the same as MAUI's, with a toggle peer.</summary>
internal sealed class TogglePanel(ToggleSwitch owner) : ContentPanel
{
	public ToggleSwitch Owner { get; } = owner;

	protected override AutomationPeer OnCreateAutomationPeer() => new TogglePanelPeer(this);

	public void RaiseToggleChanged() => (FrameworkElementAutomationPeer.FromElement(this) as TogglePanelPeer)?.RaiseState();
}

internal sealed class TogglePanelPeer(TogglePanel panel) : FrameworkElementAutomationPeer(panel), IToggleProvider
{
	private ToggleState _raised = panel.Owner.IsOn ? ToggleState.On : ToggleState.Off;

	private bool _raisedEnabled = panel.Owner.IsEnabled;

	public ToggleState ToggleState => panel.Owner.IsOn ? ToggleState.On : ToggleState.Off;

	public void Toggle()
	{
		if (panel.Owner.IsEnabled)
		{
			panel.Owner.IsOn = !panel.Owner.IsOn; // the same change a tap makes; its Toggled event is what the owner acts on
		}
	}

	/// <summary>Tells a screen reader what changed since the last time: on or off, and enabled or disabled.</summary>
	public void RaiseState()
	{
		ToggleState now = ToggleState;
		if (now != _raised)
		{
			RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty, _raised, now);
			_raised = now;
		}

		bool enabled = panel.Owner.IsEnabled;
		if (enabled != _raisedEnabled)
		{
			RaisePropertyChangedEvent(AutomationElementIdentifiers.IsEnabledProperty, _raisedEnabled, enabled);
			_raisedEnabled = enabled;
		}
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? this : base.GetPatternCore(patternInterface);

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	protected override bool IsEnabledCore() => panel.Owner.IsEnabled;
}
#endif
