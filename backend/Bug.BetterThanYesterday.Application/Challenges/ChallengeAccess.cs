using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.Entities;
using Bug.BetterThanYesterday.Domain.Challenges.Entities;

namespace Bug.BetterThanYesterday.Application.Challenges;

public static class ChallengeAccess
{
	// Membro com qualquer status lê; quem saiu perde o vínculo porque o registro é apagado.
	public static async Task<bool> CanReadAsync(
		IChallengeMemberRepository challengeMemberRepository,
		Challenge challenge,
		Guid requesterId,
		bool isPlatformAdmin)
	{
		if (isPlatformAdmin || challenge.OwnerId == requesterId)
			return true;

		if (requesterId == Guid.Empty)
			return false;

		var challengeMemberId = ChallengeMember.BuildId(challenge.Id, requesterId);
		return await challengeMemberRepository.GetByIdAsync(challengeMemberId) is not null;
	}
}
