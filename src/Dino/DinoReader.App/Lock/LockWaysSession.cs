using System.ComponentModel;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>
/// Slice 826 E1: opens Make a passcode over the page that asked (setup, the update page or Settings) and says how it ended. If the shelf's lock closes while the page is open (the app left the foreground), the page is dismissed
/// as part D does over the gate, it ends as left, and nothing is saved.
/// </summary>
internal static class PasscodeMaker
{
	/// <param name="step">The setup step this is (1-based) for the step bar; 0 outside setup.</param>
	/// <param name="steps">How many setup steps there are; 0 outside setup, where the page has no step bar.</param>
	public static async Task<PasscodeMakeResult> MakeAsync(INavigation navigation, GrownUpMode mode, PasscodeHow how, PasscodeWhere where, int step = 0, int steps = 0)
	{
		var page = new PasscodeMakePage(how, where, step, steps);
		bool wasOpen = mode.IsGrownUp;
		void OnMode(object? sender, PropertyChangedEventArgs e)
		{
			if (wasOpen && !mode.IsGrownUp)
			{
				BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(page.DismissAsync));
			}
		}

		mode.PropertyChanged += OnMode;
		try
		{
			await navigation.PushModalAsync(page, false);
			return await page.Result;
		}
		finally
		{
			mode.PropertyChanged -= OnMode;
		}
	}
}

/// <summary>
/// Slice 826 E2: the value of the Settings row "Grown-up lock": the name of the way that opens the lock by default. What the phone can do is asked, not known, so the row is drawn at once from what was last known
/// (at first: a face is saved and a passcode exists, as the family's saved ways say) and <see cref="WarmAsync"/> asks; the caller draws the list again when the answer changed the value.
/// </summary>
internal static class LockWaysRow
{
	private static DeviceUnlockState _phone = new(true, BiometricName.None, false);
	private static bool _passcode = true;

	public static string Value() => AppResources.LockWayName(LockWaysPlan.DefaultOf(LockWaysStore.Read(), _phone.BiometricSaved, _passcode), _phone.Name);

	public static void Remember(DeviceUnlockState phone, bool passcodeExists)
	{
		_phone = phone;
		_passcode = passcodeExists;
	}

	/// <summary>Asks the phone and the passcode store; true when the row's value is now a different one.</summary>
	public static async Task<bool> WarmAsync(IDeviceUnlock unlock)
	{
		string before = Value();
		try
		{
			Remember(await unlock.GetStateAsync(), await PasscodeStore.ExistsAsync());
		}
		catch (Exception)
		{
			// no-fallback: the row keeps what it last knew; the page itself asks again when it opens
		}

		return before != Value();
	}
}

/// <summary>
/// Slice 826 E1: the state behind the choose-your-ways control and what each switch does. The decisions are <see cref="LockWaysPlan"/> (Core, tested); this class only asks the phone's box, opens Make a passcode, reads and writes the stores
/// and counts. Nothing in it is Settings-only: the caller says where the control is shown (<see cref="LockWaysWhere"/>), the state it starts in when nothing is saved, and whether a change saves at once (Settings) or at Continue (setup, the update page).
/// A switch never leaves a state where no way opens the lock: face is on only after a match, passcode only after a code was made, and the hold and the sum is on whenever nothing else is.
/// </summary>
internal sealed class LockWaysSession
{
	private readonly IDeviceUnlock _unlock;
	private readonly LockWaysWhere _where;
	private readonly bool _saveAtOnce;
	private readonly bool _firstShown;
	private readonly Func<PasscodeHow, Task<PasscodeMakeResult>> _makePasscode;
	private readonly LockWaysEvents _events;
	private readonly BusyGuard _busy = new();
	private bool _working;

	/// <param name="unlock">The phone's own box and what the phone can do.</param>
	/// <param name="where">Where the control is shown: counted with every save.</param>
	/// <param name="saveAtOnce">True in Settings: each change is saved and counted when it is made. False in setup and the update page: the caller saves at Continue with <see cref="Save"/>.</param>
	/// <param name="firstShown">True for setup and the update page, where nothing saved starts with every way on; false in Settings, where nothing saved is the hold and the sum (the lock as it is).</param>
	/// <param name="makePasscode">Opens Make a passcode and says how it ended.</param>
	public LockWaysSession(IDeviceUnlock unlock, LockWaysWhere where, bool saveAtOnce, bool firstShown, Func<PasscodeHow, Task<PasscodeMakeResult>> makePasscode, LockWaysEvents events)
	{
		_unlock = unlock;
		_where = where;
		_saveAtOnce = saveAtOnce;
		_firstShown = firstShown;
		_makePasscode = makePasscode;
		_events = events;
	}

	/// <summary>Raised on the main thread whenever the ways, the phone's state or <see cref="Working"/> changed.</summary>
	public event Action? Changed;

