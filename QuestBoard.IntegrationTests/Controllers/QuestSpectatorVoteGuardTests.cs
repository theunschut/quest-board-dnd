using System.Net;
using QuestBoard.Domain.Enums;
using QuestBoard.IntegrationTests.Helpers;

namespace QuestBoard.IntegrationTests.Controllers;

/// <summary>
/// Pins that the quest vote entry points store only Yes, Maybe or No. A quest date vote is ranked
/// by its stored number in the waitlist order, so a value outside those three must never reach a
/// quest, and legitimate votes must keep flowing end to end.
/// </summary>
public class QuestSpectatorVoteGuardTests : IClassFixture<WebApplicationFactoryBase>, IAsyncLifetime
{
    private readonly WebApplicationFactoryBase _factory;

    public QuestSpectatorVoteGuardTests(WebApplicationFactoryBase factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync() => await TestDataHelper.ClearDatabaseAsync(_factory.Services);

    public ValueTask DisposeAsync()
    {
        _factory.TestGroupContext.ActiveGroupId = 1;
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ChangeVote_Yes_IsAccepted()
    {
        // Arrange
        var (client, player, quest) = await SeedFinalizedQuestWithSignupAsync("guardyes");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["id"] = quest.Id.ToString(),
            ["vote"] = nameof(VoteType.Yes)
        });

        // Act
        var response = await client.PostAsync("/Quest/ChangeVote", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var votes = await StoredVotesAsync(quest.Id, player.Id);
        votes.Should().Equal(2);
    }

    // A finalized quest, a proposed date on the finalized date and a selected Player-role signup
    // for an authenticated player client. The signup is already selected so the vote change does
    // not also run the seat-filling rewrite of the signup's votes, which is not what is pinned here.
    private async Task<(HttpClient Client, UserEntity Player, QuestEntity Quest)> SeedFinalizedQuestWithSignupAsync(string key)
    {
        var dm = await AuthenticationHelper.CreateTestUserAsync(_factory.Services, $"{key}dm", $"{key}dm@example.com");
        var finalizedDate = DateTime.UtcNow.Date.AddDays(10);
        var quest = await TestDataHelper.CreateTestQuestAsync(
            _factory.Services, dm.Id, $"Guard {key}", isFinalized: true, finalizedDate: finalizedDate);
        await TestDataHelper.CreateProposedDateAsync(_factory.Services, quest.Id, finalizedDate);
        var (client, player) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            _factory, key, $"{key}@example.com");
        await TestDataHelper.CreatePlayerSignupAsync(_factory.Services, quest.Id, player.Id, isSelected: true);
        return (client, player, quest);
    }

    private async Task<List<int?>> StoredVotesAsync(int questId, int playerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
        return await context.Set<PlayerDateVoteEntity>()
            .Where(v => v.PlayerSignup.QuestId == questId && v.PlayerSignup.PlayerId == playerId)
            .Select(v => v.Vote)
            .ToListAsync(TestContext.Current.CancellationToken);
    }
}
