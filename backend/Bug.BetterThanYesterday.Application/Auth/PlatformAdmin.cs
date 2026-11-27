namespace Bug.BetterThanYesterday.Application.Auth;

public static class PlatformAdmin
{
	public const string Email = "victoralvesbug@gmail.com";

	public static bool Is(string? email)
		=> !string.IsNullOrWhiteSpace(email)
			&& string.Equals(email.Trim(), Email, StringComparison.OrdinalIgnoreCase);
}
