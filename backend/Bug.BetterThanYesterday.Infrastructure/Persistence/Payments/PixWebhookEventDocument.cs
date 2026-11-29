using MongoDB.Bson.Serialization.Attributes;

namespace Bug.BetterThanYesterday.Infrastructure.Persistence.Payments;

public sealed class PixWebhookEventDocument
{
	[BsonId]
	public string Id { get; set; } = string.Empty;
	public string Event { get; set; } = string.Empty;
	public DateTime ReceivedAt { get; set; }
}
