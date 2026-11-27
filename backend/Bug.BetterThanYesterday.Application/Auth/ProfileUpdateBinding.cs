using Bug.BetterThanYesterday.Application.Users.UpdateUser;

namespace Bug.BetterThanYesterday.Application.Auth;

public static class ProfileUpdateBinding
{
	public static bool TryBind(
		UpdateUserCommand body,
		Guid authenticatedUserId,
		string tokenEmail,
		out UpdateUserCommand bound)
	{
		bound = new UpdateUserCommand(
			authenticatedUserId,
			body.Name,
			body.Email,
			body.PhotoUrl,
			body.Nickname,
			body.PhoneNumber,
			body.PixKey,
			body.PixKeyType);

		return GoogleEmailGuard.Matches(tokenEmail, body.Email);
	}
}
