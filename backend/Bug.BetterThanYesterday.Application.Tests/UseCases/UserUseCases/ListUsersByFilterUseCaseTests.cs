using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Users;
using Bug.BetterThanYesterday.Application.Users.ListUsersByFilter;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.UserUseCases;

public class ListUsersByFilterUseCaseTests : BaseUserUseCaseTests
{
	[Fact]
	public async Task Test_ListUsersByFilterUseCase_PlatformAdminWithoutEmail_ShouldReturnAllUsers()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListUsersByFilterUseCase>();
		var command = new ListUsersByFilterCommand { RequesterId = Guid.NewGuid(), IsPlatformAdmin = true };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.UsersSuccessfullyFound, result.GetMessage());

		var resultData = Assert.IsType<Result<IEnumerable<UserModel>>>(result).Data.ToList();
		Assert.Equal(_mock.Users.Count, resultData.Count);
		Assert.All(resultData, user => Assert.NotNull(user.Email));

		_mock.UserRepository.Verify(repo => repo.ListAllAsync(), Times.Once);
	}

	[Fact]
	public async Task Test_ListUsersByFilterUseCase_NonAdminWithoutEmail_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListUsersByFilterUseCase>();
		var command = new ListUsersByFilterCommand { RequesterId = _mock.Users[0].Id };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(403, result.GetStatusCode());
		Assert.Equal(Messages.EnterEmailToFindUsers, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.ListAllAsync(), Times.Never);
	}

	[Fact]
	public async Task Test_ListUsersByFilterUseCase_OwnEmail_ShouldReturnFullUser()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListUsersByFilterUseCase>();
		var requester = _mock.Users[0];
		var command = new ListUsersByFilterCommand { Email = requester.Email.Value, RequesterId = requester.Id };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());

		var user = Assert.Single(Assert.IsType<Result<IEnumerable<UserModel>>>(result).Data);
		Assert.Equal(requester.Id, user.Id);
		Assert.Equal(requester.Email.Value, user.Email);
		Assert.Equal(requester.PhoneNumber.Value, user.PhoneNumber);
		Assert.Equal(requester.PixKey.Value, user.PixKey);
	}

	[Fact]
	public async Task Test_ListUsersByFilterUseCase_OtherUsersEmail_ShouldReturnOnlyPublicData()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ListUsersByFilterUseCase>();
		var requester = _mock.Users[0];
		var other = _mock.Users[1];
		var command = new ListUsersByFilterCommand { Email = other.Email.Value, RequesterId = requester.Id };

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());

		var user = Assert.Single(Assert.IsType<Result<IEnumerable<UserModel>>>(result).Data);
		Assert.Equal(other.Id, user.Id);
		Assert.Equal(other.Name, user.Name);
		Assert.Equal(other.Nickname, user.Nickname);
		Assert.Null(user.Email);
		Assert.Null(user.PhoneNumber);
		Assert.Null(user.PixKey);
		Assert.Null(user.PixKeyType);
	}
}
