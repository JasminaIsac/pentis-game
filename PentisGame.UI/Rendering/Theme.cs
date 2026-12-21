using PentisGame.Core;

namespace PentisGame.UI.Rendering;

/// <summary>
/// Paleta de culori a temei + atmosfera pe nivel (tot spectrul, 10 nuanțe).
/// </summary>
public sealed class Theme
{
    /// <summary>Tema întunecată implicită.</summary>
    public static Theme Dark { get; } = new();

    /// <summary>Fundalul ferestrei și al panoului (nivel 1).</summary>
    public Color WindowBackground { get; } = Color.FromArgb(24, 28, 24);

    /// <summary>Fundalul puțului (nivel 1).</summary>
    public Color BoardBackground { get; } = Color.FromArgb(12, 16, 12);

    /// <summary>Culoarea grilei.</summary>
    public Color Grid { get; } = Color.FromArgb(40, 48, 40);

    /// <summary>Culoarea textului.</summary>
    public Color Text { get; } = Color.White;

    /// <summary>Conturul unei celule ocupate.</summary>
    public Color CellBorder { get; } = Color.FromArgb(20, 20, 24);

    /// <summary>
    /// Întoarce culoarea GDI+ pentru identificatorul din grilă (1–12).
    /// </summary>
    public Color GetPieceColor(int colorId) => colorId switch
    {
        1 => Color.DeepPink,       // F
        2 => Color.Cyan,           // I
        3 => Color.Orange,         // L
        4 => Color.LimeGreen,      // N
        5 => Color.HotPink,        // P
        6 => Color.MediumOrchid,   // T
        7 => Color.DodgerBlue,     // U
        8 => Color.Gold,           // V
        9 => Color.Coral,          // W
        10 => Color.WhiteSmoke,    // X
        11 => Color.YellowGreen,   // Y
        12 => Color.Tomato,        // Z
        GameConstants.AutoHelpColorId => Color.FromArgb(120, 220, 255), // Ajutor
        _ => BoardBackground,
    };

    /// <summary>Culoarea unei piese după tip.</summary>
    public Color GetPieceColor(PentominoType type) =>
        GetPieceColor(PentominoCatalog.GetColorId(type));

    /// <summary>
    /// Zece nuanțe pe tot spectrul (360°), trepte egale și coerente.
    /// </summary>
    public LevelAtmosphere GetAtmosphere(int level)
    {
        level = Math.Clamp(level, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        var index = level - 1;
        var hue = LevelHues[index];

        // Mai saturate ca să se vadă diferența pe nivel, dar tot pe fundal întunecat.
        return new LevelAtmosphere(
            Window: Hsv(hue, 0.48f, 0.18f),
            Board: Hsv(hue, 0.58f, 0.13f),
            Grid: Hsv(hue, 0.40f, 0.30f),
            Panel: Hsv(hue, 0.44f, 0.20f),
            Accent: Hsv(hue, 0.72f, 0.68f));
    }

    /// <summary>
    /// Hue pe nivel (1…10): tot cercul cromatic, ~36° între trepte.
    /// </summary>
    private static readonly float[] LevelHues =
    [
        200f, // 1 cyan / albastru-verde
        160f, // 2 teal
        120f, // 3 verde
        80f,  // 4 lime / galben-verde
        50f,  // 5 galben
        30f,  // 6 portocaliu
        0f,   // 7 roșu
        320f, // 8 magenta / roz
        280f, // 9 violet
        240f, // 10 albastru
    ];

    private static Color Hsv(float hue, float sat, float val)
    {
        hue = (hue % 360f + 360f) % 360f;
        sat = Math.Clamp(sat, 0f, 1f);
        val = Math.Clamp(val, 0f, 1f);

        var c = val * sat;
        var x = c * (1 - Math.Abs(hue / 60f % 2 - 1));
        var m = val - c;

        float r1, g1, b1;
        if (hue < 60)
        {
            (r1, g1, b1) = (c, x, 0);
        }
        else if (hue < 120)
        {
            (r1, g1, b1) = (x, c, 0);
        }
        else if (hue < 180)
        {
            (r1, g1, b1) = (0, c, x);
        }
        else if (hue < 240)
        {
            (r1, g1, b1) = (0, x, c);
        }
        else if (hue < 300)
        {
            (r1, g1, b1) = (x, 0, c);
        }
        else
        {
            (r1, g1, b1) = (c, 0, x);
        }

        return Color.FromArgb(
            ToByte(r1 + m),
            ToByte(g1 + m),
            ToByte(b1 + m));
    }

    private static int ToByte(float channel) =>
        Math.Clamp((int)Math.Round(channel * 255), 0, 255);
}

/// <summary>Culorile de atmosferă pentru un nivel.</summary>
public readonly record struct LevelAtmosphere(
    Color Window,
    Color Board,
    Color Grid,
    Color Panel,
    Color Accent)
{
    /// <summary>Interpolare lină între două atmosfere (trecere de nivel).</summary>
    public static LevelAtmosphere Lerp(LevelAtmosphere from, LevelAtmosphere to, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new LevelAtmosphere(
            Window: LerpColor(from.Window, to.Window, t),
            Board: LerpColor(from.Board, to.Board, t),
            Grid: LerpColor(from.Grid, to.Grid, t),
            Panel: LerpColor(from.Panel, to.Panel, t),
            Accent: LerpColor(from.Accent, to.Accent, t));
    }

    private static Color LerpColor(Color a, Color b, float t) =>
        Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
}
