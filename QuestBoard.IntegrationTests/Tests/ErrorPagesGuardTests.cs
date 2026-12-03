using System.Text.RegularExpressions;
using FluentAssertions;

namespace QuestBoard.IntegrationTests.Tests;

/// <summary>
/// Static guards for the themed error pages. The lists below only ever grow as each slice adds files; a file a
/// later change deletes is removed from them in the same commit. An integration suite reading rendered markup cannot
/// see what a comment says or in what order the pipeline is built, so only a scan of the sources can hold the line.
/// </summary>
public class ErrorPagesGuardTests
{
    // The repository root is the directory holding the solution file, found before any path is joined, because bin/
    // holds extension-less apphost binaries named like the project folders.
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

    // Every source file this work creates or edits, repository-relative, scanned for planning references. This test
    // file is left out because it has to name the shapes it forbids.
    private static readonly string[] PhaseSourceFiles =
    [
        "QuestBoard.Service/Program.cs",
        "QuestBoard.Service/Helpers/BrowserNavigation.cs",
        "QuestBoard.Service/Middleware/ErrorPageGateMiddleware.cs",
        "QuestBoard.Service/Controllers/ErrorController.cs",
        "QuestBoard.Service/ViewModels/ErrorViewModels/ErrorPageViewModel.cs",
        "QuestBoard.Service/Views/Shared/ErrorPage.cshtml",
        "QuestBoard.Service/Views/Shared/_Layout.Error.cshtml",
        "QuestBoard.UnitTests/Helpers/BrowserNavigationTests.cs",
        "QuestBoard.IntegrationTests/Tests/ErrorPageRenderTests.cs",
        "QuestBoard.IntegrationTests/Tests/ErrorPageNavigationRuleTests.cs",
        "QuestBoard.IntegrationTests/Security/CrossBoardOracleParityTests.cs",
        "QuestBoard.IntegrationTests/Security/CrossBoardHiddenRecordTests.cs",
        "QuestBoard.IntegrationTests/Security/BoardPageCoverageTests.cs",
        "QuestBoard.Service/Controllers/Admin/AccountController.cs",
        "QuestBoard.IntegrationTests/Helpers/ErrorPageComparison.cs",
        "QuestBoard.IntegrationTests/Controllers/AccountControllerIntegrationTests.cs",
        "QuestBoard.IntegrationTests/Controllers/GroupSessionMiddlewareIntegrationTests.cs",
        "QuestBoard.IntegrationTests/Helpers/CapturingLoggerProvider.cs",
        "QuestBoard.IntegrationTests/Helpers/ThrowingServicesWebApplicationFactory.cs",
        "QuestBoard.IntegrationTests/Tests/ErrorPageServerErrorTests.cs",
        "QuestBoard.IntegrationTests/Tests/ErrorPageRateLimitTests.cs",
        "QuestBoard.IntegrationTests/Tests/ErrorPageFallbackLayoutTests.cs",
        "QuestBoard.Domain/Enums/CrossBoardAccess.cs",
        "QuestBoard.Domain/Models/CrossBoardViewerBoard.cs",
        "QuestBoard.Domain/Interfaces/ICrossBoardLinkResolver.cs",
        "QuestBoard.Domain/Interfaces/ICrossBoardLinkRepository.cs",
        "QuestBoard.Domain/Services/CrossBoardLinkResolverService.cs",
        "QuestBoard.Repository/CrossBoardLinkRepository.cs",
        "QuestBoard.Service/Helpers/CrossBoardLinkRegistry.cs",
        "QuestBoard.Service/Helpers/CrossBoardRouteTarget.cs",
        "QuestBoard.Service/Middleware/CrossBoardDeepLinkMiddleware.cs",
        "QuestBoard.Service/Controllers/GroupPickerController.cs",
        "QuestBoard.IntegrationTests/Security/CrossBoardAuthorizationBoundaryTests.cs",
        "QuestBoard.IntegrationTests/Middleware/CrossBoardRouteCoverageTests.cs",
        "QuestBoard.UnitTests/Helpers/CrossBoardLinkRegistryTests.cs",
        "QuestBoard.UnitTests/Helpers/CrossBoardRouteTargetTests.cs",
        "QuestBoard.UnitTests/Services/CrossBoardLinkResolverServiceTests.cs",
        "QuestBoard.Domain/Models/CrossBoardVisibilityScope.cs",
        "QuestBoard.Domain/Models/Shop/ShopItemAvailability.cs",
        "QuestBoard.Service/Controllers/Shop/ShopController.cs",
        "QuestBoard.UnitTests/Repository/CrossBoardLinkVisibilityTests.cs",
        "QuestBoard.UnitTests/Models/ShopItemAvailabilityTests.cs",
        "QuestBoard.IntegrationTests/Helpers/CrossBoardMatrixSeeder.cs",
        "QuestBoard.IntegrationTests/Security/CrossBoardVisibilityMatrixTests.cs",
        "QuestBoard.IntegrationTests/Controllers/CrossBoardPickerSkipTests.cs",
        "docs/server-setup.md",
        "QuestBoard.Service/wwwroot/css/error.css",
        "QuestBoard.Service/wwwroot/js/error-actions.js",
        "QuestBoard.IntegrationTests/Tests/UiFoundationLayerGuardTests.cs",
        "QuestBoard.Service/Views/Shared/ErrorPage.Mobile.cshtml",
        "QuestBoard.Service/Views/Shared/_Layout.Error.Mobile.cshtml",
        "QuestBoard.Service/wwwroot/css/error.mobile.css",
        "QuestBoard.IntegrationTests/Tests/AccountPagesRenderTests.cs",
        "QuestBoard.IntegrationTests/Tests/AccountConversionGuardTests.cs",
        "QuestBoard.UnitTests/Architecture/AmbientClockSeamTests.cs",
        "QuestBoard.IntegrationTests/Tests/QuestBoardEmptyStateTests.cs",
        "QuestBoard.Domain/QuestBoard.Domain.csproj",
    ];

