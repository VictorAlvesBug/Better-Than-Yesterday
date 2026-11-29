using Bug.BetterThanYesterday.Application.Tests.Commons;
using Bug.BetterThanYesterday.Application.Tests.Extensions;
using Bug.BetterThanYesterday.Domain.Configurations;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.UserUseCases;

public class BaseUserUseCaseTests : BaseUseCaseTests
{
	public BaseUserUseCaseTests()
	{
		_mock = _mocker.SetupForUsers();
		_mocker.Use<IAwsConfig>(MockedPhotos.AwsConfig);
	}
}
