using Bug.BetterThanYesterday.Application.Mocks;
using Bug.BetterThanYesterday.Application.Penalties.ListPenaltiesByChallengeId;
using Bug.BetterThanYesterday.Application.Penalties.ListPenaltiesByChallengeMember;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Tests.UseCases.ChallengeUseCases;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.PenaltyUseCases;

public class ListPenaltiesAccessTests : BaseChallengeUseCaseTests
{
	private static readonly Guid ChallengeId = MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked;

	public ListPenaltiesAccessTests()
	{
		var penaltyRepository = _mocker.GetMock<IPenaltyRepository>();
		penaltyRepository.Setup(repo => repo.ListByChallengeIdAsync(It.IsAny<Guid>())).ReturnsAsync([]);
		penaltyRepository.Setup(repo => repo.ListByChallengeIdAndUserIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>())).ReturnsAsync([]);
	}

	[Fact]
	public async Task Test_ListPenaltiesByChallengeIdUseCase_Member_ShouldReturnSuccess()
	{
		// Act
		var result = await ListByChallengeIdAsync(MockData.UserId2, isPlatformAdmin: false);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
		Assert.Equal(Messages.PenaltiesSuccessfullyFound, result.GetMessage());
	}

	[Fact]
	public async Task Test_ListPenaltiesByChallengeIdUseCase_OwnerWhoIsNotMember_ShouldReturnSuccess()
	{
		// Act
		var result = await ListByChallengeIdAsync(MockData.UserId1, isPlatformAdmin: false);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}

	[Fact]
	public async Task Test_ListPenaltiesByChallengeIdUseCase_PlatformAdmin_ShouldReturnSuccess()
	{
		// Act
		var result = await ListByChallengeIdAsync(MockData.UserId6, isPlatformAdmin: true);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}

	[Fact]
	public async Task Test_ListPenaltiesByChallengeIdUseCase_Stranger_ShouldReturnForbidden()
	{
		// Act
		var result = await ListByChallengeIdAsync(MockData.UserId6, isPlatformAdmin: false);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.ChallengeContentIsForParticipants, result.GetMessage());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.ListByChallengeIdAsync(It.IsAny<Guid>()), Times.Never);
	}

	[Fact]
	public async Task Test_ListPenaltiesByChallengeMemberUseCase_StrangerAskingForMember_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListPenaltiesByChallengeMemberUseCase>();
		var command = new ListPenaltiesByChallengeMemberCommand(ChallengeId, MockData.UserId2) { RequesterId = MockData.UserId6 };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		_mocker.GetMock<IPenaltyRepository>()
			.Verify(repo => repo.ListByChallengeIdAndUserIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
	}

	[Fact]
	public async Task Test_ListPenaltiesByChallengeMemberUseCase_OwnerWhoIsNotMemberAskingForMember_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListPenaltiesByChallengeMemberUseCase>();
		var command = new ListPenaltiesByChallengeMemberCommand(ChallengeId, MockData.UserId2) { RequesterId = MockData.UserId1 };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}

	private Task<IResult> ListByChallengeIdAsync(Guid requesterId, bool isPlatformAdmin)
	{
		var useCase = _mocker.CreateInstance<ListPenaltiesByChallengeIdUseCase>();
		var command = new ListPenaltiesByChallengeIdCommand(ChallengeId)
		{
			RequesterId = requesterId,
			IsPlatformAdmin = isPlatformAdmin
		};

		return useCase.HandleAsync(command);
	}
}