    // Written as regex data, each forbidden shape built from fragments, so this file never holds the shapes it
    // forbids elsewhere.
    private static readonly (string Label, Regex Pattern)[] PlanningReferencePatterns =
    [
        ("a decision id", new Regex(@"\bD" + @"-(?:0[1-9]|[1-9][0-9])\b")),
        ("a question id", new Regex(@"\b(?:O)?Q" + @"-\d{1,3}\b")),
        ("a threat id", new Regex(@"\bT" + @"-10" + @"3-(?:\d{2}|SC)\b")),
        ("a phase reference", new Regex("Pha" + "se\\s+10" + "3\\b", RegexOptions.IgnoreCase)),
        ("a plan id", new Regex(@"\b10" + @"3-(?:\d\d|[A-Z]{2,})")),
        ("a requirement-style id", new Regex(@"\b(?:TENANT|EMAIL|SEC|ERR|UI)" + @"-\d{2}\b")),
        ("a planning document name", new Regex(
            "CONT" + "EXT\\.md|RESE" + "ARCH\\.md|UI-" + "SPEC|PATT" + "ERNS\\.md|VALID" + "ATION\\.md|AUD" + "IT\\.md|ROAD" + "MAP\\.md")),
    ];

    [Fact]
    public void PhaseSourceFiles_CarryNoPlanningReferences()
    {
        foreach (var path in PhaseSourceFiles)
        {
            var text = ReadRepoFile(path);
            foreach (var (label, pattern) in PlanningReferencePatterns)
                pattern.Matches(text).Select(m => m.Value).Should().BeEmpty(
                    $"{path} must not carry {label}: planning references go stale when the work closes");
        }
    }

    [Fact]
    public void PlanningScanner_FlagsEveryShapeAndAllowsPlainComments()
    {
        // Without a known-bad sample the guard above would pass on an empty list whether or not a scanner worked, so
        // the scanner is shown to fire on every shape here and to stay quiet on a clean sample.
        var planning = "// see " + "D" + "-07 and " + "Q" + "-12, " + "T" + "-103" + "-13, " + "Pha" + "se 103" + ", 103" + "-04 in "
            + "RESE" + "ARCH.md, " + "SEC" + "-02";
        PlanningReferencePatterns.Count(p => p.Pattern.IsMatch(planning)).Should().Be(PlanningReferencePatterns.Length);
        PlanningReferencePatterns.Count(p => p.Pattern.IsMatch("// every environment gets the themed status pages"))
            .Should().Be(0);
    }

    [Fact]
    public void Program_PlacesStatusPagesForEveryEnvironmentAndTheExceptionHandlerOutsideDevelopment()
    {
        var program = ReadRepoFile("QuestBoard.Service/Program.cs");

        var staticFiles = program.IndexOf("app.UseStaticFiles();", StringComparison.Ordinal);
        var statusPages = program.IndexOf("app.UseStatusCodePagesWithReExecute(", StringComparison.Ordinal);
        var gate = program.IndexOf("app.UseMiddleware<ErrorPageGateMiddleware>();", StringComparison.Ordinal);
        var routing = program.IndexOf("app.UseRouting();", StringComparison.Ordinal);
        var exceptionHandler = program.IndexOf("app.UseExceptionHandler(", StringComparison.Ordinal);
        var handlerOptions = program.IndexOf("ExceptionHandlingPath = \"/Error\"", StringComparison.Ordinal);
        var freshScope = program.IndexOf("CreateScopeForErrors = true", StringComparison.Ordinal);

        new[] { staticFiles, statusPages, gate, routing, exceptionHandler, handlerOptions, freshScope }.Should().OnlyContain(i => i >= 0);
        statusPages.Should().BeGreaterThan(staticFiles, "status pages answer for the files the static-file middleware does not serve");
        gate.Should().BeGreaterThan(statusPages, "the gate flips the feature the status pages middleware created");
        statusPages.Should().BeLessThan(routing, "the re-executed request must be routed again");

        var notDevelopment = program.IndexOf("if (!app.Environment.IsDevelopment())", StringComparison.Ordinal);
        notDevelopment.Should().BeGreaterThanOrEqualTo(0);
        var blockStart = program.IndexOf('{', notDevelopment);
        var blockEnd = BlockEnd(program, blockStart);

        exceptionHandler.Should().BeInRange(blockStart, blockEnd, "the exception handler belongs to the not-Development block");
        handlerOptions.Should().BeInRange(blockStart, blockEnd, "the handler's endpoint is set where the handler is registered");
        freshScope.Should().BeInRange(blockStart, blockEnd, "the handler's fresh scope is set where the handler is registered");
        program.Should().NotContain("UseExceptionHandler(\"/Error\")", "a bare path form would run the page in the failed request's scope");
        program.Should().NotContain("UseDeveloperExceptionPage", "the developer page stays the host's Development answer");
        statusPages.Should().NotBeInRange(blockStart, blockEnd, "status pages run in every environment, Development included");
        gate.Should().NotBeInRange(blockStart, blockEnd, "the gate runs wherever the status pages run");
    }

