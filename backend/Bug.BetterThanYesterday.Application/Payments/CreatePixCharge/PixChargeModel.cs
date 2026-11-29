namespace Bug.BetterThanYesterday.Application.Payments.CreatePixCharge;

public sealed record PixChargeModel(
	string CopyAndPaste,
	string? QrCodeImageBase64,
	DateTime? ExpiresAt,
	decimal Amount);
