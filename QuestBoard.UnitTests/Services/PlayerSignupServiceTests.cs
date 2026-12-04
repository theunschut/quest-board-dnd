using AutoMapper;
using NSubstitute;
using QuestBoard.Domain.Enums;
using QuestBoard.Domain.Interfaces;
using QuestBoard.Domain.Models;
using QuestBoard.Domain.Models.QuestBoard;
using QuestBoard.Domain.Services;

namespace QuestBoard.UnitTests.Services;

public class PlayerSignupServiceTests
{
    private readonly IPlayerSignupRepository _repository = Substitute.For<IPlayerSignupRepository>();
    private readonly PlayerSignupService _sut;

    public PlayerSignupServiceTests()
    {
        _sut = new PlayerSignupService(_repository, Substitute.For<IMapper>());
        _repository.GetByIdWithDateVotesAsync(1, Arg.Any<CancellationToken>()).Returns(MakePlayerSignup());
    }

    private static PlayerSignup MakePlayerSignup() =>
        new()
        {
            Id = 1,
            Role = SignupRole.Player,
            Player = new User { Id = 11, Name = "Player", Email = "player@example.com" },
            Quest = new Quest { Id = 1, Title = "T", Description = "D" }
        };

    [Fact]
    public async Task UpdatePlayerDateVotesAsync_VoteOutsideYesMaybeNo_ThrowsAndSavesNothing()
    {
        // Arrange
        var votes = new List<PlayerDateVote>
        {
            new() { ProposedDateId = 5, Vote = VoteType.Yes },
            new() { ProposedDateId = 6, Vote = (VoteType)3 }
        };

        // Act
        var act = () => _sut.UpdatePlayerDateVotesAsync(1, votes, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<PlayerSignup>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdatePlayerDateVotesAsync_QuestVotes_AreSaved()
    {
        // Arrange
        var votes = new List<PlayerDateVote>
        {
            new() { ProposedDateId = 5, Vote = VoteType.Yes },
            new() { ProposedDateId = 6, Vote = VoteType.Maybe },
            new() { ProposedDateId = 7, Vote = VoteType.No },
            new() { ProposedDateId = 8, Vote = null }
        };

        // Act
        await _sut.UpdatePlayerDateVotesAsync(1, votes, TestContext.Current.CancellationToken);

        // Assert
        await _repository.Received(1).UpdateAsync(
            Arg.Is<PlayerSignup>(ps => ps.DateVotes.Count == 4),
            Arg.Any<CancellationToken>());
    }
}
