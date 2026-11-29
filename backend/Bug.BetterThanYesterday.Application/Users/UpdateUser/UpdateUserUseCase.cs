using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Configurations;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Uploads;
using Bug.BetterThanYesterday.Domain.Users;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;

namespace Bug.BetterThanYesterday.Application.Users.UpdateUser;

public class UpdateUserUseCase(
	IUserRepository userRepository,
	IAwsConfig awsConfig)
	: IUseCase<UpdateUserCommand>
{
	public async Task<IResult> HandleAsync(UpdateUserCommand command)
	{
		try
		{
			command.Validate();

			var user = await userRepository.GetByIdAsync(command.UserId);

			if (user is null)
				return Result.Rejected(Messages.UserNotFound, RejectionType.NotFound);

			if (!AcceptsPhoto(command.PhotoUrl, user))
				return Result.Rejected(Messages.PhotoMustBeYourOwnUpload, RejectionType.Forbidden);

			if (!string.IsNullOrWhiteSpace(command.Email))
			{
				var existingEmailUser = await userRepository.GetByEmailAsync(Email.Create(command.Email));

				if (existingEmailUser is not null
					&& existingEmailUser.Id != user.Id)
				{
					return Result.Rejected(Messages.UserEmailAlreadyRegistered);
				}

				user.UpdateEmail(command.Email);
			}

			if (!string.IsNullOrWhiteSpace(command.Name))
				user.UpdateName(command.Name);

			if (!string.IsNullOrWhiteSpace(command.Nickname))
				user.UpdateNickname(command.Nickname);

			if (!string.IsNullOrWhiteSpace(command.PhoneNumber))
				user.UpdatePhoneNumber(command.PhoneNumber);

			if (!string.IsNullOrWhiteSpace(command.PhotoUrl))
				user.UpdatePhoto(command.PhotoUrl);

			if (!string.IsNullOrWhiteSpace(command.PixKey) && !string.IsNullOrWhiteSpace(command.PixKeyType))
				user.UpdatePixKey(command.PixKey, command.PixKeyType);

			await userRepository.UpdateAsync(user);
			return Result.Success(user.ToModel(), Messages.UserSuccessfullyUpdated);
		}
		catch (Exception ex)
		{
			return Result.Rejected(ex.Message);
		}
	}

	private bool AcceptsPhoto(string? photoUrl, User user)
	{
		if (string.IsNullOrWhiteSpace(photoUrl))
			return true;

		var trimmed = photoUrl.Trim();

		return trimmed == user.Photo?.Value
			|| PhotoUploadLocation.BelongsTo(trimmed, user.Id, awsConfig);
	}
}
