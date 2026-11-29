namespace Bug.BetterThanYesterday.Domain.Payments;

public sealed record PixCustomer(Guid UserId, string Name, string Email, string TaxId);
