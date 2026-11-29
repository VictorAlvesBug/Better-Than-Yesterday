using Bug.BetterThanYesterday.API.DevelopmentOnly;
using Bug.BetterThanYesterday.Application.AdminSettings;
using Bug.BetterThanYesterday.Application.AdminSettings.DeleteMockData;
using Bug.BetterThanYesterday.Application.AdminSettings.MoveInTime;
using Bug.BetterThanYesterday.Application.AdminSettings.PersistMockData;
using Bug.BetterThanYesterday.Application.Auth;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Strings;
using Microsoft.AspNetCore.Mvc;

namespace Bug.BetterThanYesterday.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AdminSettingsController(
	IUseCase<MoveInTimeCommand> moveInTimeUseCase,
	IUseCase<PersistMockDataCommand> persistMockDataUseCase,
	IUseCase<DeleteMockDataCommand> deleteMockDataUseCase)
	: ControllerBase
{
	[DevelopmentOnly]
	[HttpPatch(nameof(MoveInTime))]
	[HttpPatch($"~/testapi/[controller]/{nameof(MoveInTime)}")]
	public async Task<IActionResult> MoveInTime([FromBody] MoveInTimeCommand command)
	{
		if (!PlatformAdmin.Is(AuthenticatedActor.Email(User)))
			return StatusCode(
				StatusCodes.Status403Forbidden,
				Result.Rejected(Messages.OnlyPlatformAdminCanMoveTime, RejectionType.Forbidden));

		var result = await moveInTimeUseCase.HandleAsync(command);

		if (result.IsSuccess())
		{
			return StatusCode(StatusCodes.Status200OK, result.GetMessage());
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpPut($"~/testapi/[controller]/{nameof(PersistMockData)}")]
	public async Task<IActionResult> PersistMockData()
	{
		var result = await persistMockDataUseCase.HandleAsync(new PersistMockDataCommand());

		if (result.IsSuccess())
		{
			return StatusCode(StatusCodes.Status200OK, result.GetMessage());
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpDelete($"~/testapi/[controller]/{nameof(DeleteMockData)}")]
	public async Task<IActionResult> DeleteMockData()
	{
		var result = await deleteMockDataUseCase.HandleAsync(new DeleteMockDataCommand());

		if (result.IsSuccess())
		{
			return StatusCode(StatusCodes.Status200OK, result.GetMessage());
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}
}
