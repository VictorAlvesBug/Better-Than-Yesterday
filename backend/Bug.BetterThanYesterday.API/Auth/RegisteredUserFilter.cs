using Bug.BetterThanYesterday.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Bug.BetterThanYesterday.API.Auth;

public sealed class RegisteredUserFilter : IAuthorizationFilter
{
	public void OnAuthorization(AuthorizationFilterContext context)
	{
		var endpoint = context.HttpContext.GetEndpoint();
		if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
			return;

		if (endpoint?.Metadata.GetMetadata<AllowUnregisteredAttribute>() is not null)
			return;

		if (AuthenticatedActor.TryGetUserId(context.HttpContext.User, out _))
			return;

		context.Result = new UnauthorizedResult();
	}
}
