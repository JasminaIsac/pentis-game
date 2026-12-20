using PentisGame.Core;

namespace PentisGame.UI.Demo;

/// <summary>
/// Tutorial: întâi comenzile (lent, citibil), apoi construirea unei linii
/// din piese diferite, ca în jocul real.
/// </summary>
public sealed class DemoDirector
{
    private readonly GameEngine _engine;
    private readonly IReadOnlyList<DemoBeat> _beats;
    private int _index = -1;
    private double _holdMs;
    private bool _finished;

    public DemoDirector(GameEngine engine, int startLevel)
    {
        _ = startLevel;
        _engine = engine;
        _beats = BuildScript();
    }

    public string Caption { get; private set; } = "Demo Pentis";

    public bool IsFinished => _finished;

    public bool GravityEnabled { get; private set; }

    public void Start()
    {
        _index = -1;
        _holdMs = 0;
        _finished = false;
        GravityEnabled = false;
        Caption = "Tutorial Pentis";
        _engine.StartNewGame(GameConstants.StartLevelMin);
        if (_engine.State == GameState.Paused)
        {
            _engine.Resume();
        }

        Advance();
    }

    public void Update(double elapsedMs)
    {
        if (_finished)
        {
            return;
        }

        if (_engine.IsClearingLines
            || (GravityEnabled && _engine.State == GameState.Playing))
        {
            _engine.Update(elapsedMs);
        }

        _holdMs -= elapsedMs;
        while (_holdMs <= 0 && !_finished)
        {
            Advance();
        }
    }

    private void Advance()
    {
        _index++;
        if (_index >= _beats.Count)
        {
            _finished = true;
            GravityEnabled = false;
            Caption = "Acum e rândul tău — apasă Enter";
            _holdMs = double.PositiveInfinity;
            return;
        }

        var beat = _beats[_index];
        if (!string.IsNullOrWhiteSpace(beat.Caption))
        {
            Caption = beat.Caption;
        }

        GravityEnabled = beat.AllowGravity;
        Execute(beat);
        _holdMs = beat.HoldMs;
    }

    private void Execute(DemoBeat beat)
    {
        for (var i = 0; i < beat.Repeat; i++)
        {
            switch (beat.Action)
            {
                case DemoAction.None:
                    break;
                case DemoAction.BringIntoView:
                    BringPieceIntoView();
                    break;
                case DemoAction.MoveLeft:
                    _engine.MoveLeft();
                    break;
                case DemoAction.MoveRight:
                    _engine.MoveRight();
                    break;
                case DemoAction.RotateClockwise:
                    _engine.RotateClockwise();
                    break;
                case DemoAction.RotateCounterClockwise:
                    _engine.RotateCounterClockwise();
                    break;
                case DemoAction.SoftDrop:
                    _engine.SoftDrop();
                    break;
                case DemoAction.HardDrop:
                    _engine.HardDrop();
                    break;
                case DemoAction.Hold:
                    _engine.Hold();
                    break;
                case DemoAction.Spawn:
                    if (beat.SpawnType is { } type)
                    {
                        _engine.DemoSpawnPiece(type, beat.SpawnX, beat.SpawnRotations);
                    }

                    break;
                case DemoAction.FreshBoard:
                    _engine.StartNewGame(GameConstants.StartLevelMin);
                    break;
            }
        }
    }

    private void BringPieceIntoView()
    {
        // Coborâm până e clar vizibilă în zona de joc (nu doar pe marginea de sus).
        var targetY = GameConstants.HiddenRows + Math.Max(5, _engine.Board.VisibleHeight / 3);
        var guard = 0;
        while (_engine.CurrentPiece is { } piece
               && piece.Y < targetY
               && _engine.State == GameState.Playing
               && guard++ < 50)
        {
            var yBefore = piece.Y;
            _engine.Update(_engine.Score.DropIntervalMs);
            if (_engine.CurrentPiece is null || _engine.CurrentPiece.Y <= yBefore)
            {
                break;
            }
        }
    }

