using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.Tests;

public class GameSaveRepositoryTests
{
    [Fact]
    public void UpsertAndLoad_RoundTripsFinishedAndUnfinished()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSaves_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var repo = new GameSaveRepository(dir);
            var engine = new GameEngine(new Random(1), 10, 20);
            engine.StartNewGame(2);
            engine.HardDrop();

            var unfinished = SavedGame.FromSnapshot("Ana", engine.CreateSnapshot(), isFinished: false);
            var (salt, hash) = KeywordProtector.HashKeyword("cheie");
            unfinished.KeywordSaltHex = salt;
            unfinished.KeywordHashHex = hash;
            repo.Upsert(unfinished);

            var finished = SavedGame.FromSnapshot("Bob", engine.CreateSnapshot(), isFinished: true);
            finished.Score = 999;
            finished.IsFinished = true;
            repo.Upsert(finished);

            var all = repo.LoadAll();
            Assert.Equal(2, all.Count);

            var continuable = repo.LoadContinuable();
            Assert.Single(continuable);
            Assert.Equal("Ana", continuable[0].Name);
            Assert.False(continuable[0].IsFinished);
            Assert.NotEmpty(continuable[0].Cells);
            Assert.True(continuable[0].HasKeyword);
            Assert.DoesNotContain("cheie", continuable[0].KeywordHashHex, StringComparison.OrdinalIgnoreCase);
            Assert.True(KeywordProtector.Verify("cheie", continuable[0].KeywordSaltHex, continuable[0].KeywordHashHex));
            Assert.Equal(GameConstants.AutoHelpMaxUses, continuable[0].AutoHelpUsesRemaining);

            var board = repo.LoadLeaderboard();
            Assert.Contains(board, g => g.Name == "Bob" && g.IsFinished);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Upsert_SameName_ReplacesPrevious()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSaves_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var repo = new GameSaveRepository(dir);
            var snap = new GameEngine(new Random(2)).CreateSnapshot();
            // engine in Menu without StartNewGame - CreateSnapshot peeks bag. Need StartNewGame first.
            var engine = new GameEngine(new Random(2));
            engine.StartNewGame(1);
            snap = engine.CreateSnapshot();

            repo.Upsert(SavedGame.FromSnapshot("Dan", snap, false));
            var second = SavedGame.FromSnapshot("Dan", snap, false);
            second.Score = 500;
            repo.Upsert(second);

            Assert.Single(repo.LoadAll());
            Assert.Equal(500, repo.LoadAll()[0].Score);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void CheckNameClaim_ProtectsExistingNameWithItsKeyword()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSaves_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var repo = new GameSaveRepository(dir);
            var engine = new GameEngine(new Random(3));
            engine.StartNewGame(1);

            var ana = SavedGame.FromSnapshot("Ana", engine.CreateSnapshot(), isFinished: true);
            var (salt, hash) = KeywordProtector.HashKeyword("1234");
            ana.KeywordSaltHex = salt;
            ana.KeywordHashHex = hash;
            repo.Upsert(ana);

            Assert.Equal(NameClaimResult.Available, repo.CheckNameClaim("Bob", "orice"));
            Assert.Equal(NameClaimResult.Owned, repo.CheckNameClaim("Ana", "1234"));
            Assert.Equal(NameClaimResult.Owned, repo.CheckNameClaim("  ana ", "1234"));
            Assert.Equal(NameClaimResult.Taken, repo.CheckNameClaim("Ana", "abcd"));
            Assert.Equal(NameClaimResult.Taken, repo.CheckNameClaim("ANA", ""));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void CheckNameClaim_NameWithoutKeyword_IsTaken()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSaves_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var repo = new GameSaveRepository(dir);
            var engine = new GameEngine(new Random(4));
            engine.StartNewGame(1);
            repo.Upsert(SavedGame.FromSnapshot("Dan", engine.CreateSnapshot(), isFinished: true));

            Assert.Equal(NameClaimResult.Taken, repo.CheckNameClaim("Dan", "orice"));
            Assert.NotNull(repo.FindByName("dan"));
            Assert.Null(repo.FindByName("Necunoscut"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void RestoreSnapshot_RestoresScoreAndBoard()
    {
        var engine = new GameEngine(new Random(5), 10, 20);
        engine.StartNewGame(3);
        engine.HardDrop();
        var snapshot = engine.CreateSnapshot();

        var resumed = new GameEngine(new Random(9), 10, 20);
        resumed.RestoreSnapshot(snapshot);

        Assert.Equal(snapshot.Score, resumed.Score.Score);
        Assert.Equal(snapshot.Level, resumed.Score.Level);
        Assert.Equal(snapshot.Cells, resumed.Board.ExportCells());
        Assert.Equal(GameState.Playing, resumed.State);
        Assert.NotNull(resumed.CurrentPiece);
    }

    [Fact]
    public void UpsertAndLoad_PreservesAutoHelpUsesRemaining()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSaves_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var repo = new GameSaveRepository(dir);
            var engine = new GameEngine(new Random(8));
            engine.StartNewGame(1);
            Assert.True(engine.TryActivateAutoHelp());
            engine.Update(GameConstants.AutoHelpDurationMs + 50);

            var saved = SavedGame.FromSnapshot("Eva", engine.CreateSnapshot(), isFinished: false);
            Assert.Equal(1, saved.AutoHelpUsesRemaining);
            repo.Upsert(saved);

            var loaded = repo.FindByName("Eva");
            Assert.NotNull(loaded);
            Assert.Equal(1, loaded!.AutoHelpUsesRemaining);

            var resumed = new GameEngine(new Random(9), loaded.BoardWidth, loaded.BoardHeight);
            resumed.RestoreSnapshot(loaded.ToSnapshot());
            Assert.Equal(1, resumed.AutoHelpUsesRemaining);
            Assert.True(resumed.TryActivateAutoHelp());
            Assert.Equal(0, resumed.AutoHelpUsesRemaining);
            Assert.False(resumed.TryActivateAutoHelp());
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
