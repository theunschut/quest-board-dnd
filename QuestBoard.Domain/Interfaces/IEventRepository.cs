using QuestBoard.Domain.Models;

namespace QuestBoard.Domain.Interfaces;

public interface IEventRepository : IBaseRepository<Event>
{
    /// <summary>
    /// Returns every event in the active group, ordered by date then start time. Group scoping
    /// is enforced by the entity's query filter, not by a parameter on this method. This
    /// deliberately fetches all events rather than a date range, matching how the quest calendar
    /// read already works, with month filtering done in the view model.
    /// </summary>
    Task<IList<Event>> GetEventsForCalendarAsync(CancellationToken token = default);

    /// <summary>
    /// Returns the event, or null if it does not exist or belongs to another board.
    /// </summary>
    Task<Event?> GetEventWithDetailsAsync(int id, CancellationToken token = default);

    /// <summary>
    /// Returns the group that owns the given repeating-schedule row, or null if that row does
    /// not exist or is not visible to the active board. Callers use the returned value to reject
    /// a write that would attach an event to another board's schedule, and a null result must be
    /// treated as a rejection rather than as "no constraint".
    /// </summary>
    Task<int?> GetSeriesGroupIdAsync(int seriesId, CancellationToken token = default);

    /// <summary>
    /// Inserts the event together with one automatic signup per member id in a single save, so
    /// a campaign board can never hold an event that some members have no row for. The
    /// automatic rows deliberately leave the answered marker unset.
    /// </summary>
    Task AddWithCampaignFanOutAsync(Event newEvent, IEnumerable<int> memberIds, CancellationToken token = default);

    /// <summary>
    /// Sets or clears the cancelled marker on a single event by id. A null argument un-cancels.
    /// Returns false when the event does not exist or belongs to another board. This is a
    /// narrow scalar write rather than a mapped update, because the event's loaded signup
    /// collection would otherwise be dropped by a generic update.
    /// </summary>
    Task<bool> SetCancelledAsync(int eventId, DateTime? cancelledAt, CancellationToken token = default);

    /// <summary>
    /// Overwrites the title, description, start time and whether spectators are allowed on
    /// every event whose id is in the given collection, in a single save, and returns how many
    /// rows were actually updated.
    /// Deciding which occurrences are eligible for the sweep happens elsewhere; this method
    /// only performs the write. Returns 0 immediately without touching the database when the
    /// collection is empty.
    /// </summary>
    Task<int> ApplyTemplateToOccurrencesAsync(IReadOnlyCollection<int> eventIds, string title, string? description, TimeOnly? startTime, bool allowSpectators, CancellationToken token = default);

    /// <summary>
    /// Counts events belonging to the given series, dated on the given date, that are not
    /// cancelled and are not the excluded event itself. Used to notice a DM when a moved
    /// occurrence lands on a date another live session of the same series already holds; a
    /// cancelled sibling never counts.
    /// </summary>
    Task<int> CountLiveSiblingsOnDateAsync(int seriesId, DateOnly date, int excludeEventId, CancellationToken token = default);

    /// <summary>
    /// Returns every event belonging to the given series, past and future, cancelled included,
    /// ordered by date then start time, with no date predicate.
    /// </summary>
    Task<IList<Event>> GetOccurrencesForSeriesAsync(int seriesId, CancellationToken token = default);

    /// <summary>
    /// Returns the next <paramref name="take"/> live events dated on or after
    /// <paramref name="today"/>, each paired with every signup row and the signing member's
    /// name, in a single round trip. Group scoping is enforced by the entity's query filter,
    /// not by a parameter on this method. A cancelled occurrence is excluded even though its
    /// signup rows still exist, and the lower bound is date-only, so an event keeps its place
    /// for the whole of today regardless of its start time and an all-day event with a null
    /// start time is never dropped.
    /// </summary>
    Task<IList<EventWithSignups>> GetUpcomingWithSignupsAsync(DateOnly today, int take, CancellationToken token = default);

    /// <summary>
    /// Returns the next <paramref name="take"/> live events dated on or after
    /// <paramref name="today"/> across the boards named in <paramref name="memberGroupIds"/>,
    /// each paired with every signup row and the signing member's name, in a single round
    /// trip, ordered by date then start time then id across all of those boards together.
    /// Unlike every other member of this interface, scoping here is not enforced by the
    /// entity's query filter -- it comes entirely from <paramref name="memberGroupIds"/>,
    /// which the caller must derive from a membership read taken this same request. An empty
    /// collection is a legitimate input and must yield zero rows, never every board's rows.
    /// A cancelled occurrence is excluded even though its signup rows still exist, and the
    /// lower bound is date-only, so an event keeps its place for the whole of today
    /// regardless of its start time and an all-day event with a null start time is never
    /// dropped.
    /// </summary>
    Task<IList<EventWithSignups>> GetUpcomingAcrossGroupsWithSignupsAsync(IReadOnlyCollection<int> memberGroupIds, DateOnly today, int take, CancellationToken token = default);

    /// <summary>
    /// Returns the events on the given linked boards dated within [<paramref name="fromInclusive"/>,
    /// <paramref name="toExclusive"/>), as flat rows with no signups. Cancelled events are kept and
    /// flagged. The ids must come from a server-side linked set lookup taken in the same request,
    /// never from request input. An empty collection returns an empty list rather than widening.
    /// </summary>
    Task<IList<LinkedEventEntry>> GetLinkedEventsForCalendarAsync(IReadOnlyCollection<int> linkedGroupIds, DateOnly fromInclusive, DateOnly toExclusive, CancellationToken token = default);

    /// <summary>
    /// Counts the events of the given board dated on or after <paramref name="today"/>, and how
    /// many of those are cancelled. <paramref name="today"/> is the board-local date the caller
    /// takes from the board clock. The board need not be the active one: the count is pinned to
    /// <paramref name="groupId"/> explicitly rather than by the entity's query filter.
    /// </summary>
    Task<UpcomingEventCount> CountUpcomingForBoardAsync(int groupId, DateOnly today, CancellationToken token = default);

    /// <summary>
    /// Counts the repeating schedules of the given board that are still running: no end date, or
    /// an end date on or after <paramref name="today"/>. <paramref name="today"/> is the
    /// board-local date the caller takes from the board clock. The board need not be the active
    /// one: the count is pinned to <paramref name="groupId"/> explicitly rather than by the
    /// entity's query filter.
    /// </summary>
    Task<int> CountActiveSeriesForBoardAsync(int groupId, DateOnly today, CancellationToken token = default);
}

/// <summary>
/// How many events a board has dated today or later, and how many of them are cancelled
/// (the cancelled ones are included in <see cref="Total"/>).
/// </summary>
public sealed record UpcomingEventCount(int Total, int Cancelled);
