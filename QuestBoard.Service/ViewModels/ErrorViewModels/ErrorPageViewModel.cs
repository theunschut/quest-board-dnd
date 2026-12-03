using Microsoft.AspNetCore.Http;
using QuestBoard.Service.Helpers;

namespace QuestBoard.Service.ViewModels.ErrorViewModels;

/// <summary>
/// Everything the error page renders. The copy is fixed per status and never built from the
/// request: no path, query, id or route value ever reaches this model, so two failing requests for
/// different records produce the same page.
/// </summary>
public class ErrorPageViewModel
{
    public int StatusCode { get; init; }

    /// <summary>A short lower-case token naming the variant: a status such as "404", or "generic".</summary>
    public string Variant { get; init; } = "generic";

    /// <summary>
    /// The Font Awesome icon drawn in the page's seal, one per variant. Its colour is not set here: the page sheet
    /// gives each variant's wrapper its own glyph colour.
    /// </summary>
    public string Glyph { get; init; } = "fa-circle-question";

    public string Heading { get; init; } = string.Empty;

    public string Docket { get; init; } = string.Empty;

    public string Sentence { get; init; } = string.Empty;

    /// <summary>True for a signed-in viewer: the page offers Log out instead of Log in.</summary>
    public bool IsAuthenticated { get; init; }

    /// <summary>
    /// True on the 403 for a signed-out viewer, where logging in is the fix: Log in takes the one primary role and
    /// Home steps back to a neutral one. Every other page keeps Home as its primary.
    /// </summary>
    public bool LogInIsThePrimary => StatusCode == 403 && !IsAuthenticated;

    /// <summary>
    /// A local path and query taken from a same-site Referer, or null. When null the Go back link is
    /// rendered hidden, and a script reveals it only when the browser has a history to go back through.
    /// </summary>
    public string? BackHref { get; init; }

    /// <summary>
    /// True only on a 404 for a signed-in viewer who belongs to two or more boards. It is read from the
    /// viewer's own memberships and never from the record that was asked for.
    /// </summary>
    public bool ShowSwitchBoard { get; init; }

    /// <summary>
    /// The local path and query of the page an anonymous viewer was refused, for the Log in link, or null.
    /// Never set for a 404, a non-GET request or an address the site would not treat as local.
    /// </summary>
    public string? LoginReturnUrl { get; init; }

    /// <summary>
    /// The request's trace identifier, set on the 500 page only so a member can quote it and the service
    /// log can be searched for it. Nothing about the exception itself ever goes into the model.
    /// </summary>
    public string? Reference { get; init; }

    /// <summary>
    /// The page for a request, built the same way wherever an error page is answered: the viewer's own sign-in
    /// state, Go back only from a same-site Referer, and a return address for Log in only for a signed-out viewer.
    /// The caller supplies <paramref name="localReturnUrl"/> already checked to be local; it is dropped for a
    /// signed-in viewer, who is offered Log out instead.
    /// </summary>
    public static ErrorPageViewModel ForRequest(
        HttpContext context,
        int statusCode,
        string? localReturnUrl = null,
        bool showSwitchBoard = false,
        string? reference = null)
    {
        var isAuthenticated = context.User.Identity?.IsAuthenticated == true;
        return For(
            statusCode,
            isAuthenticated,
            backHref: BrowserNavigation.SameSiteLocalReferer(context.Request),
            showSwitchBoard: showSwitchBoard && isAuthenticated,
            loginReturnUrl: isAuthenticated ? null : localReturnUrl,
            reference: reference);
    }

    public static ErrorPageViewModel For(
        int statusCode,
        bool isAuthenticated,
        string? backHref = null,
        bool showSwitchBoard = false,
        string? loginReturnUrl = null,
        string? reference = null)
    {
        var (variant, glyph, heading, sentence) = statusCode switch
        {
            404 => ("404", "fa-compass", "Page not found",
                "It may have been removed, or it may belong to a board you're not viewing right now."),
            403 => ("403", "fa-lock", "You Don't Have Permission",
                isAuthenticated
                    ? "If you believe you should have access to this page, please contact an administrator."
                    : "Please log in to access this page."),
            400 => ("400", "fa-circle-exclamation", "That request could not be processed",
                "Something about that request was not valid. Go back and try again."),
            409 => ("409", "fa-layer-group", "Your board session has changed",
                "Pick your board again, then retry. Nothing was saved."),
            429 => ("429", "fa-hourglass-half", "Please wait a moment",
                "Too many requests. Please try again later."),
            500 => ("500", "fa-triangle-exclamation", "Something went wrong",
                "We hit a problem on our side. Please try again in a moment."),
            _ => ("generic", "fa-circle-question", "Something went wrong",
                "That request could not be completed. Go back or return home."),
        };

        return new ErrorPageViewModel
        {
            StatusCode = statusCode,
            Variant = variant,
            Glyph = glyph,
            Heading = heading,
            Docket = $"Error {statusCode}",
            Sentence = sentence,
            IsAuthenticated = isAuthenticated,
            BackHref = backHref,
            ShowSwitchBoard = showSwitchBoard,
            LoginReturnUrl = loginReturnUrl,
            Reference = statusCode == 500 ? reference : null,
        };
    }
}
