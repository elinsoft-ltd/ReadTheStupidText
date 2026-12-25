using DinoReader.Core;

namespace DinoReader;

/// <summary>The tour's saved step and its done flag, in the app's preferences (<see cref="TourSteps.StepKey"/>, <see cref="TourSteps.DoneKey"/>).</summary>
internal sealed class PreferencesTourStore : ITourStore
{
	public int Step
	{
		get => Preferences.Default.Get(TourSteps.StepKey, 0);
		set => Preferences.Default.Set(TourSteps.StepKey, value);
	}

	public bool Done
	{
		get => Preferences.Default.Get(TourSteps.DoneKey, false);
		set => Preferences.Default.Set(TourSteps.DoneKey, value);
	}
}
