namespace Bug.BetterThanYesterday.API.Auth;

public sealed class GoogleAuthOptions
{
	public GoogleAuthOptions(string? clientIds)
	{
		ClientIds = (clientIds ?? string.Empty)
			.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
	}

	public IReadOnlyList<string> ClientIds { get; }
}
