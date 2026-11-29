namespace Bug.BetterThanYesterday.Domain.Payments;

public interface IPixGateway
{
	Task<string> CreateCustomerAsync(PixCustomer customer);
	Task<PixChargeResult> CreateChargeAsync(PixChargeRequest request);
	Task<PixTransferResult> SendAsync(string pixKey, decimal amount, string description);
}
