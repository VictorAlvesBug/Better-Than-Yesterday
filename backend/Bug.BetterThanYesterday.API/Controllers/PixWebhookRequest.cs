namespace Bug.BetterThanYesterday.API.Controllers;

public sealed class PixWebhookRequest
{
	public string? Id { get; set; }
	public string? Event { get; set; }
	public string? DateCreated { get; set; }
	public PixWebhookPaymentRequest? Payment { get; set; }
}

public sealed class PixWebhookPaymentRequest
{
	public string? Id { get; set; }
	public string? ExternalReference { get; set; }
	public string? Status { get; set; }
	public decimal? Value { get; set; }
}
