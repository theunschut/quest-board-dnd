using System.Text.RegularExpressions;
using FluentAssertions;

namespace QuestBoard.IntegrationTests.Tests;

/// <summary>
/// Pins the rules the spectator answer was built under. Every source file the work created or
/// edited is scanned for references to the planning that produced it; the views of the answer
/// carry no inline style, script, handler or raw markup; the event-details sheet and the one rule
/// the shared components sheet gained use tokens only; and the group that holds the four answer
/// buttons carries none of the vendor flex utilities, whose important flag would beat every rule
/// of a later layer. An integration suite reading rendered markup cannot see what a comment says
/// or which sheet a rule came from, so only a scan of the sources can hold the line. Each scanner
/// is fed a known-bad and a clean sample, so a guard cannot pass because its scanner went blind.
/// </summary>
public class EventSpectatorGuardTests
{
    private static string ResolveRepoFile(params string[] segments) =>
        Path.Combine(FindRepositoryRoot().FullName, Path.Combine(segments));

    private static DirectoryInfo FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (dir.EnumerateFiles("*.slnx").Any() || dir.EnumerateDirectories(".git").Any())
                return dir;

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Repository root not found: no directory containing a solution file or '.git' was " +
            $"found walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string ReadRepoFile(string relativePath)
    {
        var path = ResolveRepoFile(relativePath.Split('/'));
        File.Exists(path).Should().BeTrue(
            $"{relativePath} is listed in this guard, so it must exist; remove it from the list in the commit that deletes it");
        return File.ReadAllText(path);
    }

