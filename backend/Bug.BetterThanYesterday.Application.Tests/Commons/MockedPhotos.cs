using Bug.BetterThanYesterday.Domain.Uploads;
using Bug.BetterThanYesterday.Infrastructure.Configurations;

namespace Bug.BetterThanYesterday.Application.Tests.Commons;

public static class MockedPhotos
{
	public static readonly AwsConfig AwsConfig = new()
	{
		AccessKey = "test-key",
		SecretKey = "test-secret",
		Region = "sa-east-1",
		BucketName = "test-bucket"
	};

	public static string UploadedBy(Guid userId)
		=> PhotoUploadLocation.PublicUrl(AwsConfig, PhotoUploadLocation.BuildKey(userId, ".jpg"));
}
