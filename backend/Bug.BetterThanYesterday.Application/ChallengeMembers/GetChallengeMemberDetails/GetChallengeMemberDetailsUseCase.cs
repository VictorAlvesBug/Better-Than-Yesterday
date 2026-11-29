using Bug.BetterThanYesterday.Application.Challenges;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Habits;
using Bug.BetterThanYesterday.Domain.ChallengeMembers;
using Bug.BetterThanYesterday.Domain.ChallengeMembers.Entities;
using Bug.BetterThanYesterday.Domain.Challenges;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Users;

namespace Bug.BetterThanYesterday.Application.ChallengeMembers.GetChallengeMemberDetails;

public sealed class GetChallengeMemberDetailsUseCase(
    IChallengeMemberRepository challengeMemberRepository,
    IChallengeRepository challengeRepository,
    IHabitRepository habitRepository,
    IUserRepository userRepository)
    : IUseCase<GetChallengeMemberDetailsCommand>
{
    public async Task<IResult> HandleAsync(GetChallengeMemberDetailsCommand command)
    {
        try
        {
            command.Validate();

            var challenge = await challengeRepository.GetByIdAsync(command.ChallengeId);

            if (challenge is null)
                return Result.Rejected(Messages.ChallengeNotFound, RejectionType.NotFound);

            if (!await ChallengeAccess.CanReadAsync(challengeMemberRepository, challenge, command.RequesterId, command.IsPlatformAdmin))
                return Result.Rejected(Messages.ChallengeContentIsForParticipants, RejectionType.Forbidden);

            var habit = await habitRepository.GetByIdAsync(challenge.HabitId);

            if (habit is null)
                return Result.Rejected(Messages.HabitNotFound, RejectionType.NotFound);

            var user = await userRepository.GetByIdAsync(command.UserId);

            if (user is null)
                return Result.Rejected(Messages.UserNotFound, RejectionType.NotFound);

            var owner = challenge.OwnerId == user.Id
                ? user
                : (await userRepository.BatchGetByIdAsync([challenge.OwnerId])).SingleOrDefault();

            if (owner is null)
                return Result.Rejected(Messages.UserNotFound, RejectionType.NotFound);
            
            var challengeMemberId = ChallengeMember.BuildId(
                command.ChallengeId,
                command.UserId
            );
            var challengeMember = await challengeMemberRepository.GetByIdAsync(challengeMemberId);

            if (challengeMember is null)
                return Result.Rejected(Messages.ChallengeMemberNotFound, RejectionType.NotFound);

            return Result.Success(
                challengeMember.ToChallengeMemberDetailsModel(habit, challenge, owner, user),
                Messages.ChallengeMemberSuccessfullyFound
            );
        }
        catch (Exception ex)
        {
            return Result.Rejected(ex.Message);
        }
    }
}
