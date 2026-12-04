using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using QuestBoard.Repository.Migrations;

namespace QuestBoard.UnitTests.Migrator;

public class AddEventSpectatorsMigrationTests
{
    [Fact]
    public void AddEventSpectators_AddsNonNullableBitColumnsDefaultingToFalse()
    {
        // Arrange
        var migration = new AddEventSpectators();

        // Act
        var addColumns = migration.UpOperations.OfType<AddColumnOperation>().ToList();
        var allowSpectators = addColumns.Where(op => op.Name == "AllowSpectators").ToList();

        // Assert: existing rows must receive a concrete false, never NULL, so the migration
        // applies cleanly to a table that already holds events and series
        addColumns.Should().HaveCount(2, "the migration adds exactly the two AllowSpectators columns");
        allowSpectators.Should().HaveCount(2);
        allowSpectators.Select(op => op.Table).Should().BeEquivalentTo(["Events", "EventSeries"]);

        foreach (var column in allowSpectators)
        {
            column.ClrType.Should().Be(typeof(bool), $"{column.Table}.AllowSpectators is a bool");
            column.ColumnType.Should().Be("bit", $"{column.Table}.AllowSpectators is a SQL bit");
            column.IsNullable.Should().BeFalse($"{column.Table}.AllowSpectators must not be nullable");
            column.DefaultValue.Should().Be(false, $"{column.Table}.AllowSpectators backfills existing rows with false");
        }
    }
}
