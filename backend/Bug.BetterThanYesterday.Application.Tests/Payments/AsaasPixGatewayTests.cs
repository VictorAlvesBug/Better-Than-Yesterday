using System.Net;
using System.Text.Json;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Infrastructure.Payments;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.Payments;

public class AsaasPixGatewayTests
{
	private const string ApiKey = "$aact_hmlg_teste";
	private readonly StubHttpMessageHandler _handler = new();
	private readonly AsaasConfig _config = new(ApiKey, "https://api-sandbox.asaas.com/v3", "webhook-token");

	[Fact]
	public async Task Test_AsaasPixGateway_CreateCustomer_ShouldPostCustomerAndReturnId()
	{
		// Arrange
		_handler.Enqueue(HttpStatusCode.OK, """{"object":"customer","id":"cus_000005219613"}""");
		var gateway = CreateGateway();
		var userId = Guid.NewGuid();

		// Act
		var customerId = await gateway.CreateCustomerAsync(new PixCustomer(userId, "Jane Doe", "jane@email.com", "52998224725"));

		// Assert
		Assert.Equal("cus_000005219613", customerId);
		var request = Assert.Single(_handler.Requests);
		Assert.Equal(HttpMethod.Post, request.Method);
		Assert.Equal("https://api-sandbox.asaas.com/v3/customers", request.Uri.ToString());
		Assert.Equal(ApiKey, request.AccessToken);

		using var body = JsonDocument.Parse(request.Body!);
		Assert.Equal("Jane Doe", body.RootElement.GetProperty("name").GetString());
		Assert.Equal("52998224725", body.RootElement.GetProperty("cpfCnpj").GetString());
		Assert.Equal("jane@email.com", body.RootElement.GetProperty("email").GetString());
		Assert.Equal(userId.ToString("N"), body.RootElement.GetProperty("externalReference").GetString());
	}

	[Fact]
	public async Task Test_AsaasPixGateway_CreateCustomerRejected_ShouldThrowFriendlyMessage()
	{
		// Arrange
		_handler.Enqueue(HttpStatusCode.BadRequest, """{"errors":[{"code":"invalid_cpfCnpj","description":"CPF inválido"}]}""");
		var gateway = CreateGateway();

		// Act
		var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
			gateway.CreateCustomerAsync(new PixCustomer(Guid.NewGuid(), "Jane", "jane@email.com", "11111111111")));

		// Assert
		Assert.Equal(Messages.PixCustomerRejected, exception.Message);
	}

	[Fact]
	public async Task Test_AsaasPixGateway_CreateCharge_ShouldPostPaymentAndFetchQrCode()
	{
		// Arrange
		_handler
			.Enqueue(HttpStatusCode.OK, """{"object":"payment","id":"pay_080225913252","status":"PENDING"}""")
			.Enqueue(HttpStatusCode.OK, """{"encodedImage":"iVBORw0K","payload":"00020101pix","expirationDate":"2026-11-30 23:59:59"}""");
		var gateway = CreateGateway();
		var request = new PixChargeRequest("cus_1", 12.5m, new DateOnly(2026, 11, 29), "Multa", "ref-opaca");

		// Act
		var charge = await gateway.CreateChargeAsync(request);

		// Assert
		Assert.Equal("pay_080225913252", charge.ExternalId);
		Assert.Equal("00020101pix", charge.CopyAndPaste);
		Assert.Equal("iVBORw0K", charge.QrCodeImageBase64);
		Assert.Equal(new DateTime(2026, 11, 30, 23, 59, 59), charge.ExpiresAt);

		Assert.Equal(2, _handler.Requests.Count);
		var payment = _handler.Requests[0];
		Assert.Equal("https://api-sandbox.asaas.com/v3/payments", payment.Uri.ToString());

		using var body = JsonDocument.Parse(payment.Body!);
		Assert.Equal("cus_1", body.RootElement.GetProperty("customer").GetString());
		Assert.Equal("PIX", body.RootElement.GetProperty("billingType").GetString());
		Assert.Equal(12.5m, body.RootElement.GetProperty("value").GetDecimal());
		Assert.Equal("2026-11-29", body.RootElement.GetProperty("dueDate").GetString());
		Assert.Equal("ref-opaca", body.RootElement.GetProperty("externalReference").GetString());

		var qrCode = _handler.Requests[1];
		Assert.Equal(HttpMethod.Get, qrCode.Method);
		Assert.Equal("https://api-sandbox.asaas.com/v3/payments/pay_080225913252/pixQrCode", qrCode.Uri.ToString());
		Assert.Equal(ApiKey, qrCode.AccessToken);
	}

	[Fact]
	public async Task Test_AsaasPixGateway_ProviderError_ShouldThrowUnavailable()
	{
		// Arrange
		_handler.Enqueue(HttpStatusCode.InternalServerError, "{}");
		var gateway = CreateGateway();
		var request = new PixChargeRequest("cus_1", 10m, new DateOnly(2026, 11, 29), "Multa", "ref");

		// Act
		var exception = await Assert.ThrowsAsync<HttpRequestException>(() => gateway.CreateChargeAsync(request));

		// Assert
		Assert.Equal(Messages.PixProviderUnavailable, exception.Message);
	}

	[Fact]
	public async Task Test_AsaasPixGateway_WithoutApiKey_ShouldThrowNotConfigured()
	{
		// Arrange
		var gateway = new AsaasPixGateway(new HttpClient(_handler), _config with { ApiKey = string.Empty });

		// Act
		var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
			gateway.CreateCustomerAsync(new PixCustomer(Guid.NewGuid(), "Jane", "jane@email.com", "52998224725")));

		// Assert
		Assert.Equal(Messages.PixProviderNotConfigured, exception.Message);
		Assert.Empty(_handler.Requests);
	}

	[Theory]
	[InlineData("webhook-token", true)]
	[InlineData("webhook-tokeN", false)]
	[InlineData("", false)]
	[InlineData(null, false)]
	public void Test_AsaasWebhookTokenValidator_Token_ShouldMatchOnlyConfiguredToken(string? token, bool expected)
	{
		// Arrange
		var validator = new AsaasWebhookTokenValidator(_config);

		// Act
		var isValid = validator.IsValid(token);

		// Assert
		Assert.Equal(expected, isValid);
	}

	[Fact]
	public void Test_AsaasWebhookTokenValidator_WithoutConfiguredToken_ShouldRejectEverything()
	{
		// Arrange
		var validator = new AsaasWebhookTokenValidator(_config with { WebhookToken = string.Empty });

		// Act
		var isValid = validator.IsValid(string.Empty);

		// Assert
		Assert.False(isValid);
	}

	private AsaasPixGateway CreateGateway() => new(new HttpClient(_handler), _config);
}