    // ---- The error page's own view, layout, sheet and script -----------------------------------------------------

    private const string CssRoot = "QuestBoard.Service/wwwroot/css";

    private static readonly string[] ErrorViews =
    [
        "QuestBoard.Service/Views/Shared/ErrorPage.cshtml",
        "QuestBoard.Service/Views/Shared/ErrorPage.Mobile.cshtml",
    ];

    private static readonly string[] ErrorLayouts =
    [
        "QuestBoard.Service/Views/Shared/_Layout.Error.cshtml",
        "QuestBoard.Service/Views/Shared/_Layout.Error.Mobile.cshtml",
    ];

    private const string DesktopErrorView = "QuestBoard.Service/Views/Shared/ErrorPage.cshtml";
    private const string PhoneErrorView = "QuestBoard.Service/Views/Shared/ErrorPage.Mobile.cshtml";
    private const string DesktopErrorLayout = "QuestBoard.Service/Views/Shared/_Layout.Error.cshtml";
    private const string PhoneErrorLayout = "QuestBoard.Service/Views/Shared/_Layout.Error.Mobile.cshtml";
    private const string PhoneErrorSheet = CssRoot + "/error.mobile.css";

    private static readonly string[] ErrorSheets =
    [
        CssRoot + "/error.css",
        PhoneErrorSheet,
    ];

    private static readonly string[] ErrorScripts =
    [
        "QuestBoard.Service/wwwroot/js/error-actions.js",
    ];

    // The foundation, in the order every layout links it; the phone layout adds the phone shell straight after it.
    private static readonly string[] FoundationInOrder = ["app", "tokens", "base", "components", "shell"];
    private static readonly string[] PhoneFoundationInOrder = [.. FoundationInOrder, "shell.mobile"];

    private static string StripCssComments(string css) => Regex.Replace(css, @"/\*[\s\S]*?\*/", " ");

    private static string StripCssUrls(string css) =>
        Regex.Replace(css, @"url\(\s*(?:""[^""]*""|'[^']*'|[^)]*)\s*\)", "url()", RegexOptions.IgnoreCase);

    private static string StripRazorAndHtmlComments(string view)
    {
        var withoutRazor = Regex.Replace(view, @"@\*[\s\S]*?\*@", " ");
        return Regex.Replace(withoutRazor, @"<!--[\s\S]*?-->", " ");
    }

    private static string StripScriptComments(string script) =>
        Regex.Replace(Regex.Replace(script, @"/\*[\s\S]*?\*/", " "), @"(?m)^\s*//.*$", " ");

    // A handful of named colours is enough to catch the habit; a hex, rgb() or hsl() value is caught whatever it is.
    private static readonly (string Label, Regex Pattern)[] SheetPatterns =
    [
        ("a hex colour", new Regex(@"#(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{6}|[0-9a-fA-F]{4}|[0-9a-fA-F]{3})(?![\w-])")),
        ("an rgb() colour", new Regex(@"\brgba?\(", RegexOptions.IgnoreCase)),
        ("an hsl() colour", new Regex(@"\bhsla?\(", RegexOptions.IgnoreCase)),
        ("a named colour", new Regex(
            @"(?<![\w.#-])(?:white|black|red|green|blue|gold|brown|gray|grey|orange|yellow|purple|silver)(?![\w-])",
            RegexOptions.IgnoreCase)),
        ("an important flag", new Regex(@"!\s*important", RegexOptions.IgnoreCase)),
        ("a keyframes block", new Regex(@"@(?:-webkit-)?keyframes\b", RegexOptions.IgnoreCase)),
        ("an endless animation", new Regex(@"(?<![\w-])animation(?:-iteration-count)?\s*:[^;}]*\binfinite\b")),
        ("a transition of every property", new Regex(@"(?<![\w-])transition(?:-property)?\s*:\s*all\b")),
        ("an aspect ratio", new Regex(@"(?<![\w-])aspect-ratio\s*:")),
        ("an object fit", new Regex(@"(?<![\w-])object-fit\s*:")),
        // Every element on the error page holds an icon or sits around one, so nothing on it may clip.
        ("an overflow that clips an icon", new Regex(@"(?<![\w-])overflow(?:-x|-y|-inline|-block)?\s*:\s*(?:hidden|clip)\b")),
    ];

