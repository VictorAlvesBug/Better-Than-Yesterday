using Bug.BetterThanYesterday.Application.SeedWork;
using Bug.BetterThanYesterday.Domain.Strings;

namespace Bug.BetterThanYesterday.Application.Payments.ConfirmPixPayment;

public sealed class ConfirmPixPaymentCommand : ICommand
{
	public string? AuthToken { get; init; }
	public required string EventId { get; init; }
	public required string Event { get; init; }
	public string? PaymentReference { get; init; }
	public decimal? PaymentValue { get; init; }

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(EventId))
			throw new ArgumentException(Messages.EnterPixWebhookEventId, nameof(EventId));

		if (string.IsNullOrWhiteSpace(Event))
			throw new ArgumentException(Messages.EnterPixWebhookEvent, nameof(Event));
	}
}