    // Every source file this work created or edited, repository-relative, scanned for planning
    // references. This test file is left out because it has to name the shapes it forbids.
    private static readonly string[] PhaseSourceFiles =
    [
        "QuestBoard.Domain/Enums/AvailabilityCellState.cs",
        "QuestBoard.Domain/Enums/VoteType.cs",
        "QuestBoard.Domain/Extensions/VoteTypeExtensions.cs",
        "QuestBoard.Domain/Interfaces/IEventRepository.cs",
        "QuestBoard.Domain/Interfaces/IEventSeriesRepository.cs",
        "QuestBoard.Domain/Interfaces/IEventSeriesService.cs",
        "QuestBoard.Domain/Models/EventAvailabilityRow.cs",
        "QuestBoard.Domain/Models/Event.cs",
        "QuestBoard.Domain/Models/EventSeries.cs",
        "QuestBoard.Domain/Services/CalendarFeedWriter.cs",
        "QuestBoard.Domain/Services/EventSeriesService.cs",
        "QuestBoard.Domain/Services/EventService.cs",
        "QuestBoard.Domain/Services/PlayerSignupService.cs",
        "QuestBoard.Domain/Services/QuestService.cs",
        "QuestBoard.IntegrationTests/Controllers/EventDetailsAvailabilityRenderTests.cs",
        "QuestBoard.IntegrationTests/Controllers/EventFormMarkupTests.cs",
        "QuestBoard.IntegrationTests/Controllers/EventsControllerIntegrationTests.cs",
        "QuestBoard.IntegrationTests/Controllers/EventSeriesSpectatorTests.cs",
        "QuestBoard.IntegrationTests/Controllers/EventsOverviewControllerIntegrationTests.cs",
        "QuestBoard.IntegrationTests/Controllers/EventSpectatorAnswerTests.cs",
        "QuestBoard.IntegrationTests/Controllers/QuestSpectatorVoteGuardTests.cs",
        "QuestBoard.IntegrationTests/Tests/AgendaMobileRenderTests.cs",
        "QuestBoard.IntegrationTests/Tests/CalendarFeedEventRevisionTests.cs",
        "QuestBoard.IntegrationTests/Tests/CalendarSubscriptionFeedTests.cs",
        "QuestBoard.IntegrationTests/Tests/EventsConversionGuardTests.cs",
        "QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs",
        "QuestBoard.Repository/Entities/EventEntity.cs",
        "QuestBoard.Repository/Entities/EventSeriesEntity.cs",
        "QuestBoard.Repository/Entities/EventSignupEntity.cs",
        "QuestBoard.Repository/EventRepository.cs",
        "QuestBoard.Repository/EventSeriesRepository.cs",
        "QuestBoard.Repository/EventSignupRepository.cs",
        "QuestBoard.Repository/Migrations/20261204082919_AddEventSpectators.cs",
        "QuestBoard.Repository/Migrations/20261204082919_AddEventSpectators.Designer.cs",
        "QuestBoard.Repository/Migrations/QuestBoardContextModelSnapshot.cs",
        "QuestBoard.Repository/PlayerSignupRepository.cs",
        "QuestBoard.Service/Automapper/ViewModelProfile.cs",
        "QuestBoard.Service/Controllers/Events/EventsController.cs",
        "QuestBoard.Service/Controllers/QuestBoard/QuestController.cs",
        "QuestBoard.Service/ViewModels/EventViewModels/EventOverviewRowViewModel.cs",
        "QuestBoard.Service/ViewModels/EventViewModels/EventOverviewViewModel.cs",
        "QuestBoard.Service/ViewModels/EventViewModels/EventViewModel.cs",
        "QuestBoard.Service/Views/Events/_AvailabilityCell.cshtml",
        "QuestBoard.Service/Views/Events/_AvailabilityCounts.cshtml",
        "QuestBoard.Service/Views/Events/Create.cshtml",
        "QuestBoard.Service/Views/Events/Details.cshtml",
        "QuestBoard.Service/Views/Events/Edit.cshtml",
        "QuestBoard.Service/Views/Events/Index.cshtml",
        "QuestBoard.Service/Views/Events/Index.Mobile.cshtml",
        "QuestBoard.Service/wwwroot/css/components.css",
        "QuestBoard.Service/wwwroot/css/event-details.css",
        "QuestBoard.Service/wwwroot/css/events-overview.css",
        "QuestBoard.Service/wwwroot/css/events-overview.mobile.css",
        "QuestBoard.Service/wwwroot/js/event-details.js",
        "QuestBoard.UnitTests/Extensions/VoteTypeExtensionsTests.cs",
        "QuestBoard.UnitTests/Repository/BoardMoveEventRepositoryTests.cs",
        "QuestBoard.UnitTests/Repository/EventSeriesMaterializationTests.cs",
        "QuestBoard.UnitTests/Repository/EventSeriesRepositoryTests.cs",
        "QuestBoard.UnitTests/Repository/EventSignupRepositoryTests.cs",
        "QuestBoard.UnitTests/Repository/FeedRevisionStamperTests.cs",
        "QuestBoard.UnitTests/Repository/PlayerSignupRepositoryTests.cs",
        "QuestBoard.UnitTests/Services/CalendarFeedWriterTests.cs",
        "QuestBoard.UnitTests/Services/CrossBoardAgendaTests.cs",
        "QuestBoard.UnitTests/Services/EventSeriesServiceTests.cs",
        "QuestBoard.UnitTests/Services/EventsOverviewAggregationTests.cs",
        "QuestBoard.UnitTests/Services/PlayerSignupServiceTests.cs",
        "QuestBoard.UnitTests/Services/QuestServiceTests.cs",
        "QuestBoard.UnitTests/ViewModels/EventsOverviewViewModelMappingTests.cs",
    ];

    // The views of the spectator answer, scanned for inline code.
    private static readonly string[] AnswerViews =
    [
        "QuestBoard.Service/Views/Events/Details.cshtml",
        "QuestBoard.Service/Views/Events/Create.cshtml",
        "QuestBoard.Service/Views/Events/Edit.cshtml",
        "QuestBoard.Service/Views/Events/Index.cshtml",
        "QuestBoard.Service/Views/Events/Index.Mobile.cshtml",
        "QuestBoard.Service/Views/Events/_AvailabilityCell.cshtml",
        "QuestBoard.Service/Views/Events/_AvailabilityCounts.cshtml",
    ];

    private const string EventDetailsSheet = "QuestBoard.Service/wwwroot/css/event-details.css";
    private const string ComponentsSheet = "QuestBoard.Service/wwwroot/css/components.css";
    private const string EventDetailsView = "QuestBoard.Service/Views/Events/Details.cshtml";