    // What is wrong with an error page sheet: it must open the pages layer, then hold none of the shapes above.
    private static List<string> SheetBreaks(string css)
    {
        var clean = StripCssUrls(StripCssComments(css));
        var breaks = new List<string>();
        if (!clean.TrimStart().StartsWith("@layer pages {", StringComparison.Ordinal))
            breaks.Add("the sheet does not open the pages layer");
        foreach (var (label, pattern) in SheetPatterns)
            breaks.AddRange(pattern.Matches(clean).Select(m => $"{label}: {m.Value.Trim()}"));
        return breaks;
    }

    // The ways a script can hand a string to the markup parser, or wire code or a look through an attribute.
    private static readonly Regex[] ScriptBreakPatterns =
    [
        new(@"\.(?:innerHTML|outerHTML)\b"),
        new(@"\binsertAdjacentHTML\b"),
        new(@"\bdocument\.write(?:ln)?\b"),
        new(@"\bcreateContextualFragment\b"),
        new(@"\bsetAttribute\(\s*['""](?:on[a-z]+|style)['""]", RegexOptions.IgnoreCase),
        new(@"\.on[a-z]+\s*=(?!=)"),
        new(@"\.style\.cssText\b"),
        new(@"\beval\s*\("),
        new(@"\bnew\s+Function\s*\("),
    ];

    private static List<string> ScriptBreaks(string script)
    {
        var clean = StripScriptComments(script);
        return ScriptBreakPatterns.SelectMany(p => p.Matches(clean).Select(m => m.Value)).ToList();
    }

    private static readonly (string Label, Regex Pattern)[] InlineCodePatterns =
    [
        ("a style attribute", new Regex(@"\sstyle\s*=", RegexOptions.IgnoreCase)),
        ("a style element", new Regex(@"<style\b", RegexOptions.IgnoreCase)),
        ("an inline script element", new Regex(@"<script\b(?![^>]*\bsrc\s*=)[^>]*>", RegexOptions.IgnoreCase)),
        ("an inline event handler", new Regex(@"\son[a-z]+\s*=", RegexOptions.IgnoreCase)),
        ("a clipping utility", new Regex(@"\boverflow-(?:hidden|clip)\b")),
    ];

    private static List<string> InlineCodeBreaks(string view)
    {
        var clean = StripRazorAndHtmlComments(view);
        return InlineCodePatterns.SelectMany(p => p.Pattern.Matches(clean).Select(m => $"{p.Label}: {m.Value.Trim()}")).ToList();
    }

    // What an error layout must not do: read a service, render the toast partial or load the Bootstrap bundle. The
    // error page answers when a side read has failed, so its layout must not depend on one.
    private static readonly (string Label, Regex Pattern)[] LayoutReadPatterns =
    [
        ("an injected service", new Regex(@"@inject\b")),
        ("a service lookup", new Regex(@"\b(?:RequestServices|GetService|GetRequiredService)\b")),
        ("the toast partial", new Regex(@"_Toasts\b")),
        ("the Bootstrap bundle", new Regex(@"bootstrap\.bundle", RegexOptions.IgnoreCase)),
        ("a view component", new Regex(@"\bComponent\.InvokeAsync\b|<vc:", RegexOptions.IgnoreCase)),
    ];

    private static List<string> LayoutReadBreaks(string layout)
    {
        var clean = StripRazorAndHtmlComments(layout);
        return LayoutReadPatterns.SelectMany(p => p.Pattern.Matches(clean).Select(m => $"{p.Label}: {m.Value}")).ToList();
    }

    private static readonly Regex LocalStylesheetHref = new(
        @"<link\b[^>]*\brel=""stylesheet""[^>]*\bhref=""~/css/(?<name>[\w.\-]+)\.css""[^>]*>");

    // What is wrong with the desktop error layout's stylesheets: the foundation linked in cascade order and nothing
    // else (no legacy sheet, no phone sheet), then the Styles section after the last link.
    private static List<string> DesktopCascadeBreaks(string layout)
    {
        var breaks = CascadeBreaks(layout, FoundationInOrder);
        if (StripRazorAndHtmlComments(layout).Contains("mobile.css", StringComparison.Ordinal))
            breaks.Add("links a phone sheet");
        return breaks;
    }

    // What is wrong with the phone error layout's stylesheets: the foundation and then the phone shell, in cascade
    // order and nothing else (not the legacy phone sheet, not the legacy desktop sheet, not the icon shims), then the
    // Styles section after the last link.
    private static List<string> PhoneCascadeBreaks(string layout)
    {
        var breaks = CascadeBreaks(layout, PhoneFoundationInOrder);
        if (Regex.IsMatch(StripRazorAndHtmlComments(layout), @"~/css/mobile\.css"))
            breaks.Add("links the legacy phone sheet");
        return breaks;
    }

