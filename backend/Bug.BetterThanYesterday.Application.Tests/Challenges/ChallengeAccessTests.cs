using Bug.BetterThanYesterday.Application.Challenges;
using Bug.BetterThanYesterday.Application.Mocks;
using Bug.BetterThanYesterday.Application.Tests.Commons;
using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.Challenges.Entities;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.Challenges;

public class ChallengeAccessTests
{
	private readonly Mock<IChallengeMemberRepository> _challengeMemberRepository = ChallengeMemberRepositoryMockFactory.Create().repo;
	private readonly Challenge _challenge = MockData.MockChallenges
		.First(challenge => challenge.Id == MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked);

	[Fact]
	public async Task Test_ChallengeAccess_ActiveMember_ShouldAllow()
	{
		// Act
		var canRead = await ChallengeAccess.CanReadAsync(_challengeMemberRepository.Object, _challenge, MockData.UserId2, isPlatformAdmin: false);

		// Assert
		Assert.True(canRead);
	}

	[Fact]
	public async Task Test_ChallengeAccess_BlockedMember_ShouldAllow()
	{
		// Act
		var canRead = await ChallengeAccess.CanReadAsync(_challengeMemberRepository.Object, _challenge, MockData.UserId3, isPlatformAdmin: false);

		// Assert
		Assert.True(canRead);
	}

	[Fact]
	public async Task Test_ChallengeAccess_OwnerWhoIsNotMember_ShouldAllow()
	{
		// Act
		var canRead = await ChallengeAccess.CanReadAsync(_challengeMemberRepository.Object, _challenge, MockData.UserId1, isPlatformAdmin: false);

		// Assert
		Assert.True(canRead);
		_challengeMemberRepository.Verify(repo => repo.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
	}

	[Fact]
	public async Task Test_ChallengeAccess_PlatformAdminWhoIsNotMember_ShouldAllow()
	{
		// Act
		var canRead = await ChallengeAccess.CanReadAsync(_challengeMemberRepository.Object, _challenge, MockData.UserId6, isPlatformAdmin: true);

		// Assert
		Assert.True(canRead);
	}

	[Fact]
	public async Task Test_ChallengeAccess_Stranger_ShouldDeny()
	{
		// Act
		var canRead = await ChallengeAccess.CanReadAsync(_challengeMemberRepository.Object, _challenge, MockData.UserId6, isPlatformAdmin: false);

		// Assert
		Assert.False(canRead);
	}

	[Fact]
	public async Task Test_ChallengeAccess_EmptyRequester_ShouldDeny()
	{
		// Act
		var canRead = await ChallengeAccess.CanReadAsync(_challengeMemberRepository.Object, _challenge, Guid.Empty, isPlatformAdmin: false);

		// Assert
		Assert.False(canRead);
		_challengeMemberRepository.Verify(repo => repo.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
	}
}
