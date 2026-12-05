using PentisGame.Core;

namespace PentisGame.Data.Models;

/// <summary>
/// Setările persistente ale jocului.
/// </summary>
public sealed class GameSettings
{
    /// <summary>Sunetul este activ.</summary>
    public bool SoundEnabled { get; set; } = true;

    /// <summary>Umbra piesei (ghost) este activă.</summary>
    public bool GhostEnabled { get; set; } = true;

    /// <summary>
    /// Nivelul de greutate (1–10): viteză inițială. Progresul pe scor pornește de aici.
    /// </summary>
    public int StartLevel { get; set; } = GameConstants.StartLevelMin;

    /// <summary>
    /// Procent din înălțimea tablei umplut de la bază la „Joc nou” (0, 25, 50 sau 75).
    /// </summary>
    public int BoardFillPercent { get; set; }

    /// <summary>Tema de culori.</summary>
    public string Theme { get; set; } = "dark";

    /// <summary>Lățimea puțului în coloane.</summary>
    public int BoardWidth { get; set; } = GameConstants.BoardWidth;

    /// <summary>Înălțimea vizibilă a puțului în rânduri.</summary>
    public int BoardHeight { get; set; } = GameConstants.BoardHeight;

    /// <summary>Pornește fereastra de joc pe tot ecranul.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>Afișează tutorialul Demo la începutul partidei.</summary>
    public bool DemoEnabled { get; set; } = true;

    /// <summary>
    /// Adduce valorile în intervalele valide.
    /// </summary>
    public void Clamp()
    {
        StartLevel = Math.Clamp(StartLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        BoardFillPercent = StartingBoardSeeder.ClampFillPercent(BoardFillPercent);
        BoardWidth = Math.Clamp(BoardWidth, GameConstants.BoardWidth, GameConstants.MaxBoardWidth);
        BoardHeight = Math.Clamp(BoardHeight, GameConstants.BoardHeight, GameConstants.MaxBoardHeight);
        if (string.IsNullOrWhiteSpace(Theme))
        {
            Theme = "dark";
        }
    }

    /// <summary>Copie profundă a setărilor.</summary>
    public GameSettings Clone() => new()
    {
        SoundEnabled = SoundEnabled,
        GhostEnabled = GhostEnabled,
        StartLevel = StartLevel,
        BoardFillPercent = BoardFillPercent,
        Theme = Theme,
        BoardWidth = BoardWidth,
        BoardHeight = BoardHeight,
        Fullscreen = Fullscreen,
        DemoEnabled = DemoEnabled,
    };
}
