using Bug.BetterThanYesterday.Domain.Users.Entities;

namespace Bug.BetterThanYesterday.Application.Users;

internal static class UserMapper
{
	public static UserModel ToModel(this User user) => new()
	{
		Id = user.Id,
		Name = user.Name,
		Email = user.Email.Value,
		PhotoUrl = user.Photo is null ? null : user.Photo.Value,
		Nickname = user.Nickname,
		PhoneNumber = user.PhoneNumber.Value,
		PixKey = user.PixKey.Value,
		PixKeyType = user.PixKey.GetPixKeyType(),
		CreatedAt = user.CreatedAt
	};

	// Contato e chave Pix só para o próprio usuário e o admin da plataforma.
	public static UserModel ToModelFor(this User user, Guid requesterId, bool isPlatformAdmin)
		=> isPlatformAdmin || user.Id == requesterId ? user.ToModel() : user.ToPublicModel();

	private static UserModel ToPublicModel(this User user) => new()
	{
		Id = user.Id,
		Name = user.Name,
		PhotoUrl = user.Photo is null ? null : user.Photo.Value,
		Nickname = user.Nickname,
		CreatedAt = user.CreatedAt
	};
}
