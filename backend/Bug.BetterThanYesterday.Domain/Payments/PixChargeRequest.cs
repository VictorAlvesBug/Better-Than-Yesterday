namespace Bug.BetterThanYesterday.Domain.Payments;

public sealed record PixChargeRequest(
	string CustomerId,
	decimal Amount,
	DateOnly DueDate,
	string Description,
	string Reference);
