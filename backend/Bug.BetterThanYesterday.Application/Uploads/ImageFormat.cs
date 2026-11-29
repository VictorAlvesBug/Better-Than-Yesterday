namespace Bug.BetterThanYesterday.Application.Uploads;

public sealed class ImageFormat
{
	public static readonly ImageFormat Jpeg = new("image/jpeg", ".jpg", "image/jpg");
	public static readonly ImageFormat Png = new("image/png", ".png");
	public static readonly ImageFormat Webp = new("image/webp", ".webp");
	public static readonly ImageFormat Heic = new("image/heic", ".heic", "image/heif");

	private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
	private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
	private static readonly string[] HeicBrands = ["heic", "heix", "heim", "heis", "hevc", "hevx", "mif1", "msf1"];

	public string ContentType { get; }
	public string Extension { get; }
	private readonly string[] _acceptedContentTypes;

	private ImageFormat(string contentType, string extension, params string[] aliases)
	{
		ContentType = contentType;
		Extension = extension;
		_acceptedContentTypes = [contentType, .. aliases];
	}

	public bool Accepts(string declaredContentType)
	{
		var mediaType = declaredContentType.Split(';')[0].Trim().ToLowerInvariant();
		return _acceptedContentTypes.Contains(mediaType);
	}

	public static ImageFormat? Detect(byte[] content)
	{
		if (content.AsSpan().StartsWith(JpegSignature))
			return Jpeg;

		if (content.AsSpan().StartsWith(PngSignature))
			return Png;

		if (HasAscii(content, 0, "RIFF") && HasAscii(content, 8, "WEBP"))
			return Webp;

		if (HasAscii(content, 4, "ftyp") && HeicBrands.Any(brand => HasAscii(content, 8, brand)))
			return Heic;

		return null;
	}

	private static bool HasAscii(byte[] content, int offset, string text)
	{
		if (content.Length < offset + text.Length)
			return false;

		for (var i = 0; i < text.Length; i++)
		{
			if (content[offset + i] != text[i])
				return false;
		}

		return true;
	}
}
