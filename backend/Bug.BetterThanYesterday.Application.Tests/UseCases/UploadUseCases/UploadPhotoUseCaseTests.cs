using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Tests.Commons;
using Bug.BetterThanYesterday.Application.Uploads;
using Bug.BetterThanYesterday.Application.Uploads.UploadPhoto;
using Bug.BetterThanYesterday.Domain.Configurations;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Uploads;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.UploadUseCases;

public class UploadPhotoUseCaseTests : BaseUseCaseTests
{
	private static readonly Guid UserId = Guid.Parse("3f1c2a9e-5b7d-4e8f-9a01-23456789abcd");

	public UploadPhotoUseCaseTests()
	{
		_mocker.Use<IAwsConfig>(MockedPhotos.AwsConfig);
	}

	public static TheoryData<byte[], string, string> ValidPhotos => new()
	{
		{ PhotoBytes.Jpeg(), "image/jpeg", ".jpg" },
		{ PhotoBytes.Png(), "image/png", ".png" },
		{ PhotoBytes.Webp(), "image/webp", ".webp" },
		{ PhotoBytes.Heic(), "image/heic", ".heic" },
	};

	[Theory]
	[MemberData(nameof(ValidPhotos))]
	public async Task Test_UploadPhotoUseCase_ValidPhoto_ShouldReturnSuccess(byte[] content, string contentType, string extension)
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();
		var command = BuildCommand(content, contentType);

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.PhotoSuccessfullyUploaded, result.GetMessage());

		var fileUrl = Assert.IsType<Result<UploadedPhotoModel>>(result).Data.FileUrl;
		Assert.EndsWith(extension, fileUrl);
		Assert.True(PhotoUploadLocation.BelongsTo(fileUrl, UserId, MockedPhotos.AwsConfig));

		_mocker.GetMock<IPhotoStorage>().Verify(storage => storage.UploadAsync(
			It.Is<string>(key => key.StartsWith($"uploads/{UserId}/") && key.EndsWith(extension)),
			content,
			contentType), Times.Once);
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_KeyAlwaysUnderUserPrefix_ShouldIgnoreAnyClientName()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();
		var keys = new List<string>();
		_mocker.GetMock<IPhotoStorage>()
			.Setup(storage => storage.UploadAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<string>()))
			.Callback<string, byte[], string>((key, _, _) => keys.Add(key))
			.Returns(Task.CompletedTask);

		// Act
		await useCase.HandleAsync(BuildCommand(PhotoBytes.Jpeg(), "image/jpeg"));
		await useCase.HandleAsync(BuildCommand(PhotoBytes.Jpeg(), "image/jpeg"));

		// Assert
		Assert.Equal(2, keys.Count);
		Assert.All(keys, key => Assert.Matches($"^uploads/{UserId}/[0-9a-f]{{32}}\\.jpg$", key));
		Assert.NotEqual(keys[0], keys[1]);
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_NotAnImage_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();
		var pdf = "%PDF-1.7 conteudo qualquer"u8.ToArray();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(pdf, "application/pdf"));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.UploadMustBeAPhoto, result.GetMessage());
		VerifyNothingUploaded();
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_NotAnImageDeclaredAsJpeg_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();
		var script = "<script>alert(1)</script>"u8.ToArray();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(script, "image/jpeg"));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.UploadMustBeAPhoto, result.GetMessage());
		VerifyNothingUploaded();
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_ContentTypeDoesNotMatchContent_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(PhotoBytes.Png(), "image/jpeg"));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.UploadContentTypeDoesNotMatchPhoto, result.GetMessage());
		VerifyNothingUploaded();
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_PhotoLargerThan5Mb_ShouldReturnPayloadTooLarge()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();
		var content = PhotoBytes.Jpeg(UploadPhotoCommand.MaxPhotoBytes + 1);

		// Act
		var result = await useCase.HandleAsync(BuildCommand(content, "image/jpeg"));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.UploadPhotoTooLarge, result.GetMessage());
		Assert.Equal(413, result.GetStatusCode());
		VerifyNothingUploaded();
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_PhotoWithExactly5Mb_ShouldReturnSuccess()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();
		var content = PhotoBytes.Jpeg(UploadPhotoCommand.MaxPhotoBytes);

		// Act
		var result = await useCase.HandleAsync(BuildCommand(content, "image/jpeg"));

		// Assert
		Assert.True(result.IsSuccess());
	}

	[Fact]
	public async Task Test_UploadPhotoUseCase_EmptyContent_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<UploadPhotoUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand([], "image/jpeg"));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Contains(Messages.EnterUploadPhoto, result.GetMessage());
		VerifyNothingUploaded();
	}

	private static UploadPhotoCommand BuildCommand(byte[] content, string contentType)
		=> new()
		{
			UserId = UserId,
			Content = content,
			ContentType = contentType
		};

	private void VerifyNothingUploaded()
		=> _mocker.GetMock<IPhotoStorage>().Verify(storage => storage.UploadAsync(
			It.IsAny<string>(),
			It.IsAny<byte[]>(),
			It.IsAny<string>()), Times.Never);
}