    private static List<string> CascadeBreaks(string layout, string[] expected)
    {
        var clean = StripRazorAndHtmlComments(layout);
        var links = LocalStylesheetHref.Matches(clean).Select(m => (Name: m.Groups["name"].Value, m.Index)).ToList();
        var breaks = new List<string>();

        var names = links.Select(l => l.Name).ToList();
        if (!names.SequenceEqual(expected))
            breaks.Add($"links [{string.Join(", ", names)}] instead of [{string.Join(", ", expected)}]");
        if (clean.Contains("legacy-pages.css", StringComparison.Ordinal))
            breaks.Add("links the legacy sheet");
        // A stylesheet linked any other way (a vendor shim, a sheet outside ~/css) is not part of the foundation.
        if (Regex.Matches(clean, @"<link\b[^>]*\brel=""stylesheet""[^>]*>").Count != links.Count)
            breaks.Add("links a stylesheet from outside the foundation");

        var styles = clean.IndexOf("RenderSectionAsync(\"Styles\"", StringComparison.Ordinal);
        if (styles < 0)
            breaks.Add("renders no Styles section");
        else if (links.Count > 0 && styles < links[^1].Index)
            breaks.Add("renders the Styles section before the last stylesheet link");

        return breaks;
    }

    [Fact]
    public void ErrorSheets_AreLayeredTokenOnlyAndStill()
    {
        foreach (var path in ErrorSheets)
            SheetBreaks(ReadRepoFile(path)).Should().BeEmpty(
                $"{path} opens the pages layer, names every colour by token and neither moves nor clips");
    }

    [Fact]
    public void SheetScanner_FlagsEverySeededBreakAndAllowsACleanSheet()
    {
        const string clean = "/* a #fff note, overflow: hidden, transition: all */\n@layer pages {\n" +
                             "  .a { color: var(--qb-fg); background: url(\"x.webp#red\"); transition: color 0.2s ease; }\n" +
                             "  @media (prefers-reduced-motion: reduce) { .a { transition: none; } }\n}";
        SheetBreaks(clean).Should().BeEmpty();

        string[] seeded =
        [
            ".a { color: var(--qb-fg); }",
            "@layer pages { .a { color: #f4e4bc; } }",
            "@layer pages { .a { color: rgba(0, 0, 0, 0.5); } }",
            "@layer pages { .a { color: hsl(30 50% 50%); } }",
            "@layer pages { .a { color: white; } }",
            "@layer pages { .a { color: var(--qb-fg) !important; } }",
            "@layer pages { @keyframes spin { to { transform: rotate(1turn); } } }",
            "@layer pages { .a { animation: spin 1s linear infinite; } }",
            "@layer pages { .a { transition: all 0.3s ease; } }",
            "@layer pages { .a { aspect-ratio: 1; } }",
            "@layer pages { .a { object-fit: cover; } }",
            "@layer pages { .error-seal { overflow: hidden; } }",
        ];
        foreach (var sample in seeded)
            SheetBreaks(sample).Should().NotBeEmpty($"the scanner must flag: {sample}");
    }

    [Fact]
    public void ErrorScripts_BuildNoMarkupFromStrings()
    {
        foreach (var path in ErrorScripts)
            ScriptBreaks(ReadRepoFile(path)).Should().BeEmpty(
                $"{path} toggles properties only: no markup from strings and no code or look wired through an attribute");
    }

    [Fact]
    public void ScriptScanner_FlagsEverySeededBreakAndAllowsPropertyToggles()
    {
        string[] seeded =
        [
            "link.innerHTML = label;",
            "link.outerHTML = html;",
            "row.insertAdjacentHTML('beforeend', html);",
            "document.write(html);",
            "range.createContextualFragment(html);",
            "link.setAttribute('onclick', 'history.back()');",
            "link.setAttribute(\"style\", \"display:none\");",
            "link.onclick = function () {};",
            "link.style.cssText = 'display:none';",
            "eval(code);",
            "new Function('return 1')();",
        ];
        foreach (var sample in seeded)
            ScriptBreaks(sample).Should().NotBeEmpty($"the scanner must flag: {sample}");

        ScriptBreaks("// never set link.innerHTML here\nlink.hidden = false;\nlink.addEventListener('click', go);\n" +
                     "if (link.onclick === null) { link.textContent = 'Go back'; }")
            .Should().BeEmpty();
    }

    [Fact]
    public void ErrorViewsAndLayouts_CarryNoInlineCode()
    {
        foreach (var path in ErrorViews.Concat(ErrorLayouts))
            InlineCodeBreaks(ReadRepoFile(path)).Should().BeEmpty(
                $"{path} styles with classes and scripts with files under the content security policy");
    }

