using Bug.BetterThanYesterday.Application.Auth;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Application.Users;
using Bug.BetterThanYesterday.Application.Users.GetUserById;
using Bug.BetterThanYesterday.Application.Users.ListUsersByFilter;
using Bug.BetterThanYesterday.Application.Users.RegisterUser;
using Bug.BetterThanYesterday.Application.Users.UpdateUser;
using Bug.BetterThanYesterday.API.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Bug.BetterThanYesterday.API.Controllers;

[Route("api/[controller]")]
[Route("testapi/[controller]")]
[ApiController]
public class UsersController(
	IUseCase<GetUserByIdCommand> getUserByIdUseCase,
	IUseCase<ListUsersByFilterCommand> listUsersByFilterUseCase,
	IUseCase<RegisterUserCommand> registerUserUseCase,
	IUseCase<UpdateUserCommand> updateUserUseCase)
	: ControllerBase
{
	[HttpGet("{userId}")]
	public async Task<IActionResult> GetById(Guid userId)
	{
		AuthenticatedActor.TryGetUserId(User, out var requesterId);
		var command = new GetUserByIdCommand(userId)
		{
			RequesterId = requesterId,
			IsPlatformAdmin = AuthHttp.IsPlatformAdmin(User)
		};
		var result = await getUserByIdUseCase.HandleAsync(command);

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[AllowUnregistered]
	[HttpGet]
	public async Task<IActionResult> ListByFilter([FromQuery] string? email)
	{
		var tokenEmail = AuthenticatedActor.Email(User);
		if (string.IsNullOrWhiteSpace(tokenEmail))
			return Unauthorized();

		var registered = AuthenticatedActor.TryGetUserId(User, out var requesterId);
		if (!registered)
		{
			var claimsOwnEmail = !string.IsNullOrWhiteSpace(email)
				&& GoogleEmailGuard.Matches(tokenEmail, email);
			if (!claimsOwnEmail)
				return AuthHttp.EmailMismatch();
		}

		var result = await listUsersByFilterUseCase.HandleAsync(new ListUsersByFilterCommand
		{
			Email = email,
			RequesterId = requesterId,
			IsPlatformAdmin = AuthHttp.IsPlatformAdmin(User)
		});

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[AllowUnregistered]
	[HttpPost]
	public async Task<IActionResult> Register([FromBody] RegisterUserCommand command)
	{
		var tokenEmail = AuthenticatedActor.Email(User);
		var googleSub = AuthenticatedActor.GoogleSub(User);
		if (string.IsNullOrWhiteSpace(tokenEmail) || string.IsNullOrWhiteSpace(googleSub))
			return Unauthorized();

		if (!RegistrationBinding.TryBind(command, tokenEmail, googleSub, out var bound))
			return AuthHttp.EmailMismatch();

		var result = await registerUserUseCase.HandleAsync(bound);

		if (result.IsSuccess())
		{
			var data = ((Result<UserModel>)result).Data;
			return Created($"Users/{data.Id}", result);
		}

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}

	[HttpPut]
	public async Task<IActionResult> Update([FromBody] UpdateUserCommand command)
	{
		if (AuthHttp.RequireActor(User, out var userId) is { } denied)
			return denied;

		var tokenEmail = AuthenticatedActor.Email(User);
		if (string.IsNullOrWhiteSpace(tokenEmail))
			return Unauthorized();

		if (!ProfileUpdateBinding.TryBind(command, userId, tokenEmail, out var bound))
			return AuthHttp.EmailMismatch();

		var result = await updateUserUseCase.HandleAsync(bound);

		if (result.IsSuccess())
			return Ok(result);

		if (result.IsRejected())
			return StatusCode(result.GetStatusCode(), result);

		return StatusCode(StatusCodes.Status500InternalServerError, result);
	}
}
