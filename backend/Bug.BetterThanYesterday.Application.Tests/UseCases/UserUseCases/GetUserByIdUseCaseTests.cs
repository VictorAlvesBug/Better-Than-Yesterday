using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Users;
using Bug.BetterThanYesterday.Application.Users.GetUserById;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.UserUseCases;

public class GetUserByIdUseCaseTests : BaseUserUseCaseTests
{
	[Fact]
	public async Task Test_GetUserByIdUseCase_UserSuccessfullyFound_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetUserByIdUseCase>();
		var firstUser = _mock.Users[0];
		var command = new GetUserByIdCommand(firstUser.Id) { RequesterId = firstUser.Id };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.UserSuccessfullyFound, result.GetMessage());

		var resultData = Assert.IsType<Result<UserModel>>(result).Data;
		Assert.Equal(firstUser.Id, resultData.Id);
		Assert.Equal(firstUser.Name, resultData.Name);
		Assert.Equal(firstUser.Email.Value, resultData.Email);
		Assert.Equal(firstUser.CreatedAt, resultData.CreatedAt);

		_mock.UserRepository.Verify(repo => repo.GetByIdAsync(It.IsAny<Guid>()), Times.Once);
	}

	[Fact]
	public async Task Test_GetUserByIdUseCase_UserNotFound_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetUserByIdUseCase>();
		var command = new GetUserByIdCommand(Guid.NewGuid());

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.UserNotFound, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.GetByIdAsync(It.IsAny<Guid>()), Times.Once);
	}

	[Fact]
	public async Task Test_GetUserByIdUseCase_OtherUser_ShouldReturnOnlyPublicData()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetUserByIdUseCase>();
		var other = _mock.Users[1];
		var command = new GetUserByIdCommand(other.Id) { RequesterId = _mock.Users[0].Id };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());

		var resultData = Assert.IsType<Result<UserModel>>(result).Data;
		Assert.Equal(other.Id, resultData.Id);
		Assert.Equal(other.Name, resultData.Name);
		Assert.Null(resultData.Email);
		Assert.Null(resultData.PhoneNumber);
		Assert.Null(resultData.PixKey);
		Assert.Null(resultData.PixKeyType);
	}

	[Fact]
	public async Task Test_GetUserByIdUseCase_PlatformAdmin_ShouldReturnFullUser()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<GetUserByIdUseCase>();
		var other = _mock.Users[1];
		var command = new GetUserByIdCommand(other.Id) { RequesterId = Guid.NewGuid(), IsPlatformAdmin = true };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());

		var resultData = Assert.IsType<Result<UserModel>>(result).Data;
		Assert.Equal(other.Email.Value, resultData.Email);
		Assert.Equal(other.PixKey.Value, resultData.PixKey);
	}
}
