using PentisGame.Core;

namespace PentisGame.Tests;

public class StartingBoardSeederTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 5)]
    [InlineData(50, 10)]
    [InlineData(75, 15)]
    public void TargetFillRows_OnReferenceBoard(int percent, int expected)
    {
        Assert.Equal(expected, StartingBoardSeeder.TargetFillRows(percent));
    }

    [Fact]
    public void TargetFillRows_ScalesWithBoardHeight_NotWidth()
    {
        var shortBoard = StartingBoardSeeder.TargetFillRows(50, 20);
        var tallBoard = StartingBoardSeeder.TargetFillRows(50, 32);
        Assert.Equal(10, shortBoard);
        Assert.Equal(16, tallBoard);
        Assert.True(tallBoard > shortBoard);
    }

    [Fact]
    public void Seed_ZeroPercent_LeavesBoardEmpty()
    {
        var board = new Board();
        StartingBoardSeeder.Seed(board, 0, new Random(1));
        Assert.Equal(0, StartingBoardSeeder.MeasureFillHeight(board));
    }

    [Fact]
    public void Seed_FiftyPercent_FillsAboutHalfHeight()
    {
        var board = new Board();
        StartingBoardSeeder.Seed(board, 50, new Random(99));

        var fillHeight = StartingBoardSeeder.MeasureFillHeight(board);
        var target = StartingBoardSeeder.TargetFillRows(50, board.VisibleHeight);
        var tolerance = StartingBoardSeeder.FillHeightTolerance(board.VisibleHeight);

        Assert.True(fillHeight >= target - tolerance, $"înălțime {fillHeight} < {target - tolerance}");
        Assert.True(fillHeight <= target + tolerance, $"înălțime {fillHeight} > {target + tolerance}");

        var percent = 100.0 * fillHeight / board.VisibleHeight;
        Assert.InRange(percent, 45, 55);
    }

    [Fact]
    public void Seed_BuildsFromBottomNotFloatingHigh()
    {
        var board = new Board();
        StartingBoardSeeder.Seed(board, 25, new Random(7));
        var occupied = CollectOccupied(board);
        Assert.NotEmpty(occupied);

        var bottom = board.TotalRows - 1;
        Assert.True(occupied.Max(c => c.Y) >= bottom - 1);
        Assert.Contains(occupied, c => c.Y == bottom || c.Y == bottom - 1);
    }

    [Fact]
    public void Seed_SamePercent_TallerBoard_GetsTallerStack()
    {
        var small = new Board(10, 20);
        var large = new Board(16, 32);
        StartingBoardSeeder.Seed(small, 50, new Random(3));
        StartingBoardSeeder.Seed(large, 50, new Random(3));

        var smallHeight = StartingBoardSeeder.MeasureFillHeight(small);
        var largeHeight = StartingBoardSeeder.MeasureFillHeight(large);
        Assert.True(largeHeight > smallHeight);
        Assert.InRange(100.0 * smallHeight / small.VisibleHeight, 40, 60);
        Assert.InRange(100.0 * largeHeight / large.VisibleHeight, 40, 60);
    }

    [Fact]
    public void ClampFillPercent_SnapsToAllowedOptions()
    {
        Assert.Equal(0, StartingBoardSeeder.ClampFillPercent(-10));
        Assert.Equal(25, StartingBoardSeeder.ClampFillPercent(20));
        Assert.Equal(75, StartingBoardSeeder.ClampFillPercent(90));
    }

    private static HashSet<(int X, int Y)> CollectOccupied(Board board)
    {
        var cells = new HashSet<(int X, int Y)>();
        for (var y = 0; y < board.TotalRows; y++)
        {
            for (var x = 0; x < board.Width; x++)
            {
                if (board.GetCell(x, y) != PentominoCatalog.EmptyCell)
                {
                    cells.Add((x, y));
                }
            }
        }

        return cells;
    }
}
