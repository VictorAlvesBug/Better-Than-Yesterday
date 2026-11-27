using System.Security.Claims;
using System.Text.Encodings.Web;
using Bug.BetterThanYesterday.Application.Auth;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Bug.BetterThanYesterday.API.Auth;

public sealed class GoogleIdTokenAuthHandler(
	IOptionsMonitor<AuthenticationSchemeOptions> options,
	ILoggerFactory logger,
	UrlEncoder encoder,
	IGoogleIdTokenValidator validator,
	GoogleUserLinker linker)
	: AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
	public const string SchemeName = "GoogleIdToken";

	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		var header = Request.Headers.Authorization.ToString();
		if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
			return AuthenticateResult.NoResult();

		var token = header["Bearer ".Length..].Trim();
		GoogleIdentity? identity;
		User? user;

		try
		{
			identity = await validator.ValidateAsync(token, Context.RequestAborted);
			if (identity is null)
				return AuthenticateResult.Fail("Token do Google inválido.");

			user = await linker.FindAndLinkAsync(identity.Email, identity.Subject);
		}
		catch (ArgumentException)
		{
			return AuthenticateResult.Fail("Token do Google inválido.");
		}
		var claims = new List<Claim>
		{
			new(ClaimTypes.Email, identity.Email),
			new(GoogleClaimTypes.Sub, identity.Subject)
		};

		if (user is not null)
			claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));

		var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
		return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
	}

	protected override Task HandleChallengeAsync(AuthenticationProperties properties)
	{
		Response.StatusCode = StatusCodes.Status401Unauthorized;
		return Task.CompletedTask;
	}
}
