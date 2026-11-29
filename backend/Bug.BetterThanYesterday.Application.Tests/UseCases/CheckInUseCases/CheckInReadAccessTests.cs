using Bug.BetterThanYesterday.Application.CheckIns.GetCheckInById;
using Bug.BetterThanYesterday.Application.CheckIns.ListCheckInsByFilter;
using Bug.BetterThanYesterday.Application.Mocks;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.CheckInUseCases;

public class CheckInReadAccessTests : BaseCheckInUseCaseTests
{
	private static readonly Guid ChallengeId = MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked;

	[Fact]
	public async Task Test_ListCheckInsByFilterUseCase_WithoutChallengeAndNotAdmin_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListCheckInsByFilterUseCase>();
		var command = new ListCheckInsByFilterCommand { RequesterId = MockData.UserId1 };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.ChooseChallengeToSeeCheckIns, result.GetMessage());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		_mock.CheckInRepository.Verify(repo => repo.ListAllAsync(), Times.Never);
	}

	[Fact]
	public async Task Test_ListCheckInsByFilterUseCase_WithoutChallengeAndAdmin_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListCheckInsByFilterUseCase>();
		var command = new ListCheckInsByFilterCommand { RequesterId = MockData.UserId6, IsPlatformAdmin = true };
		_mock.CheckInRepository.Setup(repo => repo.ListAllAsync()).ReturnsAsync([]);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
		_mock.CheckInRepository.Verify(repo => repo.ListAllAsync(), Times.Once);
	}

	[Fact]
	public async Task Test_ListCheckInsByFilterUseCase_Stranger_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListCheckInsByFilterUseCase>();
		var command = new ListCheckInsByFilterCommand { ChallengeId = ChallengeId, RequesterId = MockData.UserId6 };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.ChallengeContentIsForParticipants, result.GetMessage());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		_mock.CheckInRepository.Verify(repo => repo.ListByChallengeIdAsync(It.IsAny<Guid>()), Times.Never);
	}

	[Fact]
	public async Task Test_ListCheckInsByFilterUseCase_OwnerWhoIsNotMember_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListCheckInsByFilterUseCase>();
		var command = new ListCheckInsByFilterCommand { ChallengeId = ChallengeId, RequesterId = MockData.UserId1 };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}

	[Fact]
	public async Task Test_GetCheckInByIdUseCase_Stranger_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetCheckInByIdUseCase>();
		var command = new GetCheckInByIdCommand(MockData.CheckInId1) { RequesterId = MockData.UserId6 };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
	}

	[Fact]
	public async Task Test_GetCheckInByIdUseCase_Member_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetCheckInByIdUseCase>();
		var checkIn = _mock.CheckIns.First(checkIn => checkIn.Id == MockData.CheckInId1);
		var command = new GetCheckInByIdCommand(checkIn.Id) { RequesterId = checkIn.UserId };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
	}
}