    // Written as regex data, each forbidden shape built from fragments, so this file never holds
    // the shapes it forbids elsewhere.
    private static readonly (string Label, Regex Pattern)[] PlanningReferencePatterns =
    [
        ("a decision id", new Regex(@"\bD" + @"-\d{2}\b")),
        ("a question id", new Regex(@"\bQ" + @"-\d{2,3}\b")),
        ("a sign-off item id", new Regex(@"\bG" + @"[12]-[A-Z]\d\b")),
        ("a gate or item number", new Regex(@"\b(?:Ga" + @"te|It" + @"em)\s+\d{1,2}\b", RegexOptions.IgnoreCase)),
        ("a review finding id", new Regex(@"\b(?:W" + @"R|C" + @"R|I" + @"N)-\d{2}\b")),
        ("a threat id", new Regex(@"\bT" + @"-\d{2,3}-\d{2}\b")),
        ("a phase reference", new Regex("Pha" + "se\\s+\\d{2,3}\\b", RegexOptions.IgnoreCase)),
        ("a plan id", new Regex(@"\b1" + @"\d{2}-\d{2}\b")),
        ("a planning document name", new Regex(
            "CONT" + "EXT\\.md|RESE" + "ARCH\\.md|UI-" + "SPEC|PATT" + "ERNS\\.md|VALID" + "ATION\\.md|AUD" + "IT\\.md|" +
            "REV" + "IEW\\.md|SUMM" + "ARY\\.md|PL" + "AN\\.md|ROAD" + "MAP\\.md|\\.plan" + "ning/")),
    ];

    // Each rule is regex data so this file never holds the markup it forbids elsewhere.
    private static readonly (string Label, Regex Pattern)[] InlineCodePatterns =
    [
        ("a style attribute", new Regex(@"\sstyle\s*=", RegexOptions.IgnoreCase)),
        ("a style element", new Regex(@"<style\b", RegexOptions.IgnoreCase)),
        ("an inline script element", new Regex(@"<script\b(?![^>]*\bsrc\s*=)[^>]*>", RegexOptions.IgnoreCase)),
        ("an inline event handler", new Regex(@"\son[a-z]+\s*=", RegexOptions.IgnoreCase)),
        ("raw markup written from a string", new Regex(@"Html\s*\.\s*Raw\s*\(")),
    ];

    private const string NamedColours =
        "aliceblue|antiquewhite|aqua|aquamarine|azure|beige|bisque|black|blanchedalmond|blue|blueviolet|brown|" +
        "burlywood|cadetblue|chartreuse|chocolate|coral|cornflowerblue|cornsilk|crimson|cyan|darkblue|darkcyan|" +
        "darkgoldenrod|darkgray|darkgreen|darkgrey|darkkhaki|darkmagenta|darkolivegreen|darkorange|darkorchid|darkred|" +
        "darksalmon|darkseagreen|darkslateblue|darkslategray|darkslategrey|darkturquoise|darkviolet|deeppink|" +
        "deepskyblue|dimgray|dimgrey|dodgerblue|firebrick|floralwhite|forestgreen|fuchsia|gainsboro|ghostwhite|gold|" +
        "goldenrod|gray|green|greenyellow|grey|honeydew|hotpink|indianred|indigo|ivory|khaki|lavender|lavenderblush|" +
        "lawngreen|lemonchiffon|lightblue|lightcoral|lightcyan|lightgoldenrodyellow|lightgray|lightgreen|lightgrey|" +
        "lightpink|lightsalmon|lightseagreen|lightskyblue|lightslategray|lightslategrey|lightsteelblue|lightyellow|" +
        "lime|limegreen|linen|magenta|maroon|mediumaquamarine|mediumblue|mediumorchid|mediumpurple|mediumseagreen|" +
        "mediumslateblue|mediumspringgreen|mediumturquoise|mediumvioletred|midnightblue|mintcream|mistyrose|moccasin|" +
        "navajowhite|navy|oldlace|olive|olivedrab|orange|orangered|orchid|palegoldenrod|palegreen|paleturquoise|" +
        "palevioletred|papayawhip|peachpuff|peru|pink|plum|powderblue|purple|rebeccapurple|red|rosybrown|royalblue|" +
        "saddlebrown|salmon|sandybrown|seagreen|seashell|sienna|silver|skyblue|slateblue|slategray|slategrey|snow|" +
        "springgreen|steelblue|tan|teal|thistle|tomato|turquoise|violet|wheat|white|whitesmoke|yellow|yellowgreen";

