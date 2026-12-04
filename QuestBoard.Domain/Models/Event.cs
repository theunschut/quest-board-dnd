using System.ComponentModel.DataAnnotations;

namespace QuestBoard.Domain.Models;

public class Event : IModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    // Unbounded Markdown, rendered through the shared markdown service.
    public string? Description { get; set; }

    public DateOnly Date { get; set; }

    // A null start time means the event runs all day.
    public TimeOnly? StartTime { get; set; }

    // Off by default. When on, members may also answer as a spectator, who is listed apart
    // from the players and is never counted as attending.
    public bool AllowSpectators { get; set; }

    public int? SeriesId { get; set; }

    // Identifies which slot of a repeating schedule produced this occurrence; stays null
    // for a one-off event.
    public int? SeriesSlotIndex { get; set; }

    public DateTime? CancelledAt { get; set; }

    // Get-only so it can never be mapped or bound from a form; the only way to change
    // cancellation state is by writing CancelledAt itself.
    public bool IsCancelled => CancelledAt != null;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Read from the store and ignored on write: the store raises the revision itself when a
    // save changes what the calendar feed shows for this event.
    public int FeedRevision { get; set; } = 1;

    public DateTime FeedRevisedAt { get; set; }

    public int GroupId { get; set; }
}