    [Fact]
    public void InlineCodeScanner_FlagsEverySeededBreakAndAllowsFilesAndComments()
    {
        string[] seeded =
        [
            "<div style=\"color: red\"></div>",
            "<style>.a { color: red; }</style>",
            "<script>history.back();</script>",
            "<a href=\"/\" onclick=\"history.back()\">Go back</a>",
            "<div class=\"error-seal overflow-hidden\"></div>",
        ];
        foreach (var sample in seeded)
            InlineCodeBreaks(sample).Should().NotBeEmpty($"the scanner must flag: {sample}");

        InlineCodeBreaks("@* no style=\"\" or <script> here *@\n<script src=\"~/js/error-actions.js\" asp-append-version=\"true\"></script>\n" +
                         "<a class=\"btn btn-secondary\" data-history-back hidden>Go back</a>")
            .Should().BeEmpty();
    }

    [Fact]
    public void ErrorLayouts_ReadNothingAndRenderNoToast()
    {
        foreach (var path in ErrorLayouts)
            LayoutReadBreaks(ReadRepoFile(path)).Should().BeEmpty(
                $"{path} must render even when every service it could read has failed");
    }

    [Fact]
    public void LayoutReadScanner_FlagsEverySeededReadAndAllowsTheFooterPartial()
    {
        string[] seeded =
        [
            "@inject IGroupService Groups",
            "@{ var users = Context.RequestServices.GetService(typeof(IUserService)); }",
            "<partial name=\"_Toasts\" />",
            "<script src=\"~/lib/bootstrap-5.3.8/js/bootstrap.bundle.min.js\"></script>",
            "@await Component.InvokeAsync(\"BoardMenu\")",
        ];
        foreach (var sample in seeded)
            LayoutReadBreaks(sample).Should().NotBeEmpty($"the scanner must flag: {sample}");

        LayoutReadBreaks("@* no _Toasts here *@\n<partial name=\"_Footer\" />\n<script src=\"~/js/site.js\" asp-append-version=\"true\"></script>")
            .Should().BeEmpty();
    }

    [Fact]
    public void DesktopErrorLayout_LinksFoundationInCascadeOrder()
    {
        DesktopCascadeBreaks(ReadRepoFile(DesktopErrorLayout)).Should().BeEmpty(
            "the desktop error layout links the foundation in order, no legacy and no phone sheet, then the page's Styles");
    }

    [Fact]
    public void CascadeScanner_FlagsOrderLegacyPhoneAndLateStylesAndAllowsTheFoundation()
    {
        static string Link(string name) => $"<link rel=\"stylesheet\" href=\"~/css/{name}.css\" asp-append-version=\"true\" />\n";
        const string styles = "@await RenderSectionAsync(\"Styles\", required: false)\n";
        var foundation = string.Concat(FoundationInOrder.Select(Link));

        DesktopCascadeBreaks(foundation + styles).Should().BeEmpty();
        DesktopCascadeBreaks(Link("app") + Link("base") + Link("tokens") + Link("components") + Link("shell") + styles)
            .Should().NotBeEmpty("tokens must come before base");
        DesktopCascadeBreaks(foundation + Link("legacy-pages") + styles).Should().NotBeEmpty("no legacy sheet");
        DesktopCascadeBreaks(foundation + Link("shell.mobile") + styles).Should().NotBeEmpty("no phone sheet");
        DesktopCascadeBreaks(styles + foundation).Should().NotBeEmpty("Styles renders after the last link");
        DesktopCascadeBreaks(foundation).Should().NotBeEmpty("the Styles section must be rendered");
    }

    [Fact]
    public void PhoneErrorLayout_LinksFoundationInCascadeOrder()
    {
        PhoneCascadeBreaks(ReadRepoFile(PhoneErrorLayout)).Should().BeEmpty(
            "the phone error layout links the foundation, then the phone shell, nothing legacy, then the page's Styles");
    }

    [Fact]
    public void PhoneCascadeScanner_FlagsOrderLegacyShimsAndLateStylesAndAllowsThePhoneFoundation()
    {
        static string Link(string name) => $"<link rel=\"stylesheet\" href=\"~/css/{name}.css\" asp-append-version=\"true\" />\n";
        const string styles = "@await RenderSectionAsync(\"Styles\", required: false)\n";
        var foundation = string.Concat(FoundationInOrder.Select(Link));
        var phone = foundation + Link("shell.mobile");

        PhoneCascadeBreaks(phone + styles).Should().BeEmpty();
        PhoneCascadeBreaks(foundation + styles).Should().NotBeEmpty("the phone shell must be linked");
        PhoneCascadeBreaks(Link("shell.mobile") + foundation + styles).Should().NotBeEmpty("the phone shell follows the shell");
        PhoneCascadeBreaks(phone + Link("mobile") + styles).Should().NotBeEmpty("no legacy phone sheet");
        PhoneCascadeBreaks(phone + Link("legacy-pages") + styles).Should().NotBeEmpty("no legacy desktop sheet");
        PhoneCascadeBreaks(phone + "<link href=\"~/lib/fontawesome-6.7.2/css/v4-shims.min.css\" rel=\"stylesheet\">\n" + styles)
            .Should().NotBeEmpty("no icon shims");
        PhoneCascadeBreaks(styles + phone).Should().NotBeEmpty("Styles renders after the last link");
        PhoneCascadeBreaks("@* ~/css/mobile.css is never linked *@\n" + phone + styles).Should().BeEmpty("comments do not count");
    }

