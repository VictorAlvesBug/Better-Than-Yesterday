using Bug.BetterThanYesterday.API.Controllers;
using Bug.BetterThanYesterday.Application.Uploads.UploadPhoto;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Uploads;
using Bug.BetterThanYesterday.Infrastructure.Configurations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using Moq;
using System.Security.Claims;
using Xunit;
using IResult = Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure.IResult;

namespace Bug.BetterThanYesterday.API.Tests;

public class UploadsControllerTests
{
	private static readonly Guid TokenUserId = Guid.Parse("9b2e7c41-0d3a-4f5b-8e6c-1a2b3c4d5e6f");
	private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

	private readonly Mock<IPhotoStorage> _photoStorage = new();
	private readonly AwsConfig _awsConfig = new()
	{
		AccessKey = "test-key",
		SecretKey = "test-secret",
		Region = "sa-east-1",
		BucketName = "test-bucket"
	};

	[Fact]
	public async Task Test_UploadPhoto_KeyFromTokenUser_ShouldIgnoreClientUserIdAndFileName()
	{
		// Arrange
		var otherUserId = Guid.NewGuid();
		var controller = BuildController(
			Authenticated(TokenUserId),
			PhotoForm($"../uploads/{otherUserId}/escolhido.php", "image/jpeg", ("userId", otherUserId.ToString())));

		// Act
		var response = await controller.Upload();

		// Assert
		var created = Assert.IsType<CreatedResult>(response);
		Assert.StartsWith($"https://test-bucket.s3.sa-east-1.amazonaws.com/uploads/{TokenUserId}/", created.Location);
		_photoStorage.Verify(storage => storage.UploadAsync(
			It.Is<string>(key => key.StartsWith($"uploads/{TokenUserId}/") && key.EndsWith(".jpg") && !key.Contains("escolhido")),
			JpegBytes,
			"image/jpeg"), Times.Once);
	}

	[Fact]
	public async Task Test_UploadPhoto_WithoutAuthenticatedUser_ShouldReturnUnauthorized()
	{
		// Arrange
		var controller = BuildController(new ClaimsPrincipal(new ClaimsIdentity()), PhotoForm("foto.jpg", "image/jpeg"));

		// Act
		var response = await controller.Upload();

		// Assert
		Assert.IsType<UnauthorizedResult>(response);
		VerifyNothingUploaded();
	}

	[Fact]
	public async Task Test_UploadPhoto_WithoutPhotoField_ShouldReturnBadRequest()
	{
		// Arrange
		var controller = BuildController(Authenticated(TokenUserId), new FormCollection([]));

		// Act
		var response = await controller.Upload();

		// Assert
		var rejected = Assert.IsType<ObjectResult>(response);
		Assert.Equal(StatusCodes.Status400BadRequest, rejected.StatusCode);
		Assert.Equal(Messages.EnterUploadPhoto, Assert.IsAssignableFrom<IResult>(rejected.Value).GetMessage());
		VerifyNothingUploaded();
	}

	[Fact]
	public async Task Test_UploadPhoto_LyingContentType_ShouldReturnBadRequest()
	{
		// Arrange
		var controller = BuildController(Authenticated(TokenUserId), PhotoForm("foto.png", "image/png"));

		// Act
		var response = await controller.Upload();

		// Assert
		var rejected = Assert.IsType<ObjectResult>(response);
		Assert.Equal(StatusCodes.Status400BadRequest, rejected.StatusCode);
		Assert.Equal(Messages.UploadContentTypeDoesNotMatchPhoto, Assert.IsAssignableFrom<IResult>(rejected.Value).GetMessage());
		VerifyNothingUploaded();
	}

	private UploadsController BuildController(ClaimsPrincipal user, FormCollection form)
	{
		var httpContext = new DefaultHttpContext { User = user };
		httpContext.Request.ContentType = "multipart/form-data; boundary=teste";
		httpContext.Request.Form = form;

		var useCase = new UploadPhotoUseCase(_photoStorage.Object, _awsConfig);
		return new UploadsController(useCase)
		{
			ControllerContext = new ControllerContext { HttpContext = httpContext }
		};
	}

	private static ClaimsPrincipal Authenticated(Guid userId)
		=> new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));

	private static FormCollection PhotoForm(string fileName, string contentType, params (string Name, string Value)[] fields)
	{
		var file = new FormFile(new MemoryStream(JpegBytes), 0, JpegBytes.Length, UploadsController.PhotoFieldName, fileName)
		{
			Headers = new HeaderDictionary(),
			ContentType = contentType
		};

		var values = fields.ToDictionary(field => field.Name, field => new StringValues(field.Value));
		return new FormCollection(values, new FormFileCollection { file });
	}

	private void VerifyNothingUploaded()
		=> _photoStorage.Verify(storage => storage.UploadAsync(
			It.IsAny<string>(),
			It.IsAny<byte[]>(),
			It.IsAny<string>()), Times.Never);
}
