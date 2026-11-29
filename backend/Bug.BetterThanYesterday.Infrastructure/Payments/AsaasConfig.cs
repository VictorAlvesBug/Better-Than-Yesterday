namespace Bug.BetterThanYesterday.Infrastructure.Payments;

public sealed record AsaasConfig(string ApiKey, string BaseUrl, string WebhookToken)
{
	public const string SandboxBaseUrl = "https://api-sandbox.asaas.com/v3";

	public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

	public static AsaasConfig FromEnvironment()
	{
		var baseUrl = Environment.GetEnvironmentVariable("ASAAS_BASE_URL");

		return new AsaasConfig(
			Environment.GetEnvironmentVariable("ASAAS_API_KEY") ?? string.Empty,
			string.IsNullOrWhiteSpace(baseUrl) ? SandboxBaseUrl : baseUrl.Trim(),
			Environment.GetEnvironmentVariable("ASAAS_WEBHOOK_TOKEN") ?? string.Empty);
	}

	public Uri BaseAddress() => new($"{BaseUrl.TrimEnd('/')}/");
}
