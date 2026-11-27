using Google.Apis.Auth;

namespace Bug.BetterThanYesterday.API.Auth;

public sealed class GoogleIdTokenValidator(GoogleAuthOptions options) : IGoogleIdTokenValidator
{
	public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		if (string.IsNullOrWhiteSpace(idToken) || options.ClientIds.Count == 0)
			return null;

		try
		{
			var payload = await GoogleJsonWebSignature.ValidateAsync(
				idToken,
				new GoogleJsonWebSignature.ValidationSettings
				{
					Audience = options.ClientIds
				});

			if (!payload.EmailVerified
				|| string.IsNullOrWhiteSpace(payload.Email)
				|| string.IsNullOrWhiteSpace(payload.Subject))
				return null;

			return new GoogleIdentity(payload.Email, payload.Subject);
		}
		catch (InvalidJwtException)
		{
			return null;
		}
	}
}
