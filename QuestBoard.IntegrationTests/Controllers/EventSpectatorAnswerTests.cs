using Microsoft.EntityFrameworkCore;
using QuestBoard.Domain.Enums;
using QuestBoard.IntegrationTests.Helpers;
using System.Net;

namespace QuestBoard.IntegrationTests.Controllers;

/// <summary>
/// End-to-end facts for the spectator answer on events. They post the numeric answer because that
/// is what the event page's script sends from a button's data-answer attribute; the member name,
/// which the enum binder also accepts, runs as a second case of the same theory.
/// </summary>
public class EventSpectatorAnswerTests(WebApplicationFactoryBase factory)
    : IClassFixture<WebApplicationFactoryBase>, IAsyncLifetime
{
    private const string RefusalSentence =
        "Spectating is not allowed for this event any more. Choose Yes, Maybe or No instead.";

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    // The harness context is a shared singleton, so leaving either mutated bleeds into
    // whichever test class runs next.
    public ValueTask DisposeAsync()
    {
        factory.TestGroupContext.ActiveGroupId = 1;
        factory.TestGroupContext.BoardType = BoardType.OneShot;
        return ValueTask.CompletedTask;
    }

    private async Task<int> SeedEventAsync(string title, bool allowSpectators = false)
    {
        await using var ctx = factory.Database.CreateContext();
        var eventEntity = new EventEntity
        {
            Title = title,
            GroupId = 1,
            Date = DateOnly.FromDateTime(DateTime.Today),
            CreatedAt = DateTime.UtcNow,
            AllowSpectators = allowSpectators
        };
        ctx.Events.Add(eventEntity);
        await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);

        return eventEntity.Id;
    }

    private async Task SeedSignupAsync(int eventId, int userId, VoteType availability, bool answered)
    {
        await using var ctx = factory.Database.CreateContext();
        ctx.Set<EventSignupEntity>().Add(new EventSignupEntity
        {
            EventId = eventId,
            UserId = userId,
            Availability = (int)availability,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = answered ? DateTime.UtcNow : null
        });
        await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<EventSignupEntity?> GetSignupAsync(int eventId, int userId)
    {
        await using var ctx = factory.Database.CreateContext();
        return await ctx.Set<EventSignupEntity>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.EventId == eventId && s.UserId == userId, TestContext.Current.CancellationToken);
    }

    private async Task<EventEntity> GetEventAsync(int eventId)
    {
        await using var ctx = factory.Database.CreateContext();
        return await ctx.Events
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(e => e.Id == eventId, TestContext.Current.CancellationToken);
    }

    private static Task<HttpResponseMessage> PostAnswerAsync(HttpClient client, int eventId, string answer) =>
        client.PostAsync($"/Events/SetAvailability/{eventId}",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["availability"] = answer }),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> PostEditAsync(HttpClient client, EventEntity existing, bool? allowSpectators)
    {
        var fields = new Dictionary<string, string>
        {
            ["Id"] = existing.Id.ToString(),
            ["Title"] = existing.Title,
            ["Date"] = existing.Date.ToString("yyyy-MM-dd")
        };
        if (allowSpectators == true)
        {
            fields["AllowSpectators"] = "true";
        }

        return client.PostAsync($"/Events/Edit/{existing.Id}", new FormUrlEncodedContent(fields),
            TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("Spectator")]
    public async Task OrganiserAllowsSpectators_MemberSpectates_AndTheAnswerIsStored(string answer)
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync("Spectator Welcome Evening");
        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "spectate_dm_allows", "spectate_dm_allows@example.com", roles: ["DungeonMaster"]);

        var editResponse = await PostEditAsync(dmClient, await GetEventAsync(eventId), allowSpectators: true);

        editResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await GetEventAsync(eventId)).AllowSpectators.Should().BeTrue();

        var (memberClient, member) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "spectate_member_" + answer.ToLowerInvariant(), "spectate_member_" + answer.ToLowerInvariant() + "@example.com");

        var response = await PostAnswerAsync(memberClient, eventId, answer);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var row = await GetSignupAsync(eventId, member.Id);
        row.Should().NotBeNull();
        row!.Availability.Should().Be(3);
        row.UpdatedAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData("3")]
    [InlineData("Spectator")]
    public async Task Spectate_OnEventThatDoesNotAllowIt_IsRefusedAndWritesNoRow(string answer)
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync("Players Only Evening");
        var (client, member) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "spectate_refused_" + answer.ToLowerInvariant(), "spectate_refused_" + answer.ToLowerInvariant() + "@example.com");

        var response = await PostAnswerAsync(client, eventId, answer);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain(RefusalSentence);
        (await GetSignupAsync(eventId, member.Id)).Should().BeNull();
    }

    [Fact]
    public async Task RetainedSpectator_OptionSwitchedOff_KeepsAnswerAndCanOnlySwitchAway()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync("Option Switched Off Evening", allowSpectators: true);
        var (memberClient, member) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "spectate_retained", "spectate_retained@example.com");
        await SeedSignupAsync(eventId, member.Id, VoteType.Spectator, answered: true);
        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "spectate_dm_switchoff", "spectate_dm_switchoff@example.com", roles: ["DungeonMaster"]);

        var editResponse = await PostEditAsync(dmClient, await GetEventAsync(eventId), allowSpectators: null);

        editResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await GetEventAsync(eventId)).AllowSpectators.Should().BeFalse();
        (await GetSignupAsync(eventId, member.Id))!.Availability.Should().Be(3);

        var stillSpectating = await PostAnswerAsync(memberClient, eventId, "3");
        stillSpectating.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await GetSignupAsync(eventId, member.Id))!.Availability.Should().Be(3);

        var switchedAway = await PostAnswerAsync(memberClient, eventId, "2");
        switchedAway.StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetSignupAsync(eventId, member.Id))!.Availability.Should().Be(2);

        var comingBack = await PostAnswerAsync(memberClient, eventId, "3");
        comingBack.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await GetSignupAsync(eventId, member.Id))!.Availability.Should().Be(2);
    }

    [Fact]
    public async Task Edit_ChangingOnlyTheOption_StoresItAndLeavesTheFeedRevision()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync("Quiet Option Toggle Evening");
        var seededRevision = (await GetEventAsync(eventId)).FeedRevision;
        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "spectate_dm_toggle", "spectate_dm_toggle@example.com", roles: ["DungeonMaster"]);

        await PostEditAsync(dmClient, await GetEventAsync(eventId), allowSpectators: true);

        var afterOn = await GetEventAsync(eventId);
        afterOn.AllowSpectators.Should().BeTrue();
        afterOn.FeedRevision.Should().Be(seededRevision);

        await PostEditAsync(dmClient, afterOn, allowSpectators: null);

        var afterOff = await GetEventAsync(eventId);
        afterOff.AllowSpectators.Should().BeFalse();
        afterOff.FeedRevision.Should().Be(seededRevision);
    }
}
