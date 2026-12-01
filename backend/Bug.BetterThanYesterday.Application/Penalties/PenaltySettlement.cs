using Bug.BetterThanYesterday.Application.Ledger;
using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.Entities;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.ValueObjects;
using Bug.BetterThanYesterday.Domain.Ledger;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.Entities;
using Bug.BetterThanYesterday.Domain.Penalties.ValueObjects;

namespace Bug.BetterThanYesterday.Application.Penalties;

public static class PenaltySettlement
{
	public static async Task SettleAsync(
		Penalty penalty,
		PaymentMethod paymentMethod,
		Guid? confirmedByUserId,
		IPenaltyRepository penaltyRepository,
		ILedgerRepository ledgerRepository,
		IChallengeMemberRepository challengeMemberRepository)
	{
		penalty.MarkAsPaid(paymentMethod, confirmedByUserId);
		await penaltyRepository.UpdateAsync(penalty);
		await CompleteAsync(penalty, penaltyRepository, ledgerRepository, challengeMemberRepository);
	}

	// Pode ser repetido: conclui a quitação se ela parou depois de marcar a multa como paga.
	public static async Task CompleteAsync(
		Penalty penalty,
		IPenaltyRepository penaltyRepository,
		ILedgerRepository ledgerRepository,
		IChallengeMemberRepository challengeMemberRepository)
	{
		await FinePaymentBook.RecordAsync(ledgerRepository, penalty);
		await UnblockIfClearAsync(penalty, penaltyRepository, challengeMemberRepository);
	}

	private static async Task UnblockIfClearAsync(
		Penalty penalty,
		IPenaltyRepository penaltyRepository,
		IChallengeMemberRepository challengeMemberRepository)
	{
		var challengeMemberId = ChallengeMember.BuildId(penalty.ChallengeId, penalty.UserId);
		var challengeMember = await challengeMemberRepository.GetByIdAsync(challengeMemberId);

		if (challengeMember is null || challengeMember.Status != ChallengeMemberStatus.Blocked)
			return;

		if (await penaltyRepository.HasPendingPenaltiesAsync(penalty.ChallengeId, penalty.UserId))
			return;

		challengeMember.MarkAsActive();
		await challengeMemberRepository.UpdateAsync(challengeMember);
	}
}
