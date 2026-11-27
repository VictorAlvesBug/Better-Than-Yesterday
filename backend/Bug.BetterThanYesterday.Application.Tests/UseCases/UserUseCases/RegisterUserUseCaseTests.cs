using Bug.BetterThanYesterday.Application.Users.RegisterUser;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.UserUseCases;

public class RegisterUserUseCaseTests : BaseUserUseCaseTests
{
	[Fact]
	public async Task Test_RegisterUserUseCase_UserSuccessfullyRegistered_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<RegisterUserUseCase>();
		var command = new RegisterUserCommand(
			"Jane Doe", 
			"jane.doe@email.com",
			null,
			"Jane",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.UserSuccessfullyRegistered, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.GetByEmailAsync(It.IsAny<Email>()), Times.Once);
		_mock.UserRepository.Verify(repo => repo.AddAsync(It.IsAny<User>()), Times.Once);
	}

	[Fact]
	public async Task Test_RegisterUserUseCase_EnterUserName_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<RegisterUserUseCase>();
		var command = new RegisterUserCommand(
			string.Empty, 
			"jane.doe@email.com",
			null,
			"Jane",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsRejected());
		Assert.Contains(Messages.EnterUserName, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.GetByEmailAsync(It.IsAny<Email>()), Times.Never);
		_mock.UserRepository.Verify(repo => repo.AddAsync(It.IsAny<User>()), Times.Never);
	}

	[Fact]
	public async Task Test_RegisterUserUseCase_EnterUserEmail_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<RegisterUserUseCase>();
		var command = new RegisterUserCommand(
			"Jane Doe", 
			string.Empty,
			null,
			"Jane",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsRejected());
		Assert.Contains(Messages.EnterUserEmail, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.GetByEmailAsync(It.IsAny<Email>()), Times.Never);
		_mock.UserRepository.Verify(repo => repo.AddAsync(It.IsAny<User>()), Times.Never);
	}

	[Fact]
	public async Task Test_RegisterUserUseCase_EnterValidUserEmail_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<RegisterUserUseCase>();
		var command = new RegisterUserCommand(
			"Jane Doe", 
			"invalid_email",
			null,
			"Jane",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsRejected());
		Assert.Contains(Messages.EnterValidUserEmail, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.GetByEmailAsync(It.IsAny<Email>()), Times.Never);
		_mock.UserRepository.Verify(repo => repo.AddAsync(It.IsAny<User>()), Times.Never);
	}

	[Fact]
	public async Task Test_RegisterUserUseCase_UserEmailAlreadyRegistered_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<RegisterUserUseCase>();
		var firstUser = _mock.Users[0];
		var command = new RegisterUserCommand(
			"Other Name", 
			firstUser.Email.Value,
			null,
			"Jane",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber));

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.NotNull(result);
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.UserEmailAlreadyRegistered, result.GetMessage());

		_mock.UserRepository.Verify(repo => repo.GetByEmailAsync(It.IsAny<Email>()), Times.Once);
		_mock.UserRepository.Verify(repo => repo.AddAsync(It.IsAny<User>()), Times.Never);
	}

	[Fact]
	public async Task Test_RegisterUserUseCase_GoogleSub_ShouldPersistOnUser()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<RegisterUserUseCase>();
		User? saved = null;
		_mock.UserRepository
			.Setup(repo => repo.AddAsync(It.IsAny<User>()))
			.Callback<User>(user => saved = user);

		var command = new RegisterUserCommand(
			"Jane Doe",
			"jane.doe@email.com",
			null,
			"Jane",
			"11987654321",
			"11987654321",
			nameof(PixKeyType.PhoneNumber),
			"google-sub-1");

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());
		Assert.NotNull(saved);
		Assert.Equal("google-sub-1", saved!.GoogleSub);
	}
}
