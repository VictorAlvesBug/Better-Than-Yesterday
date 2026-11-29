using Bug.BetterThanYesterday.Application.Auth;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Strings;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Bug.BetterThanYesterday.API.Auth;

internal static class AuthHttp
{
	public static IActionResult? RequireActor(ClaimsPrincipal user, out Guid userId)
	{
		if (AuthenticatedActor.TryGetUserId(user, out userId))
			return null;

		return new UnauthorizedResult();
	}

	public static bool IsPlatformAdmin(ClaimsPrincipal user)
		=> PlatformAdmin.Is(AuthenticatedActor.Email(user));

	public static IActionResult EmailMismatch()
		=> new ObjectResult(Result.Rejected(
			Messages.AuthenticatedEmailDoesNotMatch,
			RejectionType.Forbidden))
		{
			StatusCode = StatusCodes.Status403Forbidden
		};
}
