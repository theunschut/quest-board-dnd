using Microsoft.EntityFrameworkCore;
using QuestBoard.Domain.Enums;
using QuestBoard.IntegrationTests.Helpers;
using System.Net;
using System.Text.RegularExpressions;

namespace QuestBoard.IntegrationTests.Controllers;

// This class protects the event details page's conditional rendering only: the three answer
// buttons appear for every signed-in board member, the withdraw control appears only where a
// one-shot board's viewer already holds a signup row, the named roster shows plain Yes/Maybe/No
// badges without ever leaking whether an answer was automatic, and the delete confirmation
// carries the live signup count. The answer and withdraw controls are wired by a script module
// from data attributes, so these facts count those attributes rather than any inline call.
// Confirming the layout renders correctly on a real mobile device stays a manual check -- this
// page has no mobile variant, and devtools emulation has masked a live case of mobile markup
// never actually being selected before.
public class EventDetailsAvailabilityRenderTests(WebApplicationFactoryBase factory)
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

    // The spectator badge is the quest's class list, icon and word. The quest view writes it over three
    // lines and this view writes it on one, so every assertion allows whitespace between the parts.
    private static readonly Regex SpectatorBadge = new(
        @"<span class=""badge bg-info"">\s*<i class=""fas fa-eye me-1"" aria-hidden=""true""></i>\s*Spectator\s*</span>",
        RegexOptions.Compiled);

    private static readonly Regex AnswerButton = new(
        @"<button\b[^>]*\bdata-answer=""(?<value>\d+)""[^>]*>",
        RegexOptions.Compiled);

    private async Task<int> SeedEventAsync(string title = "Council Session", bool allowSpectators = false, bool cancelled = false)
    {
        await using var ctx = factory.Database.CreateContext();
        var eventEntity = new EventEntity
        {
            Title = title,
            GroupId = 1,
            Date = DateOnly.FromDateTime(DateTime.Today),
            CreatedAt = DateTime.UtcNow,
            AllowSpectators = allowSpectators,
            CancelledAt = cancelled ? DateTime.UtcNow : null
        };
        ctx.Events.Add(eventEntity);
        await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);

        return eventEntity.Id;
    }

    private async Task SeedSignupAsync(int eventId, int userId, VoteType availability)
    {
        await using var ctx = factory.Database.CreateContext();
        ctx.Set<EventSignupEntity>().Add(new EventSignupEntity
        {
            EventId = eventId,
            UserId = userId,
            Availability = (int)availability,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Details_SignedInMember_SeesAllThreeAnswerButtons()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();

        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_buttons_viewer", "evtavail_buttons_viewer@example.com");

        var response = await client.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        // The buttons carry their answer and address as data attributes for the page's script module;
        // no inline call remains in the markup.
        System.Text.RegularExpressions.Regex.Matches(body, @"<button\b[^>]*\bdata-answer=""\d+""[^>]*\bdata-answer-url=""/Events/SetAvailability/\d+""")
            .Count.Should().Be(3);
        body.Should().NotContain("setAvailability(");
        body.Should().Contain("name=\"request-verification-token\"");
        body.Should().Contain("/js/event-details.js");
    }

    [Fact]
    public async Task Details_OneShotBoard_ViewerHoldsRow_ShowsWithdraw()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        factory.TestGroupContext.BoardType = BoardType.OneShot;
        var eventId = await SeedEventAsync();

        var (client, user) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_withdraw_shown", "evtavail_withdraw_shown@example.com", name: "Withdraw Shown Person");
        await SeedSignupAsync(eventId, user.Id, VoteType.Yes);

        var response = await client.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().Contain("data-withdraw-url=\"/Events/Withdraw/");
        body.Should().Contain("data-confirm-message=\"Withdrawing removes your answer entirely and returns you to not having responded. Continue?\"");
    }

    [Fact]
    public async Task Details_OneShotBoard_ViewerHoldsNoRow_HidesWithdraw()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        factory.TestGroupContext.BoardType = BoardType.OneShot;
        var eventId = await SeedEventAsync();

        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_withdraw_norow", "evtavail_withdraw_norow@example.com");

        var response = await client.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().NotContain("data-withdraw-url");
    }

    [Fact]
    public async Task Details_CampaignBoard_ViewerHoldsRow_HidesWithdraw()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        factory.TestGroupContext.BoardType = BoardType.Campaign;
        var eventId = await SeedEventAsync();

        var (client, user) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_withdraw_campaign", "evtavail_withdraw_campaign@example.com", name: "Withdraw Campaign Person");
        await SeedSignupAsync(eventId, user.Id, VoteType.Yes);

        var response = await client.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // The control is hidden here even though the row exists -- opting out on a campaign
        // board means answering No, not deleting the row.
        body.Should().NotContain("data-withdraw-url");
    }

    [Fact]
    public async Task Details_ThreeMembersAnswered_RosterShowsNamesAndBadges()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();

        var (viewerClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_roster_viewer", "evtavail_roster_viewer@example.com");
        var (_, yesUser) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_roster_yes", "evtavail_roster_yes@example.com", name: "Roster Yes Person");
        var (_, maybeUser) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_roster_maybe", "evtavail_roster_maybe@example.com", name: "Roster Maybe Person");
        var (_, noUser) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_roster_no", "evtavail_roster_no@example.com", name: "Roster No Person");

        await SeedSignupAsync(eventId, yesUser.Id, VoteType.Yes);
        await SeedSignupAsync(eventId, maybeUser.Id, VoteType.Maybe);
        await SeedSignupAsync(eventId, noUser.Id, VoteType.No);

        var response = await viewerClient.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().Contain(yesUser.Name);
        body.Should().Contain(maybeUser.Name);
        body.Should().Contain(noUser.Name);
        body.Should().Contain("badge bg-success");
        body.Should().Contain("badge bg-warning");
        body.Should().Contain("badge bg-danger");
    }

    [Fact]
    public async Task Details_Body_NeverLeaksAnsweredMarkerOrRawTimestampField()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();

        var (client, user) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_leak_viewer", "evtavail_leak_viewer@example.com");
        await SeedSignupAsync(eventId, user.Id, VoteType.Yes);

        var response = await client.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().NotContain("HasAnswered");
        body.Should().NotContain("UpdatedAt");
    }

    [Fact]
    public async Task Details_DungeonMaster_SeesDeleteConfirmationWithSignupCount()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();

        var (dmClient, dmUser) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_dm_delete", "evtavail_dm_delete@example.com", roles: ["DungeonMaster"]);
        var (_, otherUser) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_dm_delete_other", "evtavail_dm_delete_other@example.com");

        await SeedSignupAsync(eventId, dmUser.Id, VoteType.Yes);
        await SeedSignupAsync(eventId, otherUser.Id, VoteType.No);

        var response = await dmClient.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().Contain("2 people have signed up");
    }

    [Fact]
    public async Task Details_DeleteConfirmation_UsesSingularWordingForOneSignup()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();

        var (dmClient, dmUser) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_dm_one", "evtavail_dm_one@example.com", roles: ["DungeonMaster"]);

        await SeedSignupAsync(eventId, dmUser.Id, VoteType.Yes);

        var response = await dmClient.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().Contain("1 person has signed up");
        body.Should().NotContain("1 people have signed up");
    }

    [Fact]
    public async Task Details_DeleteConfirmation_PromisesNoLostAvailabilityWhenNobodySignedUp()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();

        var (dmClient, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_dm_zero", "evtavail_dm_zero@example.com", roles: ["DungeonMaster"]);

        var response = await dmClient.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        body.Should().NotContain("0 people have signed up");
        body.Should().Contain("Delete this event? This action cannot be undone.");
    }

    private static async Task<string> GetDetailsAsync(HttpClient client, int eventId)
    {
        var response = await client.GetAsync($"/Events/Details/{eventId}", TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    // The class list of the element that directly holds the answer buttons: the last opening div
    // before the first button.
    private static string AnswerGroupClasses(string body)
    {
        var firstButton = AnswerButton.Match(body);
        firstButton.Success.Should().BeTrue("the page offers answer buttons");
        var divStart = body.LastIndexOf("<div", firstButton.Index, StringComparison.Ordinal);
        var tag = body[divStart..(body.IndexOf('>', divStart) + 1)];
        return Regex.Match(tag, @"class=""(?<cls>[^""]*)""").Groups["cls"].Value;
    }

    private static string ButtonTag(string body, int answer)
    {
        var match = AnswerButton.Matches(body).Single(m => m.Groups["value"].Value == answer.ToString());
        return match.Value;
    }

    [Fact]
    public async Task Details_AllowingEvent_MemberSpectatesAndSeesSpectatorAsTheirAnswer()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_spectate_viewer", "evtavail_spectate_viewer@example.com");

        var body = await GetDetailsAsync(client, eventId);

        AnswerButton.Matches(body).Should().HaveCount(4);
        var spectate = Regex.Match(body,
            @"<button\b[^>]*\bdata-answer=""(?<value>\d+)""[^>]*\bdata-answer-url=""(?<url>[^""]+)""[^>]*>\s*<i class=""fas fa-eye me-2""");
        spectate.Success.Should().BeTrue("the Spectate button carries its own answer and address");
        var token = Regex.Match(body, @"name=""request-verification-token"" content=""(?<t>[^""]+)""").Groups["t"].Value;

        var post = await client.PostAsync(WebUtility.HtmlDecode(spectate.Groups["url"].Value),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["availability"] = spectate.Groups["value"].Value,
                ["__RequestVerificationToken"] = token
            }),
            TestContext.Current.CancellationToken);

        post.StatusCode.Should().Be(HttpStatusCode.OK);
        var after = await GetDetailsAsync(client, eventId);
        Regex.IsMatch(after, @"Your current answer:\s*<span class=""badge bg-info"">").Should().BeTrue();
        SpectatorBadge.IsMatch(after).Should().BeTrue("the member's answer reads as the Spectator badge");
    }

    [Fact]
    public async Task Details_AllowingEvent_ButtonsRunYesSpectateMaybeNoInTheirOwnGroup()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_group_viewer", "evtavail_group_viewer@example.com");

        var body = await GetDetailsAsync(client, eventId);

        AnswerButton.Matches(body).Select(m => m.Groups["value"].Value).Should().Equal("2", "3", "1", "0");

        var spectate = ButtonTag(body, 3);
        spectate.Should().Contain("class=\"btn btn-info\"");
        Regex.IsMatch(body, @"data-answer=""3""[^>]*>\s*<i class=""fas fa-eye me-2"" aria-hidden=""true""></i>Spectate\s*</button>")
            .Should().BeTrue("Spectate carries the eye icon, its spacing and the word");

        // The framework's flex utilities cannot be overridden by a page rule, so the four-button group
        // takes its own class and none of them.
        var groupClasses = AnswerGroupClasses(body).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        groupClasses.Should().Contain("answer-buttons");
        groupClasses.Should().Contain("answer-buttons--grid");
        groupClasses.Should().NotContain("d-flex").And.NotContain("flex-wrap").And.NotContain("flex-fill");
        foreach (var match in AnswerButton.Matches(body).Select(m => m.Value))
            match.Should().NotContain("flex-fill", "a button in the four-button group is laid out by the group's own rule");
    }

    [Fact]
    public async Task Details_EventNotAllowingSpectators_KeepsTodaysThreeButtonGroup()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();
        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_three_viewer", "evtavail_three_viewer@example.com");

        var body = await GetDetailsAsync(client, eventId);

        AnswerButton.Matches(body).Select(m => m.Groups["value"].Value).Should().Equal("2", "1", "0");
        AnswerGroupClasses(body).Should().Be("d-flex flex-wrap flex-grow-1 flex-md-grow-0 gap-2");
        body.Should().NotContain("answer-buttons");
        body.Should().NotContain("Spectate");
    }

    private const string RetainedSpectatorLine =
        "Spectating is no longer offered for this event. You can keep this answer or change it.";

    private static readonly Regex SpectatorsList = new(
        @"<ul[^>]*aria-labelledby=""event-spectators-label""[^>]*>(?<inner>.*?)</ul>",
        RegexOptions.Singleline | RegexOptions.Compiled);

    private async Task<(HttpClient client, UserEntity user)> CreateAnsweredMemberAsync(
        int eventId, string key, string name, VoteType availability)
    {
        var created = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, key, key + "@example.com", name: name);
        await SeedSignupAsync(eventId, created.user.Id, availability);
        return created;
    }

    // The part of the page between the first table's opening tag and its closing tag.
    private static string TableSection(string body)
    {
        var start = body.IndexOf("<table", StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, "the players table is rendered");
        return body[start..(body.IndexOf("</table>", start, StringComparison.Ordinal) + 8)];
    }

    [Fact]
    public async Task Details_MixedRoster_ListsSpectatorsApartFromPlayers()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var (viewer, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_mixed_viewer", "evtavail_mixed_viewer@example.com");
        await CreateAnsweredMemberAsync(eventId, "evtavail_mixed_yes", "Mixed Yes Player", VoteType.Yes);
        await CreateAnsweredMemberAsync(eventId, "evtavail_mixed_maybe", "Mixed Maybe Player", VoteType.Maybe);
        await CreateAnsweredMemberAsync(eventId, "evtavail_mixed_no", "Mixed No Player", VoteType.No);
        await CreateAnsweredMemberAsync(eventId, "evtavail_mixed_watch", "Mixed Watching Person", VoteType.Spectator);

        var body = await GetDetailsAsync(viewer, eventId);

        var table = TableSection(body);
        table.Should().Contain("Mixed Yes Player").And.Contain("Mixed Maybe Player").And.Contain("Mixed No Player");
        table.Should().NotContain("Mixed Watching Person", "a spectator is listed apart from the players");
        body.IndexOf("Mixed Watching Person", StringComparison.Ordinal)
            .Should().BeGreaterThan(body.IndexOf("</table>", StringComparison.Ordinal));
        body.Should().Contain("id=\"event-spectators-label\"");
        Regex.IsMatch(body, @"<strong><i class=""fas fa-eye me-1"" aria-hidden=""true""></i>Spectators \(1\):</strong>").Should().BeTrue();
        var list = SpectatorsList.Match(body);
        list.Success.Should().BeTrue("the names sit in a list labelled by the spectators label");
        list.Groups["inner"].Value.Should().Contain("Mixed Watching Person").And.NotContain("badge");
        SpectatorBadge.IsMatch(table).Should().BeFalse("no row of the players table carries the Spectator badge");
    }

    [Fact]
    public async Task Details_AllowingEventNobodyAnswered_ShowsTheEmptySpectatorsBlock()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var cancelledId = await SeedEventAsync("Called Off Session", allowSpectators: true, cancelled: true);
        var (viewer, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_empty_viewer", "evtavail_empty_viewer@example.com");

        var body = await GetDetailsAsync(viewer, eventId);

        body.Should().Contain("Nobody has answered yet -- be the first.");
        body.Should().Contain("Spectators (0):");
        body.Should().Contain("No spectators yet. Choose Spectate to watch this game.");
        body.Should().NotContain("<table");

        var cancelled = await GetDetailsAsync(viewer, cancelledId);
        cancelled.Should().Contain("Spectators (0):").And.Contain("No spectators yet.");
        cancelled.Should().NotContain("Choose Spectate", "a cancelled session offers no Spectate button to point at");
    }

    [Fact]
    public async Task Details_AllowingEventPlayersOnly_OffersTheSpectatorHintOnlyToSomeoneWhoCanSpectate()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var (player, _) = await CreateAnsweredMemberAsync(eventId, "evtavail_hint_player", "Hint Player", VoteType.Yes);
        var (watcher, _) = await CreateAnsweredMemberAsync(eventId, "evtavail_hint_watcher", "Hint Watcher", VoteType.Spectator);

        (await GetDetailsAsync(player, eventId)).Should().Contain("Spectators (1):");

        // The watcher is a spectator, so the block lists them and there is no empty line to explain.
        var watcherBody = await GetDetailsAsync(watcher, eventId);
        watcherBody.Should().NotContain("No spectators yet.");
        SpectatorBadge.IsMatch(watcherBody).Should().BeTrue();

        // Remove the spectator: the player now sees the empty line with the way forward.
        await using (var ctx = factory.Database.CreateContext())
        {
            var row = ctx.Set<EventSignupEntity>().IgnoreQueryFilters().Single(x => x.EventId == eventId && x.Availability == (int)VoteType.Spectator);
            row.Availability = (int)VoteType.No;
            await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        (await GetDetailsAsync(player, eventId)).Should().Contain("No spectators yet. Choose Spectate to watch this game.");
    }

    [Fact]
    public async Task Details_OnlySpectators_ShowsNoPlayerTableAndSaysSo()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var (viewer, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_only_viewer", "evtavail_only_viewer@example.com");
        await CreateAnsweredMemberAsync(eventId, "evtavail_only_watch", "Only Watching Person", VoteType.Spectator);

        var body = await GetDetailsAsync(viewer, eventId);

        body.Should().NotContain("<table");
        body.Should().Contain("No players have answered yet.");
        body.Should().NotContain("Nobody has answered yet");
        SpectatorsList.Match(body).Groups["inner"].Value.Should().Contain("Only Watching Person");
    }

    [Fact]
    public async Task Details_OptionSwitchedOff_RetainedSpectatorKeepsBadgeAndListing()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();
        var (client, _) = await CreateAnsweredMemberAsync(eventId, "evtavail_kept_watch", "Kept Watching Person", VoteType.Spectator);

        var body = await GetDetailsAsync(client, eventId);

        SpectatorBadge.IsMatch(body).Should().BeTrue("the member's answer is still shown as the Spectator badge");
        AnswerButton.Matches(body).Select(m => m.Groups["value"].Value).Should().Equal("2", "1", "0");
        body.Should().Contain(RetainedSpectatorLine);
        body.Should().Contain("Spectators (1):");
        SpectatorsList.Match(body).Groups["inner"].Value.Should().Contain("Kept Watching Person");
        body.Should().NotContain("No spectators yet.");
    }

    [Fact]
    public async Task Details_EventNotAllowingSpectators_HasNoSpectatorsBlock()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync();
        var (viewer, _) = await CreateAnsweredMemberAsync(eventId, "evtavail_plain_yes", "Plain Yes Player", VoteType.Yes);

        var body = await GetDetailsAsync(viewer, eventId);

        body.Should().NotContain("event-spectators-label");
        body.Should().NotContain("Spectators (");
        body.Should().NotContain("No players have answered yet.");
        body.Should().NotContain(RetainedSpectatorLine);
        body.Should().Contain("Plain Yes Player");

        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var emptyId = await SeedEventAsync("Quiet Evening");
        var (other, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_plain_viewer", "evtavail_plain_viewer@example.com");

        var empty = await GetDetailsAsync(other, emptyId);
        empty.Should().Contain("Nobody has answered yet -- be the first.");
        empty.Should().NotContain("Spectators (");
    }

    [Fact]
    public async Task Details_CancelledOccurrence_KeepsTheSpectatorRecordWithoutControls()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true, cancelled: true);
        var (client, _) = await CreateAnsweredMemberAsync(eventId, "evtavail_cancel_watch", "Cancelled Watching Person", VoteType.Spectator);

        var body = await GetDetailsAsync(client, eventId);

        AnswerButton.Matches(body).Should().BeEmpty("a cancelled session has nothing left to answer");
        SpectatorBadge.IsMatch(body).Should().BeTrue("the answer given stays visible as the record");
        SpectatorsList.Match(body).Groups["inner"].Value.Should().Contain("Cancelled Watching Person");
        body.Should().NotContain(RetainedSpectatorLine);
    }

    [Fact]
    public async Task Details_TwelveSpectators_AreListedInNameOrder()
    {
        await TestDataHelper.ClearDatabaseAsync(factory.Services);
        var eventId = await SeedEventAsync(allowSpectators: true);
        var (viewer, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, "evtavail_twelve_viewer", "evtavail_twelve_viewer@example.com");
        for (var i = 12; i >= 1; i--)
        {
            await CreateAnsweredMemberAsync(eventId, $"evtavail_twelve_{i:00}", $"Crowd Watcher {i:00}", VoteType.Spectator);
        }

        var body = await GetDetailsAsync(viewer, eventId);

        body.Should().Contain("Spectators (12):");
        var names = Regex.Matches(SpectatorsList.Match(body).Groups["inner"].Value, @"<li[^>]*>\s*(?<name>[^<]+?)\s*</li>")
            .Select(m => m.Groups["name"].Value).ToList();
        names.Should().Equal(Enumerable.Range(1, 12).Select(i => $"Crowd Watcher {i:00}"));
    }
}
