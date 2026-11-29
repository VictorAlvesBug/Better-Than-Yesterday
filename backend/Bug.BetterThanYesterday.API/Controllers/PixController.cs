using Bug.BetterThanYesterday.Application.Payments.ConfirmPixPayment;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bug.BetterThanYesterday.API.Controllers;

[Route("api/[controller]")]
[Route("testapi/[controller]")]
[ApiController]
public class PixController(
	IUseCase<ConfirmPixPaymentCommand> confirmPixPaymentUseCase,
	ILogger<PixController> logger) : ControllerBase
{
	[AllowAnonymous]
	[HttpPost("Webhook")]
	public async Task<IActionResult> Webhook(
		[FromHeader(Name = "asaas-access-token")] string? accessToken,
		[FromBody] PixWebhookRequest request)
	{
		var result = await confirmPixPaymentUseCase.HandleAsync(new ConfirmPixPaymentCommand
		{
			AuthToken = accessToken,
			EventId = request.Id ?? string.Empty,
			Event = request.Event ?? string.Empty,
			PaymentReference = request.Payment?.ExternalReference,
			PaymentValue = request.Payment?.Value
		});

		if (result.IsFailure())
			return StatusCode(StatusCodes.Status500InternalServerError, result);

		if (result.GetStatusCode() == StatusCodes.Status401Unauthorized)
			return Unauthorized(result);

		// O Asaas pausa a fila depois de 15 respostas diferentes de 200; rejeição de negócio vira log.
		if (result.IsRejected())
			logger.LogWarning("Webhook Pix {EventId} ({Event}) não quitou multa: {Reason}",
				request.Id, request.Event, result.GetMessage());

		return Ok(result);
	}
}
