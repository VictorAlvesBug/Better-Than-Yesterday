namespace Bug.BetterThanYesterday.API.DevelopmentOnly;

public sealed class DevelopmentOnlyRoutesMiddleware(RequestDelegate next, IWebHostEnvironment environment)
{
	public const string TestApiPrefix = "/testapi";

	public Task InvokeAsync(HttpContext context)
	{
		if (environment.IsDevelopment() || !IsDevelopmentOnly(context))
			return next(context);

		context.Response.StatusCode = StatusCodes.Status404NotFound;
		return Task.CompletedTask;
	}

	private static bool IsDevelopmentOnly(HttpContext context)
	{
		var path = context.Request.Path;
		if (path.StartsWithSegments(TestApiPrefix, StringComparison.OrdinalIgnoreCase))
			return true;

		// Cobre MoveInTime mesmo se o endpoint ainda não estiver resolvido.
		if (path.StartsWithSegments("/api/AdminSettings/MoveInTime", StringComparison.OrdinalIgnoreCase))
			return true;

		return context.GetEndpoint()?.Metadata.GetMetadata<DevelopmentOnlyAttribute>() is not null;
	}
}
