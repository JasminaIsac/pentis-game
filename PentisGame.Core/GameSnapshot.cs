namespace PentisGame.Core;

/// <summary>
/// Starea unei partide, pentru salvare / continuare.
/// </summary>
public sealed class GameSnapshot
{
    public int Score { get; init; }

    public int Level { get; init; }

    public int TotalLines { get; init; }

    public int StartLevel { get; init; }

    public int BoardWidth { get; init; }

    public int BoardHeight { get; init; }

    /// <summary>Celule row-major, TotalRows × Width.</summary>
    public int[] Cells { get; init; } = [];

    public PentominoType? CurrentType { get; init; }

    public int CurrentX { get; init; }

    public int CurrentY { get; init; }

    public int CurrentRotation { get; init; }

    public PentominoType? HeldPiece { get; init; }

    public bool CanHold { get; init; } = true;

    public IReadOnlyList<PentominoType> Bag { get; init; } = [];

    public bool IsGameOver { get; init; }

    /// <summary>Activări Ajutor rămase (0–2). Lipsă la salvări vechi = 2.</summary>
    public int AutoHelpUsesRemaining { get; init; } = GameConstants.AutoHelpMaxUses;
}
