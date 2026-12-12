using DinoReader.Testing;

namespace DinoReader.Tests;

public sealed class OpenLinkPlanTests
{
	[Theory]
	[InlineData("dinoreader://sonos-link?code=00000000000000000000000000000000")]
	[InlineData("https://dino.elinsoft.co.uk/dino/sonos-link?code=abc")]
	[InlineData("https://dinoreader.sirous.uk/dino/sonos-link?code=abc")]
	public void Own_scheme_and_the_two_link_hosts_are_accepted(string url)
	{
		Assert.True(OpenLinkPlan.TryAccept(url, out string error));
		Assert.Empty(error);
	}

	[Theory]
	[InlineData("", "no url")]
	[InlineData("not a link", "bad url")]
	[InlineData("https://example.com/dino/sonos-link", "link not allowed")]
	[InlineData("http://dino.elinsoft.co.uk/dino/sonos-link", "link not allowed")]
	[InlineData("tel:+441234567890", "link not allowed")]
	public void Anything_else_fails_with_its_reason(string url, string reason)
	{
		Assert.False(OpenLinkPlan.TryAccept(url, out string error));
		Assert.Equal(reason, error);
	}
}
