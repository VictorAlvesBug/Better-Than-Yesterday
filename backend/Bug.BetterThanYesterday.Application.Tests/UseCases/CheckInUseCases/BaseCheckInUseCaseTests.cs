using Bug.BetterThanYesterday.Application.Tests.Commons;
using Bug.BetterThanYesterday.Application.Tests.Extensions;
using Bug.BetterThanYesterday.Domain.Configurations;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.CheckInUseCases;

public class BaseCheckInUseCaseTests : BaseUseCaseTests
{
    public BaseCheckInUseCaseTests()
    {
        _mock = _mocker.SetupForCheckIns();
        _mocker.Use<IAwsConfig>(MockedPhotos.AwsConfig);
    }
}