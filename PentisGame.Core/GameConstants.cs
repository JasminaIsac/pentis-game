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

    /// <summary>Intervalul de cădere la nivel 1, în milisecunde (viteză minimă).</summary>
    public const int InitialDropIntervalMs = 800;

    /// <summary>Intervalul de cădere la nivel maxim (10), în milisecunde (viteză maximă).</summary>
    public const int MinDropIntervalMs = 100;

    /// <summary>
    /// Factorul cu care scade intervalul (crește viteza) la fiecare nivel.
    /// interval(L) = round(InitialDropIntervalMs / DropIntervalGrowth^(L-1)), plafonat la MinDropIntervalMs.
    /// Ales astfel încât nivelul 10 să ajungă exact la MinDropIntervalMs.
    /// </summary>
    public static double DropIntervalGrowth { get; } =
        Math.Pow(InitialDropIntervalMs / (double)MinDropIntervalMs, 1.0 / (StartLevelMax - StartLevelMin));

    /// <summary>
    /// Puncte necesare pentru a trece de la nivelul 1 la 2.
    /// Pașii următori cresc exponential cu <see cref="LevelScoreGrowth"/>.
    /// </summary>
    public const int LevelScoreBase = 600;

    /// <summary>
    /// Factorul de creștere al pragului între nivele consecutive.
    /// Prag(L→L+1) = round(LevelScoreBase × LevelScoreGrowth^(L-1)).
    /// </summary>
    public const double LevelScoreGrowth = 1.4;

    /// <summary>Bonus dacă ai apăsat măcar o săgeată (←/→/↓) înainte de plasare, fără Spațiu.</summary>
    public const int ArrowBonusPoints = 1;

    /// <summary>Bonus Spațiu (hard drop), în locul bonusului de săgeată: +2 la cele 10 de bază.</summary>
    public const int HardDropPoints = 2;

    /// <summary>Umplerea maximă a tablei la începutul partidei, în procente.</summary>
    public const int MaxBoardFillPercent = 75;

    /// <summary>Procentele de umplere disponibile în setări.</summary>
    public static IReadOnlyList<int> BoardFillPercentOptions { get; } = [0, 25, 50, 75];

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

    /// <summary>Durata animației de eliminare a liniilor, în milisecunde.</summary>
    public const int LineClearFlashMs = 380;

    /// <summary>Durata animației de trecere între nivele, în milisecunde.</summary>
    public const int LevelTransitionMs = 700;

    /// <summary>Puncte de bază la fiecare piesă plasată.</summary>
    public const int PiecePlacementPoints = 10;

    /// <summary>
    /// Punctele pentru liniile eliminate. Indexul este numărul de linii (0–5).
    /// Cinci linii simultane = Pentis.
    /// </summary>
    public static IReadOnlyList<int> LineClearScores { get; } = [0, 100, 300, 500, 800, 1200];

    /// <summary>Durata modului Ajutor (Auto), în milisecunde.</summary>
    public const int AutoHelpDurationMs = 6000;

    /// <summary>Numărul maxim de activări Ajutor pe partidă.</summary>
    public const int AutoHelpMaxUses = 2;

    /// <summary>Intervalul dintre plasările automate de forme Ajutor, în milisecunde.</summary>
    public const int AutoHelpPlaceIntervalMs = 450;

    /// <summary>Durata animației de cădere a unei forme Ajutor, în milisecunde.</summary>
    public const int AutoHelpFallMs = 320;

    /// <summary>Numărul maxim de celule pe o formă temporară Ajutor.</summary>
    public const int AutoHelpMaxCellsPerPiece = 5;

    /// <summary>
    /// Identificator de culoare pentru celulele plasate în modul Ajutor (în afara 1–12).
    /// </summary>
    public const int AutoHelpColorId = 13;
}
