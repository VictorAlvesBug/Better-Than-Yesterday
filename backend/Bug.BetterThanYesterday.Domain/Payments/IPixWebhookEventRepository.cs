namespace Bug.BetterThanYesterday.Domain.Payments;

public interface IPixWebhookEventRepository
{
	Task<bool> ExistsAsync(string eventId);
	Task RegisterAsync(string eventId, string eventType);
}