    [Fact]
    public void PhoneErrorLayout_IsTheStaticBrandOnlyShell()
    {
        var layout = StripRazorAndHtmlComments(ReadRepoFile(PhoneErrorLayout));

        layout.Should().MatchRegex("<body class=\"[^\"]*\\bmobile-layout\\b", "the phone shell rules key on the body class");
        layout.Should().NotContain("shell-fixed-nav", "the phone bar scrolls with the page");
        var skip = layout.IndexOf("skip-link", StringComparison.Ordinal);
        var header = layout.IndexOf("<header", StringComparison.Ordinal);
        skip.Should().BeGreaterThan(-1);
        header.Should().BeGreaterThan(skip, "the skip link comes first");
        layout.Should().MatchRegex("<nav\\b[^>]*aria-label=\"Main\"");
        Regex.Matches(layout, "<a\\b[^>]*class=\"navbar-brand\"[^>]*href=\"/\"").Count.Should().Be(1);
        layout.Should().NotContain("navbar-toggler").And.NotContain("offcanvas").And.NotContain("Logout");
        layout.Should().Contain("<main id=\"main-content\" tabindex=\"-1\"");
        layout.Should().Contain("<partial name=\"_Footer.Mobile\" />");
        layout.IndexOf("/js/site.js", StringComparison.Ordinal).Should().BeLessThan(
            layout.IndexOf("RenderSectionAsync(\"Scripts\"", StringComparison.Ordinal));
    }

    [Fact]
    public void DesktopViewNeverLinksThePhoneSheet()
    {
        var view = StripRazorAndHtmlComments(ReadRepoFile(DesktopErrorView));

        view.Should().NotContain("error.mobile.css", "a desktop browser is never sent the phone deltas");
        view.Should().NotContain("shell.mobile.css");
    }

    [Fact]
    public void PhoneView_LinksBothSheetsInStylesInOrderAndItsScriptInScripts()
    {
        var view = StripRazorAndHtmlComments(ReadRepoFile(PhoneErrorView));

        var styles = Regex.Match(view, @"@section\s+Styles\s*\{(?<inner>[^}]*)\}");
        styles.Success.Should().BeTrue("the twin links its sheets from the Styles section");
        var links = LocalStylesheetHref.Matches(styles.Groups["inner"].Value).Select(m => m.Groups["name"].Value).ToList();
        links.Should().Equal(["error", "error.mobile"], "the phone deltas follow the page sheet they adjust");
        Regex.Matches(styles.Groups["inner"].Value, @"asp-append-version=""true""").Count.Should().Be(2);
        Regex.Matches(view, @"\.css""").Count.Should().Be(2, "the twin links no other sheet anywhere");
        Regex.Match(view, @"@section\s+Scripts\s*\{[^}]*src=""~/js/error-actions\.js""[^}]*asp-append-version=""true""[^}]*\}")
            .Success.Should().BeTrue("the page script is loaded from the Scripts section");
        view.Should().MatchRegex(@"Layout\s*=\s*""_Layout\.Error""", "the layout is chosen by name so the phone expander finds its twin");
    }

    // A media query in any form: an at-rule in a sheet or a style block (Razor escapes the at sign by doubling it),
    // or a media attribute on a link or style element.
    private static readonly Regex MediaQuery = new(@"@@?media\b|<(?:link|style)\b[^>]*\smedia\s*=", RegexOptions.IgnoreCase);

    private static List<string> MediaQueryBreaks(string source, bool isView)
    {
        var clean = isView ? StripRazorAndHtmlComments(source) : StripCssComments(source);
        return MediaQuery.Matches(clean).Select(m => m.Value).ToList();
    }

    [Fact]
    public void PhoneTwinAndSheet_CarryNoMediaQuery()
    {
        // The phone layout is chosen by the device, not the window width, so a width query in the phone files would
        // either never fire or quietly fork the phone look in two.
        MediaQueryBreaks(ReadRepoFile(PhoneErrorView), isView: true).Should().BeEmpty($"{PhoneErrorView} carries no media query");
        MediaQueryBreaks(ReadRepoFile(PhoneErrorLayout), isView: true).Should().BeEmpty($"{PhoneErrorLayout} carries no media query");
        MediaQueryBreaks(ReadRepoFile(PhoneErrorSheet), isView: false).Should().BeEmpty($"{PhoneErrorSheet} carries no media query");
    }

