using AutoMapper;
using QuestBoard.Domain.Enums;
using QuestBoard.Domain.Extensions;
using QuestBoard.Domain.Interfaces;
using QuestBoard.Domain.Models.QuestBoard;
using QuestBoard.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace QuestBoard.Repository;

internal class PlayerSignupRepository(QuestBoardContext dbContext, IMapper mapper) : BaseRepository<PlayerSignup, PlayerSignupEntity>(dbContext, mapper), IPlayerSignupRepository
{
    /// <inheritdoc/>
    public async Task<PlayerSignup?> GetByIdWithDateVotesAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await DbSet
            .Include(ps => ps.DateVotes)
            .FirstOrDefaultAsync(ps => ps.Id == id, cancellationToken);
        return entity == null ? null : Mapper.Map<PlayerSignup>(entity);
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateCharacterAsync(int playerSignupId, int? characterId, CancellationToken cancellationToken = default)
    {
        var entity = await DbSet.FirstOrDefaultAsync(ps => ps.Id == playerSignupId, cancellationToken);
        if (entity == null) return false;

        entity.CharacterId = characterId;
        await DbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc/>
    public async Task<PlayerSignup?> GetByIdWithQuestAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await DbSet
            .Include(ps => ps.Quest)
            .FirstOrDefaultAsync(ps => ps.Id == id, cancellationToken);
        return entity == null ? null : Mapper.Map<PlayerSignup>(entity);
    }

    /// <inheritdoc/>
    public async Task<bool> ChangeVoteAsync(int playerSignupId, int proposedDateId, VoteType vote, CancellationToken cancellationToken = default)
    {
        if (!vote.IsQuestVote())
        {
            throw new ArgumentOutOfRangeException(nameof(vote), "A quest date vote can only be Yes, Maybe or No.");
        }

        var entity = await DbSet
            .Include(ps => ps.DateVotes)
            .FirstOrDefaultAsync(ps => ps.Id == playerSignupId, cancellationToken);

        if (entity == null)
        {
            throw new ArgumentException("Player signup not found", nameof(playerSignupId));
        }

        var wasSelected = entity.IsSelected;

        // Only a selected Player-role signup frees a seat that counts against TotalPlayerCount;
        // the waitlist candidate pool and seat capacity are both scoped to Player.
        var wasSelectedPlayer = wasSelected && entity.SignupRole == (int)SignupRole.Player;

        var existingVote = entity.DateVotes.FirstOrDefault(dv => dv.ProposedDateId == proposedDateId);

        if (existingVote != null)
        {
            existingVote.Vote = (int)vote;
        }
        else
        {
            entity.DateVotes.Add(new PlayerDateVoteEntity
            {
                ProposedDateId = proposedDateId,
                PlayerSignupId = playerSignupId,
                Vote = (int)vote
            });
        }

        entity.LastVoteChangeTime = DateTime.UtcNow;

        if (vote == VoteType.No && wasSelected)
        {
            // A seat just freed. IsSelected for a Yes vote is decided by the caller based on a
            // freshly computed seat count — this method never rejects or auto-selects on capacity.
            entity.IsSelected = false;
        }

        await DbContext.SaveChangesAsync(cancellationToken);

        return wasSelectedPlayer && vote == VoteType.No;
    }

    /// <inheritdoc/>
    public async Task<PlayerSignup?> GetTopWaitlistedCandidateAsync(int questId, int finalizedProposedDateId, CancellationToken cancellationToken = default)
    {
        var candidates = await DbSet
            .Include(ps => ps.DateVotes)
            .Where(ps => ps.QuestId == questId && !ps.IsSelected && ps.SignupRole == (int)SignupRole.Player)
            .ToListAsync(cancellationToken);

        // A freed seat can only go to a player who confirmed availability (Yes or Maybe) for the
        // finalized date; a No vote - or no vote at all - never grants a seat, so those signups
        // stay on the waitlist and are never auto-promoted into the participant list. This
        // mirrors the seat-fill rule already applied when a player casts a Yes/Maybe vote.
        var entity = candidates
            .Where(ps =>
            {
                var vote = VoteForProposedDate(ps, finalizedProposedDateId);
                return vote == (int)VoteType.Yes || vote == (int)VoteType.Maybe;
            })
            .OrderByDescending(ps => WaitlistOrdering.VotePriority(VoteForProposedDate(ps, finalizedProposedDateId)))
            .ThenBy(ps => ps.LastVoteChangeTime ?? ps.SignupTime)
            .FirstOrDefault();

        return entity == null ? null : Mapper.Map<PlayerSignup>(entity);
    }

    private static int? VoteForProposedDate(PlayerSignupEntity entity, int proposedDateId)
    {
        return entity.DateVotes.FirstOrDefault(dv => dv.ProposedDateId == proposedDateId)?.Vote;
    }

    /// <inheritdoc/>
    public override async Task AddAsync(PlayerSignup model, CancellationToken token = default)
    {
        // Every new signup is created here, whether from the open signup, joining a finalized
        // quest or a follow-up's imported players, so this is where a date vote outside the
        // quest answers is refused for all of them.
        EnsureQuestVotes(model);

        await base.AddAsync(model, token);
    }

    /// <inheritdoc/>
    public override async Task UpdateAsync(PlayerSignup model, CancellationToken token = default)
    {
        // The update replaces the stored date votes wholesale, so it refuses a vote outside the
        // quest answers before anything is cleared, exactly as the other writers do.
        EnsureQuestVotes(model);

        var entity = await DbSet
            .Include(ps => ps.DateVotes)
            .FirstOrDefaultAsync(ps => ps.Id == model.Id, token);
        if (entity == null) return;

        // Update scalar properties
        entity.IsSelected = model.IsSelected;
        entity.CharacterId = model.CharacterId;
        entity.SignupRole = (int)model.Role;

        // Update date votes
        entity.DateVotes.Clear();
        var dateVoteEntities = Mapper.Map<List<PlayerDateVoteEntity>>(model.DateVotes);
        foreach (var vote in dateVoteEntities)
        {
            entity.DateVotes.Add(vote);
        }

        await DbContext.SaveChangesAsync(token);
    }

    private static void EnsureQuestVotes(PlayerSignup model)
    {
        if (model.DateVotes?.Any(dv => dv.Vote is { } vote && !vote.IsQuestVote()) == true)
        {
            throw new ArgumentOutOfRangeException(nameof(model), "A quest date vote can only be Yes, Maybe or No.");
        }
    }
}
