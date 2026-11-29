using System.Text;

namespace Bug.BetterThanYesterday.Application.Tests.Commons;

public static class PhotoBytes
{
	public static byte[] Jpeg(int length = 64)
		=> Pad([0xFF, 0xD8, 0xFF, 0xE0], length);

	public static byte[] Png()
		=> Pad([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], 64);

	public static byte[] Webp()
		=> Pad([.. Ascii("RIFF"), 0x24, 0x00, 0x00, 0x00, .. Ascii("WEBPVP8 ")], 64);

	public static byte[] Heic()
		=> Pad([0x00, 0x00, 0x00, 0x18, .. Ascii("ftypheic"), 0x00, 0x00, 0x00, 0x00, .. Ascii("mif1heic")], 64);

	private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

	private static byte[] Pad(byte[] header, int length)
	{
		var content = new byte[length];
		header.CopyTo(content, 0);
		return content;
	}
}