    [Fact]
    public void MediaQueryScanner_FlagsASeededRuleAndStyleBlockAndStaysQuietOnACleanFile()
    {
        MediaQueryBreaks("@layer pages {\n  @media (max-width: 400px) { .a { inline-size: 100%; } }\n}", isView: false)
            .Should().NotBeEmpty("a width rule in a sheet");
        MediaQueryBreaks("<style>\n  @@media (max-width: 400px) { .a { inline-size: 100%; } }\n</style>", isView: true)
            .Should().NotBeEmpty("a width rule in a view's style block");
        MediaQueryBreaks("<link rel=\"stylesheet\" href=\"~/css/a.css\" media=\"(max-width: 400px)\" />", isView: true)
            .Should().NotBeEmpty("a media attribute on a link");

        MediaQueryBreaks("/* no @media here */\n@layer pages {\n  .mobile-layout .a { inline-size: 100%; }\n}", isView: false)
            .Should().BeEmpty();
        MediaQueryBreaks("@* no @media here *@\n<link rel=\"stylesheet\" href=\"~/css/error.mobile.css\" asp-append-version=\"true\" />", isView: true)
            .Should().BeEmpty();
    }

    [Fact]
    public void ErrorView_LinksItsSheetInStylesAndItsScriptInScripts()
    {
        var view = StripRazorAndHtmlComments(ReadRepoFile(DesktopErrorView));

        Regex.Match(view, @"@section\s+Styles\s*\{[^}]*href=""~/css/error\.css""[^}]*asp-append-version=""true""[^}]*\}")
            .Success.Should().BeTrue("the page sheet is linked from the Styles section");
        Regex.Match(view, @"@section\s+Scripts\s*\{[^}]*src=""~/js/error-actions\.js""[^}]*asp-append-version=""true""[^}]*\}")
            .Success.Should().BeTrue("the page script is loaded from the Scripts section");
    }

    // ---- The hidden-record reproduction facts ---------------------------------------------------------------------

    // The facts that prove a hidden record looks exactly like a nonexistent id were written before the fix and must
    // all run now, the board-page fact included: a skipped one would let the leak come back unnoticed. The route
    // registry those facts walk is pinned at eighteen entries by CrossBoardLinkRegistryTests.RegisteredRoutes_HasExactly18Entries
    // in the unit suite, so it is not counted again here.
    private const string ReproductionFactFile = "QuestBoard.IntegrationTests/Security/CrossBoardHiddenRecordTests.cs";

    // Every way an xunit fact can be kept from running: a skip argument (plain or conditional), a skip from inside
    // the body, a skippable attribute from the add-on package, or an explicit-only fact the default run leaves out.
    private static readonly Regex[] SkipPatterns =
    [
        new(@"\bSkip(?:Unless|When|Type)?\s*=(?!=)"),
        new(@"\bAssert\.Skip(?:Unless|When)?\s*\("),
        new(@"\bSkippable(?:Fact|Theory)\b"),
        new(@"\bExplicit\s*=\s*true\b"),
    ];

    private static List<string> SkippedFacts(string source)
    {
        var clean = Regex.Replace(Regex.Replace(source, @"/\*[\s\S]*?\*/", " "), @"(?m)^\s*//.*$", " ");
        return SkipPatterns.SelectMany(p => p.Matches(clean).Select(m => m.Value)).ToList();
    }

    [Fact]
    public void NoReproductionFactIsLeftSkipped()
    {
        var source = ReadRepoFile(ReproductionFactFile);

        Regex.Matches(source, @"\[Fact\b").Count.Should().BeGreaterThan(0,
            $"{ReproductionFactFile} still holds the hidden-record facts this guard keeps running");
        SkippedFacts(source).Should().BeEmpty(
            $"{ReproductionFactFile} holds no skipped fact: each one guards a hidden record against looking different from a nonexistent id");
    }

    [Fact]
    public void SkipScanner_FlagsEverySeededSkipAndAllowsPlainFactsAndComments()
    {
        string[] seeded =
        [
            "[Fact(Skip = \"waiting for the fix\")]\npublic async Task A() { }",
            "[Theory(Skip=\"waiting\")]\n[InlineData(1)]\npublic void B(int x) { }",
            "[Fact(Skip = \"off\", SkipUnless = nameof(Ready))]\npublic void C() { }",
            "[Fact]\npublic void D() { Assert.Skip(\"not yet\"); }",
            "[Fact]\npublic void E() { Assert.SkipWhen(true, \"not yet\"); }",
            "[SkippableFact]\npublic void F() { }",
            "[Fact(Explicit = true)]\npublic void G() { }",
        ];
        foreach (var sample in seeded)
            SkippedFacts(sample).Should().NotBeEmpty($"the scanner must flag: {sample}");

        const string clean = "// a skipped fact would carry Skip = \"reason\"\n/* or call Assert.Skip(\"x\") */\n" +
                             "[Fact]\npublic async Task A() { var skip = 1; (skip == 1).Should().BeTrue(); }";
        SkippedFacts(clean).Should().BeEmpty();
    }

    private static int BlockEnd(string text, int openBrace)
    {
        var depth = 0;
        for (var i = openBrace; i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}' && --depth == 0) return i;
        }

        throw new InvalidOperationException("Unbalanced braces in Program.cs");
    }
}
