using PentisGame.Core;

namespace PentisGame.Data.Models;

/// <summary>
/// O partidă salvată în clasament / continuare.
/// </summary>
public sealed class SavedGame
{
    public string Name { get; set; } = "";

    public int Score { get; set; }

    public int Level { get; set; } = GameConstants.StartLevelMin;

    public int TotalLines { get; set; }

    public int StartLevel { get; set; } = GameConstants.StartLevelMin;

    /// <summary>True dacă partida s-a încheiat (game over); false = se poate continua.</summary>
    public bool IsFinished { get; set; }

    public int BoardWidth { get; set; } = GameConstants.BoardWidth;

    public int BoardHeight { get; set; } = GameConstants.BoardHeight;

    public int[] Cells { get; set; } = [];

    public PentominoType? CurrentType { get; set; }

    public int CurrentX { get; set; }

    public int CurrentY { get; set; }

    public int CurrentRotation { get; set; }

    public PentominoType? HeldPiece { get; set; }

    public bool CanHold { get; set; } = true;

    public List<PentominoType> Bag { get; set; } = [];

    /// <summary>Activări Ajutor rămase; salvările vechi fără câmp = 2.</summary>
    public int AutoHelpUsesRemaining { get; set; } = GameConstants.AutoHelpMaxUses;

    public DateTimeOffset SavedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Salt hex pentru parolă (gol dacă lipsește).</summary>
    public string KeywordSaltHex { get; set; } = "";

    /// <summary>Hash hex al parolei (nu forma brută).</summary>
    public string KeywordHashHex { get; set; } = "";

    public bool HasKeyword =>
        !string.IsNullOrWhiteSpace(KeywordSaltHex) &&
        !string.IsNullOrWhiteSpace(KeywordHashHex) &&
        KeywordSaltHex != "-" &&
        KeywordHashHex != "-";

    public GameSnapshot ToSnapshot() => new()
    {
        Score = Score,
        Level = Level,
        TotalLines = TotalLines,
        StartLevel = StartLevel,
        BoardWidth = BoardWidth,
        BoardHeight = BoardHeight,
        Cells = Cells,
        CurrentType = CurrentType,
        CurrentX = CurrentX,
        CurrentY = CurrentY,
        CurrentRotation = CurrentRotation,
        HeldPiece = HeldPiece,
        CanHold = CanHold,
        Bag = Bag,
        IsGameOver = IsFinished,
        AutoHelpUsesRemaining = AutoHelpUsesRemaining,
    };

    public static SavedGame FromSnapshot(string name, GameSnapshot snapshot, bool isFinished) => new()
    {
        Name = SanitizeName(name),
        Score = snapshot.Score,
        Level = snapshot.Level,
        TotalLines = snapshot.TotalLines,
        StartLevel = snapshot.StartLevel,
        IsFinished = isFinished,
        BoardWidth = snapshot.BoardWidth,
        BoardHeight = snapshot.BoardHeight,
        Cells = snapshot.Cells,
        CurrentType = snapshot.CurrentType,
        CurrentX = snapshot.CurrentX,
        CurrentY = snapshot.CurrentY,
        CurrentRotation = snapshot.CurrentRotation,
        HeldPiece = snapshot.HeldPiece,
        CanHold = snapshot.CanHold,
        Bag = snapshot.Bag.ToList(),
        AutoHelpUsesRemaining = snapshot.AutoHelpUsesRemaining,
        SavedAt = DateTimeOffset.UtcNow,
    };

    public static string SanitizeName(string name)
    {
        var cleaned = new string(name.Trim().Where(c => c is not ('|' or '\r' or '\n')).ToArray());
        if (cleaned.Length > GameConstants.MaxNameLength)
        {
            cleaned = cleaned[..GameConstants.MaxNameLength];
        }

        return string.IsNullOrWhiteSpace(cleaned) ? "Jucator" : cleaned;
    }
}
