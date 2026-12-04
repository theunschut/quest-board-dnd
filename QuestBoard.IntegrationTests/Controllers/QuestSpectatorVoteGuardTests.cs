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

    [Fact]
    public async Task UpdateSignup_MaybeVote_IsStored()
    {
        // Arrange
        var dm = await AuthenticationHelper.CreateTestUserAsync(_factory.Services, "guardupdm", "guardupdm@example.com");
        var quest = await TestDataHelper.CreateTestQuestAsync(_factory.Services, dm.Id, "Guard update");
        var date = await TestDataHelper.CreateProposedDateAsync(_factory.Services, quest.Id, DateTime.UtcNow.Date.AddDays(10));
        var (client, player) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            _factory, "guardup", "guardup@example.com");
        var signup = await TestDataHelper.CreatePlayerSignupAsync(_factory.Services, quest.Id, player.Id);
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
            context.Set<PlayerDateVoteEntity>().Add(new PlayerDateVoteEntity
            {
                PlayerSignupId = signup.Id,
                ProposedDateId = date.Id,
                Vote = (int)VoteType.Yes
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["questId"] = quest.Id.ToString(),
            ["dateVotes[0].ProposedDateId"] = date.Id.ToString(),
            ["dateVotes[0].Vote"] = nameof(VoteType.Maybe)
        });

        // Act
        var response = await client.PostAsync("/Quest/UpdateSignup", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Found, HttpStatusCode.Redirect);
        (await StoredVotesAsync(quest.Id, player.Id)).Should().Equal(1);
    }

    [Fact]
    public async Task SignupPost_MaybeDateVote_CreatesTheSignup()
    {
        // Arrange
        var dm = await AuthenticationHelper.CreateTestUserAsync(_factory.Services, "guardsigndm", "guardsigndm@example.com");
        var quest = await TestDataHelper.CreateTestQuestAsync(_factory.Services, dm.Id, "Guard signup");
        var date = await TestDataHelper.CreateProposedDateAsync(_factory.Services, quest.Id, DateTime.UtcNow.Date.AddDays(10));
        var (client, player) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            _factory, "guardsign", "guardsign@example.com");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Id"] = "0",
            ["Quest.Id"] = quest.Id.ToString(),
            ["selectedRole"] = "0",
            ["DateVotes[0].ProposedDateId"] = date.Id.ToString(),
            ["DateVotes[0].Vote"] = nameof(VoteType.Maybe)
        });

        // Act
        var response = await client.PostAsync("/Quest/Details", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Found, HttpStatusCode.Redirect);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
        var signups = await context.PlayerSignups
            .IgnoreQueryFilters()
            .Where(s => s.QuestId == quest.Id && s.PlayerId == player.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        signups.Should().ContainSingle();
        (await StoredVotesAsync(quest.Id, player.Id)).Should().Equal(1);
    }

    [Theory]
    [InlineData("Spectator")]
    [InlineData("3")]
    public async Task ChangeVote_Spectator_IsRefusedAndStoresNothing(string vote)
    {
        // Arrange
        var (client, player, quest) = await SeedFinalizedQuestWithSignupAsync("guardspec" + vote.ToLowerInvariant());
        var before = await SignupStateAsync(quest.Id, player.Id);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["id"] = quest.Id.ToString(),
            ["vote"] = vote
        });

        // Act
        var response = await client.PostAsync("/Quest/ChangeVote", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain("Invalid vote value.");
        (await StoredVotesAsync(quest.Id, player.Id)).Should().NotContain(3);
        (await SignupStateAsync(quest.Id, player.Id)).Should().Be(before);
    }

    [Fact]
    public async Task UpdateSignup_SpectatorVote_IsRefusedAndKeepsStoredVotes()
    {
        // Arrange
        var dm = await AuthenticationHelper.CreateTestUserAsync(_factory.Services, "guardspecupdm", "guardspecupdm@example.com");
        var quest = await TestDataHelper.CreateTestQuestAsync(_factory.Services, dm.Id, "Guard spectator update");
        var date = await TestDataHelper.CreateProposedDateAsync(_factory.Services, quest.Id, DateTime.UtcNow.Date.AddDays(10));
        var (client, player) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            _factory, "guardspecup", "guardspecup@example.com");
        var signup = await TestDataHelper.CreatePlayerSignupAsync(_factory.Services, quest.Id, player.Id);
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
            context.Set<PlayerDateVoteEntity>().Add(new PlayerDateVoteEntity
            {
                PlayerSignupId = signup.Id,
                ProposedDateId = date.Id,
                Vote = (int)VoteType.Yes
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["questId"] = quest.Id.ToString(),
            ["dateVotes[0].ProposedDateId"] = date.Id.ToString(),
            ["dateVotes[0].Vote"] = nameof(VoteType.Spectator)
        });

        // Act
        var response = await client.PostAsync("/Quest/UpdateSignup", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await StoredVotesAsync(quest.Id, player.Id)).Should().Equal(2);
    }

    [Fact]
    public async Task SignupPost_SpectatorDateVote_IsRefusedAndCreatesNoSignup()
    {
        // Arrange
        var dm = await AuthenticationHelper.CreateTestUserAsync(_factory.Services, "guardspecsigndm", "guardspecsigndm@example.com");
        var quest = await TestDataHelper.CreateTestQuestAsync(_factory.Services, dm.Id, "Guard spectator signup");
        var date = await TestDataHelper.CreateProposedDateAsync(_factory.Services, quest.Id, DateTime.UtcNow.Date.AddDays(10));
        var (client, player) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            _factory, "guardspecsign", "guardspecsign@example.com");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Id"] = "0",
            ["Quest.Id"] = quest.Id.ToString(),
            ["selectedRole"] = "0",
            ["DateVotes[0].ProposedDateId"] = date.Id.ToString(),
            ["DateVotes[0].Vote"] = nameof(VoteType.Spectator)
        });

        // Act
        var response = await client.PostAsync("/Quest/Details", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Found, HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Contain($"/Quest/Details/{quest.Id}");
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
            var signups = await context.PlayerSignups
                .IgnoreQueryFilters()
                .Where(s => s.QuestId == quest.Id && s.PlayerId == player.Id)
                .ToListAsync(TestContext.Current.CancellationToken);
            signups.Should().BeEmpty();
        }

        var followed = await client.GetAsync(response.Headers.Location, TestContext.Current.CancellationToken);
        (await followed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("A date vote can only be Yes, Maybe or No.");
    }

    private async Task<(DateTime? LastVoteChangeTime, bool IsSelected)> SignupStateAsync(int questId, int playerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
        var signup = await context.PlayerSignups
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(s => s.QuestId == questId && s.PlayerId == playerId, TestContext.Current.CancellationToken);
        return (signup.LastVoteChangeTime, signup.IsSelected);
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
