namespace QuestBoard.Domain.Enums;

public enum VoteType
{
    No,
    Maybe,
    Yes,

    /// <summary>
    /// An event answer only: the member will attend to watch rather than play. Only an event whose
    /// organiser allowed spectators accepts it, and a quest date vote never holds it. Appended so the
    /// stored values for No, Maybe and Yes keep their meaning.
    /// </summary>
    Spectator = 3
}
