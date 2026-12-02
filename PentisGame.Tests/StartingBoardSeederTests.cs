using PentisGame.Core;

namespace PentisGame.Tests;

public class StartingBoardSeederTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(10, 9)]
    public void PieceCountForLevel_OnReferenceBoard(int level, int expected)
    {
        Assert.Equal(expected, StartingBoardSeeder.PieceCountForLevel(level));
    }

    [Fact]
    public void PieceCountForLevel_ScalesUpOnLargerBoard()
    {
        var small = StartingBoardSeeder.PieceCountForLevel(5, 10, 20);
        var large = StartingBoardSeeder.PieceCountForLevel(5, 16, 32);
        Assert.Equal(4, small);
        Assert.True(large > small);
        Assert.Equal(10, large); // 4 * (512/200) ≈ 10.24
    }

    [Fact]
    public void Seed_Level1_LeavesBoardEmpty()
    {
        var board = new Board();
        StartingBoardSeeder.Seed(board, 1, new Random(1));
        Assert.Equal(0, CountOccupied(board));
    }

    [Fact]
    public void Seed_HigherLevel_PlacesAdjacentCluster()
    {
        var board = new Board();
        StartingBoardSeeder.Seed(board, 6, new Random(99));
        var occupied = CollectOccupied(board);
        Assert.True(occupied.Count >= 5 * StartingBoardSeeder.PieceCountForLevel(6, board.Width, board.VisibleHeight));

        var withNeighbor = occupied.Count(cell =>
            occupied.Contains((cell.X - 1, cell.Y)) ||
            occupied.Contains((cell.X + 1, cell.Y)) ||
            occupied.Contains((cell.X, cell.Y - 1)) ||
            occupied.Contains((cell.X, cell.Y + 1)));
        Assert.True(withNeighbor >= occupied.Count / 2);
    }

    [Fact]
    public void Seed_BuildsFromBottomNotFloatingHigh()
    {
        var board = new Board();
        StartingBoardSeeder.Seed(board, 8, new Random(7));
        var occupied = CollectOccupied(board);
        Assert.NotEmpty(occupied);

        var bottom = board.TotalRows - 1;
        var maxY = occupied.Max(c => c.Y);

        Assert.True(maxY >= bottom - 1);

        var mid = (board.TotalRows + GameConstants.HiddenRows) / 2;
        var inLowerHalf = occupied.Count(c => c.Y >= mid);
        Assert.True(inLowerHalf >= occupied.Count * 3 / 4);

        Assert.Contains(occupied, c => c.Y == bottom || c.Y == bottom - 1);
    }

    [Fact]
    public void Seed_LargeBoard_GetsMoreStartingCellsThanSmall()
    {
        var small = new Board(10, 20);
        var large = new Board(16, 32);
        StartingBoardSeeder.Seed(small, 5, new Random(3));
        StartingBoardSeeder.Seed(large, 5, new Random(3));
        Assert.True(CountOccupied(large) > CountOccupied(small));
    }

    private static int CountOccupied(Board board) => CollectOccupied(board).Count;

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
