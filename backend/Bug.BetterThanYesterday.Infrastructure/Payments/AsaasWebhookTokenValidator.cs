using System.Security.Cryptography;
using System.Text;
using Bug.BetterThanYesterday.Domain.Payments;

namespace Bug.BetterThanYesterday.Infrastructure.Payments;

public sealed class AsaasWebhookTokenValidator(AsaasConfig config) : IPixWebhookTokenValidator
{
	public bool IsValid(string? token)
	{
		if (string.IsNullOrEmpty(config.WebhookToken) || string.IsNullOrEmpty(token))
			return false;

		return CryptographicOperations.FixedTimeEquals(
			SHA256.HashData(Encoding.UTF8.GetBytes(token)),
			SHA256.HashData(Encoding.UTF8.GetBytes(config.WebhookToken)));
	}
}
