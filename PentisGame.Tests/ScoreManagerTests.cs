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
    public void LevelThresholds_GrowExponentially()
    {
        Assert.Equal(600, ScoreManager.PointsToAdvanceFrom(1));
        Assert.Equal(840, ScoreManager.PointsToAdvanceFrom(2));
        Assert.Equal(1176, ScoreManager.PointsToAdvanceFrom(3));

        var previous = ScoreManager.PointsToAdvanceFrom(1);
        for (var level = 2; level <= 9; level++)
        {
            var current = ScoreManager.PointsToAdvanceFrom(level);
            Assert.True(current > previous, $"Pragul {level}→{level + 1} ar trebui > {previous}");
            previous = current;
        }
    }

    [Fact]
    public void StartLevel5_NeedsSameGapAsClimbingFromFive()
    {
        var score = new ScoreManager();
        score.Reset(5);
        Assert.Equal(5, score.Level);
        Assert.Equal(ScoreManager.PointsToAdvanceFrom(5), score.PointsToNextLevel);

        score.AddScoreForTests(ScoreManager.PointsToAdvanceFrom(5) - 1);
        Assert.Equal(5, score.Level);
        Assert.Equal(1, score.PointsToNextLevel);

        score.AddScoreForTests(1);
        Assert.Equal(6, score.Level);
        Assert.Equal(ScoreManager.PointsToAdvanceFrom(6), score.PointsToNextLevel);
    }

    [Fact]
    public void StartLevel1_ReachesLevel2AtFirstThreshold()
    {
        var score = new ScoreManager();
        score.Reset(1);
        var need = ScoreManager.PointsToAdvanceFrom(1);
        score.AddScoreForTests(need - 1);
        Assert.Equal(1, score.Level);
        score.AddScoreForTests(1);
        Assert.Equal(2, score.Level);
    }

    [Fact]
    public void Cumulative_From1To10_MatchesSumOfGaps()
    {
        var expected = 0;
        for (var level = 1; level <= 9; level++)
        {
            expected += ScoreManager.PointsToAdvanceFrom(level);
        }

        Assert.Equal(expected, ScoreManager.CumulativePointsToReach(1, 10));
    }

    [Fact]
    public void Level_CapsAtTen()
    {
        var score = new ScoreManager();
        score.Reset(9);
        score.AddScoreForTests(ScoreManager.PointsToAdvanceFrom(9) * 3);
        Assert.Equal(GameConstants.StartLevelMax, score.Level);
        Assert.Equal(0, score.PointsToNextLevel);
        Assert.Equal(GameConstants.MinDropIntervalMs, score.DropIntervalMs);
    }

    [Fact]
    public void DropInterval_DecreasesExponentiallyWithLevel()
    {
        Assert.Equal(800, ScoreManager.ComputeDropInterval(1));
        Assert.Equal(100, ScoreManager.ComputeDropInterval(10));

        var previous = ScoreManager.ComputeDropInterval(1);
        for (var level = 2; level <= 10; level++)
        {
            var current = ScoreManager.ComputeDropInterval(level);
            Assert.True(current < previous, $"Nivel {level}: {current} ar trebui < {previous}");
            previous = current;
        }

        // Creștere exponentială: fiecare pas ≈ / DropIntervalGrowth față de precedent.
        for (var level = 2; level <= 9; level++)
        {
            var expected = Math.Max(
                GameConstants.MinDropIntervalMs,
                (int)Math.Round(
                    GameConstants.InitialDropIntervalMs
                    / Math.Pow(GameConstants.DropIntervalGrowth, level - 1)));
            Assert.Equal(expected, ScoreManager.ComputeDropInterval(level));
        }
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
    public void ArrowAndHardDrop_AwardFlatBonuses()
    {
        var score = new ScoreManager();
        score.Reset(1);
        score.AddArrowBonus();
        Assert.Equal(GameConstants.ArrowBonusPoints, score.Score);
        score.AddHardDrop();
        Assert.Equal(GameConstants.ArrowBonusPoints + GameConstants.HardDropPoints, score.Score);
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

internal static class ScoreManagerTestExtensions
{
    public static void AddScoreForTests(this ScoreManager score, int points) =>
        score.AddPointsForTests(points);
}
