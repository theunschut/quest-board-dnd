using QuestBoard.Domain.Enums;

namespace QuestBoard.Domain.Extensions;

public static class VoteTypeExtensions
{
    /// <summary>
    /// These are the only answers a quest date vote may hold. Any other value, such as an answer
    /// that only events accept, would outrank Yes in the waitlist order, which ranks votes by
    /// their stored number, so quest paths refuse it before writing.
    /// </summary>
    public static bool IsQuestVote(this VoteType vote) =>
        vote is VoteType.No or VoteType.Maybe or VoteType.Yes;
}
