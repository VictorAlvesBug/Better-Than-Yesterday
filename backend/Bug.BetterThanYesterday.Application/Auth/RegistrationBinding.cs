using Bug.BetterThanYesterday.Application.Users.RegisterUser;

namespace Bug.BetterThanYesterday.Application.Auth;

public static class RegistrationBinding
{
	public static bool TryBind(
		RegisterUserCommand body,
		string tokenEmail,
		string googleSub,
		out RegisterUserCommand bound)
	{
		bound = new RegisterUserCommand(
			body.Name,
			tokenEmail,
			body.PhotoUrl,
			body.Nickname,
			body.PhoneNumber,
			body.PixKey,
			body.PixKeyType,
			googleSub);

		return GoogleEmailGuard.Matches(tokenEmail, body.Email);
	}
}
