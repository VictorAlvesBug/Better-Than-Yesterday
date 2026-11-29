using Bug.BetterThanYesterday.Application.Mocks;
using Bug.BetterThanYesterday.Application.Penalties.Models;
using Bug.BetterThanYesterday.Application.Penalties.PayPenalty;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Tests.UseCases.ChallengeUseCases;
using Bug.BetterThanYesterday.Domain.Ledger;
using Bug.BetterThanYesterday.Domain.Ledger.Entities;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.Entities;
using Bug.BetterThanYesterday.Domain.Penalties.ValueObjects;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.PenaltyUseCases;

public class PayPenaltyUseCaseTests : BaseChallengeUseCaseTests
{
	private static readonly Guid ChallengeId = MockData.PrivateFinishedChallengeId4_WithUserId2ActiveAndUserId3Blocked;

	private readonly Penalty _penalty = Penalty.CreateNew(ChallengeId, MockData.UserId2, new DateOnly(2024, 6, 10), 10m);

	public PayPenaltyUseCaseTests()
	{
		_mocker.GetMock<IPenaltyRepository>()
			.Setup(repo => repo.GetByIdAsync(_penalty.Id))
			.ReturnsAsync(_penalty);
		_mocker.GetMock<ILedgerRepository>()
			.Setup(repo => repo.ListByChallengeIdAsync(It.IsAny<Guid>()))
			.ReturnsAsync([]);
	}

	[Fact]
	public async Task Test_PayPenaltyUseCase_PlatformAdmin_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<PayPenaltyUseCase>();
		var command = new PayPenaltyCommand(ChallengeId, _penalty.Id, MockData.UserId1, isPlatformAdmin: true);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess(), result.GetMessage());
		Assert.Equal(Messages.PenaltySuccessfullyPaid, result.GetMessage());
		var resultData = Assert.IsType<Result<PenaltyModel>>(result).Data;
		Assert.Equal(_penalty.Id, resultData.Id);
		Assert.Equal(PenaltyStatus.Paid, _penalty.Status);

		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(_penalty), Times.Once);
		_mocker.GetMock<ILedgerRepository>().Verify(repo => repo.AddAsync(It.IsAny<LedgerEntry>()), Times.Once);
	}

	[Fact]
	public async Task Test_PayPenaltyUseCase_ChallengeOwnerWhoIsNotAdmin_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<PayPenaltyUseCase>();
		var command = new PayPenaltyCommand(ChallengeId, _penalty.Id, MockData.UserId1, isPlatformAdmin: false);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.OnlyPlatformAdminCanConfirmPenaltyPayment, result.GetMessage());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		Assert.Equal(PenaltyStatus.Pending, _penalty.Status);

		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<Penalty>()), Times.Never);
		_mocker.GetMock<ILedgerRepository>().Verify(repo => repo.AddAsync(It.IsAny<LedgerEntry>()), Times.Never);
	}

	[Fact]
	public async Task Test_PayPenaltyUseCase_PenalizedMemberWhoIsNotAdmin_ShouldReturnForbidden()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<PayPenaltyUseCase>();
		var command = new PayPenaltyCommand(ChallengeId, _penalty.Id, MockData.UserId2, isPlatformAdmin: false);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal((int)RejectionType.Forbidden, result.GetStatusCode());
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<Penalty>()), Times.Never);
	}
}
