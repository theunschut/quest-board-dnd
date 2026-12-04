using Microsoft.EntityFrameworkCore;
using QuestBoard.Domain.Enums;
using QuestBoard.IntegrationTests.Helpers;
using System.Net;

namespace QuestBoard.IntegrationTests.Controllers;

/// <summary>
/// End-to-end facts for the "Allow spectators" option on recurring series: it is stored on the
/// series, copied onto every occurrence the series generates, and carried forward by a
/// "this and future events" save the way the title and start time are, without ever touching a
/// stored answer. They post the form fields directly, a spectator answer as the numeric value
/// the event page sends.
/// </summary>
public class EventSeriesSpectatorTests(WebApplicationFactoryBase factory)
    : IClassFixture<WebApplicationFactoryBase>, IAsyncLifetime
{
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    // The harness context is a shared singleton, so leaving either mutated bleeds into
    // whichever test class runs next.
    public ValueTask DisposeAsync()
    {
        factory.TestGroupContext.ActiveGroupId = 1;
        factory.TestGroupContext.BoardType = BoardType.OneShot;
        return ValueTask.CompletedTask;
    }

    private static async Task<HttpResponseMessage> PostRecurringCreateAsync(
        HttpClient client, string title, params bool[] allowSpectatorsValues)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new("Title", title),
            new("Date", DateTime.Today.ToString("yyyy-MM-dd")),
            new("IsRecurring", "true"),
            new("IntervalWeeks", "1"),
            new("CycleMask", "1")
        };
        foreach (var value in allowSpectatorsValues)
        {
            fields.Add(new("AllowSpectators", value ? "true" : "false"));
        }

        return await client.PostAsync("/Events/Create", new FormUrlEncodedContent(fields),
            TestContext.Current.CancellationToken);
    }

    private async Task<(EventSeriesEntity Series, List<EventEntity> Occurrences)> ReadSeriesAsync(string title)
    {
        await using var ctx = factory.Database.CreateContext();
        var series = await ctx.EventSeries
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(s => s.Title == title, TestContext.Current.CancellationToken);
        var occurrences = await ctx.Events
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => e.SeriesId == series.Id)
            .OrderBy(e => e.Date)
            .ToListAsync(TestContext.Current.CancellationToken);
        return (series, occurrences);
    }

    [Fact]
    public async Task CreateRecurring_WithSpectatorsAllowed_EveryOccurrenceAllowsSpectators()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        factory.TestGroupContext.ActiveGroupId = 1;
        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "seriesspec_create_dm", "seriesspec_create_dm@example.com", roles: ["DungeonMaster"]);

        // A ticked checkbox posts true and then the hidden false that follows it.
        var response = await PostRecurringCreateAsync(dmClient, "Spectator Friendly Series", true, false);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var (series, occurrences) = await ReadSeriesAsync("Spectator Friendly Series");
        series.AllowSpectators.Should().BeTrue();
        occurrences.Should().NotBeEmpty();
        occurrences.Should().OnlyContain(e => e.AllowSpectators);

        var (memberClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "seriesspec_create_member", "seriesspec_create_member@example.com");
        var answer = await memberClient.PostAsync($"/Events/SetAvailability/{occurrences[0].Id}",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["availability"] = "3" }),
            TestContext.Current.CancellationToken);

        answer.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateRecurring_Unticked_NoOccurrenceAllowsSpectators()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        factory.TestGroupContext.ActiveGroupId = 1;
        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "seriesspec_unticked_dm", "seriesspec_unticked_dm@example.com", roles: ["DungeonMaster"]);

        var response = await PostRecurringCreateAsync(dmClient, "Players Only Series", false);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var (series, occurrences) = await ReadSeriesAsync("Players Only Series");
        series.AllowSpectators.Should().BeFalse();
        occurrences.Should().NotBeEmpty();
        occurrences.Should().OnlyContain(e => !e.AllowSpectators);
    }

    [Fact]
    public async Task ThisAndFuture_SwitchingSpectatorsOff_KeepsStoredAnswers()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        factory.TestGroupContext.ActiveGroupId = 1;
        const string title = "Spectator Sweep Series";
        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "seriesspec_sweep_dm", "seriesspec_sweep_dm@example.com", roles: ["DungeonMaster"]);
        (await PostRecurringCreateAsync(dmClient, title, true, false)).StatusCode.Should().Be(HttpStatusCode.Redirect);
        var (_, member) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "seriesspec_sweep_member", "seriesspec_sweep_member@example.com");

        var (_, before) = await ReadSeriesAsync(title);
        before.Count.Should().BeGreaterThanOrEqualTo(3);
        before.Should().OnlyContain(e => e.AllowSpectators);
        var edited = before[0];
        var later = before[2];

        await using (var ctx = factory.Database.CreateContext())
        {
            ctx.Set<EventSignupEntity>().Add(new EventSignupEntity
            {
                EventId = later.Id,
                UserId = member.Id,
                Availability = (int)VoteType.Spectator,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Only the hidden false is posted: the box is unticked.
        var response = await dmClient.PostAsync($"/Events/Edit/{edited.Id}", new FormUrlEncodedContent(
            new List<KeyValuePair<string, string>>
            {
                new("Id", edited.Id.ToString()),
                new("Title", title),
                new("Date", edited.Date.ToString("yyyy-MM-dd")),
                new("EditScope", "ThisAndFutureEvents"),
                new("AllowSpectators", "false")
            }), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var (series, after) = await ReadSeriesAsync(title);
        series.AllowSpectators.Should().BeFalse();
        after.Should().OnlyContain(e => !e.AllowSpectators);

        await using var readCtx = factory.Database.CreateContext();
        var answer = await readCtx.Set<EventSignupEntity>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(s => s.EventId == later.Id && s.UserId == member.Id, TestContext.Current.CancellationToken);
        answer.Availability.Should().Be(3);
    }
}
