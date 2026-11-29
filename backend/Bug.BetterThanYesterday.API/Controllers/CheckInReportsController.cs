using Bug.BetterThanYesterday.Application.Reports.CreateCheckInReport;
using Bug.BetterThanYesterday.Application.Reports.ListCheckInReports;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.API.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Bug.BetterThanYesterday.API.Controllers;

[Route("api/[controller]")]
[Route("testapi/[controller]")]
[ApiController]
public class CheckInReportsController(
	IUseCase<CreateCheckInReportCommand> createCheckInReportUseCase,
	IUseCase<ListCheckInReportsCommand> listCheckInReportsUseCase)
	: ControllerBase
{
	[HttpPost]
	public async Task<IActionResult> Create([FromBody] CreateCheckInReportCommand command)
	{
		var result = await createCheckInReportUseCase.HandleAsync(command);

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpGet]
	public async Task<IActionResult> List([FromQuery] Guid challengeId, [FromQuery] Guid? requesterId)
	{
		_ = requesterId;
		if (AuthHttp.RequireActor(User, out var actorId) is { } denied)
			return denied;

		var result = await listCheckInReportsUseCase.HandleAsync(new ListCheckInReportsCommand
		{
			ChallengeId = challengeId,
			RequesterId = actorId,
			IsPlatformAdmin = AuthHttp.IsPlatformAdmin(User)
		});

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}
}
