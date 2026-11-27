using Bug.BetterThanYesterday.Application.Auth;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.Auth;

public class PlatformAdminTests
{
	[Fact]
	public void Test_PlatformAdmin_SameEmailDifferentCase_ShouldAllow()
	{
		var allowed = PlatformAdmin.Is("  VictorAlvesBug@gmail.com ");

		Assert.True(allowed);
	}

	[Fact]
	public void Test_PlatformAdmin_OutroEmail_ShouldReject()
	{
		var allowed = PlatformAdmin.Is("outra@ex.com");

		Assert.False(allowed);
	}

	[Fact]
	public void Test_PlatformAdmin_EmailVazio_ShouldReject()
	{
		Assert.False(PlatformAdmin.Is(null));
		Assert.False(PlatformAdmin.Is("  "));
	}
}
