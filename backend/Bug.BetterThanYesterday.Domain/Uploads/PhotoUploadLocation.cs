using Bug.BetterThanYesterday.Domain.Configurations;
using System.Text.RegularExpressions;

namespace Bug.BetterThanYesterday.Domain.Uploads;

public static class PhotoUploadLocation
{
	private static readonly Regex GeneratedFileName = new(@"^[0-9a-f]{32}\.(jpg|png|webp|heic)\z", RegexOptions.Compiled);

	public static string BuildKey(Guid userId, string extension)
		=> $"{UserPrefix(userId)}{Guid.NewGuid():N}{extension}";

	public static string PublicUrl(IAwsConfig config, string key)
		=> $"https://{config.BucketName}.s3.{config.Region}.amazonaws.com/{key}";

	public static bool BelongsTo(string photoUrl, Guid userId, IAwsConfig config)
	{
		var prefix = PublicUrl(config, UserPrefix(userId));

		if (!photoUrl.StartsWith(prefix, StringComparison.Ordinal))
			return false;

		return GeneratedFileName.IsMatch(photoUrl[prefix.Length..]);
	}

	private static string UserPrefix(Guid userId) => $"uploads/{userId}/";
}
