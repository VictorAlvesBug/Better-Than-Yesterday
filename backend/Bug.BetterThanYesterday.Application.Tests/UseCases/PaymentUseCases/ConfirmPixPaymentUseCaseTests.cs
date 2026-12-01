using Bug.BetterThanYesterday.Application.Payments.ConfirmPixPayment;
using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.Entities;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.ValueObjects;
using Bug.BetterThanYesterday.Domain.Ledger;
using Bug.BetterThanYesterday.Domain.Ledger.Entities;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.Entities;
using Bug.BetterThanYesterday.Domain.Penalties.ValueObjects;
using Bug.BetterThanYesterday.Domain.Strings;
using Moq;
using Moq.AutoMock;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.PaymentUseCases;

public class ConfirmPixPaymentUseCaseTests
{
	private const string ValidToken = "token-valido";
	private const string Reference = "ref-opaca";
	private readonly AutoMocker _mocker = new();
	private readonly Penalty _penalty;
	private readonly ChallengeMember _member;

	public ConfirmPixPaymentUseCaseTests()
	{
		_penalty = Penalty.CreateNew(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 11, 20), 10m);
		_penalty.AssignCharge(Reference);
		_member = ChallengeMember.CreateNew(_penalty.ChallengeId, _penalty.UserId);
		_member.MarkAsBlocked();

		_mocker.GetMock<IPixWebhookTokenValidator>()
			.Setup(validator => validator.IsValid(ValidToken))
			.Returns(true);

		_mocker.GetMock<IPenaltyRepository>()
			.Setup(repo => repo.GetByExternalPaymentIdAsync(Reference))
			.ReturnsAsync(_penalty);

		_mocker.GetMock<IPenaltyRepository>()
			.Setup(repo => repo.HasPendingPenaltiesAsync(_penalty.ChallengeId, _penalty.UserId))
			.ReturnsAsync(false);

		_mocker.GetMock<ILedgerRepository>()
			.Setup(repo => repo.ListByChallengeIdAsync(It.IsAny<Guid>()))
			.ReturnsAsync([]);

		_mocker.GetMock<IChallengeMemberRepository>()
			.Setup(repo => repo.GetByIdAsync(_member.Id))
			.ReturnsAsync(_member);
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_InvalidToken_ShouldReturnUnauthorized()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();
		var command = BuildCommand(token: "token-errado");

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(401, result.GetStatusCode());
		Assert.Equal(Messages.InvalidPixWebhookToken, result.GetMessage());
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.ExistsAsync(It.IsAny<string>()), Times.Never);
		AssertPenaltyWasNotSettled();
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_RepeatedEvent_ShouldReturnSuccessWithoutReprocessing()
	{
		// Arrange
		_mocker.GetMock<IPixWebhookEventRepository>()
			.Setup(repo => repo.ExistsAsync("evt_1"))
			.ReturnsAsync(true);
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.PixWebhookEventAlreadyProcessed, result.GetMessage());
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.GetByExternalPaymentIdAsync(It.IsAny<string>()), Times.Never);
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
		AssertPenaltyWasNotSettled();
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_ConfirmedEvent_ShouldIgnoreAndRegister()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(eventType: "PAYMENT_CONFIRMED"));

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.PixWebhookEventIgnored, result.GetMessage());
		Assert.Equal(PenaltyStatus.Pending, _penalty.Status);
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync("evt_1", "PAYMENT_CONFIRMED"), Times.Once);
		AssertPenaltyWasNotSettled();
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_PaymentReceived_ShouldSettlePenalty()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.PixPaymentConfirmed, result.GetMessage());
		Assert.Equal(PenaltyStatus.Paid, _penalty.Status);
		Assert.Equal(PaymentMethod.Pix, _penalty.PaymentMethod);
		Assert.Equal(Reference, _penalty.ExternalPaymentId);
		Assert.Equal(ChallengeMemberStatus.Active, _member.Status);

		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(_penalty), Times.Once);
		_mocker.GetMock<ILedgerRepository>().Verify(repo => repo.AddAsync(It.Is<LedgerEntry>(entry =>
			entry.PenaltyId == _penalty.Id && entry.Amount == 10m)), Times.Once);
		_mocker.GetMock<IChallengeMemberRepository>().Verify(repo => repo.UpdateAsync(_member), Times.Once);
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync("evt_1", ConfirmPixPaymentUseCase.PaymentReceivedEvent), Times.Once);
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_AmountMismatch_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(value: 9.99m));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PixPaymentAmountMismatch, result.GetMessage());
		Assert.Equal(PenaltyStatus.Pending, _penalty.Status);
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync("evt_1", It.IsAny<string>()), Times.Once);
		AssertPenaltyWasNotSettled();
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_UnknownReference_ShouldReturnNotFound()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(reference: "ref-desconhecida"));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PenaltyNotFound, result.GetMessage());
		Assert.Equal(404, result.GetStatusCode());
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync("evt_1", It.IsAny<string>()), Times.Once);
		AssertPenaltyWasNotSettled();
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_PenaltyAlreadyPaid_ShouldReturnRejected()
	{
		// Arrange
		_penalty.MarkAsPaid(PaymentMethod.Manual, Guid.NewGuid());
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PenaltyAlreadyPaid, result.GetMessage());
		Assert.Equal(PaymentMethod.Manual, _penalty.PaymentMethod);
		AssertPenaltyWasNotSettled();
	}

	[Fact]
	public async Task Test_ConfirmPixPaymentUseCase_RetryAfterLedgerFailure_ShouldCompleteSettlement()
	{
		// Arrange
		_mocker.GetMock<ILedgerRepository>()
			.SetupSequence(repo => repo.AddAsync(It.IsAny<LedgerEntry>()))
			.ThrowsAsync(new InvalidOperationException("ledger indisponível"))
			.Returns(Task.CompletedTask);
		var useCase = _mocker.CreateInstance<ConfirmPixPaymentUseCase>();

		// Act
		await Assert.ThrowsAsync<InvalidOperationException>(() => useCase.HandleAsync(BuildCommand()));
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
		await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.Equal(PenaltyStatus.Paid, _penalty.Status);
		Assert.Equal(ChallengeMemberStatus.Active, _member.Status);
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(_penalty), Times.Once);
		_mocker.GetMock<ILedgerRepository>().Verify(repo => repo.AddAsync(It.Is<LedgerEntry>(entry =>
			entry.PenaltyId == _penalty.Id && entry.Amount == 10m)), Times.Exactly(2));
		_mocker.GetMock<IChallengeMemberRepository>().Verify(repo => repo.UpdateAsync(_member), Times.Once);
		_mocker.GetMock<IPixWebhookEventRepository>().Verify(repo => repo.RegisterAsync("evt_1", ConfirmPixPaymentUseCase.PaymentReceivedEvent), Times.Once);
	}

	private static ConfirmPixPaymentCommand BuildCommand(
		string token = ValidToken,
		string eventType = ConfirmPixPaymentUseCase.PaymentReceivedEvent,
		string reference = Reference,
		decimal value = 10m) => new()
	{
		AuthToken = token,
		EventId = "evt_1",
		Event = eventType,
		PaymentReference = reference,
		PaymentValue = value
	};

	private void AssertPenaltyWasNotSettled()
	{
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<Penalty>()), Times.Never);
		_mocker.GetMock<ILedgerRepository>().Verify(repo => repo.AddAsync(It.IsAny<LedgerEntry>()), Times.Never);
		_mocker.GetMock<IChallengeMemberRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<ChallengeMember>()), Times.Never);
	}
}
