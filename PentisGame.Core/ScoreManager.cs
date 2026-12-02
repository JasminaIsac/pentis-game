namespace PentisGame.Core;

/// <summary>
/// Scor, nivel, linii eliminate și intervalul de cădere.
/// Punctele se acordă la plasarea piesei și la eliminarea de linii, nu în timpul căderii.
/// Viteza crește exponential până la nivelul maxim 10.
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

    /// <summary>Ridicat doar când scorul se schimbă.</summary>
    public event Action? ScoreChanged;

    /// <summary>Ridicat doar când nivelul se schimbă.</summary>
    public event Action? LevelChanged;

    /// <summary>
    /// Resetează scorul la 0 și pornește de la nivelul cerut (1–10).
    /// </summary>
    public void Reset(int startLevel)
    {
        _startLevel = Math.Clamp(startLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        Score = 0;
        Level = _startLevel;
        TotalLines = 0;
        DropIntervalMs = ComputeDropInterval(Level);
    }

    /// <summary>
    /// Restaurează scorul/nivelul dintr-o salvare.
    /// </summary>
    public void Restore(int score, int level, int totalLines, int startLevel)
    {
        _startLevel = Math.Clamp(startLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        Score = Math.Max(0, score);
        Level = Math.Clamp(level, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        TotalLines = Math.Max(0, totalLines);
        DropIntervalMs = ComputeDropInterval(Level);
    }

    /// <summary>
    /// Puncte pentru o piesă tocmai plasată pe tablă.
    /// </summary>
    public void AddPiecePlaced()
    {
        Score += GameConstants.PiecePlacementPoints;
        ScoreChanged?.Invoke();
    }

    /// <summary>
    /// Adaugă punctele pentru 1–5 linii la plasarea unei piese, apoi actualizează nivelul și viteza.
    /// </summary>
    public void AddLineClear(int lines)
    {
        if (lines is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(lines), lines, "Numărul de linii trebuie să fie între 1 și 5.");
        }

        var previousScore = Score;
        var previousLevel = Level;

        Score += GameConstants.LineClearScores[lines] * Level;
        TotalLines += lines;
        Level = Math.Min(
            GameConstants.StartLevelMax,
            _startLevel + TotalLines / GameConstants.LinesPerLevel);
        DropIntervalMs = ComputeDropInterval(Level);

        if (Score != previousScore)
        {
            ScoreChanged?.Invoke();
        }

        if (Level != previousLevel)
        {
            LevelChanged?.Invoke();
        }
    }

    /// <summary>
    /// Interval exponential: nivel 1 = InitialDropIntervalMs, nivel 10 = MinDropIntervalMs.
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

        var t = (clamped - 1) / (double)(GameConstants.StartLevelMax - 1);
        var ratio = GameConstants.MinDropIntervalMs / (double)GameConstants.InitialDropIntervalMs;
        var interval = GameConstants.InitialDropIntervalMs * Math.Pow(ratio, t);
        return Math.Max(GameConstants.MinDropIntervalMs, (int)Math.Round(interval));
    }
}
