using Bug.BetterThanYesterday.Domain.Payments;

namespace Bug.BetterThanYesterday.Infrastructure.Payments;

public sealed class DevPixGateway : IPixGateway
{
	public Task<string> CreateCustomerAsync(PixCustomer customer)
	{
		return Task.FromResult($"cus_dev_{customer.UserId:N}");
	}

	public Task<PixChargeResult> CreateChargeAsync(PixChargeRequest request)
	{
		var cents = decimal.Round(request.Amount * 100m, 0, MidpointRounding.AwayFromZero).ToString("0");
		var payload = $"00020126BR.GOV.BCB.PIX{request.Reference}54{cents}5802BR";
		var expiresAt = request.DueDate.ToDateTime(new TimeOnly(23, 59, 59));
		return Task.FromResult(new PixChargeResult($"pay_dev_{Guid.NewGuid():N}", payload, null, expiresAt));
	}

	public Task<PixTransferResult> SendAsync(string pixKey, decimal amount, string description)
	{
		return Task.FromResult(new PixTransferResult(Guid.NewGuid().ToString("N")));
	}
}