	public LockWays Ways { get; private set; } = LockWays.SumOnly;

	public DeviceUnlockState Phone { get; private set; } = DeviceUnlockState.Nothing;

	/// <summary>True while a box, Make a passcode or a store is awaited: no switch can be pressed.</summary>
	public bool Working => _working;

	/// <summary>The face or fingerprint card shows only when a face or finger is saved on the phone.</summary>
	public bool FaceOffered => Phone.BiometricSaved;

	/// <summary>Reads what the phone can do and whether a passcode exists, and starts the control from what the family saved. Saves nothing.</summary>
	public Task LoadAsync() => RunAsync(async () =>
	{
		Phone = await ReadPhoneAsync();
		bool passcode = await ReadPasscodeAsync();
		LockWaysRow.Remember(Phone, passcode);
		Ways = LockWaysPlan.Start(LockWaysStore.Read(), _firstShown, Phone.BiometricSaved, passcode, keepPasscodeWithoutCode: !_saveAtOnce); // saved at Continue: the code is made there, so passcode starts on
	});

	/// <summary>The switch of <paramref name="way"/> was pressed to <paramref name="on"/>.</summary>
	public Task TurnAsync(LockWay way, bool on) => RunAsync(async () =>
	{
		if (on == Ways.IsOn(way) || !LockWaysPlan.SwitchMayChange(Ways, way))
		{
			return;
		}

		if (!_saveAtOnce)
		{
			Ways = Ways.Turn(way, on); // saved at Continue: a switch only flips; the phone's box and Make a passcode come at ContinueAsync
			return;
		}

		switch (way)
		{
			case LockWay.Face when on:
				await TurnFaceOnAsync();
				break;
			case LockWay.Passcode when on:
				await TurnPasscodeOnAsync();
				break;
			case LockWay.Passcode:
				await TurnPasscodeOffAsync();
				break;
			default:
				Ways = Ways.Turn(way, on);
				Commit();
				break;
		}
	});

	/// <summary>"Make default" was pressed on a way that is on.</summary>
	public Task MakeDefaultAsync(LockWay way) => RunAsync(() =>
	{
		LockWays next = Ways.MakeDefault(way);
		if (next != Ways)
		{
			Ways = next;
			Commit();
		}

		return Task.CompletedTask;
	});

	/// <summary>"Change passcode": Skip or Back keep the old code and the way on, so nothing changes here.</summary>
	public Task ChangePasscodeAsync() => RunAsync(async () => await _makePasscode(PasscodeHow.Changed));

	/// <summary>Saves and counts the ways now (Continue in setup and the update page).</summary>
	public void Save()
	{
		LockWaysStore.Save(Ways);
		_events.MethodSet(Ways, _where);
	}

	/// <summary>
	/// Continue, for a session that saves at Continue (setup, the update page): the phone's own box if face or fingerprint is on, then Make a passcode if passcode is on, then <see cref="Save"/>. Returns true when the page may go on.
	/// A box that does not match switches face off and the page stays; a passcode left (Back, a failed save) keeps the page with nothing saved; "Skip the passcode" switches it off and goes on. Nothing is saved before all of it has ended,
	/// and a second press while it runs does nothing (false). In a session that saves at once (Settings) there is nothing to do and it returns true.
	/// </summary>
	/// <param name="beforeFaceBox">Asked only when face is on, before the phone's box (iPhone setup: the hold and the sum); false keeps the page with face still on and asks no box. Null asks nothing.</param>
	public async Task<bool> ContinueAsync(Func<Task<bool>>? beforeFaceBox = null)
	{
		if (_saveAtOnce)
		{
			return true;
		}

		bool mayGoOn = false;
		await RunAsync(async () => mayGoOn = await ContinueStepsAsync(beforeFaceBox));
		return mayGoOn;
	}

	private async Task<bool> ContinueStepsAsync(Func<Task<bool>>? beforeFaceBox)
	{
		if (Ways.IsOn(LockWay.Face) && !await FaceStepAsync(beforeFaceBox))
		{
			return false;
		}

		if (Ways.IsOn(LockWay.Passcode) && !await PasscodeStepAsync())
		{
			return false;
		}

		Save();
		await ClearUnusedPasscodeAsync();
		return true;
	}

	private async Task<bool> FaceStepAsync(Func<Task<bool>>? beforeFaceBox)
	{
		if (beforeFaceBox is not null && !await BeforeBoxAsync(beforeFaceBox))
		{
			return false;
		}

		LockContinueChange change = LockWaysPlan.AtFace(Ways, await AskFaceAsync());
		if (change.TrustFaces)
		{
			await TrustFacesAsync();
		}

		Ways = change.Ways;
		return change.Proceed;
	}

