using PentisGame.Core;

namespace PentisGame.Tests;

public class BoardSizeTests
{
    [Fact]
    public void CustomBoard_UsesRequestedDimensions()
    {
        var board = new Board(14, 28);
        Assert.Equal(14, board.Width);
        Assert.Equal(28, board.VisibleHeight);
        Assert.Equal(28 + GameConstants.HiddenRows, board.TotalRows);
    }

    [Fact]
    public void Engine_SpawnsCenteredOnWideBoard()
    {
        var engine = new GameEngine(new Random(1), boardWidth: 16, boardHeight: 32);
        engine.StartNewGame();
        Assert.Equal(16, engine.Board.Width);
        Assert.Equal(32, engine.Board.VisibleHeight);
        Assert.NotNull(engine.CurrentPiece);

        var size = PentominoCatalog.GetSize(engine.CurrentPiece!.Type);
        Assert.Equal((16 - size) / 2, engine.CurrentPiece.X);
    }

    [Fact]
    public void MaxBoard_ClampsAboveLimit()
    {
        var board = new Board(100, 100);
        Assert.Equal(GameConstants.MaxBoardWidth, board.Width);
        Assert.Equal(GameConstants.MaxBoardHeight, board.VisibleHeight);
    }
}
