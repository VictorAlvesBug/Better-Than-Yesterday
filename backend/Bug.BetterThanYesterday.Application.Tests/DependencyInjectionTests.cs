using Bug.BetterThanYesterday.Application.DependencyInjection;
using Bug.BetterThanYesterday.Application.Reports.CreateCheckInReport;
using Bug.BetterThanYesterday.Domain.Configurations;
using Bug.BetterThanYesterday.Infrastructure.Configurations;
using Bug.BetterThanYesterday.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests;

public class DependencyInjectionTests
{

	[Fact]
	public void ShouldValidadeAllDepencencies()
	{
		// Arrange
		var services = new ServiceCollection();

		var cfg = new DatabaseConfig { DatabaseName = "di-tests" };
		services.AddSingleton(Options.Create(cfg));
		services.AddSingleton<IDatabaseConfig>(_ => cfg);

		var awsCfg = new AwsConfig
		{
			AccessKey = "test-key",
			SecretKey = "test-secret",
			Region = "sa-east-1",
			BucketName = "test-bucket"
		};
		services.AddSingleton<IOptions<AwsConfig>>(Options.Create(awsCfg));
		services.AddSingleton<IAwsConfig>(_ => awsCfg);

		services.AddSingleton(Options.Create(new PlatformAdminOptions()));

		// Mock do IMongoDatabase
		var db = Substitute.For<IMongoDatabase>();
		services.AddSingleton(db);

		services.AddInfrastructureServices();
		services.AddPixGateway(useDevGateway: false);
		services.AddApplicationServices();

		var provider = services.BuildServiceProvider(validateScopes: true);
		var errorsSet = new HashSet<string>();

		// Act
		foreach (var service in services)
		{
			if (service.ServiceType.IsGenericType && service.ServiceType.ContainsGenericParameters)
				continue;

			try
			{
				using var scope = provider.CreateScope();

				if (service.ImplementationType != null)
				{
					ActivatorUtilities.CreateInstance(scope.ServiceProvider, service.ImplementationType);
				}
				else if (service.ImplementationFactory != null)
				{
					service.ImplementationFactory(scope.ServiceProvider);
				}
			}
			catch (Exception ex)
			{
				errorsSet.Add($"Service: {service.ServiceType.FullName}\nError: {ex.Message}");
			}
		}

		// Assert
		Assert.Empty(errorsSet);
		Console.WriteLine(string.Join("\n\n", errorsSet));
	}
}