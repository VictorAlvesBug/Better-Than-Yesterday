using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Bug.BetterThanYesterday.Domain.Configurations;
using Bug.BetterThanYesterday.Domain.Uploads;
using Bug.BetterThanYesterday.Infrastructure.Configurations;
using Microsoft.Extensions.Options;

namespace Bug.BetterThanYesterday.Infrastructure.S3;

public sealed class S3PhotoStorage(IOptions<AwsConfig> awsConfigOptions)
	: IPhotoStorage
{
	public async Task UploadAsync(string key, byte[] content, string contentType)
	{
		IAwsConfig config = awsConfigOptions.Value;
		var region = RegionEndpoint.GetBySystemName(config.Region);

		using var client = new AmazonS3Client(config.AccessKey, config.SecretKey, region);
		using var stream = new MemoryStream(content);

		var request = new PutObjectRequest
		{
			BucketName = config.BucketName,
			Key = key,
			InputStream = stream,
			ContentType = contentType
		};

		await client.PutObjectAsync(request);
	}
}
