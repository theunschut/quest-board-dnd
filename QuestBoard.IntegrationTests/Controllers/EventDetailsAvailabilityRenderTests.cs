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

    private async Task<int> SeedEventAsync(string title = "Council Session", bool allowSpectators = false)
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
}