    private static List<DemoBeat> BuildScript() =>
    [
        // Text scurt: ce tastă / ce se întâmplă. Fără „privește…”.
        // L (nu X): rotirea trebuie să se vadă clar.
        new("Piesa pe tablă", DemoAction.Spawn, 400, SpawnType: PentominoType.L, SpawnX: 2),
        new("", DemoAction.BringIntoView, 400),
        new("Cădere automată", DemoAction.None, 1400, AllowGravity: true),

        new("←  stânga", DemoAction.None, 1100),
        new("←", DemoAction.MoveLeft, 1100),
        new("←", DemoAction.MoveLeft, 1100),

        new("→  dreapta", DemoAction.None, 1100),
        new("→", DemoAction.MoveRight, 1100),
        new("→", DemoAction.MoveRight, 1100),

        new("↑ / X  rotire", DemoAction.None, 1100),
        new("↑ / X", DemoAction.RotateClockwise, 1200),
        new("Z  rotire inversă", DemoAction.RotateCounterClockwise, 1200),

        new("↓  coborâre rapidă", DemoAction.None, 1100),
        new("↓", DemoAction.SoftDrop, 400, Repeat: 4),

        new("C  rezervă", DemoAction.None, 1100),
        new("C", DemoAction.Hold, 1400),

        new("Spațiu  fixare imediată", DemoAction.None, 1200),
        new("", DemoAction.BringIntoView, 700),
        new("", DemoAction.SoftDrop, 300, Repeat: 3),
        new("Spațiu", DemoAction.HardDrop, 1600),

        // Linie: I → V → W — aici explicațiile rămân clare
        new("Acum facem o linie, piesă cu piesă", DemoAction.FreshBoard, 1500),

        new("1) Piesa I pe stânga", DemoAction.Spawn, 1400, SpawnType: PentominoType.I, SpawnX: 0),
        new("O coborâm…", DemoAction.BringIntoView, 350),
        new("↓", DemoAction.SoftDrop, 280, Repeat: 3),
        new("Spațiu — I rămâne pe stânga", DemoAction.HardDrop, 1400),
        new("Jumătate din linie e gata", DemoAction.None, 1400),

        new("2) Piesa V lângă I", DemoAction.Spawn, 1400, SpawnType: PentominoType.V, SpawnX: 5),
        new("V coboară…", DemoAction.BringIntoView, 350),
        new("↓", DemoAction.SoftDrop, 280, Repeat: 2),
        new("Spațiu — V se lipește de I", DemoAction.HardDrop, 1400),
        new("Mai lipsește colțul din dreapta", DemoAction.None, 1400),

        new("3) Piesa W completează", DemoAction.Spawn, 1400, SpawnType: PentominoType.W, SpawnX: 7),
        new("W coboară…", DemoAction.BringIntoView, 350),
        new("↓", DemoAction.SoftDrop, 280, Repeat: 2),
        new("Spațiu — linia se umple!", DemoAction.HardDrop, 1500),
        new("Linia a dispărut — ai puncte", DemoAction.None, 1800),

        new("În joc: la fel, tipuri diferite de piese", DemoAction.None, 1500),
        new("Poți elimina 2–5 linii odată (Pentis)", DemoAction.None, 1500),
        new("P / Esc = pauză   ·   F11 = ecran complet", DemoAction.None, 1400),
        new("Gata! Enter — începe jocul", DemoAction.None, 1200),
    ];

    private readonly record struct DemoBeat(
        string Caption,
        DemoAction Action,
        double HoldMs,
        int Repeat = 1,
        bool AllowGravity = false,
        PentominoType? SpawnType = null,
        int SpawnX = 0,
        int SpawnRotations = 0);

    private enum DemoAction
    {
        None,
        BringIntoView,
        MoveLeft,
        MoveRight,
        RotateClockwise,
        RotateCounterClockwise,
        SoftDrop,
        HardDrop,
        Hold,
        Spawn,
        FreshBoard,
    }
}
