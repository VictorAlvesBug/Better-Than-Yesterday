namespace Bug.BetterThanYesterday.Infrastructure.Payments;

internal sealed record AsaasCustomerRequest(
	string Name,
	string CpfCnpj,
	string Email,
	string ExternalReference);

internal sealed record AsaasPaymentRequest(
	string Customer,
	string BillingType,
	decimal Value,
	string DueDate,
	string Description,
	string ExternalReference);

internal sealed record AsaasIdResponse(string Id);

internal sealed record AsaasPixQrCodeResponse(
	string EncodedImage,
	string Payload,
	string? ExpirationDate);
