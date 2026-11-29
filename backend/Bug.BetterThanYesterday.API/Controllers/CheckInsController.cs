using Bug.BetterThanYesterday.Application.CheckIns.AddCheckIn;
using Bug.BetterThanYesterday.Application.CheckIns.GetCheckInById;
using Bug.BetterThanYesterday.Application.CheckIns.ListCheckInsByFilter;
using Bug.BetterThanYesterday.Application.CheckIns.ReplaceCheckIn;
using Bug.BetterThanYesterday.Application.CheckIns.ReviewCheckIn;
using Bug.BetterThanYesterday.Application.CheckIns;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.API.Auth;
using Microsoft.AspNetCore.Mvc;
using Bug.BetterThanYesterday.Application.CheckIns.Models;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Bug.BetterThanYesterday.API.Controllers;

[Route("api/[controller]")]
[Route("testapi/[controller]")]
[ApiController]
public class CheckInsController(
	IUseCase<AddCheckInCommand> addCheckInUseCase,
	IUseCase<ListCheckInsByFilterCommand> listCheckInsByFilterUseCase,
	IUseCase<GetCheckInByIdCommand> getCheckInByIdUseCase,
	IUseCase<ReviewCheckInCommand> reviewCheckInUseCase,
	IUseCase<ReplaceCheckInCommand> replaceCheckInUseCase,
	IUseCase<RemoveReviewCommand> removeReviewUseCase)
	: ControllerBase
{
	[HttpGet("{checkInId}")]
	public async Task<IActionResult> GetById(Guid checkInId)
	{
		if (AuthHttp.RequireActor(User, out var requesterId) is { } denied)
			return denied;

		var command = new GetCheckInByIdCommand(checkInId)
		{
			RequesterId = requesterId,
			IsPlatformAdmin = AuthHttp.IsPlatformAdmin(User)
		};
		var result = await getCheckInByIdUseCase.HandleAsync(command);

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpGet]
	public async Task<IActionResult> ListByFilter([FromQuery] ListCheckInsByFilterCommand filter)
	{
		if (AuthHttp.RequireActor(User, out var requesterId) is { } denied)
			return denied;

		var command = new ListCheckInsByFilterCommand
		{
			ChallengeId = filter.ChallengeId,
			UserId = filter.UserId,
			Date = filter.Date,
			Status = filter.Status,
			RequesterId = requesterId,
			IsPlatformAdmin = AuthHttp.IsPlatformAdmin(User)
		};
		var result = await listCheckInsByFilterUseCase.HandleAsync(command);

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpPost]
	public async Task<IActionResult> Add([FromBody] AddCheckInCommand body)
	{
		if (AuthHttp.RequireActor(User, out var userId) is { } denied)
			return denied;

		var command = new AddCheckInCommand
		{
			ChallengeId = body.ChallengeId,
			UserId = userId,
			Date = body.Date,
			Title = body.Title,
			EvidencePhotoUrl = body.EvidencePhotoUrl
		};
		var result = await addCheckInUseCase.HandleAsync(command);

		if (result.IsSuccess())
		{
			var data = ((Result<CheckInModel>)result).Data;
			return Created($"CheckIns/{data.Id}", result);
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpPut("{checkInId}")]
	public async Task<IActionResult> Replace(Guid checkInId, [FromBody] ReplaceCheckInRequest request)
	{
		if (AuthHttp.RequireActor(User, out var userId) is { } denied)
			return denied;

		var command = new ReplaceCheckInCommand
		{
			CheckInId = checkInId,
			UserId = userId,
			Title = request.Title,
			EvidencePhotoUrl = request.EvidencePhotoUrl
		};

		var result = await replaceCheckInUseCase.HandleAsync(command);

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpPost("{checkInId}/Reviews")]
	public async Task<IActionResult> Review(Guid checkInId, [FromBody] ReviewCheckInRequest request)
	{
		if (AuthHttp.RequireActor(User, out var reviewerId) is { } denied)
			return denied;

		var command = new ReviewCheckInCommand
		{
			CheckInId = checkInId,
			ReviewerId = reviewerId,
			Status = request.Status,
			Date = request.Date
		};

		var result = await reviewCheckInUseCase.HandleAsync(command);

		if (result.IsSuccess())
		{
			var data = ((Result<CheckInModel>)result).Data;
			return Created($"CheckIns/{data.Id}/Reviews", result);
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpDelete("{checkInId}/Reviews/{reviewerId}")]
	public async Task<IActionResult> RemoveReview(Guid checkInId, Guid reviewerId)
	{
		_ = reviewerId;
		if (AuthHttp.RequireActor(User, out var actorId) is { } denied)
			return denied;

		var command = new RemoveReviewCommand
		{
			CheckInId = checkInId,
			ReviewerId = actorId
		};

		var result = await removeReviewUseCase.HandleAsync(command);

		if (result.IsSuccess())
		{
			var data = ((Result<CheckInModel>)result).Data;
			return Ok(result);
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}
}
