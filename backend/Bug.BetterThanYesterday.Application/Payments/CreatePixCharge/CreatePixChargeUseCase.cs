using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.Entities;
using Bug.BetterThanYesterday.Domain.Penalties.ValueObjects;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Users;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;

namespace Bug.BetterThanYesterday.Application.Payments.CreatePixCharge;

public sealed class CreatePixChargeUseCase(
	IPenaltyRepository penaltyRepository,
	IUserRepository userRepository,
	IPixGateway pixGateway)
	: IUseCase<CreatePixChargeCommand>
{
	public async Task<IResult> HandleAsync(CreatePixChargeCommand command)
	{
		command.Validate();

		var penalty = await penaltyRepository.GetByIdAsync(command.PenaltyId);

		if (penalty is null || penalty.ChallengeId != command.ChallengeId)
			return Result.Rejected(Messages.PenaltyNotFound, RejectionType.NotFound);

		if (penalty.UserId != command.UserId)
			return Result.Rejected(Messages.OnlyPenaltyOwnerCanCreatePixCharge);

		if (penalty.Status != PenaltyStatus.Pending)
			return Result.Rejected(Messages.PenaltyAlreadyPaid);

		var user = await userRepository.GetByIdAsync(command.UserId);

		if (user is null)
			return Result.Rejected(Messages.UserNotFound, RejectionType.NotFound);

		if (user.PaymentCustomerId is null)
		{
			var taxId = command.TaxIdDigits ?? user.TaxIdentification?.Value;
			var rejection = await RegisterPaymentCustomerAsync(user, taxId);

			if (rejection is not null)
				return rejection;
		}

		var charge = await CreateChargeAsync(penalty, user.PaymentCustomerId!);

		return Result.Success(
			new PixChargeModel(charge.CopyAndPaste, charge.QrCodeImageBase64, charge.ExpiresAt, penalty.Amount),
			Messages.PixChargeSuccessfullyCreated);
	}

	private async Task<IResult?> RegisterPaymentCustomerAsync(User user, string? taxId)
	{
		if (taxId is null)
			return Result.Rejected(Messages.EnterCpfToPayWithPix);

		if (!TaxIdentification.TryCreate(taxId, out _, out var errorMessage))
			return Result.Rejected(errorMessage!);

		user.AssignTaxIdentification(taxId);
		var customerId = await pixGateway.CreateCustomerAsync(
			new PixCustomer(user.Id, user.Name, user.Email.Value, taxId));

		user.AssignPaymentCustomer(customerId);
		await userRepository.UpdateAsync(user);
		return null;
	}

	private async Task<PixChargeResult> CreateChargeAsync(Penalty penalty, string customerId)
	{
		var reference = penalty.ExternalPaymentId ?? Guid.NewGuid().ToString("N");
		var charge = await pixGateway.CreateChargeAsync(new PixChargeRequest(
			customerId,
			penalty.Amount,
			DateOnly.FromDateTime(DateTime.Now),
			Messages.PixChargeDescription,
			reference));

		if (penalty.ExternalPaymentId != reference)
		{
			penalty.AssignCharge(reference);
			await penaltyRepository.UpdateAsync(penalty);
		}

		return charge;
	}
}