    private static readonly (string Label, Regex Pattern)[] ColourLiteralPatterns =
    [
        ("a hex colour", new Regex(
            @"#(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{6}|[0-9a-fA-F]{4}|[0-9a-fA-F]{3})(?![\w-])", RegexOptions.Compiled)),
        ("an rgb() colour", new Regex(@"\brgba?\(", RegexOptions.Compiled | RegexOptions.IgnoreCase)),
        ("an hsl() colour", new Regex(@"\bhsla?\(", RegexOptions.Compiled | RegexOptions.IgnoreCase)),
        ("a named colour", new Regex(@"(?<![\w.#-])(?:" + NamedColours + @")(?![\w-])",
            RegexOptions.Compiled | RegexOptions.IgnoreCase)),
    ];

    private static readonly (string Label, Regex Pattern)[] SheetRulePatterns =
    [
        ("an important flag", new Regex(@"!\s*important", RegexOptions.IgnoreCase)),
        ("an order property", new Regex(@"(?<![\w-])order\s*:", RegexOptions.IgnoreCase)),
        ("a keyframes block", new Regex(@"@(?:-\w+-)?keyframes\b", RegexOptions.IgnoreCase)),
        ("a transition on all", new Regex(@"transition\s*:\s*all\b", RegexOptions.IgnoreCase)),
    ];

    private static readonly string[] VendorFlexUtilities = ["d-flex", "flex-wrap", "flex-fill"];

    private static string StripCssComments(string css) => Regex.Replace(css, @"/\*[\s\S]*?\*/", " ");

    private static string StripUrls(string css) =>
        Regex.Replace(css, @"url\(\s*(?:""[^""]*""|'[^']*'|[^)]*)\s*\)", "url()", RegexOptions.IgnoreCase);

    private static string StripRazorAndHtmlComments(string view)
    {
        var withoutRazor = Regex.Replace(view, @"@\*[\s\S]*?\*@", " ");
        return Regex.Replace(withoutRazor, @"<!--[\s\S]*?-->", " ");
    }

    private static List<string> ColourLiterals(string css)
    {
        var stripped = StripUrls(StripCssComments(css));
        return ColourLiteralPatterns.SelectMany(p => p.Pattern.Matches(stripped).Select(m => m.Value)).ToList();
    }

    private static List<string> SheetRuleViolations(string css)
    {
        var stripped = StripCssComments(css);
        return SheetRulePatterns.SelectMany(p => p.Pattern.Matches(stripped).Select(m => p.Label + ": " + m.Value))
            .ToList();
    }

    private static List<string> InlineCode(string view)
    {
        var stripped = StripRazorAndHtmlComments(view);
        return InlineCodePatterns.SelectMany(p => p.Pattern.Matches(stripped).Select(m => p.Label + ": " + m.Value))
            .ToList();
    }

    private static List<string> PlanningReferences(string text) =>
        PlanningReferencePatterns.SelectMany(p => p.Pattern.Matches(text).Select(m => p.Label + ": " + m.Value))
            .ToList();

    // The body of the one rule whose selector is exactly the class given, or null when it is absent.
    private static string? RuleBody(string css, string selector)
    {
        var match = Regex.Match(StripCssComments(css),
            @"(?<![\w-])" + Regex.Escape(selector) + @"\s*\{(?<body>[^{}]*)\}");
        return match.Success ? match.Groups["body"].Value : null;
    }

