using Bug.BetterThanYesterday.Application.SeedWork;
using Bug.BetterThanYesterday.Domain.Strings;

namespace Bug.BetterThanYesterday.Application.Uploads.UploadPhoto;

public class UploadPhotoCommand : ICommand
{
	public const int MaxPhotoBytes = 5 * 1024 * 1024;

	public required Guid UserId { get; init; }
	public required byte[] Content { get; init; }
	public required string ContentType { get; init; }

	public void Validate()
	{
		if (UserId == Guid.Empty)
			throw new ArgumentNullException(nameof(UserId), Messages.EnterUserId);

		if (Content.Length == 0)
			throw new ArgumentException(Messages.EnterUploadPhoto, nameof(Content));

		if (string.IsNullOrWhiteSpace(ContentType))
			throw new ArgumentException(Messages.EnterUploadContentType, nameof(ContentType));
	}
}
