using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Configurations;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Uploads;

namespace Bug.BetterThanYesterday.Application.Uploads.UploadPhoto;

public sealed class UploadPhotoUseCase(
	IPhotoStorage photoStorage,
	IAwsConfig awsConfig)
	: IUseCase<UploadPhotoCommand>
{
	public async Task<IResult> HandleAsync(UploadPhotoCommand command)
	{
		try
		{
			command.Validate();

			if (command.Content.Length > UploadPhotoCommand.MaxPhotoBytes)
				return Result.Rejected(Messages.UploadPhotoTooLarge, RejectionType.PayloadTooLarge);

			var format = ImageFormat.Detect(command.Content);

			if (format is null)
				return Result.Rejected(Messages.UploadMustBeAPhoto);

			if (!format.Accepts(command.ContentType))
				return Result.Rejected(Messages.UploadContentTypeDoesNotMatchPhoto);

			if (string.IsNullOrWhiteSpace(awsConfig.AccessKey)
				|| string.IsNullOrWhiteSpace(awsConfig.SecretKey)
				|| string.IsNullOrWhiteSpace(awsConfig.BucketName))
				return Result.Rejected(Messages.AwsConfigNotConfigured);

			var key = PhotoUploadLocation.BuildKey(command.UserId, format.Extension);
			await photoStorage.UploadAsync(key, command.Content, format.ContentType);

			return Result.Success(
				new UploadedPhotoModel { FileUrl = PhotoUploadLocation.PublicUrl(awsConfig, key) },
				Messages.PhotoSuccessfullyUploaded);
		}
		catch (Exception ex)
		{
			return Result.Rejected(ex.Message);
		}
	}
}
