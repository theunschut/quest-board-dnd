using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QuestBoard.Domain.Enums;
using QuestBoard.Domain.Interfaces;
using QuestBoard.IntegrationTests.Helpers;
using QuestBoard.Repository.Entities;

namespace QuestBoard.IntegrationTests.Tests;

/// <summary>
/// The themed error page as a browser sees it: the right status, one heading, a docket line and the
/// fixed sentence for the status, and a 404 that never depends on what was asked for.
/// </summary>
public class ErrorPageRenderTests(WebApplicationFactoryBase factory) : IClassFixture<WebApplicationFactoryBase>
{
    private const string NotFoundSentence =
        "It may have been removed, or it may belong to a board you&#x27;re not viewing right now.";

    internal static HttpRequestMessage Navigation(string url, HttpMethod? method = null)
    {
        var request = new HttpRequestMessage(method ?? HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "document");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "navigate");
        return request;
    }

    internal static async Task<(HttpStatusCode Status, string Body)> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private async Task<HttpClient> SignedInClientAsync(string prefix)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, $"{prefix}_{suffix}", $"{prefix}_{suffix}@test.com");
        return client;
    }

    [Fact]
    public async Task MissingRecord_AsANavigation_AnswersTheThemedNotFoundPage()
    {
        var client = await SignedInClientAsync("nfpage");

        var (status, body) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));

        status.Should().Be(HttpStatusCode.NotFound);
        Regex.Matches(body, "<h1\\b").Count.Should().Be(1);
        body.Should().Contain("Page not found");
        body.Should().Contain("Error 404");
        body.Should().Contain(NotFoundSentence);
        body.Should().MatchRegex("<title>\\s*Page not found - ");
    }

    [Fact]
    public async Task MissingRecord_ForASignedInViewer_OffersALogOutFormAndNoLogInLink()
    {
        var client = await SignedInClientAsync("nflogout");

        var (_, body) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));

        var form = Regex.Match(body, "<form\\b[^>]*action=\"/Account/Logout\"[^>]*>(?<inner>.*?)</form>", RegexOptions.Singleline);
        form.Success.Should().BeTrue();
        form.Value.Should().Contain("method=\"post\"");
        form.Groups["inner"].Value.Should().Contain("name=\"__RequestVerificationToken\"");
        form.Groups["inner"].Value.Should().MatchRegex("name=\"toLogin\"[^>]*value=\"true\"|value=\"true\"[^>]*name=\"toLogin\"");
        form.Groups["inner"].Value.Should().Contain("btn btn-secondary");
        body.Should().NotContain("/Account/Login");
    }

    [Fact]
    public async Task MissingRecord_ForAnAnonymousViewer_OffersALogInLinkAndNoLogOutForm()
    {
        var (_, body) = await SendAsync(factory.CreateClient(), Navigation("/Error/404"));

        body.Should().Contain("href=\"/Account/Login\"");
        body.Should().NotContain("/Account/Logout");
    }

    [Fact]
    public async Task MissingRecord_NeverEchoesTheIdOrThePath()
    {
        var client = await SignedInClientAsync("nfecho");

        var (_, body) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));

        body.Should().NotContain(int.MaxValue.ToString());
        body.Should().NotContain("/Quest/Details");
    }

    [Fact]
    public async Task TwoMissingRecords_AnswerIdenticalBodies()
    {
        var client = await SignedInClientAsync("nftwo");
        await ErrorPageComparison.PrimeAsync(client);

        var (firstStatus, first) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));
        var (secondStatus, second) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue - 7}"));

        firstStatus.Should().Be(HttpStatusCode.NotFound);
        secondStatus.Should().Be(HttpStatusCode.NotFound);
        ErrorPageComparison.AssertSameBody(first, second);
    }

    [Fact]
    public async Task ErrorEndpoint_VisitedDirectlyAsANavigation_AnswersTheSamePage()
    {
        var client = await SignedInClientAsync("nfdirect");
        await ErrorPageComparison.PrimeAsync(client);

        var (viaMissing, missingBody) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));
        var (status, body) = await SendAsync(client, Navigation("/Error/404"));

        status.Should().Be(HttpStatusCode.NotFound);
        viaMissing.Should().Be(HttpStatusCode.NotFound);
        ErrorPageComparison.AssertSameBody(body, missingBody);
    }

    [Fact]
    public async Task ErrorPage_ReadsNothingFromTheBoard_AndLinksOnlyTheFoundationSheets()
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation("/Error/404"));

        status.Should().Be(HttpStatusCode.NotFound);
        body.Should().Contain("href=\"/\"");
        body.Should().NotContain("legacy-pages.css");
        body.Should().NotContain("toast");
    }
    public static TheoryData<int, string, string> CopyMap => new()
    {
        { 400, "That request could not be processed", "Something about that request was not valid. Go back and try again." },
        { 409, "Your board session has changed", "Pick your board again, then retry. Nothing was saved." },
        { 429, "Please wait a moment", "Too many requests. Please try again later." },
        { 500, "Something went wrong", "We hit a problem on our side. Please try again in a moment." },
        { 418, "Something went wrong", "That request could not be completed. Go back or return home." },
        { 503, "Something went wrong", "That request could not be completed. Go back or return home." },
    };

    [Theory]
    [MemberData(nameof(CopyMap))]
    public async Task ErrorEndpoint_AsANavigation_AnswersItsStatusWithTheCopyOfThatStatus(int code, string heading, string sentence)
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation($"/Error/{code}"));
        var text = WebUtility.HtmlDecode(body);

        ((int)status).Should().Be(code);
        Regex.Matches(body, "<h1\\b").Count.Should().Be(1);
        text.Should().Contain(heading);
        text.Should().Contain($"Error {code}");
        text.Should().Contain(sentence);
    }

    [Fact]
    public async Task ErrorEndpoint_Forbidden_SignedIn_AsksToContactAnAdministrator()
    {
        var client = await SignedInClientAsync("forbidauth");

        var (status, body) = await SendAsync(client, Navigation("/Error/403"));
        var text = WebUtility.HtmlDecode(body);

        status.Should().Be(HttpStatusCode.Forbidden);
        text.Should().Contain("You Don't Have Permission");
        text.Should().Contain("Error 403");
        text.Should().Contain("If you believe you should have access to this page, please contact an administrator.");
        text.Should().NotContain("Please log in to access this page.");
        text.Should().NotContain("Dungeon Master");
    }

    [Fact]
    public async Task ErrorEndpoint_Forbidden_SignedOut_AsksToLogIn()
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation("/Error/403"));
        var text = WebUtility.HtmlDecode(body);

        status.Should().Be(HttpStatusCode.Forbidden);
        text.Should().Contain("You Don't Have Permission");
        text.Should().Contain("Please log in to access this page.");
        text.Should().NotContain("please contact an administrator");
    }

    [Theory]
    [InlineData(200)]
    [InlineData(302)]
    [InlineData(999)]
    [InlineData(0)]
    public async Task ErrorEndpoint_WithACodeThatIsNotAnError_AnswersTheNotFoundPage(int code)
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation($"/Error/{code}"));

        status.Should().Be(HttpStatusCode.NotFound);
        WebUtility.HtmlDecode(body).Should().Contain("Page not found");
        body.Should().Contain("Error 404");
    }

    [Fact]
    public async Task ErrorEndpoint_WithNoCode_AnswersTheServerErrorCopy()
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation("/Error"));

        status.Should().Be(HttpStatusCode.InternalServerError);
        body.Should().Contain("Error 500");
        WebUtility.HtmlDecode(body).Should().Contain("We hit a problem on our side. Please try again in a moment.");
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task ErrorEndpoint_AcceptsEveryVerbWithoutAnAntiforgeryToken(string verb)
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation("/Error/418", new HttpMethod(verb)));

        ((int)status).Should().Be(418);
        body.Should().Contain("Error 418");
    }

    private static string? AnchorTag(string body, string marker)
    {
        var match = Regex.Match(body, "<a\\b[^>]*" + Regex.Escape(marker) + "[^>]*>");
        return match.Success ? match.Value : null;
    }

    private static HttpRequestMessage NavigationFrom(string url, string? referer, HttpMethod? method = null)
    {
        var request = Navigation(url, method);
        if (referer != null)
            request.Headers.TryAddWithoutValidation("Referer", referer);
        return request;
    }

    [Fact]
    public async Task GoBack_WithASameSiteReferer_LinksToThatLocalPage()
    {
        var client = await SignedInClientAsync("backlocal");

        var (_, body) = await SendAsync(client, NavigationFrom($"/Quest/Details/{int.MaxValue}", "http://localhost/Quest/Details/5?x=1"));

        var anchor = AnchorTag(body, "data-history-back");
        anchor.Should().NotBeNull();
        anchor.Should().Contain("href=\"/Quest/Details/5?x=1\"");
        anchor.Should().NotMatchRegex("\\shidden\\b");
        anchor.Should().Contain("btn btn-secondary");
    }

    [Theory]
    [InlineData("https://evil.example/Quest")]
    [InlineData("//evil.example/Quest")]
    [InlineData("not a url")]
    [InlineData("http://localhost/Error/404")]
    [InlineData(null)]
    public async Task GoBack_WithNoUsableReferer_IsHiddenAndLinksOnlyToThePageItself(string? referer)
    {
        var client = await SignedInClientAsync("backhidden");

        var (_, body) = await SendAsync(client, NavigationFrom($"/Quest/Details/{int.MaxValue}", referer));

        var anchor = AnchorTag(body, "data-history-back");
        anchor.Should().NotBeNull();
        anchor.Should().MatchRegex("\\shidden\\b");
        anchor.Should().Contain("href=\"#\"", "a link without an href is skipped by Tab once the script reveals it");
        body.Should().NotContain("evil.example");
    }

    // Both layouts, because the desktop view and its phone twin each draw their own Go back. An anchor needs an
    // href to be a Tab stop with a link role, so it always carries one: the same-site page the request came from,
    // or "#" for the script to turn into a step back through history once it reveals the link.
    [Theory]
    [InlineData("desktop", null, "#", true)]
    [InlineData("phone", null, "#", true)]
    [InlineData("desktop", "http://localhost/Quest/Details/5?x=1", "/Quest/Details/5?x=1", false)]
    [InlineData("phone", "http://localhost/Quest/Details/5?x=1", "/Quest/Details/5?x=1", false)]
    public async Task GoBack_OnEitherLayout_AlwaysCarriesAnHref_AndStartsHiddenOnlyWithoutAReferer(
        string layout, string? referer, string href, bool hidden)
    {
        var client = await SignedInClientAsync("backhref");
        var url = $"/Quest/Details/{int.MaxValue}";
        var request = layout == "phone" ? PhoneNavigation(url, referer) : DesktopNavigation(url, referer);

        var (status, body) = await SendAsync(client, request);

        status.Should().Be(HttpStatusCode.NotFound);
        if (layout == "phone")
            body.Should().MatchRegex("<body class=\"[^\"]*\\bmobile-layout\\b", "the phone twin must be the view under test");
        else
            body.Should().NotContain("mobile-layout", "the desktop view must be the view under test");
        var anchors = Regex.Matches(ActionRow(body), "<a\\b[^>]*data-history-back[^>]*>");
        anchors.Count.Should().Be(1, "each layout draws Go back once");
        var anchor = anchors[0].Value;
        anchor.Should().Contain($"href=\"{href}\"");
        Regex.IsMatch(anchor, "\\shidden\\b").Should().Be(hidden,
            hidden ? "with no same-site Referer only the script may reveal it" : "a page to return to shows the link straight away");
    }

    [Fact]
    public async Task ActionRow_OffersEachActionOnceInTheDocumentedOrderWithOnePrimary()
    {
        var client = await SignedInClientAsync("actionorder");

        var (_, body) = await SendAsync(client, DesktopNavigation($"/Quest/Details/{int.MaxValue}"));
        var row = ActionRow(body);

        Regex.Matches(body, "btn-primary").Count.Should().Be(1);
        var back = row.IndexOf("data-history-back", StringComparison.Ordinal);
        var logout = row.IndexOf("/Account/Logout", StringComparison.Ordinal);
        var home = row.IndexOf("href=\"/\"", StringComparison.Ordinal);
        back.Should().BeGreaterThan(-1);
        logout.Should().BeGreaterThan(back);
        home.Should().BeGreaterThan(logout);
        Regex.Matches(row, "<i class=\"fas [^\"]* me-2\" aria-hidden=\"true\"></i>").Count.Should().BeGreaterThanOrEqualTo(3);
    }

    // ---- The desktop look: chrome, page sheet, seal and action row ----------------------------------------------

    private const string DesktopUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

    internal static HttpRequestMessage DesktopNavigation(string url, string? referer = null)
    {
        var request = Navigation(url);
        request.Headers.TryAddWithoutValidation("User-Agent", DesktopUserAgent);
        if (referer != null)
            request.Headers.TryAddWithoutValidation("Referer", referer);
        return request;
    }

    // The action row: from the row's opening tag to the end of main, so the brand link in the bar never counts.
    internal static string ActionRow(string body)
    {
        var start = body.IndexOf("class=\"error-actions", StringComparison.Ordinal);
        start.Should().BeGreaterThan(-1, "the page draws one action row");
        var end = body.IndexOf("</main>", start, StringComparison.Ordinal);
        end.Should().BeGreaterThan(start);
        return body[start..end];
    }

    private static readonly Regex ButtonElement = new(
        "<(?<tag>a|button)\\b(?<attrs>[^>]*)>(?<inner>.*?)</\\k<tag>>", RegexOptions.Singleline | RegexOptions.Compiled);

    // Every button of a row in document order: its visible label, its role class and whether it starts hidden.
    internal static List<(string Label, string Role, bool Hidden)> Buttons(string row) =>
        ButtonElement.Matches(row)
            .Select(m => (Attrs: m.Groups["attrs"].Value, Inner: m.Groups["inner"].Value))
            .Select(b => (b.Attrs, b.Inner, Role: Regex.Match(b.Attrs, "class=\"btn btn-(?<role>[a-z]+)\"")))
            .Where(b => b.Role.Success)
            .Select(b => (
                Label: WebUtility.HtmlDecode(Regex.Replace(b.Inner, "<[^>]+>", string.Empty)).Trim(),
                Role: b.Role.Groups["role"].Value,
                Hidden: Regex.IsMatch(b.Attrs, "\\shidden\\b")))
            .ToList();

    private static string MainNav(string body)
    {
        var nav = Regex.Match(body, "<nav\\b[^>]*aria-label=\"Main\"[^>]*>(?<inner>.*?)</nav>", RegexOptions.Singleline);
        nav.Success.Should().BeTrue("the bar is a nav labelled Main");
        return nav.Groups["inner"].Value;
    }

    [Fact]
    public async Task DesktopNotFound_ForAOneBoardViewer_RendersTheBrandOnlyChromeAndThePageSheet()
    {
        var client = await SignedInClientWithBoardsAsync("chrome", boards: 1);

        var (status, body) = await SendAsync(client, DesktopNavigation($"/Quest/Details/{int.MaxValue}"));

        status.Should().Be(HttpStatusCode.NotFound);
        var skip = body.IndexOf("class=\"visually-hidden-focusable skip-link\"", StringComparison.Ordinal);
        var header = body.IndexOf("<header", StringComparison.Ordinal);
        var main = body.IndexOf("<main id=\"main-content\" tabindex=\"-1\">", StringComparison.Ordinal);
        skip.Should().BeGreaterThan(-1);
        header.Should().BeGreaterThan(skip, "the skip link comes first");
        main.Should().BeGreaterThan(header);

        var nav = MainNav(body);
        var links = Regex.Matches(nav, "<a\\b[^>]*>").Select(m => m.Value).ToList();
        links.Should().ContainSingle("the bar holds only the brand link");
        links[0].Should().Contain("class=\"navbar-brand\"").And.Contain("href=\"/\"");
        nav.Should().NotContain("<form").And.NotContain("Logout").And.NotContain("Log out");

        body.Should().Contain("<footer class=\"navbar navbar-dark chrome-footer\">");
        body.IndexOf("<footer", StringComparison.Ordinal).Should().BeGreaterThan(main);
        Regex.Matches(body, "href=\"/css/error\\.css(?:\\?v=[^\"]*)?\"").Count.Should().Be(1, "the page sheet is linked once");
        body.IndexOf("/css/error.css", StringComparison.Ordinal).Should().BeGreaterThan(
            body.IndexOf("/css/shell.css", StringComparison.Ordinal), "the page sheet follows the foundation");
        body.Should().Contain("/js/site.js");
        body.Should().NotContain("bootstrap.bundle");
        body.Should().NotContain("toast");
    }

    [Fact]
    public async Task DesktopNotFound_DrawsTheCompassSealInsideTheVariantWrapperUnderAPlainTitle()
    {
        var client = await SignedInClientWithBoardsAsync("seal", boards: 1);

        var (_, body) = await SendAsync(client, DesktopNavigation($"/Quest/Details/{int.MaxValue}"));

        body.Should().Contain("class=\"error-page error-page--404\"");
        body.Should().MatchRegex("<div class=\"error-seal\">\\s*<i class=\"fas fa-compass\" aria-hidden=\"true\"></i>\\s*</div>");
        Regex.Matches(body, "<h1\\b").Count.Should().Be(1);
        Regex.Match(body, "<h1\\b[^>]*>(?<t>.*?)</h1>", RegexOptions.Singleline).Groups["t"].Value.Trim()
            .Should().Be("Page not found", "the title is plain: the glyph lives in the seal");
        body.Should().MatchRegex("<p class=\"error-sentence\">It may have been removed");
        body.IndexOf("<hr>", StringComparison.Ordinal).Should().BeLessThan(
            body.IndexOf("class=\"error-actions", StringComparison.Ordinal));
        Regex.Matches(body, "btn-primary").Count.Should().Be(1);
    }

    [Fact]
    public async Task DesktopNotFound_ForAOneBoardViewer_OrdersGoBackLogOutHomeWithHomeThePrimary()
    {
        var client = await SignedInClientWithBoardsAsync("roworder", boards: 1);

        var (_, body) = await SendAsync(client, DesktopNavigation($"/Quest/Details/{int.MaxValue}", "http://localhost/Quests"));

        var row = ActionRow(body);
        row.Should().StartWith("class=\"error-actions d-flex flex-wrap justify-content-between gap-2\"");
        Buttons(row).Select(b => (b.Label, b.Role)).Should().Equal(
            ("Go back", "secondary"), ("Log out", "secondary"), ("Home", "primary"));
        row.Should().MatchRegex("<div class=\"d-flex flex-wrap gap-2 justify-content-end ms-auto\">",
            "the right group keeps right when Go back is hidden");
    }

    // ---- The phone twin: its own layout, its own sheet and one full-width column of actions ---------------------

    // The same iPhone User-Agent the phone stylesheet facts send; the middleware picks the phone layout from it.
    private const string PhoneUserAgent =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1";

    internal static HttpRequestMessage PhoneNavigation(string url, string? referer = null)
    {
        var request = Navigation(url);
        request.Headers.TryAddWithoutValidation("User-Agent", PhoneUserAgent);
        if (referer != null)
            request.Headers.TryAddWithoutValidation("Referer", referer);
        return request;
    }

    private static bool LinksSheet(string body, string name) =>
        Regex.IsMatch(body, "href=\"/css/" + Regex.Escape(name) + "(?:\\?v=[^\"]*)?\"");

    [Fact]
    public async Task PhoneNotFound_RendersTheTwinInThePhoneLayoutWithItsOwnSheet()
    {
        var client = await SignedInClientWithBoardsAsync("phonetwin", boards: 1);

        var (status, body) = await SendAsync(client, PhoneNavigation($"/Quest/Details/{int.MaxValue}"));

        status.Should().Be(HttpStatusCode.NotFound);
        body.Should().MatchRegex("<body class=\"[^\"]*\\bmobile-layout\\b");
        LinksSheet(body, "shell.mobile.css").Should().BeTrue("the phone layout links the phone shell");
        LinksSheet(body, "error.css").Should().BeTrue("the twin links the page sheet");
        LinksSheet(body, "error.mobile.css").Should().BeTrue("the twin links its phone deltas");
        LinksSheet(body, "mobile.css").Should().BeFalse("the error page does not take the legacy phone sheet");
        body.IndexOf("/css/error.mobile.css", StringComparison.Ordinal).Should().BeGreaterThan(
            body.IndexOf("/css/error.css", StringComparison.Ordinal), "the phone deltas follow the page sheet");

        var main = Regex.Match(body, "<main\\b[^>]*>(?<inner>.*?)</main>", RegexOptions.Singleline);
        main.Success.Should().BeTrue();
        main.Groups["inner"].Value.Should().NotMatchRegex("class=\"row\\b", "the card sits directly in the page, with no root row");

        var row = ActionRow(body);
        row.Should().StartWith("class=\"error-actions d-grid gap-2\"");
        Buttons(row).First().Should().Be(("Home", "primary", false));
    }

    [Fact]
    public async Task DesktopNotFound_LinksNeitherThePhoneShellNorThePhoneSheet()
    {
        var client = await SignedInClientWithBoardsAsync("desktopnophone", boards: 1);

        var (_, body) = await SendAsync(client, DesktopNavigation($"/Quest/Details/{int.MaxValue}"));

        body.Should().NotContain("shell.mobile.css");
        body.Should().NotContain("error.mobile.css");
        body.Should().NotContain("mobile-layout");
    }

    // ---- Every variant and viewer on the desktop layout --------------------------------------------------------

    private const string Missing = "/Quest/Details/2147483647";

    // Each row: the address, whether the viewer is signed in and on how many boards, and the action row as
    // "label:role" in document order, which is also the visual order on the desktop layout.
    public static TheoryData<string, bool, int, string> DesktopButtonMatrix => new()
    {
        { Missing, true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { Missing, true, 2, "Go back:secondary|Switch board:info|Log out:secondary|Home:primary" },
        { "/Error/404", false, 0, "Go back:secondary|Log in:secondary|Home:primary" },
        { "/Error/403", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Error/403", false, 0, "Go back:secondary|Log in:primary|Home:secondary" },
        { "/Error/400", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Error/400", false, 0, "Go back:secondary|Log in:secondary|Home:primary" },
        { "/Error/409", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Error/409", false, 0, "Go back:secondary|Log in:secondary|Home:primary" },
        { "/Error/429", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Error/429", false, 0, "Go back:secondary|Log in:secondary|Home:primary" },
        { "/Error/500", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Error/500", false, 0, "Go back:secondary|Log in:secondary|Home:primary" },
        { "/Error/418", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Error/418", false, 0, "Go back:secondary|Log in:secondary|Home:primary" },
        { "/Error/418", true, 2, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Account/AccessDenied", true, 1, "Go back:secondary|Log out:secondary|Home:primary" },
        { "/Account/AccessDenied", false, 0, "Go back:secondary|Log in:primary|Home:secondary" },
    };

    [Theory]
    [MemberData(nameof(DesktopButtonMatrix))]
    public async Task DesktopActionRow_HoldsTheApprovedButtonsInOrderWithExactlyOnePrimary(
        string url, bool signedIn, int boards, string expected)
    {
        var client = signedIn
            ? await SignedInClientWithBoardsAsync("matrix", boards)
            : factory.CreateClient();

        var (_, body) = await SendAsync(client, DesktopNavigation(url));

        var actual = string.Join("|", Buttons(ActionRow(body)).Select(b => $"{b.Label}:{b.Role}"));
        actual.Should().Be(expected);
        Regex.Matches(body, "btn-primary").Count.Should().Be(1, "a page has one commit action");
        Regex.Matches(body, "<h1\\b").Count.Should().Be(1);
    }

    // ---- Every variant and viewer on the phone layout, and the phone saying what the desktop says --------------

    // Each row as in the desktop matrix, with the phone's column order: the primary first, then Switch board when
    // offered, then Go back, then Log out or Log in.
    public static TheoryData<string, bool, int, string> PhoneButtonMatrix => new()
    {
        { Missing, true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { Missing, true, 2, "Home:primary|Switch board:info|Go back:secondary|Log out:secondary" },
        { "/Error/404", false, 0, "Home:primary|Go back:secondary|Log in:secondary" },
        { "/Error/403", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Error/403", false, 0, "Log in:primary|Home:secondary|Go back:secondary" },
        { "/Error/400", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Error/400", false, 0, "Home:primary|Go back:secondary|Log in:secondary" },
        { "/Error/409", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Error/409", false, 0, "Home:primary|Go back:secondary|Log in:secondary" },
        { "/Error/429", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Error/429", false, 0, "Home:primary|Go back:secondary|Log in:secondary" },
        { "/Error/500", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Error/500", false, 0, "Home:primary|Go back:secondary|Log in:secondary" },
        { "/Error/418", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Error/418", false, 0, "Home:primary|Go back:secondary|Log in:secondary" },
        { "/Error/418", true, 2, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Account/AccessDenied", true, 1, "Home:primary|Go back:secondary|Log out:secondary" },
        { "/Account/AccessDenied", false, 0, "Log in:primary|Home:secondary|Go back:secondary" },
    };

    [Theory]
    [MemberData(nameof(PhoneButtonMatrix))]
    public async Task PhoneActionColumn_HoldsTheApprovedButtonsPrimaryFirstWithExactlyOnePrimary(
        string url, bool signedIn, int boards, string expected)
    {
        var client = signedIn
            ? await SignedInClientWithBoardsAsync("phonematrix", boards)
            : factory.CreateClient();

        var (_, body) = await SendAsync(client, PhoneNavigation(url));

        body.Should().MatchRegex("<body class=\"[^\"]*\\bmobile-layout\\b", "a phone gets the phone layout");
        var row = ActionRow(body);
        row.Should().StartWith("class=\"error-actions d-grid gap-2\"", "the phone stacks the actions in one column");
        var actual = string.Join("|", Buttons(row).Select(b => $"{b.Label}:{b.Role}"));
        actual.Should().Be(expected);
        Regex.Matches(body, "btn-primary").Count.Should().Be(1, "a page has one commit action");
        Regex.Matches(body, "<h1\\b").Count.Should().Be(1);
        ReferenceChip.Matches(body).Count.Should().Be(url == "/Error/500" ? 1 : 0, "only the server error carries a reference");
        body.IndexOf("<hr>", StringComparison.Ordinal).Should().BeLessThan(
            body.IndexOf("class=\"error-actions", StringComparison.Ordinal));
    }

    // Everything a reader takes from the page, independent of layout: the title, heading, docket line, sentence, variant
    // and glyph, the reference (its id is the request's own trace identifier, so only its presence and wording are
    // compared), the buttons as a set of label, role and starting visibility, and every address the actions lead to.
    private static List<string> PageContent(string body)
    {
        string One(string label, string pattern)
        {
            var match = Regex.Match(body, pattern, RegexOptions.Singleline);
            match.Success.Should().BeTrue($"the page carries its {label}");
            return $"{label}: {WebUtility.HtmlDecode(Regex.Replace(match.Groups["v"].Value, "\\s+", " ")).Trim()}";
        }

        var content = new List<string>
        {
            One("title", "<title>(?<v>.*?)</title>"),
            One("heading", "<h1\\b[^>]*>(?<v>.*?)</h1>"),
            One("docket", "<span class=\"header-subtitle\">(?<v>.*?)</span>"),
            One("sentence", "<p class=\"error-sentence\">(?<v>.*?)</p>"),
            One("variant", "class=\"error-page error-page--(?<v>[a-z0-9]+)\""),
            One("glyph", "<div class=\"error-seal\">\\s*<i class=\"fas (?<v>[a-z0-9-]+)\""),
        };

        var chips = ReferenceChip.Matches(body);
        chips.Count.Should().BeLessThanOrEqualTo(1);
        content.Add(chips.Count == 1 && chips[0].Groups["id"].Value.Trim().Length > 0
            ? "reference: shown with its hint"
            : "reference: none");

        var row = ActionRow(body);
        content.AddRange(Buttons(row)
            .Select(b => $"button: {b.Label} {b.Role} {(b.Hidden ? "hidden" : "shown")}")
            .OrderBy(b => b, StringComparer.Ordinal));
        content.AddRange(Regex.Matches(row, "\\s(?:href|action)=\"(?<v>[^\"]*)\"")
            .Select(m => $"target: {WebUtility.HtmlDecode(m.Groups["v"].Value)}")
            .OrderBy(t => t, StringComparer.Ordinal));
        return content;
    }

    public static TheoryData<string, bool, int, string?> EquivalenceRows => new()
    {
        { Missing, true, 1, null },
        { Missing, true, 1, "http://localhost/Quests" },
        { Missing, true, 2, null },
        { "/Error/404", false, 0, null },
        { "/Error/403", true, 1, null },
        { "/Error/403", false, 0, null },
        { "/Error/400", true, 1, null },
        { "/Error/400", false, 0, null },
        { "/Error/409", true, 1, null },
        { "/Error/409", false, 0, null },
        { "/Error/429", true, 1, null },
        { "/Error/429", false, 0, null },
        { "/Error/500", true, 1, null },
        { "/Error/500", false, 0, null },
        { "/Error/418", true, 1, null },
        { "/Error/418", false, 0, null },
        { "/Account/Logout?x=1", false, 0, null },
        { "/Account/AccessDenied", true, 1, null },
        { "/Account/AccessDenied", false, 0, null },
        { "/Account/AccessDenied?ReturnUrl=%2FShopManagement", false, 0, "http://localhost/Quests" },
    };

    [Theory]
    [MemberData(nameof(EquivalenceRows))]
    public async Task PhoneAndDesktop_SayTheSameThingForEveryVariantAndViewer(
        string url, bool signedIn, int boards, string? referer)
    {
        var client = signedIn
            ? await SignedInClientWithBoardsAsync("equal", boards)
            : factory.CreateClient();

        var (desktopStatus, desktop) = await SendAsync(client, DesktopNavigation(url, referer));
        var (phoneStatus, phone) = await SendAsync(client, PhoneNavigation(url, referer));

        phone.Should().Contain("mobile-layout").And.Contain("error.mobile.css");
        desktop.Should().NotContain("mobile-layout").And.NotContain("error.mobile.css");
        phoneStatus.Should().Be(desktopStatus);
        PageContent(phone).Should().Equal(PageContent(desktop),
            "only the order and layout of the actions may differ between the phone and the desktop page");
    }

    public static TheoryData<string, string, string> VariantGlyphs => new()
    {
        { "/Error/404", "404", "fa-compass" },
        { "/Error/403", "403", "fa-lock" },
        { "/Error/400", "400", "fa-circle-exclamation" },
        { "/Error/429", "429", "fa-hourglass-half" },
        { "/Error/500", "500", "fa-triangle-exclamation" },
        { "/Error/409", "409", "fa-layer-group" },
        { "/Error/418", "generic", "fa-circle-question" },
    };

    [Theory]
    [MemberData(nameof(VariantGlyphs))]
    public async Task EveryVariant_CarriesItsModifierAndItsGlyphInTheSeal(string url, string variant, string glyph)
    {
        var (_, body) = await SendAsync(factory.CreateClient(), DesktopNavigation(url));

        body.Should().Contain($"class=\"error-page error-page--{variant}\"");
        body.Should().MatchRegex($"<div class=\"error-seal\">\\s*<i class=\"fas {glyph}\" aria-hidden=\"true\"></i>\\s*</div>");
        Regex.Matches(body, "class=\"error-seal\"").Count.Should().Be(1);
    }

    private static readonly Regex ReferenceChip = new(
        "<p class=\"error-reference\"><span class=\"error-reference-label\">Reference:</span> " +
        "<span class=\"error-reference-id\">(?<id>[^<]+)</span></p>\\s*" +
        "<p class=\"form-text mb-0\">Quote this reference if you ask for help\\.</p>",
        RegexOptions.Compiled);

    [Fact]
    public async Task ServerError_DrawsTheReferenceChipAndHintInsideTheCentredBody()
    {
        var (_, body) = await SendAsync(factory.CreateClient(), DesktopNavigation("/Error/500"));

        var chip = ReferenceChip.Match(body);
        chip.Success.Should().BeTrue("the 500 carries one reference chip followed by its hint");
        chip.Groups["id"].Value.Should().NotBeNullOrWhiteSpace();
        ReferenceChip.Matches(body).Count.Should().Be(1);
        var bodyStart = body.IndexOf("class=\"error-page-body", StringComparison.Ordinal);
        chip.Index.Should().BeGreaterThan(bodyStart);
        chip.Index.Should().BeLessThan(body.IndexOf("<hr>", StringComparison.Ordinal), "the chip sits above the rule");
    }

    [Theory]
    [InlineData("/Error/404")]
    [InlineData("/Error/400")]
    [InlineData("/Error/403")]
    [InlineData("/Error/409")]
    [InlineData("/Error/429")]
    [InlineData("/Error/418")]
    public async Task EveryVariantButTheServerError_CarriesNoReference(string url)
    {
        var (_, body) = await SendAsync(factory.CreateClient(), DesktopNavigation(url));

        body.Should().NotContain("error-reference");
        body.Should().NotContain("Quote this reference");
    }

    [Fact]
    public async Task GoBackScript_IsLoadedOnceAfterTheSiteScript_AndGoBackStartsHiddenWithoutAReferer()
    {
        var (_, body) = await SendAsync(factory.CreateClient(), DesktopNavigation("/Error/404"));

        var scripts = Regex.Matches(body, "<script src=\"/js/error-actions\\.js(?:\\?v=[^\"]*)?\"></script>");
        scripts.Count.Should().Be(1, "the page script is loaded once from the view");
        scripts[0].Index.Should().BeGreaterThan(body.IndexOf("/js/site.js", StringComparison.Ordinal));
        var back = Buttons(ActionRow(body)).First();
        back.Label.Should().Be("Go back");
        back.Hidden.Should().BeTrue("with no same-site Referer only the script may reveal it");
    }

    [Fact]
    public async Task LogOut_SubmitIsLockedByTheSiteScriptWhileInFlight()
    {
        var client = await SignedInClientAsync("logoutlock");

        var (_, body) = await SendAsync(client, DesktopNavigation("/Error/404"));

        var form = Regex.Match(body, "<form\\b[^>]*action=\"/Account/Logout\"[^>]*>");
        form.Success.Should().BeTrue();
        form.Value.Should().MatchRegex("\\sdata-disable-on-submit\\b", "the site script locks opted-in forms on submit");
    }

    private async Task<HttpClient> SignedInClientWithBoardsAsync(string prefix, int boards)
    {
        await TestDataHelper.SeedDefaultGroupAsync(factory.Services);
        var client = await SignedInClientAsync(prefix);
        if (boards < 2)
            return client;

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<QuestBoardContext>();
        var userId = int.Parse(
            client.DefaultRequestHeaders.Authorization!.Parameter!.Split(':')[0]);
        var second = new GroupEntity { Name = "Second_" + Guid.NewGuid().ToString("N")[..8], CreatedAt = DateTime.UtcNow };
        context.Groups.Add(second);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        context.UserGroups.Add(new UserGroupEntity { UserId = userId, GroupId = second.Id, GroupRole = (int)GroupRole.Player });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return client;
    }

    [Fact]
    public async Task SwitchBoard_OnANotFound_ForAViewerOfTwoBoards_LinksToThePicker()
    {
        var client = await SignedInClientWithBoardsAsync("switchtwo", boards: 2);

        var (_, body) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));

        var anchor = AnchorTag(body, "href=\"/groups/pick\"");
        anchor.Should().NotBeNull();
        anchor.Should().Contain("btn btn-info");
    }

    [Fact]
    public async Task SwitchBoard_ForAViewerOfOneBoard_IsNeverOffered()
    {
        var client = await SignedInClientWithBoardsAsync("switchone", boards: 1);

        var (_, body) = await SendAsync(client, Navigation($"/Quest/Details/{int.MaxValue}"));

        body.Should().NotContain("/groups/pick");
        body.Should().NotContain("btn-info");
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(409)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(418)]
    public async Task SwitchBoard_OnAnythingButANotFound_IsNeverOffered(int code)
    {
        var client = await SignedInClientWithBoardsAsync("switchother", boards: 2);

        var (_, body) = await SendAsync(client, Navigation($"/Error/{code}"));

        body.Should().NotContain("/groups/pick");
    }

    [Fact]
    public async Task SwitchBoard_ForAnAnonymousViewer_IsNeverOffered()
    {
        var (_, body) = await SendAsync(factory.CreateClient(), Navigation("/Error/404"));

        body.Should().NotContain("/groups/pick");
    }

    [Fact]
    public async Task SwitchBoard_ReadsOnlyTheViewersMemberships_SoTwoMissingIdsStayIdentical()
    {
        var client = await SignedInClientWithBoardsAsync("switchparity", boards: 2);
        await ErrorPageComparison.PrimeAsync(client);

        var first = await client.SendAsync(Navigation($"/Quest/Details/{int.MaxValue}"), TestContext.Current.CancellationToken);
        var second = await client.SendAsync(Navigation($"/Quest/Details/{int.MaxValue - 3}"), TestContext.Current.CancellationToken);

        await ErrorPageComparison.AssertIndistinguishableAsync(first, second);
    }

    [Fact]
    public async Task LogIn_ForAnAnonymousViewerOnANotFound_CarriesNoReturnUrl()
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation("/no-such-page-here?a=1"));

        status.Should().Be(HttpStatusCode.NotFound);
        var anchor = AnchorTag(body, "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().NotContain("returnUrl");
        anchor.Should().NotContain("ReturnUrl");
        body.Should().NotContain("no-such-page-here");
    }

    [Fact]
    public async Task LogIn_ForAnAnonymousGetThatAnswersAnotherError_CarriesTheLocalPathAsReturnUrl()
    {
        var (status, body) = await SendAsync(factory.CreateClient(), Navigation("/Account/Logout?x=1"));

        status.Should().Be(HttpStatusCode.MethodNotAllowed);
        var anchor = AnchorTag(body, "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().Contain("returnUrl=%2FAccount%2FLogout%3Fx%3D1");
    }

    [Fact]
    public async Task LogIn_ForAnAnonymousPostThatAnswersAnotherError_NeverCarriesAReturnUrl()
    {
        var (status, body) = await SendAsync(
            factory.CreateClient(), Navigation("/Account/AccessDenied", HttpMethod.Post));

        status.Should().Be(HttpStatusCode.MethodNotAllowed);
        var anchor = AnchorTag(body, "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().NotContain("eturnUrl");
    }

    [Fact]
    public async Task LogIn_OnADirectVisitToTheErrorEndpoint_CarriesNoReturnUrl()
    {
        var (_, body) = await SendAsync(factory.CreateClient(), Navigation("/Error/405"));

        var anchor = AnchorTag(body, "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().NotContain("eturnUrl");
    }

    [Fact]
    public async Task LogIn_NeverAppearsForASignedInViewer()
    {
        var client = await SignedInClientAsync("noreturnauth");

        var (_, body) = await SendAsync(client, Navigation("/Error/405"));

        AnchorTag(body, "/Account/Login").Should().BeNull();
    }

    // ---- The access-denied address as the shared page's refusal variant ---------------------------------------

    private const string AccessDenied = "/Account/AccessDenied";

    private const string MemberRefusal =
        "If you believe you should have access to this page, please contact an administrator.";

    private const string AnonymousRefusal = "Please log in to access this page.";

    // A script's fetch: no HTML in Accept and an empty destination, as every page script sends.
    private static HttpRequestMessage ScriptRequest(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Accept", "*/*");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "empty");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "cors");
        return request;
    }

    [Fact]
    public async Task AccessDenied_ForASignedInNavigation_AnswersForbiddenWithTheSharedRefusalPage()
    {
        var client = await SignedInClientWithBoardsAsync("denyauth", boards: 1);

        var (status, body) = await SendAsync(client, DesktopNavigation(AccessDenied));
        var text = WebUtility.HtmlDecode(body);

        status.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("class=\"error-page error-page--403\"");
        body.Should().MatchRegex("<div class=\"error-seal\">\\s*<i class=\"fas fa-lock\" aria-hidden=\"true\"></i>");
        Regex.Matches(body, "<h1\\b").Count.Should().Be(1);
        WebUtility.HtmlDecode(Regex.Match(body, "<h1\\b[^>]*>(?<t>.*?)</h1>", RegexOptions.Singleline).Groups["t"].Value.Trim())
            .Should().Be("You Don't Have Permission");
        text.Should().MatchRegex("<title>\\s*You Don't Have Permission - ");
        text.Should().Contain("Error 403");
        text.Should().Contain(MemberRefusal);
        text.Should().NotContain(AnonymousRefusal);
        text.Should().NotContain("Dungeon Master");
        LinksSheet(body, "error.css").Should().BeTrue();
        body.Should().NotContain("account.css");
        string.Join("|", Buttons(ActionRow(body)).Select(b => $"{b.Label}:{b.Role}"))
            .Should().Be("Go back:secondary|Log out:secondary|Home:primary");
    }

    [Fact]
    public async Task AccessDenied_ForAScriptThatFollowedARefusal_KeepsTheOkStatusItAlwaysSaw()
    {
        var client = await SignedInClientWithBoardsAsync("denyscript", boards: 1);

        var (status, _) = await SendAsync(client, ScriptRequest(AccessDenied + "?ReturnUrl=%2FShopManagement"));

        status.Should().Be(HttpStatusCode.OK, "a script's own success check must not change because a browser now sees 403");
    }

    [Fact]
    public async Task PlayerOnADungeonMasterPage_IsStillRedirectedToAccessDenied_AndLandsOnTheSharedRefusalPage()
    {
        var client = await SignedInClientWithBoardsAsync("denyplayer", boards: 1);

        var refusal = await client.SendAsync(DesktopNavigation("/ShopManagement"), TestContext.Current.CancellationToken);

        refusal.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var location = refusal.Headers.Location!;
        var target = location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
        target.Should().StartWith(AccessDenied + "?ReturnUrl=");
        target.Should().Contain("ShopManagement");

        var (status, body) = await SendAsync(client, DesktopNavigation(target));

        status.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("class=\"error-page error-page--403\"");
        WebUtility.HtmlDecode(body).Should().Contain(MemberRefusal);
        body.Should().NotContain("ShopManagement", "the refusal never echoes the page that was refused");
    }

    [Fact]
    public async Task AccessDenied_SignedOut_OffersLogInAsThePrimaryWithNoReturnUrlAndHomeNeutral()
    {
        var (status, body) = await SendAsync(factory.CreateClient(), DesktopNavigation(AccessDenied));
        var text = WebUtility.HtmlDecode(body);

        status.Should().Be(HttpStatusCode.Forbidden);
        text.Should().Contain(AnonymousRefusal);
        text.Should().NotContain("please contact an administrator");
        string.Join("|", Buttons(ActionRow(body)).Select(b => $"{b.Label}:{b.Role}"))
            .Should().Be("Go back:secondary|Log in:primary|Home:secondary");
        var anchor = AnchorTag(ActionRow(body), "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().Contain("href=\"/Account/Login\"").And.NotContain("eturnUrl");
        Regex.Matches(body, "btn-primary").Count.Should().Be(1);
    }

    [Fact]
    public async Task AccessDenied_SignedOut_CarriesALocalReturnUrlIntoLogIn()
    {
        var (_, body) = await SendAsync(factory.CreateClient(), DesktopNavigation(AccessDenied + "?ReturnUrl=%2FShopManagement"));

        var anchor = AnchorTag(ActionRow(body), "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().Contain("href=\"/Account/Login?returnUrl=%2FShopManagement\"");
    }

    [Theory]
    [InlineData("https%3A%2F%2Fevil.example%2FShop")]
    [InlineData("%2F%2Fevil.example%2FShop")]
    [InlineData("%2F%5Cevil.example%2FShop")]
    [InlineData("javascript%3Aalert(1)")]
    public async Task AccessDenied_SignedOut_NeverCarriesAReturnUrlThatLeavesTheSite(string returnUrl)
    {
        var (status, body) = await SendAsync(factory.CreateClient(), DesktopNavigation(AccessDenied + "?ReturnUrl=" + returnUrl));

        status.Should().Be(HttpStatusCode.Forbidden);
        var anchor = AnchorTag(ActionRow(body), "/Account/Login");
        anchor.Should().NotBeNull();
        anchor.Should().NotContain("eturnUrl");
        body.Should().NotContain("evil.example").And.NotContain("javascript");
    }

    [Fact]
    public async Task AccessDenied_SignedIn_NeverCarriesTheReturnUrl()
    {
        var client = await SignedInClientWithBoardsAsync("denyreturn", boards: 1);

        var (_, body) = await SendAsync(client, DesktopNavigation(AccessDenied + "?ReturnUrl=%2FShopManagement"));

        AnchorTag(body, "/Account/Login").Should().BeNull();
        body.Should().NotContain("ShopManagement");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AccessDenied_AnswersTheSamePageAsTheErrorEndpointsRefusal(bool signedIn)
    {
        var client = signedIn ? await SignedInClientWithBoardsAsync("denysame", boards: 1) : factory.CreateClient();
        await ErrorPageComparison.PrimeAsync(client);

        var (deniedStatus, denied) = await SendAsync(client, DesktopNavigation(AccessDenied));
        var (errorStatus, error) = await SendAsync(client, DesktopNavigation("/Error/403"));

        deniedStatus.Should().Be(errorStatus);
        ErrorPageComparison.AssertSameBody(denied, error);
    }
}

/// <summary>
/// A factory whose board service answers everything except the membership read, which always fails: the
/// rest of the application still needs the service, and the error page must survive losing only this read.
/// </summary>
public class FailingMembershipReadFactory : WebApplicationFactoryBase
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            var original = services.Last(d => d.ServiceType == typeof(IGroupService));
            services.AddScoped<IGroupService>(provider =>
            {
                var inner = (IGroupService)ActivatorUtilities.CreateInstance(provider, original.ImplementationType!);
                var proxy = DispatchProxy.Create<IGroupService, FailingMembershipProxy>();
                ((FailingMembershipProxy)(object)proxy).Inner = inner;
                return proxy;
            });
        });
    }

    public class FailingMembershipProxy : DispatchProxy
    {
        public IGroupService Inner { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name == nameof(IGroupService.GetGroupsForUserAsync))
                throw new InvalidOperationException("the membership read is down");

            try
            {
                return targetMethod.Invoke(Inner, args);
            }
            catch (TargetInvocationException exception) when (exception.InnerException != null)
            {
                throw exception.InnerException;
            }
        }
    }
}

public class ErrorPageSwitchBoardFailureTests(FailingMembershipReadFactory factory) : IClassFixture<FailingMembershipReadFactory>
{
    [Fact]
    public async Task NotFound_WhenTheMembershipReadFails_StillRendersWithoutSwitchBoard()
    {
        await TestDataHelper.SeedDefaultGroupAsync(factory.Services);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, $"failgroup_{suffix}", $"failgroup_{suffix}@test.com");

        var (status, body) = await ErrorPageRenderTests.SendAsync(
            client, ErrorPageRenderTests.Navigation("/Error/404"));

        status.Should().Be(HttpStatusCode.NotFound);
        body.Should().Contain("Page not found");
        body.Should().NotContain("/groups/pick");
        body.Should().Contain("/Account/Logout");
    }

    // The error page writes no log line of its own. A membership read that fails while the error page
    // is building the Switch board button is swallowed silently, so neither the controller's category
    // nor the failure text may appear in the captured log.
    [Fact]
    public async Task NotFound_WhenTheMembershipReadFails_WritesNoErrorControllerLogLine()
    {
        await TestDataHelper.SeedDefaultGroupAsync(factory.Services);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (client, _) = await AuthenticationHelper.CreateAuthenticatedClientWithUserAsync(
            factory, $"faillog_{suffix}", $"faillog_{suffix}@test.com");

        factory.LogCapture.Clear();

        var (status, _) = await ErrorPageRenderTests.SendAsync(
            client, ErrorPageRenderTests.Navigation("/Error/404"));

        status.Should().Be(HttpStatusCode.NotFound);
        factory.LogCapture.Entries.Should().NotContain(entry => entry.Category.Contains("ErrorController"));
        // Records carry the exception's ToString() after the message, so this catches a logged exception
        // even though the formatted message alone would not name the failure.
        factory.LogCapture.Records.Should().NotContain(record => record.Contains("the membership read is down"));
    }
}
