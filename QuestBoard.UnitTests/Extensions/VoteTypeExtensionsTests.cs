using QuestBoard.Domain.Enums;
using QuestBoard.Domain.Extensions;

namespace QuestBoard.UnitTests.Extensions;

public class VoteTypeExtensionsTests
{
    // Every declared VoteType member and whether a quest date vote may hold it. A quest vote is
    // ranked by its stored number in the waitlist order, so a member that only events accept
    // must be classified false here before it ships.
    private static readonly Dictionary<VoteType, bool> QuestVoteExpectation = new()
    {
        [VoteType.No] = true,
        [VoteType.Maybe] = true,
        [VoteType.Yes] = true
    };

    public static TheoryData<VoteType, bool> ExpectationRows()
    {
        var rows = new TheoryData<VoteType, bool>();
        foreach (var (vote, expected) in QuestVoteExpectation)
        {
            rows.Add(vote, expected);
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(ExpectationRows))]
    public void IsQuestVote_MatchesTheExpectationForEveryMember(VoteType vote, bool expected)
    {
        vote.IsQuestVote().Should().Be(expected);
    }

    [Fact]
    public void Expectation_CoversEveryDeclaredMember()
    {
        QuestVoteExpectation.Keys.Should().BeEquivalentTo(
            Enum.GetValues<VoteType>(),
            "a new VoteType member must be classified as a quest vote or not before it ships");
    }

    [Theory]
    [InlineData(3)]
    [InlineData(99)]
    [InlineData(-1)]
    public void IsQuestVote_IsFalseOutsideYesMaybeAndNo(int raw)
    {
        ((VoteType)raw).IsQuestVote().Should().BeFalse();
    }
}
