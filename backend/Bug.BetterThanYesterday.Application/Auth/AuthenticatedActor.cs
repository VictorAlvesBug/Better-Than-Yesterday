using System.Security.Claims;

namespace Bug.BetterThanYesterday.Application.Auth;

public static class AuthenticatedActor
{
	public static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
	{
		var raw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
		return Guid.TryParse(raw, out userId) && userId != Guid.Empty;
	}

	public static string? Email(ClaimsPrincipal principal)
		=> principal.FindFirst(ClaimTypes.Email)?.Value;

	public static string? GoogleSub(ClaimsPrincipal principal)
		=> principal.FindFirst(GoogleClaimTypes.Sub)?.Value;
}
