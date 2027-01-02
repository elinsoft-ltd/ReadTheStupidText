using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader;

/// <summary>
/// Slice 826 B5: sends <c>passcode_set</c> and <c>passcode_wait</c> through the usage counter (so the grown-up's switch, the remote switch and the production-build gate all apply). It carries only the closed words of
/// <see cref="PasscodeUsage"/>, never the numbers, and never throws or changes what the page does.
/// </summary>
internal static class PasscodeUsageCounter
{
	public static readonly PasscodeEvents Events = new(Record);

	private static void Record(string name, string detail)
	{
		try
		{
			IPlatformApplication.Current?.Services.GetService<UsageCounter>()?.RecordGeneral(name, UsageEvent.NoLanguage, detail);
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself or changes what the page does
		}
	}
}
