namespace Bug.BetterThanYesterday.Domain.Payments;

public sealed record PixChargeResult(
	string ExternalId,
	string CopyAndPaste,
	string? QrCodeImageBase64,
	DateTime? ExpiresAt);
