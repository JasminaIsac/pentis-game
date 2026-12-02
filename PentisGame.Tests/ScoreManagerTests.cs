using PentisGame.Core;

namespace PentisGame.Tests;

public class ScoreManagerTests
{
    [Theory]
    [InlineData(1, 100)]
    [InlineData(2, 300)]
    [InlineData(3, 500)]
    [InlineData(4, 800)]
    [InlineData(5, 1200)]
    public void Level1_LineClearsUseClassicTable(int lines, int expectedScore)
    {
        var score = new ScoreManager();
        score.Reset(1);
        score.AddLineClear(lines);
        Assert.Equal(expectedScore, score.Score);
    }

    [Fact]
    public void Level3_FiveLinesAward3600()
    {
        var score = new ScoreManager();
        score.Reset(3);
        score.AddLineClear(5);
        Assert.Equal(3600, score.Score);
    }

    [Fact]
    public void TenthLine_RaisesLevelAfterPointsUseOldLevel()
    {
        var score = new ScoreManager();
        score.Reset(1);
        score.AddLineClear(4);
        score.AddLineClear(4);
        score.AddLineClear(1);

        Assert.Equal(1, score.Level);
        Assert.Equal(1700, score.Score);

        var levels = new List<int>();
        score.LevelChanged += () => levels.Add(score.Level);
        score.AddLineClear(1);

        Assert.Equal(2, score.Level);
        Assert.Equal(1800, score.Score);
        Assert.Equal([2], levels);
    }

    [Fact]
    public void StartLevel5_ReachesLevel6AfterTenLines()
    {
        var score = new ScoreManager();
        score.Reset(5);
        Assert.Equal(5, score.Level);
        for (var i = 0; i < 5; i++)
        {
            score.AddLineClear(2);
        }

        Assert.Equal(6, score.Level);
        Assert.Equal(10, score.TotalLines);
    }

    [Fact]
    public void Level_CapsAtTen()
    {
        var score = new ScoreManager();
        score.Reset(9);
        for (var i = 0; i < 20; i++)
        {
            score.AddLineClear(5);
        }

        Assert.Equal(GameConstants.StartLevelMax, score.Level);
        Assert.Equal(GameConstants.MinDropIntervalMs, score.DropIntervalMs);
    }

    [Fact]
    public void DropInterval_DecreasesExponentiallyToFloorAtLevel10()
    {
        Assert.Equal(800, ScoreManager.ComputeDropInterval(1));
        Assert.Equal(100, ScoreManager.ComputeDropInterval(10));

        var previous = ScoreManager.ComputeDropInterval(1);
        for (var level = 2; level <= 10; level++)
        {
            var current = ScoreManager.ComputeDropInterval(level);
            Assert.True(current <= previous, $"Nivel {level}: {current} ar trebui ≤ {previous}");
            previous = current;
        }

        // Creștere exponentială vizibilă pe mijlocul scării (nu liniară lentă).
        var mid = ScoreManager.ComputeDropInterval(5);
        Assert.True(mid < 400);
        Assert.True(mid > 200);
    }

    [Fact]
    public void PiecePlaced_AddsBasePoints()
    {
        var score = new ScoreManager();
        score.Reset(1);
        score.AddPiecePlaced();
        Assert.Equal(GameConstants.PiecePlacementPoints, score.Score);
        score.AddLineClear(1);
        Assert.Equal(GameConstants.PiecePlacementPoints + 100, score.Score);
    }

    [Fact]
    public void Events_FireOnlyWhenValuesChange()
    {
        var score = new ScoreManager();
        score.Reset(1);
        var scoreEvents = 0;
        var levelEvents = 0;
        score.ScoreChanged += () => scoreEvents++;
        score.LevelChanged += () => levelEvents++;

        score.AddPiecePlaced();
        Assert.Equal(1, scoreEvents);
        score.AddLineClear(1);
        Assert.Equal(2, scoreEvents);
        Assert.Equal(0, levelEvents);
    }
}
