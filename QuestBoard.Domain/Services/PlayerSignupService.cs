using AutoMapper;
using QuestBoard.Domain.Extensions;
using QuestBoard.Domain.Interfaces;
using QuestBoard.Domain.Models.QuestBoard;

namespace QuestBoard.Domain.Services;

internal class PlayerSignupService(IPlayerSignupRepository repository, IMapper mapper) : BaseService<PlayerSignup>(repository, mapper), IPlayerSignupService
{
    /// <inheritdoc/>
    public async Task UpdatePlayerDateVotesAsync(int playerSignupId, List<PlayerDateVote> dateVotes, CancellationToken cancellationToken = default)
    {
        // Get the existing player signup with its date votes
        var playerSignup = await repository.GetByIdWithDateVotesAsync(playerSignupId, cancellationToken);
        if (playerSignup == null)
        {
            throw new ArgumentException("Player signup not found", nameof(playerSignupId));
        }

        // Validate: Spectators cannot vote (SignupRole == Spectator)
        if (playerSignup.Role == QuestBoard.Domain.Enums.SignupRole.Spectator)
        {
            throw new InvalidOperationException("Spectators cannot vote on dates");
        }

        if (dateVotes.Any(dv => dv.Vote is { } vote && !vote.IsQuestVote()))
        {
            throw new ArgumentOutOfRangeException(nameof(dateVotes), "A quest date vote can only be Yes, Maybe or No.");
        }

        // Replace date votes on the domain model
        playerSignup.DateVotes = dateVotes;
        foreach (var vote in playerSignup.DateVotes)
        {
            vote.PlayerSignupId = playerSignupId;
        }

        await repository.UpdateAsync(playerSignup, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task UpdateSignupCharacterAsync(int playerSignupId, int? characterId, CancellationToken cancellationToken = default)
    {
        // Write only the character. The general update replaces the signup's whole date-vote
        // collection from the model it is handed, so routing a scalar edit through it would
        // destroy the player's votes — dropping them from reminder eligibility and waitlist
        // promotion — while reporting success.
        var updated = await repository.UpdateCharacterAsync(playerSignupId, characterId, cancellationToken);
        if (!updated)
        {
            throw new ArgumentException("Player signup not found", nameof(playerSignupId));
        }
    }

    /// <inheritdoc/>
    public Task<PlayerSignup?> GetByIdWithQuestAsync(int id, CancellationToken cancellationToken = default) =>
        repository.GetByIdWithQuestAsync(id, cancellationToken);
}
