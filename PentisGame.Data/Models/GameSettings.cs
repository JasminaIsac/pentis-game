using PentisGame.Core;

namespace PentisGame.Data.Models;

/// <summary>
/// Setările persistente ale jocului.
/// </summary>
public sealed class GameSettings
{
    /// <summary>Muzica de fundal este activă.</summary>
    public bool MusicEnabled { get; set; } = true;

    /// <summary>Volumul muzicii de fundal (0–100).</summary>
    public int MusicVolume { get; set; } = 45;

    /// <summary>Piesa de fundal (implicit Unity).</summary>
    public string MusicTrack { get; set; } = MusicTracks.Unity;

    /// <summary>Efectele sonore (blocuri / linii) sunt active.</summary>
    public bool SfxEnabled { get; set; } = true;

    /// <summary>Volumul efectelor sonore (0–100).</summary>
    public int SfxVolume { get; set; } = 100;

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

    /// <summary>Tema de fundal: peșteră (implicit), Crăciun, Pădure sau Spațiu.</summary>
    public const string ThemeCave = "cave";

    /// <summary>Tema de fundal de Crăciun.</summary>
    public const string ThemeChristmas = "christmas";

    /// <summary>Tema de fundal de pădure.</summary>
    public const string ThemeForest = "forest";

    /// <summary>Tema de fundal spațială.</summary>
    public const string ThemeSpace = "space";

    /// <summary>Tema de fundal a ecranului de joc.</summary>
    public string Theme { get; set; } = ThemeCave;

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
        MusicVolume = Math.Clamp(MusicVolume, 0, 100);
        MusicTrack = MusicTracks.Normalize(MusicTrack);
        SfxVolume = Math.Clamp(SfxVolume, 0, 100);
        BoardFillPercent = StartingBoardSeeder.ClampFillPercent(BoardFillPercent);
        BoardWidth = Math.Clamp(BoardWidth, GameConstants.BoardWidth, GameConstants.MaxBoardWidth);
        BoardHeight = Math.Clamp(BoardHeight, GameConstants.BoardHeight, GameConstants.MaxBoardHeight);
        Theme = NormalizeTheme(Theme);
    }

    /// <summary>Mapează valorile vechi / necunoscute la tema peșteră.</summary>
    public static string NormalizeTheme(string? theme)
    {
        if (string.Equals(theme, ThemeChristmas, StringComparison.OrdinalIgnoreCase))
        {
            return ThemeChristmas;
        }

        if (string.Equals(theme, ThemeForest, StringComparison.OrdinalIgnoreCase))
        {
            return ThemeForest;
        }

        if (string.Equals(theme, ThemeSpace, StringComparison.OrdinalIgnoreCase))
        {
            return ThemeSpace;
        }

        return ThemeCave;
    }

    /// <summary>Copie profundă a setărilor.</summary>
    public GameSettings Clone() => new()
    {
        MusicEnabled = MusicEnabled,
        MusicVolume = MusicVolume,
        MusicTrack = MusicTrack,
        SfxEnabled = SfxEnabled,
        SfxVolume = SfxVolume,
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
