namespace Bug.BetterThanYesterday.Domain.Payments;

public interface IPixWebhookTokenValidator
{
	bool IsValid(string? token);
}
