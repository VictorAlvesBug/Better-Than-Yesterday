using Bug.BetterThanYesterday.Application.SeedWork;
using Bug.BetterThanYesterday.Domain.Strings;

namespace Bug.BetterThanYesterday.Application.Challenges.CancelChallenge;

public class CancelChallengeCommand : ICommand
{
	public CancelChallengeCommand(Guid challengeId, Guid requesterId)
	{
		ChallengeId = challengeId;
		RequesterId = requesterId;
	}

	public Guid ChallengeId { get; init; }
	public Guid RequesterId { get; init; }

	public void Validate()
	{
		if (ChallengeId == Guid.Empty)
			throw new ArgumentNullException(nameof(ChallengeId), Messages.EnterChallengeId);

		if (RequesterId == Guid.Empty)
			throw new ArgumentNullException(nameof(RequesterId), Messages.EnterUserId);
	}
}
