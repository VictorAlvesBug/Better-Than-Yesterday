using Bug.BetterThanYesterday.Domain.Payments;
using MongoDB.Driver;

namespace Bug.BetterThanYesterday.Infrastructure.Persistence.Payments;

public sealed class PixWebhookEventRepository(IMongoCollection<PixWebhookEventDocument> collection)
	: IPixWebhookEventRepository
{
	public async Task<bool> ExistsAsync(string eventId)
	{
		return await collection.CountDocumentsAsync(doc => doc.Id == eventId) > 0;
	}

	public async Task RegisterAsync(string eventId, string eventType)
	{
		try
		{
			await collection.InsertOneAsync(new PixWebhookEventDocument
			{
				Id = eventId,
				Event = eventType,
				ReceivedAt = DateTime.Now
			});
		}
		catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
		{
			// Entrega simultânea do mesmo evento: o _id já garante que ele fica registrado uma vez só.
		}
	}
}
