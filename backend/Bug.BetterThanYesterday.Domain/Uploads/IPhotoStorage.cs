namespace Bug.BetterThanYesterday.Domain.Uploads;

public interface IPhotoStorage
{
	Task UploadAsync(string key, byte[] content, string contentType);
}
