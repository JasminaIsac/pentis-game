namespace PentisGame.Core;

/// <summary>
/// Scor, nivel, linii eliminate și intervalul de cădere.
/// Trecerea de nivel cere un prag tot mai mare (creștere exponentială),
/// pornind de la nivelul de greutate ales la începutul partidei.
/// </summary>
public sealed class ScoreManager
{
    private int _startLevel = GameConstants.StartLevelMin;

    /// <summary>Scorul curent.</summary>
    public int Score { get; private set; }

    /// <summary>Nivelul curent (1–10).</summary>
    public int Level { get; private set; } = GameConstants.StartLevelMin;

    /// <summary>Nivelul de greutate de la care a început partida.</summary>
    public int StartLevel => _startLevel;

    /// <summary>Numărul total de linii eliminate în partidă.</summary>
    public int TotalLines { get; private set; }

    /// <summary>Intervalul de cădere pentru nivelul curent, în milisecunde.</summary>
    public int DropIntervalMs { get; private set; } = GameConstants.InitialDropIntervalMs;

    /// <summary>
    /// Puncte rămase până la nivelul următor.
    /// 0 când nivelul este maxim.
    /// </summary>
    public int PointsToNextLevel
    {
        get
        {
            if (Level >= GameConstants.StartLevelMax)
            {
                return 0;
            }

            var spent = CumulativePointsToReach(_startLevel, Level);
            var needForNext = PointsToAdvanceFrom(Level);
            return needForNext - (Score - spent);
        }
    }

    /// <summary>Ridicat doar când scorul se schimbă.</summary>
    public event Action? ScoreChanged;

    /// <summary>Ridicat doar când nivelul se schimbă.</summary>
    public event Action? LevelChanged;

    /// <summary>
    /// Punctele necesare cât timp ești pe <paramref name="level"/> ca să treci la nivelul următor.
    /// </summary>
    public static int PointsToAdvanceFrom(int level)
    {
        var clamped = Math.Clamp(level, GameConstants.StartLevelMin, GameConstants.StartLevelMax - 1);
        return (int)Math.Round(
            GameConstants.LevelScoreBase * Math.Pow(GameConstants.LevelScoreGrowth, clamped - 1));
    }

    /// <summary>
    /// Scorul total necesar ca, pornind de la <paramref name="startLevel"/>, să ajungi la <paramref name="targetLevel"/>.
    /// </summary>
    public static int CumulativePointsToReach(int startLevel, int targetLevel)
    {
        var start = Math.Clamp(startLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        var target = Math.Clamp(targetLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        if (target <= start)
        {
            return 0;
        }

        var total = 0;
        for (var level = start; level < target; level++)
        {
            total += PointsToAdvanceFrom(level);
        }

        return total;
    }

    /// <summary>
    /// Resetează scorul la 0 și pornește de la nivelul cerut (1–10).
    /// </summary>
    public void Reset(int startLevel)
    {
        _startLevel = Math.Clamp(startLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        Score = 0;
        TotalLines = 0;
        ApplyLevelFromScore();
        DropIntervalMs = ComputeDropInterval(Level);
    }

    /// <summary>
    /// Restaurează scorul dintr-o salvare. Nivelul se recalculează din scor și nivelul de start.
    /// </summary>
    public void Restore(int score, int level, int totalLines, int startLevel)
    {
        _ = level;
        _startLevel = Math.Clamp(startLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        Score = Math.Max(0, score);
        TotalLines = Math.Max(0, totalLines);
        ApplyLevelFromScore();
        DropIntervalMs = ComputeDropInterval(Level);
    }

    /// <summary>
    /// Puncte pentru o piesă tocmai plasată pe tablă.
    /// </summary>
    public void AddPiecePlaced()
    {
        AddScore(GameConstants.PiecePlacementPoints);
    }

    /// <summary>
    /// Bonus săgeată: +1 o singură dată la plasare (fără Spațiu).
    /// </summary>
    public void AddArrowBonus() => AddScore(GameConstants.ArrowBonusPoints);

    /// <summary>
    /// Bonus Spațiu: +2 o singură dată la plasare (în locul bonusului de săgeată).
    /// </summary>
    public void AddHardDrop() => AddScore(GameConstants.HardDropPoints);

    /// <summary>Compatibilitate teste: adaugă N puncte.</summary>
    internal void AddPointsForTests(int points)
    {
        if (points > 0)
        {
            AddScore(points);
        }
    }

    /// <summary>
    /// Adaugă punctele pentru 1–5 linii, apoi actualizează nivelul și viteza.
    /// </summary>
    public void AddLineClear(int lines)
    {
        if (lines is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(lines), lines, "Numărul de linii trebuie să fie între 1 și 5.");
        }

        TotalLines += lines;
        AddScore(GameConstants.LineClearScores[lines] * Level);
    }

    /// <summary>
    /// În modul Ajutor: scade aceleași puncte pe care le-ar fi adus liniile (−1× tabel × nivel).
    /// Scorul nu coboară sub 0; liniile eliminate tot se numără.
    /// </summary>
    public void SubtractLineClear(int lines)
    {
        if (lines is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(lines), lines, "Numărul de linii trebuie să fie între 1 și 5.");
        }

        TotalLines += lines;
        AddScore(-(GameConstants.LineClearScores[lines] * Level));
    }

    /// <summary>
    /// Interval de cădere exponential cu nivelul:
    /// viteza crește de ~<see cref="GameConstants.DropIntervalGrowth"/> ori la fiecare nivel,
    /// de la <see cref="GameConstants.InitialDropIntervalMs"/> la <see cref="GameConstants.MinDropIntervalMs"/>.
    /// </summary>
    internal static int ComputeDropInterval(int level)
    {
        var clamped = Math.Clamp(level, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        if (clamped <= GameConstants.StartLevelMin)
        {
            return GameConstants.InitialDropIntervalMs;
        }

        if (clamped >= GameConstants.StartLevelMax)
        {
            return GameConstants.MinDropIntervalMs;
        }

        var interval = GameConstants.InitialDropIntervalMs
            / Math.Pow(GameConstants.DropIntervalGrowth, clamped - 1);
        return Math.Max(GameConstants.MinDropIntervalMs, (int)Math.Round(interval));
    }

    private void AddScore(int points)
    {
        if (points == 0)
        {
            return;
        }

        var previousLevel = Level;
        Score = Math.Max(0, Score + points);
        ApplyLevelFromScore();
        DropIntervalMs = ComputeDropInterval(Level);
        ScoreChanged?.Invoke();

        if (Level != previousLevel)
        {
            LevelChanged?.Invoke();
        }
    }

    private void ApplyLevelFromScore()
    {
        var level = _startLevel;
        var remaining = Score;
        while (level < GameConstants.StartLevelMax)
        {
            var need = PointsToAdvanceFrom(level);
            if (remaining < need)
            {
                break;
            }

            remaining -= need;
            level++;
        }

        Level = level;
    }
}
