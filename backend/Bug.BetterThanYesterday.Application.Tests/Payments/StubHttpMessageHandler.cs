using System.Net;
using System.Text;

namespace Bug.BetterThanYesterday.Application.Tests.Payments;

internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
	private readonly Queue<(HttpStatusCode Status, string Body)> _responses = new();

	public List<RecordedRequest> Requests { get; } = [];

	public StubHttpMessageHandler Enqueue(HttpStatusCode status, string body)
	{
		_responses.Enqueue((status, body));
		return this;
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
		var accessToken = request.Headers.TryGetValues("access_token", out var values) ? values.Single() : null;
		Requests.Add(new RecordedRequest(request.Method, request.RequestUri!, accessToken, body));

		var (status, responseBody) = _responses.Dequeue();
		return new HttpResponseMessage(status)
		{
			Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
		};
	}
}

internal sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? AccessToken, string? Body);
