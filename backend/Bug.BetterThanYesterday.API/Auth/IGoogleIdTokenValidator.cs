namespace Bug.BetterThanYesterday.API.Auth;

public interface IGoogleIdTokenValidator
{
	Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
