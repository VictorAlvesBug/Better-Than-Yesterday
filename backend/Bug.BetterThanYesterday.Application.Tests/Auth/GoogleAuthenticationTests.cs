using System.Security.Claims;
using Bug.BetterThanYesterday.Application.Auth;
using Bug.BetterThanYesterday.Application.Users.RegisterUser;
using Bug.BetterThanYesterday.Application.Users.UpdateUser;
using Bug.BetterThanYesterday.Domain.Users;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.Auth;

public class GoogleAuthenticationTests
{
	[Fact]
	public void Test_GoogleEmailGuard_EmailDeOutraPessoa_ShouldReject()
	{
		// Act
		var matches = GoogleEmailGuard.Matches("ana@ex.com", "outra@ex.com");

		// Assert
		Assert.False(matches);
	}

	[Fact]
	public void Test_GoogleEmailGuard_SameEmailDifferentCase_ShouldMatch()
	{
		// Act
		var matches = GoogleEmailGuard.Matches("Ana@ex.com", " ana@ex.com ");

		// Assert
		Assert.True(matches);
	}

	[Fact]
	public void Test_RegistrationBinding_EmailDeOutraPessoa_ShouldReject()
	{
		// Arrange
		var body = new RegisterUserCommand(
			"Ana",
			"outra@ex.com",
			null,
			"ana",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));

		// Act
		var accepted = RegistrationBinding.TryBind(body, "ana@ex.com", "sub-ana", out var bound);

		// Assert
		Assert.False(accepted);
		Assert.Equal("ana@ex.com", bound.Email);
		Assert.Equal("sub-ana", bound.GoogleSub);
	}

	[Fact]
	public void Test_ProfileUpdateBinding_UserIdDeOutraPessoa_ShouldUseTokenUser()
	{
		// Arrange
		var otherId = Guid.NewGuid();
		var authenticatedUserId = Guid.NewGuid();
		var body = new UpdateUserCommand(otherId, name: "Ana", email: "ana@ex.com");

		// Act
		var accepted = ProfileUpdateBinding.TryBind(body, authenticatedUserId, "ana@ex.com", out var bound);

		// Assert
		Assert.True(accepted);
		Assert.Equal(authenticatedUserId, bound.UserId);
		Assert.NotEqual(otherId, bound.UserId);
	}

	[Fact]
	public void Test_ProfileUpdateBinding_EmailDeOutraPessoa_ShouldReject()
	{
		// Arrange
		var authenticatedUserId = Guid.NewGuid();
		var body = new UpdateUserCommand(authenticatedUserId, email: "outra@ex.com");

		// Act
		var accepted = ProfileUpdateBinding.TryBind(body, authenticatedUserId, "ana@ex.com", out _);

		// Assert
		Assert.False(accepted);
	}

	[Fact]
	public void Test_AuthenticatedActor_ShouldReadUserFromToken()
	{
		// Arrange
		var userId = Guid.NewGuid();
		var otherId = Guid.NewGuid();
		var identity = new ClaimsIdentity(
		[
			new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
			new Claim(ClaimTypes.Email, "ana@ex.com")
		],
			"GoogleIdToken");
		var principal = new ClaimsPrincipal(identity);

		// Act
		var found = AuthenticatedActor.TryGetUserId(principal, out var resolved);

		// Assert
		Assert.True(found);
		Assert.Equal(userId, resolved);
		Assert.NotEqual(otherId, resolved);
	}

	[Fact]
	public async Task Test_GoogleUserLinker_EmailDeOutraPessoa_ShouldNotReturnThatUser()
	{
		// Arrange
		var other = User.CreateNew(
			"Outra",
			"outra@ex.com",
			null,
			"outra",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber),
			"sub-other");
		var repository = new Mock<IUserRepository>();
		repository
			.Setup(repo => repo.GetByEmailAsync(It.IsAny<Email>()))
			.ReturnsAsync((Email email) => email.Value == other.Email.Value ? other : null);
		repository
			.Setup(repo => repo.GetByGoogleSubAsync("sub-attacker"))
			.ReturnsAsync((User?)null);
		var linker = new GoogleUserLinker(repository.Object);

		// Act
		var found = await linker.FindAndLinkAsync("attacker@ex.com", "sub-attacker");

		// Assert
		Assert.Null(found);
		repository.Verify(repo => repo.UpdateAsync(It.IsAny<User>()), Times.Never);
	}

	[Fact]
	public async Task Test_GoogleUserLinker_KnownEmail_ShouldSaveGoogleSub()
	{
		// Arrange
		var user = User.CreateNew(
			"Ana",
			"ana@ex.com",
			null,
			"ana",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));
		var repository = new Mock<IUserRepository>();
		repository
			.Setup(repo => repo.GetByEmailAsync(It.IsAny<Email>()))
			.ReturnsAsync(user);
		repository
			.Setup(repo => repo.GetByGoogleSubAsync("sub-ana"))
			.ReturnsAsync((User?)null);
		var linker = new GoogleUserLinker(repository.Object);

		// Act
		var found = await linker.FindAndLinkAsync("Ana@ex.com", "sub-ana");

		// Assert
		Assert.Same(user, found);
		Assert.Equal("sub-ana", user.GoogleSub);
		repository.Verify(repo => repo.UpdateAsync(user), Times.Once);
	}
}
