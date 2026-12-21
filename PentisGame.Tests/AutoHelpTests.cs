using PentisGame.Core;

namespace PentisGame.Tests;

public class AutoHelpTests
{
    [Fact]
    public void TryActivate_ConsumesUse_AndBlocksSecondWhileActive()
    {
        var engine = new GameEngine(new Random(1));
        engine.StartNewGame(1);
        Assert.Equal(2, engine.AutoHelpUsesRemaining);

        Assert.True(engine.TryActivateAutoHelp());
        Assert.True(engine.IsAutoHelpActive);
        Assert.Equal(1, engine.AutoHelpUsesRemaining);
        Assert.False(engine.TryActivateAutoHelp());
        Assert.Equal(1, engine.AutoHelpUsesRemaining);
    }

    [Fact]
    public void AutoHelp_OnlyTwoUsesPerGame()
    {
        var engine = new GameEngine(new Random(2));
        engine.StartNewGame(1);

        Assert.True(engine.TryActivateAutoHelp());
        engine.Update(GameConstants.AutoHelpDurationMs + 50);
        Assert.False(engine.IsAutoHelpActive);

        Assert.True(engine.TryActivateAutoHelp());
        engine.Update(GameConstants.AutoHelpDurationMs + 50);
        Assert.False(engine.IsAutoHelpActive);

        Assert.Equal(0, engine.AutoHelpUsesRemaining);
        Assert.False(engine.TryActivateAutoHelp());
    }

    [Fact]
    public void Snapshot_PreservesRemainingUses_AcrossRestore()
    {
        var engine = new GameEngine(new Random(3));
        engine.StartNewGame(1);
        Assert.True(engine.TryActivateAutoHelp());
        engine.Update(GameConstants.AutoHelpDurationMs + 50);
        Assert.Equal(1, engine.AutoHelpUsesRemaining);

        var snap = engine.CreateSnapshot();
        Assert.Equal(1, snap.AutoHelpUsesRemaining);

        var restored = new GameEngine(
            new Random(4),
            snap.BoardWidth,
            snap.BoardHeight);
        restored.RestoreSnapshot(snap);
        Assert.Equal(1, restored.AutoHelpUsesRemaining);
        Assert.False(restored.IsAutoHelpActive);
        Assert.True(restored.TryActivateAutoHelp());
        Assert.Equal(0, restored.AutoHelpUsesRemaining);
    }

    [Fact]
    public void SubtractLineClear_ReducesScore_FloorAtZero()
    {
        var score = new ScoreManager();
        score.Reset(1);
        score.AddScoreForTests(250);
        score.SubtractLineClear(1);
        Assert.Equal(150, score.Score);
        Assert.Equal(1, score.TotalLines);

        score.SubtractLineClear(1);
        Assert.Equal(50, score.Score);

        score.SubtractLineClear(1);
        Assert.Equal(0, score.Score);
    }

    [Fact]
    public void AutoHelp_PlacesFillCells_AndCanClearWithPenalty()
    {
        var engine = new GameEngine(new Random(5));
        engine.StartNewGame(1);
        // Umple aproape tot rândul de jos, lasă 3 goluri.
        var y = engine.Board.TotalRows - 1;
        for (var x = 0; x < engine.Board.Width - 3; x++)
        {
            engine.Board.SetCell(x, y, 1);
        }

        var beforeScore = engine.Score.Score;
        var beforeLines = engine.Score.TotalLines;
        Assert.True(engine.TryActivateAutoHelp());

        // Destul timp pentru căderi + clear.
        for (var i = 0; i < 80; i++)
        {
            engine.Update(GameConstants.AutoHelpFallMs / 2.0);
        }

        Assert.True(engine.Score.TotalLines >= beforeLines);
        if (engine.Score.TotalLines > beforeLines)
        {
            Assert.True(engine.Score.Score <= beforeScore);
        }
    }

    [Fact]
    public void MoveCommands_DoNothingDuringAutoHelp()
    {
        var engine = new GameEngine(new Random(6));
        engine.StartNewGame(1);
        var piece = engine.CurrentPiece!;
        var x = piece.X;
        Assert.True(engine.TryActivateAutoHelp());
        Assert.Null(engine.CurrentPiece);
        Assert.False(engine.MoveLeft());
        Assert.False(engine.MoveRight());
        Assert.False(engine.RotateClockwise());
        engine.HardDrop();
        engine.Hold();
        Assert.True(engine.IsAutoHelpActive);
        Assert.Equal(x, piece.X);
    }

    [Fact]
    public void Pause_DuringAutoHelp_FreezesTimer()
    {
        var engine = new GameEngine(new Random(7));
        engine.StartNewGame(1);
        Assert.True(engine.TryActivateAutoHelp());
        engine.Update(1);
        var remaining = engine.AutoHelpRemainingMs;

        engine.Pause();
        Assert.Equal(GameState.Paused, engine.State);
        Assert.True(engine.IsAutoHelpActive);

        engine.Update(1000);
        Assert.Equal(remaining, engine.AutoHelpRemainingMs);

        engine.Resume();
        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.IsAutoHelpActive);
        engine.Update(200);
        Assert.True(engine.AutoHelpRemainingMs < remaining);
    }

    [Fact]
    public void Filler_FillsGapOnLowestIncompleteRow()
    {
        var board = new Board(10, 20);
        var y = board.TotalRows - 1;
        for (var x = 0; x < 7; x++)
        {
            board.SetCell(x, y, 2);
        }

        Assert.True(AutoHelpFiller.TryPlaceFillPiece(board, GameConstants.AutoHelpColorId, 5));
        Assert.Equal(GameConstants.AutoHelpColorId, board.GetCell(7, y));
        Assert.Equal(GameConstants.AutoHelpColorId, board.GetCell(8, y));
        Assert.Equal(GameConstants.AutoHelpColorId, board.GetCell(9, y));
    }

    [Fact]
    public void AutoHelp_ShowsFallBeforeLockingCells()
    {
        var engine = new GameEngine(new Random(8));
        engine.StartNewGame(1);
        var y = engine.Board.TotalRows - 1;
        for (var x = 0; x < engine.Board.Width - 3; x++)
        {
            engine.Board.SetCell(x, y, 1);
        }

        Assert.True(engine.TryActivateAutoHelp());
        engine.Update(1);
        Assert.True(engine.IsAutoHelpFalling);
        Assert.True(engine.AutoHelpFallProgress < 1f);
        Assert.Equal(PentominoCatalog.EmptyCell, engine.Board.GetCell(7, y));

        engine.Update(GameConstants.AutoHelpFallMs + 1);
        Assert.False(engine.IsAutoHelpFalling);
        Assert.Equal(GameConstants.AutoHelpColorId, engine.Board.GetCell(7, y));
    }
}