    // The vendor flex utilities carried by the element whose class list holds the given class, and
    // by any button inside it that carries flex-fill. A class list is read token by token so a
    // longer class name that merely starts with the given one does not count.
    private static List<string> VendorUtilitiesOnGroup(string view, string groupClass)
    {
        var markup = StripRazorAndHtmlComments(view);
        var found = new List<string>();
        var opening = Regex.Matches(markup, @"<(?<tag>[a-zA-Z][\w-]*)\b[^>]*?\bclass\s*=\s*""(?<classes>[^""]*)""[^>]*>");
        foreach (Match open in opening)
        {
            var tokens = open.Groups["classes"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!tokens.Contains(groupClass))
                continue;

            found.AddRange(tokens.Where(t => VendorFlexUtilities.Contains(t)).Select(t => "group carries " + t));

            var tag = open.Groups["tag"].Value;
            var depth = 1;
            var rest = markup[(open.Index + open.Length)..];
            var inner = string.Empty;
            foreach (Match tagMatch in Regex.Matches(rest, @"<(?<close>/?)" + Regex.Escape(tag) + @"\b[^>]*>"))
            {
                depth += tagMatch.Groups["close"].Value.Length == 0 ? 1 : -1;
                if (depth == 0)
                {
                    inner = rest[..tagMatch.Index];
                    break;
                }
            }

            foreach (Match button in Regex.Matches(inner, @"<button\b[^>]*?\bclass\s*=\s*""(?<classes>[^""]*)""[^>]*>"))
                if (button.Groups["classes"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("flex-fill"))
                    found.Add("a button inside carries flex-fill");
        }

        return found;
    }

    // ---- Guards ---------------------------------------------------------------------------------

    [Fact]
    public void PhaseSourceFiles_CarryNoPlanningReferences()
    {
        foreach (var path in PhaseSourceFiles)
            PlanningReferences(ReadRepoFile(path)).Should().BeEmpty(
                $"{path} must not name the planning that produced it: planning references go stale when the work closes");
    }

    [Fact]
    public void PhaseViews_CarryNoInlineCode()
    {
        foreach (var path in AnswerViews)
            InlineCode(ReadRepoFile(path)).Should().BeEmpty(
                $"{path} must carry no inline code; it belongs in a stylesheet or a script file");
    }

    [Fact]
    public void EventDetailsSheet_UsesTokensOnly()
    {
        var css = ReadRepoFile(EventDetailsSheet);
        StripCssComments(css).TrimStart().Should().StartWith("@layer pages {",
            "a page sheet opens the pages layer so the foundation wins the order it is meant to");
        ColourLiterals(css).Should().BeEmpty("a colour comes from a token, never a literal");
        SheetRuleViolations(css).Should().BeEmpty("the sheet holds no important flag, order property, keyframes or transition on all");
    }

    [Fact]
    public void SpectatingFigureRule_UsesTokensOnly()
    {
        var body = RuleBody(ReadRepoFile(ComponentsSheet), ".avail-count-spectating");
        body.Should().NotBeNull("the spectating figure has its own rule in the shared components sheet");
        ColourLiterals(body! + "}").Should().BeEmpty("a colour comes from a token, never a literal");
        SheetRuleViolations(body!).Should().BeEmpty("the rule holds no important flag, order property or transition on all");
    }

    [Fact]
    public void AttendanceColumnPreferredWidth_AppliesOnlyToAGridThatShowsTheSpectatingFigure()
    {
        var css = ReadRepoFile("QuestBoard.Service/wwwroot/css/events-overview.css");

        // The wider column exists for the Spectating figure, so only the grid carrying the modifier may ask for it;
        // a board without the figure keeps the column it always had.
        var widthRules = Regex.Matches(css, @"([^{}]*)\{([^{}]*\bwidth:\s*220px[^{}]*)\}");
        widthRules.Count.Should().Be(1, "the preferred attendance width is declared once");
        var beforeBrace = widthRules[0].Groups[1].Value;
        var selector = beforeBrace[(beforeBrace.LastIndexOf("*/", StringComparison.Ordinal) + 2)..].Trim();
        selector.Should().Be(".avail-grid--spectating .avail-col-attendance");
    }

    [Fact]
    public void FourButtonGroup_CarriesNoVendorFlexUtility()
    {
        var view = ReadRepoFile(EventDetailsView);
        view.Should().Contain("answer-buttons", "the group that holds the four buttons is the thing under guard");
        VendorUtilitiesOnGroup(view, "answer-buttons").Should().BeEmpty(
            "the vendor flex utilities carry the important flag and would beat the sheet's own layout of the group");
    }

    [Fact]
    public void AnswerScript_ShowsTheResponseBodyOnlyForAClientError()
    {
        // A server error answers with a whole error page, which must never be pasted into an
        // alert; only a 4xx carries the one-sentence refusal the controller wrote for the member.
        var script = ReadRepoFile("QuestBoard.Service/wwwroot/js/event-details.js");

        var bodyRead = script.IndexOf("res.text()", StringComparison.Ordinal);
        bodyRead.Should().BeGreaterThan(0, "the refusal sentence is read from the response body");
        script.IndexOf("res.text()", bodyRead + 1, StringComparison.Ordinal)
            .Should().Be(-1, "the body is read in exactly one place");

        var statusCheck = Regex.Match(script, @"res\.status\s*>=\s*400\s*&&\s*res\.status\s*<\s*500");
        statusCheck.Success.Should().BeTrue("the body is only shown for a 4xx response");
        statusCheck.Index.Should().BeLessThan(bodyRead, "the status check must come before the body is read");
    }

    [Fact]
    public void Scanners_FlagWhatTheyForbidAndAllowWhatTheyPermit()
    {
        // Without a known-bad sample the guards above would pass whether or not a scanner worked,
        // so each scanner is shown to fire here and to stay quiet on a clean sample.
        var planning = "// see " + "D" + "-09 and " + "Q" + "-116, " + "Pha" + "se 104" + ", 104" + "-06, " + "Ga" + "te 1" +
                       ", " + "W" + "R-03 in " + "RESE" + "ARCH.md";
        PlanningReferencePatterns.Count(p => p.Pattern.IsMatch(planning)).Should().BeGreaterThanOrEqualTo(6);
        PlanningReferences("// keyboard users must be able to leave the field").Should().BeEmpty();
        PlanningReferences("Spectators see the same list. Pick the first item in the list.").Should().BeEmpty();

        InlineCode("<p st" + "yle=\"color:red\">x</p>").Should().HaveCount(1);
        InlineCode("<sty" + "le>p { top: 0 }</sty" + "le>").Should().HaveCount(1);
        InlineCode("<scr" + "ipt>run()</scr" + "ipt>").Should().HaveCount(1);
        InlineCode("<button on" + "click=\"run()\">x</button>").Should().HaveCount(1);
        InlineCode("@Html." + "Raw(text)").Should().HaveCount(1);
        InlineCode("<script type=\"module\" src=\"~/js/a.js\"></script><p class=\"a\">x</p>").Should().BeEmpty();
        InlineCode("@* <p st" + "yle=\"x\"> *@ <!-- @Html." + "Raw(x) -->").Should().BeEmpty();

        ColourLiterals(".a { color: #abc; background: rgba(0,0,0,.5); border-color: hsl(1,2%,3%); color: white }")
            .Should().HaveCount(4);
        ColourLiterals(".a { color: var(--qb-fg); background-image: url(\"x#fff.png\"); white-space: nowrap; " +
                       "border-color: transparent } /* #123456 and white */ #main-content, .white { top: 0 }")
            .Should().BeEmpty();

        SheetRuleViolations(".a { color: var(--qb-fg) !" + "important; }").Should().HaveCount(1);
        SheetRuleViolations(".a { or" + "der: 2; }").Should().HaveCount(1);
        SheetRuleViolations("@key" + "frames spin { to { top: 0 } }").Should().HaveCount(1);
        SheetRuleViolations(".a { transition: " + "all .2s; }").Should().HaveCount(1);
        SheetRuleViolations(".a { border-color: var(--qb-fg); transition: color .2s; } /* order: 1 */").Should().BeEmpty();

        RuleBody(".x { top: 0 } .avail-count-spectating { white-space: nowrap; }", ".avail-count-spectating")
            .Should().Contain("nowrap");
        RuleBody(".avail-count-spectating-x { top: 0 }", ".avail-count-spectating").Should().BeNull();

        VendorUtilitiesOnGroup("<div class=\"answer-buttons d-" + "flex\"><button class=\"btn\">x</button></div>",
            "answer-buttons").Should().HaveCount(1);
        VendorUtilitiesOnGroup("<div class=\"answer-buttons\"><div><i></i></div><button class=\"btn flex-" + "fill\">x</button></div>",
            "answer-buttons").Should().HaveCount(1);
        VendorUtilitiesOnGroup("<div class=\"answer-buttons answer-buttons--grid\"><button class=\"btn\">x</button></div>" +
                               "<div class=\"d-flex flex-wrap\"><button class=\"btn flex-fill\">x</button></div>",
            "answer-buttons").Should().BeEmpty("a group that is not the one under guard keeps its utilities");
        VendorUtilitiesOnGroup("<div class=\"answer-buttons-x d-flex\"></div>", "answer-buttons").Should().BeEmpty();
    }
}