	private static async Task<bool> BeforeBoxAsync(Func<Task<bool>> beforeFaceBox)
	{
		try
		{
			return await beforeFaceBox();
		}
		catch (Exception)
		{
			// no-fallback: a step before the box that throws keeps the page with face still on; Continue or the switch is then usable again
			return false;
		}
	}

	private async Task<bool> PasscodeStepAsync()
	{
		LockContinueChange change = LockWaysPlan.AtPasscode(Ways, await MakeEndAsync());
		Ways = change.Ways;
		return change.Proceed;
	}

	private async Task<LockMakeEnd> MakeEndAsync()
	{
		try
		{
			return await _makePasscode(PasscodeHow.Made) switch
			{
				PasscodeMakeResult.Made => LockMakeEnd.Made,
				PasscodeMakeResult.Skipped => LockMakeEnd.Skipped,
				_ => LockMakeEnd.Left,
			};
		}
		catch (Exception)
		{
			// no-fallback: the page could not save the code (it reports its own failure); the page stays and the passcode switch can be turned off
			return LockMakeEnd.Left;
		}
	}

	// A code made on an earlier try of Continue is not kept when the way ended up off.
	private async Task ClearUnusedPasscodeAsync()
	{
		if (Ways.IsOn(LockWay.Passcode))
		{
			return;
		}

		try
		{
			await PasscodeStore.ClearAsync();
		}
		catch (Exception)
		{
			// no-fallback: the way is saved off, so a leftover code opens nothing
		}
	}

	private async Task TurnFaceOnAsync()
	{
		LockWaysChange change = LockWaysPlan.AfterFaceAsk(Ways, await AskFaceAsync());
		if (change.TrustFaces)
		{
			await TrustFacesAsync();
		}

		Ways = change.Ways;
		if (change.TrustFaces)
		{
			Commit();
		}
	}

	private async Task TurnPasscodeOnAsync()
	{
		bool made = await MadeAsync();
		Ways = LockWaysPlan.AfterPasscodeMake(Ways, made);
		if (made)
		{
			Commit();
		}
	}

	// The way is saved off first: with it off, a code that could not be erased opens nothing (PasscodeVault keeps a failed erase closed until a new code is made).
	private async Task TurnPasscodeOffAsync()
	{
		Ways = LockWaysPlan.AfterPasscodeOff(Ways);
		Commit();
		try
		{
			await PasscodeStore.ClearAsync();
		}
		catch (Exception)
		{
			// no-fallback: the way is saved off, so the code opens nothing; the store is asked again the next time the passcode is cleared or made
		}
	}

	private async Task<DeviceUnlockResult> AskFaceAsync()
	{
		try
		{
			return await _unlock.AskBiometricAsync();
		}
		catch (Exception)
		{
			// no-fallback: a box that throws is a box that failed; the way stays off and the lock keeps the ways it had
			return DeviceUnlockResult.Error;
		}
	}

	private async Task TrustFacesAsync()
	{
		try
		{
			await _unlock.TrustCurrentAsync();
		}
		catch (Exception)
		{
			// no-fallback: nothing is remembered as trusted, so the lock asks another way once before it trusts the phone's faces; nobody is locked out
		}
	}

	private async Task<bool> MadeAsync()
	{
		try
		{
			return await _makePasscode(PasscodeHow.Made) == PasscodeMakeResult.Made;
		}
		catch (Exception)
		{
			// no-fallback: the page could not save the code, so the way stays off (the page reports its own failure)
			return false;
		}
	}

	private async Task<DeviceUnlockState> ReadPhoneAsync()
	{
		try
		{
			return await _unlock.GetStateAsync();
		}
		catch (Exception)
		{
			// no-fallback: an unreadable phone state leaves the face card out; the passcode and the sum still open the lock
			return DeviceUnlockState.Nothing;
		}
	}

	private static async Task<bool> ReadPasscodeAsync()
	{
		try
		{
			return await PasscodeStore.ExistsAsync();
		}
		catch (Exception)
		{
			// no-fallback: an unreadable secure store is "no passcode" (the vault says the same)
			return false;
		}
	}

	private void Commit()
	{
		LockWaysRow.Remember(Phone, Ways.IsOn(LockWay.Passcode)); // the Settings row's value follows a passcode made or switched off (review s826e-1 #1)
		if (_saveAtOnce)
		{
			Save();
		}
	}

	// One action at a time: a second press while a box is open does nothing, and the switches are disabled while it runs.
	private async Task RunAsync(Func<Task> work)
	{
		await _busy.RunAsync(async () =>
		{
			SetWorking(true);
			try
			{
				await work();
			}
			finally
			{
				SetWorking(false);
			}
		});
	}

	private void SetWorking(bool working)
	{
		_working = working;
		Changed?.Invoke();
	}
}
