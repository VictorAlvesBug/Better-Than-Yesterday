using Bug.BetterThanYesterday.Application.Challenges.GetChallengeRanking;
using Bug.BetterThanYesterday.Application.Mocks;
using Bug.BetterThanYesterday.Application.Penalties;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Tests.UseCases.CheckInUseCases;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.ChallengeUseCases;

public class GetChallengeRankingAccessTests : BaseCheckInUseCaseTests
{
	public GetChallengeRankingAccessTests()
	{
		_mocker.GetMock<IPenaltyRepository>()
			.Setup(repo => repo.ListByChallengeIdAsync(It.IsAny<Guid>()))
			.ReturnsAsync([]);
	}

	[Fact]
	public async Task Test_GetChallengeRankingUseCase_StrangerOnPrivateChallenge_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetChallengeRankingUseCase>();
		var command = new GetChallengeRankingCommand(MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked, MockData.UserId6);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.ChallengeContentIsForParticipants, result.GetMessage());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		_mocker.GetMock<IChallengeDayClosureProcessor>()
			.Verify(processor => processor.ProcessChallengeAsync(It.IsAny<Guid>()), Times.Never);
	}

	[Fact]
	public async Task Test_GetChallengeRankingUseCase_OwnerWhoIsNotMemberOnPrivateChallenge_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetChallengeRankingUseCase>();
		var command = new GetChallengeRankingCommand(MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked, MockData.UserId1);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}

	[Fact]
	public async Task Test_GetChallengeRankingUseCase_PlatformAdminOnPrivateChallenge_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetChallengeRankingUseCase>();
		var command = new GetChallengeRankingCommand(MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked, MockData.UserId6)
		{
			IsPlatformAdmin = true
		};

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}

	[Fact]
	public async Task Test_GetChallengeRankingUseCase_StrangerOnPublicChallenge_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetChallengeRankingUseCase>();
		var command = new GetChallengeRankingCommand(MockData.PublicRunningChallengeId7_WithUserId3BlockedAndUserId4ActiveAndUserId5Active, MockData.UserId6);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
		Assert.Equal(Messages.ChallengeRankingSuccessfullyFound, result.GetMessage());
	}
}
