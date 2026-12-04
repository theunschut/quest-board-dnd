using QuestBoard.Domain.Enums;

namespace QuestBoard.Service.ViewModels.EventViewModels;

// The whole availability grid: the shared member axis (columns), one row per event, and
// the three paging values the growth flag below is computed from.
public class EventOverviewViewModel
{
    public IList<OverviewMemberViewModel> Members { get; set; } = [];

    public IList<EventOverviewRowViewModel> Rows { get; set; } = [];

    public bool HasMore { get; set; }

    public int Take { get; set; }

    // The value the Show More control links to, precomputed server-side so the view never
    // does arithmetic on a client-supplied number.
    public int NextTake { get; set; }

    // Lets the view highlight the viewer's own column without disturbing the alphabetical
    // column order.
    public int CurrentUserId { get; set; }

    // Further events existing is not by itself enough to offer growth, because the window
    // can already sit on its ceiling -- in that case NextTake equals Take and a Show More
    // control would only link back to the page the reader is already on.
    public bool CanShowMore => HasMore && NextTake > Take;

    // The legend explains what can be on screen, so a board whose displayed rows neither allow
    // spectators nor hold a Spectator answer shows the page it always showed.
    public bool ShowsSpectatorLegend =>
        Rows.Any(r => r.AllowSpectators || r.Cells.Contains(AvailabilityCellState.Spectator));

    // The Spectating figure renders only on a row whose event allows spectators (a retained Spectator
    // answer on a switched-off event shows none), so only such a grid needs the wider attendance column
    // and every other board keeps the column it always had.
    public bool ShowsSpectatingFigure => Rows.Any(r => r.AllowSpectators);
}
