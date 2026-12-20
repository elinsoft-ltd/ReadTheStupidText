using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

// Slice 552: the reading page's wait overlay, moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	private const double WaitCornerRadius = 18; // the picture box's corner (frame 64)
	private const double TransportWhileWaiting = 0.4; // the player row is dimmed while the wait overlay shows (frame 64)

	private readonly WaitOverlay _waitOverlay = DinoWait.OverPicture();
	private readonly WaitController _wait;
	private bool _loadingSeen;
	private readonly ReadWaitOwner _waitOwner = new();
	private bool _firstLoadDone; // the first Loading is the book opening; later ones are restarts the reader triggered

	// Slice 143: a read that is waiting for its first audio (the voice, or the translation it needs) shows the wait overlay after 500 ms
	// and hides it the moment audio plays, or the read stops or fails. Cancel stops the read and goes back to the shelf.
	private WaitController BuildWait()
	{
		SurfaceHost.Children.Add(_waitOverlay);
		_waitOverlay.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == VisualElement.IsVisibleProperty.PropertyName)
			{
				Transport.Opacity = _waitOverlay.IsVisible ? TransportWhileWaiting : 1;
				Transport.InputTransparent = _waitOverlay.IsVisible;
			}
		};
		_waitOverlay.SizeChanged += (_, _) =>
			_waitOverlay.Clip = new Microsoft.Maui.Controls.Shapes.RoundRectangleGeometry(WaitCornerRadius, new Rect(0, 0, _waitOverlay.Width, _waitOverlay.Height));
		var wait = new WaitController(_waitOverlay);
		wait.CancelRequested += OnWaitCancelled;
		wait.ShownChanged += shown => ReadStartTrace.Write(shown ? $"wait overlay shown ({wait.Stage})" : "wait overlay hidden"); // Slice 259 item 1: Debug trace, proves the 500 ms rule on a device
		return wait;
	}

	private void ApplyWait()
	{
		bool loading = _session.State == SessionState.Loading;
		if (loading)
		{
			_loadingSeen = true;
		}
		else
		{
			_firstLoadDone |= _loadingSeen; // only a Loading that has ended is the book opening; an Idle before it is not
		}

		// Slice 148: this page ends the one wait it began (loading or stalled) as soon as the read no longer needs it; a wait it did not begin (save, import) is left alone.
		ReadWaitAction action = _waitOwner.Next(loading, stalled: false, ForeignWaitActive()); // nothing stalls any more: no engine builds audio while the read waits
		if (action == ReadWaitAction.End)
		{
			EndWait();
		}
		else if (action == ReadWaitAction.Begin)
		{
			BeginReadWait();
		}
	}

	private bool ForeignWaitActive()
	{
		return _wait.IsActive && !_waitOwner.Owns;
	}

	private void BeginReadWait()
	{
		bool translating = IsTranslating();
		WaitStage stage = translating ? WaitStage.Translating : WaitStage.PreparingVoice;
		_wait.Begin(stage, translating ? AppResources.Wait_Translating : AppResources.Wait_GettingBook, canCancel: true); // while a wait runs this re-words it
	}

	// Cancel, or the page leaving: the overlay goes whichever wait showed, and the page owns none.
	private void EndOwnedWait()
	{
		_waitOwner.Cancelled();
		EndWait();
	}

	private void EndWait()
	{
		if (_wait.IsActive)
		{
			_wait.End();
		}
	}

	private bool IsTranslating()
	{
		return _story is { } story && _services.GetRequiredService<StoryTranslator>().Applies(story, _session.ReadingLanguage);
	}

	// Cancel always stops the read; only the wait of opening the book (the first load) also goes back to the shelf. A mid-book restart stays on the page.
	private async void OnWaitCancelled()
	{
		if (_previewSwitch.Downloading)
		{
			return; // Slice 693 B3: Cancel on a preview's language switch only stops the sound fetch (its own token); the read and the page stay
		}

		bool opening = !_firstLoadDone;
		try
		{
			EndOwnedWait();
			_session.Stop(ReadStopReason.Cancelled);
			if (opening)
			{
				await _busy.RunAsync(() => Navigation.PopAsync());
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the page stays open
			Debug.WriteLine($"Dino Reader could not leave the page after Cancel: {ex}"); // async void: a throw here would crash the app
		}
	}
}
