using Bug.BetterThanYesterday.API.Auth;
using Xunit;

namespace Bug.BetterThanYesterday.API.Tests;

public class GoogleIdTokenValidatorTests
{
	[Fact]
	public async Task Test_GoogleIdTokenValidator_InvalidToken_ShouldReturnNull()
	{
		// Arrange
		var validator = new GoogleIdTokenValidator(new GoogleAuthOptions("client.apps.googleusercontent.com"));

		// Act
		var identity = await validator.ValidateAsync("not-a-jwt", CancellationToken.None);

		// Assert
		Assert.Null(identity);
	}

	[Fact]
	public async Task Test_GoogleIdTokenValidator_MissingClientIds_ShouldReturnNull()
	{
		// Arrange
		var validator = new GoogleIdTokenValidator(new GoogleAuthOptions(null));

		// Act
		var identity = await validator.ValidateAsync("not-a-jwt", CancellationToken.None);

		// Assert
		Assert.Null(identity);
	}
}
