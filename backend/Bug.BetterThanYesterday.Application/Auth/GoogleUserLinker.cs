using Bug.BetterThanYesterday.Domain.Users;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;

namespace Bug.BetterThanYesterday.Application.Auth;

public sealed class GoogleUserLinker(IUserRepository users)
{
	public async Task<User?> FindAndLinkAsync(string email, string googleSub)
	{
		var normalized = Email.Create(email);
		var byEmail = await users.GetByEmailAsync(normalized);

		if (byEmail is not null)
		{
			await LinkSubAsync(byEmail, googleSub);
			return byEmail;
		}

		var bySub = await users.GetByGoogleSubAsync(googleSub);
		if (bySub is null)
			return null;

		if (!string.Equals(bySub.Email.Value, normalized.Value, StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				bySub.UpdateEmail(normalized.Value);
				await users.UpdateAsync(bySub);
			}
			catch (ArgumentException)
			{
				return bySub;
			}
		}

		return bySub;
	}

	private async Task LinkSubAsync(User user, string googleSub)
	{
		if (user.GoogleSub == googleSub)
			return;

		var owner = await users.GetByGoogleSubAsync(googleSub);
		if (owner is not null && owner.Id != user.Id)
			return;

		user.AssignGoogleSub(googleSub);
		await users.UpdateAsync(user);
	}
}
