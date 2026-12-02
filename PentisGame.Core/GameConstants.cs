namespace PentisGame.Core;

/// <summary>
/// Valorile fixe ale jocului. Restul proiectului le folosește de aici.
/// </summary>
public static class GameConstants
{
    /// <summary>Numărul minim (și implicit) de coloane ale puțului.</summary>
    public const int BoardWidth = 10;

    /// <summary>Numărul minim (și implicit) de rânduri vizibile ale puțului.</summary>
    public const int BoardHeight = 20;

    /// <summary>Lățimea maximă a puțului (coloane).</summary>
    public const int MaxBoardWidth = 16;

    /// <summary>Înălțimea maximă vizibilă a puțului (rânduri).</summary>
    public const int MaxBoardHeight = 32;

    /// <summary>Rânduri ascunse deasupra zonei vizibile, pentru apariția piesei.</summary>
    public const int HiddenRows = 5;

    /// <summary>Latura unei celule, în pixeli.</summary>
    public const int CellSize = 30;

    /// <summary>Lățimea ferestrei de joc, în pixeli.</summary>
    public const int GameFormWidth = 600;

    /// <summary>Înălțimea ferestrei de joc, în pixeli.</summary>
    public const int GameFormHeight = 720;

    /// <summary>Intervalul de cădere la nivel 1, în milisecunde.</summary>
    public const int InitialDropIntervalMs = 800;

    /// <summary>Intervalul de cădere la nivel maxim (10), în milisecunde.</summary>
    public const int MinDropIntervalMs = 100;

    /// <summary>Linii eliminate necesare pentru a crește nivelul.</summary>
    public const int LinesPerLevel = 10;

    /// <summary>Lungimea maximă a numelui din clasament.</summary>
    public const int MaxNameLength = 12;

    /// <summary>Numărul maxim de scoruri păstrate în clasament.</summary>
    public const int MaxHighScores = 10;

    /// <summary>Nivelul de start minim.</summary>
    public const int StartLevelMin = 1;

    /// <summary>Nivelul de start maxim.</summary>
    public const int StartLevelMax = 10;

    /// <summary>Întârzierea până la repetarea unei săgeți ținute apăsată, în milisecunde.</summary>
    public const int DasDelayMs = 170;

    /// <summary>Intervalul de repetare a unei săgeți ținute apăsată, în milisecunde.</summary>
    public const int DasRepeatMs = 50;

    /// <summary>Durata evidențierii liniilor eliminate, în milisecunde.</summary>
    public const int LineClearFlashMs = 200;

    /// <summary>Puncte de bază la fiecare piesă plasată (fără eliminare de linii).</summary>
    public const int PiecePlacementPoints = 10;

    /// <summary>
    /// Punctele pentru liniile eliminate. Indexul este numărul de linii (0–5).
    /// Cinci linii simultane = Pentis.
    /// </summary>
    public static IReadOnlyList<int> LineClearScores { get; } = [0, 100, 300, 500, 800, 1200];
}
