using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Domain.Strings;

namespace Bug.BetterThanYesterday.Infrastructure.Payments;

public sealed class AsaasPixGateway(HttpClient httpClient, AsaasConfig config) : IPixGateway
{
	private const string PixBillingType = "PIX";
	private const string DueDateFormat = "yyyy-MM-dd";
	private const string ExpirationDateFormat = "yyyy-MM-dd HH:mm:ss";
	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

	public async Task<string> CreateCustomerAsync(PixCustomer customer)
	{
		var body = new AsaasCustomerRequest(
			customer.Name,
			customer.TaxId,
			customer.Email,
			customer.UserId.ToString("N"));

		using var response = await PostAsync("customers", body);

		if (response.StatusCode == HttpStatusCode.BadRequest)
			throw new InvalidOperationException(Messages.PixCustomerRejected);

		var created = await ReadAsync<AsaasIdResponse>(response);
		return created.Id;
	}

	public async Task<PixChargeResult> CreateChargeAsync(PixChargeRequest request)
	{
		var body = new AsaasPaymentRequest(
			request.CustomerId,
			PixBillingType,
			request.Amount,
			request.DueDate.ToString(DueDateFormat, CultureInfo.InvariantCulture),
			request.Description,
			request.Reference);

		using var paymentResponse = await PostAsync("payments", body);
		var payment = await ReadAsync<AsaasIdResponse>(paymentResponse);

		using var qrCodeResponse = await GetAsync($"payments/{Uri.EscapeDataString(payment.Id)}/pixQrCode");
		var qrCode = await ReadAsync<AsaasPixQrCodeResponse>(qrCodeResponse);

		return new PixChargeResult(
			payment.Id,
			qrCode.Payload,
			qrCode.EncodedImage,
			ParseExpirationDate(qrCode.ExpirationDate));
	}

	public Task<PixTransferResult> SendAsync(string pixKey, decimal amount, string description)
		=> Task.FromException<PixTransferResult>(new NotSupportedException(Messages.PixTransferNotAvailable));

	private async Task<HttpResponseMessage> PostAsync<TBody>(string path, TBody body)
	{
		using var request = BuildRequest(HttpMethod.Post, path);
		request.Content = JsonContent.Create(body, options: JsonOptions);
		return await httpClient.SendAsync(request);
	}

	private async Task<HttpResponseMessage> GetAsync(string path)
	{
		using var request = BuildRequest(HttpMethod.Get, path);
		return await httpClient.SendAsync(request);
	}

	private HttpRequestMessage BuildRequest(HttpMethod method, string path)
	{
		if (!config.HasApiKey)
			throw new InvalidOperationException(Messages.PixProviderNotConfigured);

		var request = new HttpRequestMessage(method, new Uri(config.BaseAddress(), path));
		request.Headers.Add("access_token", config.ApiKey);
		return request;
	}

	private static async Task<TResponse> ReadAsync<TResponse>(HttpResponseMessage response)
	{
		if (!response.IsSuccessStatusCode)
			throw new HttpRequestException(Messages.PixProviderUnavailable, null, response.StatusCode);

		return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions)
			?? throw new HttpRequestException(Messages.PixProviderUnavailable);
	}

	private static DateTime? ParseExpirationDate(string? expirationDate)
	{
		var parsed = DateTime.TryParseExact(
			expirationDate,
			ExpirationDateFormat,
			CultureInfo.InvariantCulture,
			DateTimeStyles.None,
			out var value);

		return parsed ? value : null;
	}
}
