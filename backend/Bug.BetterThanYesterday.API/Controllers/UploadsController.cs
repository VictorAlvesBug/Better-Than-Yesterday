using Bug.BetterThanYesterday.API.Auth;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Uploads;
using Bug.BetterThanYesterday.Application.Uploads.UploadPhoto;
using Bug.BetterThanYesterday.Domain.Strings;
using Microsoft.AspNetCore.Mvc;
using IResult = Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure.IResult;

namespace Bug.BetterThanYesterday.API.Controllers;

[Route("api/[controller]")]
[Route("testapi/[controller]")]
[ApiController]
public class UploadsController(IUseCase<UploadPhotoCommand> uploadPhotoUseCase)
	: ControllerBase
{
	public const string PhotoFieldName = "photo";
	private const int MultipartOverheadBytes = 64 * 1024;
	private const int MaxRequestBytes = UploadPhotoCommand.MaxPhotoBytes + MultipartOverheadBytes;

	[HttpPost]
	[RequestSizeLimit(MaxRequestBytes)]
	[RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
	public async Task<IActionResult> Upload()
	{
		if (AuthHttp.RequireActor(User, out var userId) is { } denied)
			return denied;

		IFormFile? photo;
		try
		{
			photo = await ReadPhotoAsync();
		}
		catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
		{
			return Rejected(Result.Rejected(Messages.UploadPhotoTooLarge, RejectionType.PayloadTooLarge));
		}
		catch (InvalidDataException)
		{
			return Rejected(Result.Rejected(Messages.EnterUploadPhoto));
		}

		if (photo is null)
			return Rejected(Result.Rejected(Messages.EnterUploadPhoto));

		var command = new UploadPhotoCommand
		{
			UserId = userId,
			Content = await ReadAllBytesAsync(photo),
			ContentType = photo.ContentType
		};

		var result = await uploadPhotoUseCase.HandleAsync(command);

		if (result.IsSuccess())
		{
			var data = ((Result<UploadedPhotoModel>)result).Data;
			return Created(data.FileUrl, result);
		}

		if (result.IsRejected())
			return Rejected(result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	private async Task<IFormFile?> ReadPhotoAsync()
	{
		if (!Request.HasFormContentType)
			return null;

		var form = await Request.ReadFormAsync();
		return form.Files.GetFile(PhotoFieldName);
	}

	private static async Task<byte[]> ReadAllBytesAsync(IFormFile photo)
	{
		using var buffer = new MemoryStream();
		await photo.CopyToAsync(buffer);
		return buffer.ToArray();
	}

	private ObjectResult Rejected(IResult result)
		=> StatusCode(result.GetStatusCode(), result);
}
