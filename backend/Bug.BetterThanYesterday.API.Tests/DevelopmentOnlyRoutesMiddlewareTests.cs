using Bug.BetterThanYesterday.API.DevelopmentOnly;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Moq;
using Xunit;

namespace Bug.BetterThanYesterday.API.Tests;

public class DevelopmentOnlyRoutesMiddlewareTests
{
	[Theory]
	[InlineData("/testapi/Challenges")]
	[InlineData("/testapi/AdminSettings/PersistMockData")]
	[InlineData("/testapi/AdminSettings/DeleteMockData")]
	[InlineData("/TESTAPI/AdminSettings/MoveInTime")]
	public async Task Test_DevelopmentOnlyRoutesMiddleware_TestApiOutsideDevelopment_ShouldReturnNotFound(string path)
	{
		// Arrange
		var (context, nextCalled) = await InvokeAsync(Environments.Production, path);

		// Assert
		Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
		Assert.False(nextCalled);
	}

	[Fact]
	public async Task Test_DevelopmentOnlyRoutesMiddleware_DevelopmentOnlyEndpointOutsideDevelopment_ShouldReturnNotFound()
	{
		// Arrange
		var (context, nextCalled) = await InvokeAsync(Environments.Production, "/api/AdminSettings/MoveInTime", new DevelopmentOnlyAttribute());

		// Assert
		Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
		Assert.False(nextCalled);
	}

	[Fact]
	public async Task Test_DevelopmentOnlyRoutesMiddleware_MoveInTimePathWithoutEndpointMetadata_ShouldReturnNotFound()
	{
		// Arrange — cobre o path mesmo sem metadata de endpoint resolvido
		var (context, nextCalled) = await InvokeAsync(Environments.Production, "/api/AdminSettings/MoveInTime");

		// Assert
		Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
		Assert.False(nextCalled);
	}

	[Theory]
	[InlineData("/testapi/AdminSettings/DeleteMockData")]
	[InlineData("/api/AdminSettings/MoveInTime")]
	public async Task Test_DevelopmentOnlyRoutesMiddleware_InDevelopment_ShouldCallNext(string path)
	{
		// Arrange
		var (_, nextCalled) = await InvokeAsync(Environments.Development, path, new DevelopmentOnlyAttribute());

		// Assert
		Assert.True(nextCalled);
	}

	[Fact]
	public async Task Test_DevelopmentOnlyRoutesMiddleware_RegularApiOutsideDevelopment_ShouldCallNext()
	{
		// Arrange
		var (_, nextCalled) = await InvokeAsync(Environments.Production, "/api/Challenges");

		// Assert
		Assert.True(nextCalled);
	}

	private static async Task<(HttpContext Context, bool NextCalled)> InvokeAsync(string environmentName, string path, params object[] endpointMetadata)
	{
		var environment = new Mock<IWebHostEnvironment>();
		environment.Setup(env => env.EnvironmentName).Returns(environmentName);

		var context = new DefaultHttpContext();
		context.Request.Path = path;
		context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(endpointMetadata), path));

		var nextCalled = false;
		var middleware = new DevelopmentOnlyRoutesMiddleware(_ =>
		{
			nextCalled = true;
			return Task.CompletedTask;
		}, environment.Object);

		// Act
		await middleware.InvokeAsync(context);

		return (context, nextCalled);
	}
}
