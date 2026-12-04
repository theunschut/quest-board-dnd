namespace QuestBoard.Domain.Enums;

// Six states, not three: an availability grid cell can be a stored Yes nobody has
// confirmed yet (still counted as available), any of the three confirmed answers, the
// absence of a signup row entirely, or a spectator -- an explicit answer to watch rather
// than play, shown apart from every attending state and never counted. Collapsing
// UnconfirmedYes into ConfirmedYes or Empty would erase a real distinction the page
// needs to show.
public enum AvailabilityCellState
{
    Empty,
    ConfirmedYes,
    ConfirmedMaybe,
    ConfirmedNo,
    UnconfirmedYes,
    Spectator
}
