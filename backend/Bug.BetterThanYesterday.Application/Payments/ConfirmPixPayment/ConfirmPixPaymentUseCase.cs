using Bug.BetterThanYesterday.Application.Penalties;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.Ledger;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.ValueObjects;
using Bug.BetterThanYesterday.Domain.Strings;

namespace Bug.BetterThanYesterday.Application.Payments.ConfirmPixPayment;

public sealed class ConfirmPixPaymentUseCase(
	IPixWebhookTokenValidator webhookTokenValidator,
	IPixWebhookEventRepository webhookEventRepository,
	IPenaltyRepository penaltyRepository,
	ILedgerRepository ledgerRepository,
	IChallengeMemberRepository challengeMemberRepository)
	: IUseCase<ConfirmPixPaymentCommand>
{
	// CONFIRMED pode ser provisório (até 72h em conta PF); só RECEIVED quita a multa.
	public const string PaymentReceivedEvent = "PAYMENT_RECEIVED";

	public async Task<IResult> HandleAsync(ConfirmPixPaymentCommand command)
	{
		if (!webhookTokenValidator.IsValid(command.AuthToken))
			return Result.Rejected(Messages.InvalidPixWebhookToken, RejectionType.Unauthorized);

		command.Validate();

		if (await webhookEventRepository.ExistsAsync(command.EventId))
			return Result.Success(Messages.PixWebhookEventAlreadyProcessed);

		var result = await ProcessAsync(command);
		await webhookEventRepository.RegisterAsync(command.EventId, command.Event);
		return result;
	}

	private async Task<IResult> ProcessAsync(ConfirmPixPaymentCommand command)
	{
		if (command.Event != PaymentReceivedEvent)
			return Result.Success(Messages.PixWebhookEventIgnored);

		if (string.IsNullOrWhiteSpace(command.PaymentReference))
			return Result.Rejected(Messages.EnterPixPaymentReference);

		var penalty = await penaltyRepository.GetByExternalPaymentIdAsync(command.PaymentReference);

		if (penalty is null)
			return Result.Rejected(Messages.PenaltyNotFound, RejectionType.NotFound);

		if (penalty.Status == PenaltyStatus.Paid && penalty.PaymentMethod == PaymentMethod.Pix)
			await PenaltySettlement.CompleteAsync(
				penalty,
				penaltyRepository,
				ledgerRepository,
				challengeMemberRepository);

		if (penalty.Status != PenaltyStatus.Pending)
			return Result.Rejected(Messages.PenaltyAlreadyPaid);

		if (command.PaymentValue != penalty.Amount)
			return Result.Rejected(Messages.PixPaymentAmountMismatch);

		await PenaltySettlement.SettleAsync(
			penalty,
			PaymentMethod.Pix,
			null,
			penaltyRepository,
			ledgerRepository,
			challengeMemberRepository);

		return Result.Success(PenaltyMapper.ToModel(penalty), Messages.PixPaymentConfirmed);
	}
}
