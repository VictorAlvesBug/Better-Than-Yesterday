using Bug.BetterThanYesterday.API.Tests.Commons;
using Bug.BetterThanYesterday.Domain.Strings;
using Microsoft.AspNetCore.Http;

namespace Bug.BetterThanYesterday.API.Tests.RouteTestCases;

public partial class TestCases
{
	private const string OtherOwnerId = "52e253c0-fa75-4ae5-bf6f-02f9f4b7b853";
	private const string OtherOwnersPrivateChallengeId = "79754103-5278-4ed2-afc5-bad44e97c4f6";

	// Desafio privado de outro dono, sem o usuário autenticado como membro.
	private static MocksCollection OtherOwnersPrivateChallenge() => new()
	{
		Habits = "[{\"Name\":\"Habit f8cfc6a0-7304-41bb-985e-a3ce9c955bde\",\"Id\":\"f8cfc6a0-7304-41bb-985e-a3ce9c955bde\",\"CreatedAt\":\"2005-04-02T00:00:00\"}]",
		Users = $"[{{\"Name\":\"User {OtherOwnerId}\",\"Email\":\"52e2@ex.com\",\"PhotoUrl\":null,\"Nickname\":\"User {OtherOwnerId} Nickname\",\"PhoneNumber\":\"11987654321\",\"PixKey\":\"11987654321\",\"PixKeyType\":\"PhoneNumber\",\"Id\":\"{OtherOwnerId}\",\"CreatedAt\":\"2020-06-20T00:00:00\"}}]",
		Challenges = $"[{{\"OwnerId\":\"{OtherOwnerId}\",\"HabitId\":\"f8cfc6a0-7304-41bb-985e-a3ce9c955bde\",\"Description\":\"Challenge {OtherOwnersPrivateChallengeId}\",\"StartsAt\":\"2024-01-01T00:00:00\",\"EndsAt\":\"2024-12-31T00:00:00\",\"Type\":\"Private\",\"DaysOffPerWeek\":2,\"PenaltyValue\":10.0,\"IsCancelled\":false,\"Id\":\"{OtherOwnersPrivateChallengeId}\",\"CreatedAt\":\"2021-10-05T00:00:00\"}}]"
	};

	public static void SetUpBusinessRulesTestCases()
	{
		Routes.AddRange([
			new()
			{
				Name = "PayPenalty_WhenRequesterIsNotPlatformAdmin_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Post,
				Path = $"Challenges/{OtherOwnersPrivateChallengeId}/Penalties/{Guid.NewGuid()}/Pay",
				Body = new { },
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.OnlyPlatformAdminCanConfirmPenaltyPayment
			},
			new()
			{
				Name = "CancelChallenge_WhenRequesterIsNotOwner_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Delete,
				Path = $"Challenges/{OtherOwnersPrivateChallengeId}",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.OnlyOwnerCanCancelChallenge
			},
			new()
			{
				Name = "ListPenaltiesByChallengeId_WhenRequesterIsNotParticipant_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Get,
				Path = $"Challenges/{OtherOwnersPrivateChallengeId}/Penalties",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.ChallengeContentIsForParticipants
			},
			new()
			{
				Name = "GetChallengeWithMembers_WhenRequesterIsNotParticipant_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Get,
				Path = $"Challenges/{OtherOwnersPrivateChallengeId}/Members",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.ChallengeContentIsForParticipants
			},
			new()
			{
				Name = "GetChallengeRanking_WhenPrivateAndRequesterIsNotParticipant_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Get,
				Path = $"Challenges/{OtherOwnersPrivateChallengeId}/Ranking",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.ChallengeContentIsForParticipants
			},
			new()
			{
				Name = "ListCheckInsByFilter_WhenRequesterIsNotParticipant_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Get,
				Path = $"CheckIns?challengeId={OtherOwnersPrivateChallengeId}",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.ChallengeContentIsForParticipants
			},
			new()
			{
				Name = "ListCheckInsByFilter_WithoutChallengeAndNotAdmin_ShouldReturnForbidden",
				Method = HttpMethod.Get,
				Path = "CheckIns",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.ChooseChallengeToSeeCheckIns
			},
			new()
			{
				Name = "GetUserWithChallenges_WhenUserIsAnotherOne_ShouldReturnForbidden",
				MocksSetUp = OtherOwnersPrivateChallenge(),
				Method = HttpMethod.Get,
				Path = $"Users/{OtherOwnerId}/Challenges",
				ExpectedStatusCode = StatusCodes.Status403Forbidden,
				ExpectedMessageContains = Messages.UserChallengesAreForTheUser
			}
		]);
	}
}
