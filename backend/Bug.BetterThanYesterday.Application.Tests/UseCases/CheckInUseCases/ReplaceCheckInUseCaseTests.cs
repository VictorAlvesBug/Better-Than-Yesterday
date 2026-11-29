using Bug.BetterThanYesterday.Application.CheckIns.Models;
using Bug.BetterThanYesterday.Application.CheckIns.ReplaceCheckIn;
using Bug.BetterThanYesterday.Application.Mocks;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Tests.Commons;
using Bug.BetterThanYesterday.Domain.CheckIns.Entities;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.CheckInUseCases;

public class ReplaceCheckInUseCaseTests : BaseCheckInUseCaseTests
{
	[Fact]
	public async Task Test_ReplaceCheckInUseCase_NewPhotoFromOwnUploads_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ReplaceCheckInUseCase>();
		var checkIn = ArrangeReplaceableCheckIn("https://old.example.com/checkins/foto.jpg");
		var newPhotoUrl = MockedPhotos.UploadedBy(MockData.UserId1);
		var command = BuildCommand(checkIn, newPhotoUrl);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.CheckInSuccessfullyRegistered, result.GetMessage());
		var resultData = Assert.IsType<Result<CheckInModel>>(result).Data;
		Assert.Equal(newPhotoUrl, resultData.EvidencePhotoUrl);
		_mock.CheckInRepository.Verify(x => x.UpdateAsync(It.IsAny<CheckIn>()), Times.Once);
	}

	[Fact]
	public async Task Test_ReplaceCheckInUseCase_KeepsCurrentPhoto_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ReplaceCheckInUseCase>();
		var currentPhotoUrl = "https://old.example.com/checkins/foto.jpg";
		var checkIn = ArrangeReplaceableCheckIn(currentPhotoUrl);
		var command = BuildCommand(checkIn, currentPhotoUrl);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());
		_mock.CheckInRepository.Verify(x => x.UpdateAsync(It.IsAny<CheckIn>()), Times.Once);
	}

	[Fact]
	public async Task Test_ReplaceCheckInUseCase_PhotoFromAnotherUser_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ReplaceCheckInUseCase>();
		var checkIn = ArrangeReplaceableCheckIn(MockedPhotos.UploadedBy(MockData.UserId1));
		var command = BuildCommand(checkIn, MockedPhotos.UploadedBy(MockData.UserId4));

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PhotoMustBeYourOwnUpload, result.GetMessage());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		Assert.False(checkIn.IsReplacement);
		_mock.CheckInRepository.Verify(x => x.UpdateAsync(It.IsAny<CheckIn>()), Times.Never);
	}

	private CheckIn ArrangeReplaceableCheckIn(string photoUrl)
	{
		var checkIn = CheckIn.CreateNew(
			MockData.PublicRunningChallengeId1_WithUserId1Active,
			MockData.UserId1,
			DateTime.Today,
			1,
			"Treino feito",
			photoUrl);

		_mock.CheckInRepository
			.Setup(repo => repo.GetByIdAsync(checkIn.Id))
			.ReturnsAsync(checkIn);

		return checkIn;
	}

	private static ReplaceCheckInCommand BuildCommand(CheckIn checkIn, string photoUrl)
		=> new()
		{
			CheckInId = checkIn.Id,
			UserId = checkIn.UserId,
			Title = "Treino refeito",
			EvidencePhotoUrl = photoUrl
		};
}
