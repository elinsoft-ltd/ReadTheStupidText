using System.ComponentModel;
using DinoReader.Core;

namespace DinoReader;

/// <summary>Whether the shelf is unlocked (Slice 80, Slice 418, Slice 774): the grown-up's ••• menus and the Store and Settings tabs. Never persisted: a new
/// process starts locked. One unlock lasts the visit: <see cref="Visit"/> (Core, pure) closes only by a tap on the lock, "Back to the shelf" after buying, a story opened to read, or the app
/// going to the background. <see cref="DinoApp"/> owns the reset on leaving.</summary>
public sealed class GrownUpMode : INotifyPropertyChanged
{
	private LockCloseDetail? _pendingMessage; // the reason of a lock the gallery has not told about yet (another page was on top when it happened)

	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>The shelf was locked by a tap, after buying or by a story (not by leaving the app): the gallery shows the short message.</summary>
	public event Action<LockCloseDetail>? Locked;

	public bool IsGrownUp => Visit.IsOpen;

	/// <summary>The visit's rule (Slice 774): open from the gate until one of the four closings.</summary>
	public LockVisit Visit { get; } = new(UiUsage.LockClosed); // every real change from open to locked is counted once, with its detail

	/// <summary>The open tab (Slice 325 part A). Never persisted; entering and leaving both put it back on Books.</summary>
	public CornerTab Tab { get; private set; } = CornerTab.Books;

	public void Enter()
	{
		ResetTab();
		_pendingMessage = null;
		Visit.Open();
		UnlockQueueHost.Queue.BeginUnlock(); // Slice 826 part C: a new unlock, so one of our pages or cards may show again
		RaiseIsGrownUp();
		RateReminderHost.OnUnlocked(); // Slice 503: the rate card, only right after a passed grown-up gate and only when due
	}

	/// <summary>Locks without a message: the app left the foreground, a new window opened, or the update page took over. Counts <c>lock_closed</c> with <see cref="LockCloseDetail.Background"/> when that closed an open visit.</summary>
	public void Leave()
	{
		ResetTab();
		CloseVisit(LockCloseDetail.Background);
	}

	/// <summary>The app went to the background: closes the visit unless a store sheet is open (the sheet's own call decides when it is over). True when the shelf is now locked by this.</summary>
	public bool Background()
	{
		if (Visit.IsGuarded)
		{
			return false;
		}

		Leave();
		return true;
	}

	/// <summary>Locks and says why (Slice 774): the lock was tapped, the grown-up went back to the shelf after buying, or a story was opened. The reason stays pending until the gallery shows its message.</summary>
	public void Lock(LockCloseDetail detail)
	{
		ResetTab();
		if (CloseVisit(detail))
		{
			_pendingMessage = detail;
			Locked?.Invoke(detail);
		}
	}

	/// <summary>The reason of a lock the gallery has not shown yet, once; null when there is none.</summary>
	public LockCloseDetail? TakePendingMessage()
	{
		LockCloseDetail? reason = _pendingMessage;
		_pendingMessage = null;
		return reason;
	}

	/// <summary>Shows <paramref name="tab"/>; raises <c>PropertyChanged("Tab")</c> when it changed.</summary>
	public void SelectTab(CornerTab tab)
	{
		if (Tab != tab)
		{
			Tab = tab;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Tab)));
		}
	}

	// One real change from open to locked: the count goes out once, and a lock that was already closed counts nothing.
	private bool CloseVisit(LockCloseDetail detail)
	{
		bool changed = Visit.Close(detail);
		RaiseIsGrownUp();
		return changed;
	}

	// Through SelectTab, so the views hear of a reset even when IsGrownUp itself does not change (the debug hook, a second window).
	private void ResetTab() => SelectTab(CornerTab.Books);

	private bool _announced;

	private void RaiseIsGrownUp()
	{
		bool now = Visit.IsOpen;
		if (_announced != now)
		{
			_announced = now;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsGrownUp)));
		}
	}
}
