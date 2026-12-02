using PentisGame.Core;

namespace PentisGame.UI.Demo;

/// <summary>
/// Demonstrație vizuală lentă: coboară piesa în zona vizibilă, apoi arată comenzile.
/// </summary>
public sealed class DemoDirector
{
    private readonly GameEngine _engine;
    private readonly IReadOnlyList<DemoBeat> _beats;
    private int _index = -1;
    private double _holdMs;
    private bool _finished;

    /// <summary>
    /// Creează directorul pentru motorul dat.
    /// </summary>
    public DemoDirector(GameEngine engine, int startLevel)
    {
        _ = startLevel;
        _engine = engine;
        _beats = BuildScript();
    }

    /// <summary>Textul afișat acum peste demonstrație.</summary>
    public string Caption { get; private set; } = "Demo Pentis";

    /// <summary>True când demonstrația s-a încheiat.</summary>
    public bool IsFinished => _finished;

    /// <summary>True cât timp piesa trebuie să cadă singură (gravitație).</summary>
    public bool GravityEnabled { get; private set; }

    /// <summary>Pornește demonstrația de la început, cu tablă curată.</summary>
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

    /// <summary>
    /// Avansul scriptului. Dacă pasul curent permite, aplică și gravitația.
    /// </summary>
    public void Update(double elapsedMs)
    {
        if (_finished)
        {
            return;
        }

        if (GravityEnabled && _engine.State == GameState.Playing)
        {
            _engine.Update(elapsedMs * 0.75);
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
        Caption = beat.Caption;
        GravityEnabled = beat.AllowGravity;
        Execute(beat.Action, beat.Repeat);
        _holdMs = beat.HoldMs;
    }

    private void Execute(DemoAction action, int repeat)
    {
        for (var i = 0; i < repeat; i++)
        {
            switch (action)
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
            }
        }
    }

    /// <summary>
    /// Coboară piesa până în treimea de sus a zonei vizibile, ca să se vadă pe tablă.
    /// </summary>
    private void BringPieceIntoView()
    {
        var targetY = GameConstants.HiddenRows + Math.Max(3, _engine.Board.VisibleHeight / 4);
        var guard = 0;
        while (_engine.CurrentPiece is { } piece
               && piece.Y < targetY
               && _engine.State == GameState.Playing
               && guard++ < 40)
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
        new("Urmărește: piesa coboară pe tablă", DemoAction.BringIntoView, 800, 1, AllowGravity: false),
        new("Iată piesa — cade încet în jos", DemoAction.None, 3500, 1, AllowGravity: true),

        new("Acum o mutăm. Tasta ←  STÂNGA", DemoAction.None, 2200, 1, AllowGravity: false),
        new("←  o celulă la stânga", DemoAction.MoveLeft, 1200, 1, AllowGravity: false),
        new("←  încă o dată", DemoAction.MoveLeft, 1200, 1, AllowGravity: false),
        new("←  încă o dată", DemoAction.MoveLeft, 1600, 1, AllowGravity: false),

        new("Tasta →  DREAPTA", DemoAction.None, 2000, 1, AllowGravity: false),
        new("→  o celulă la dreapta", DemoAction.MoveRight, 1200, 1, AllowGravity: false),
        new("→  încă o dată", DemoAction.MoveRight, 1200, 1, AllowGravity: false),
        new("→  încă o dată", DemoAction.MoveRight, 1600, 1, AllowGravity: false),

        new("Poți roti piesa cu ↑ sau X", DemoAction.None, 2200, 1, AllowGravity: false),
        new("↑ / X  — privește cum se rotește", DemoAction.RotateClockwise, 2000, 1, AllowGravity: false),
        new("↑ / X  — încă o rotire", DemoAction.RotateClockwise, 2000, 1, AllowGravity: false),
        new("Z  — rotire inversă", DemoAction.RotateCounterClockwise, 2200, 1, AllowGravity: false),

        new("Cu ↓ piesa cade mai repede", DemoAction.None, 2000, 1, AllowGravity: false),
        new("↓  cădere accelerată", DemoAction.SoftDrop, 800, 1, AllowGravity: false),
        new("↓  cădere accelerată", DemoAction.SoftDrop, 800, 1, AllowGravity: false),
        new("↓  cădere accelerată", DemoAction.SoftDrop, 800, 1, AllowGravity: false),
        new("↓  cădere accelerată", DemoAction.SoftDrop, 1400, 1, AllowGravity: false),

        new("Cu C păstrezi piesa (HOLD)", DemoAction.None, 2200, 1, AllowGravity: false),
        new("C  — piesa trece în panoul HOLD", DemoAction.Hold, 2800, 1, AllowGravity: false),

        new("Cu Spațiu piesa cade imediat", DemoAction.None, 2200, 1, AllowGravity: false),
        new("Spațiu  — cădere instantanee", DemoAction.HardDrop, 2000, 1, AllowGravity: false),

        new("Piesa nouă: o coborâm ca să o vezi", DemoAction.BringIntoView, 600, 1, AllowGravity: false),
        new("Mută…", DemoAction.MoveLeft, 1100, 1, AllowGravity: false),
        new("…rotește…", DemoAction.RotateClockwise, 1600, 1, AllowGravity: false),
        new("…și fixează cu Spațiu", DemoAction.HardDrop, 2000, 1, AllowGravity: false),

        new("P / Esc = pauză   ·   F11 = ecran complet", DemoAction.None, 3000, 1, AllowGravity: false),
    ];

    private readonly record struct DemoBeat(
        string Caption,
        DemoAction Action,
        double HoldMs,
        int Repeat,
        bool AllowGravity);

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
    }
}
