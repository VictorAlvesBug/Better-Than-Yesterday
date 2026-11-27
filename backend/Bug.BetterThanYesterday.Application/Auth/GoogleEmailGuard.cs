namespace Bug.BetterThanYesterday.Application.Auth;

public static class GoogleEmailGuard
{
	public static bool Matches(string tokenEmail, string? claimedEmail)
	{
		if (string.IsNullOrWhiteSpace(claimedEmail))
			return true;

		return string.Equals(tokenEmail.Trim(), claimedEmail.Trim(), StringComparison.OrdinalIgnoreCase);
	}
}
