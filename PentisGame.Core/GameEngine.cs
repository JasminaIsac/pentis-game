namespace PentisGame.Core;

/// <summary>
/// Motorul partidei: stări, gravitație, comenzi și evenimente. Fără dependențe UI.
/// </summary>
public sealed class GameEngine
{
    private static readonly (int Dx, int Dy)[] WallKicks =
    [
        (-1, 0),
        (1, 0),
        (-2, 0),
        (2, 0),
        (0, -1),
    ];

    private readonly Random _random;
    private readonly PieceFactory _factory;
    private double _gravityAccumulator;
    private Pentomino? _currentPiece;
    private IReadOnlyList<int> _clearingRows = Array.Empty<int>();
    private double _lineClearRemainingMs;
    private bool _arrowUsedThisPiece;
    private bool _hardDropThisLock;

    /// <summary>
    /// Creează motorul. Testele pot injecta un <see cref="Random"/> cu seed fix.
    /// </summary>
    public GameEngine(
        Random? random = null,
        int boardWidth = GameConstants.BoardWidth,
        int boardHeight = GameConstants.BoardHeight)
    {
        _random = random ?? Random.Shared;
        Board = new Board(boardWidth, boardHeight);
        Score = new ScoreManager();
        _factory = new PieceFactory(_random);
        State = GameState.Menu;
    }

    /// <summary>Puțul partidei.</summary>
    public Board Board { get; }

    /// <summary>Scorul, nivelul și viteza.</summary>
    public ScoreManager Score { get; }

    /// <summary>Starea curentă a partidei.</summary>
    public GameState State { get; private set; }

    /// <summary>Piesa activă; null înainte de StartNewGame.</summary>
    public Pentomino? CurrentPiece => _currentPiece;

    /// <summary>Tipul piesei din Hold, dacă există.</summary>
    public PentominoType? HeldPiece { get; private set; }

    /// <summary>True cât timp Hold este permis pentru piesa curentă.</summary>
    public bool CanHold { get; private set; } = true;

    /// <summary>True cât timp rulează animația de eliminare a liniilor.</summary>
    public bool IsClearingLines => _clearingRows.Count > 0;

    /// <summary>Rândurile evidențiate în timpul animației de clear (indici absoluți pe tablă).</summary>
    public IReadOnlyList<int> ClearingRows => _clearingRows;

    /// <summary>Progresul animației de clear, 0 = început, 1 = gata.</summary>
    public float LineClearProgress =>
        IsClearingLines
            ? (float)Math.Clamp(1.0 - (_lineClearRemainingMs / GameConstants.LineClearFlashMs), 0, 1)
            : 0f;

    /// <summary>Ridicat imediat înainte de fixarea piesei (pentru SFX precoce).</summary>
    public event Action? PieceLocking;

    /// <summary>Ridicat după fixarea unei piese în puț.</summary>
    public event Action? PieceLocked;

    /// <summary>Ridicat când se elimină linii (după animație).</summary>
    public event Action<int>? LinesCleared;

    /// <summary>Ridicat când scorul se schimbă.</summary>
    public event Action? ScoreChanged
    {
        add => Score.ScoreChanged += value;
        remove => Score.ScoreChanged -= value;
    }

    /// <summary>Ridicat când nivelul se schimbă.</summary>
    public event Action? LevelChanged
    {
        add => Score.LevelChanged += value;
        remove => Score.LevelChanged -= value;
    }

    /// <summary>Ridicat la sfârșitul partidei.</summary>
    public event Action? GameOver;

    /// <summary>Ridicat la orice schimbare de stare.</summary>
    public event Action? StateChanged;

    /// <summary>Următoarele tipuri din sac, fără extragere.</summary>
    public IReadOnlyList<PentominoType> PeekNext(int count = 1) => _factory.Peek(count);

    /// <summary>
    /// Pornește o partidă nouă.
    /// <paramref name="startLevel"/> setează viteza inițială;
    /// <paramref name="boardFillPercent"/> umple tabla (0–75% din aria vizibilă).
    /// </summary>
    public void StartNewGame(
        int startLevel = GameConstants.StartLevelMin,
        int boardFillPercent = 0)
    {
        Board.Clear();
        Score.Reset(startLevel);
        _factory.Reset();
        HeldPiece = null;
        CanHold = true;
        _gravityAccumulator = 0;
        ClearLineClearState();
        StartingBoardSeeder.Seed(Board, boardFillPercent, _random);
        SetState(GameState.Playing);
        SpawnNextPiece();
    }

    /// <summary>
    /// Capturează starea curentă pentru salvare.
    /// </summary>
    public GameSnapshot CreateSnapshot()
    {
        if (IsClearingLines)
        {
            CompleteLineClear();
        }

        // Asigură că sacul are tipuri pe care să le salvăm.
        _ = PeekNext(1);

        return new GameSnapshot
        {
            Score = Score.Score,
            Level = Score.Level,
            TotalLines = Score.TotalLines,
            StartLevel = Score.StartLevel,
            BoardWidth = Board.Width,
            BoardHeight = Board.VisibleHeight,
            Cells = Board.ExportCells(),
            CurrentType = _currentPiece?.Type,
            CurrentX = _currentPiece?.X ?? 0,
            CurrentY = _currentPiece?.Y ?? 0,
            CurrentRotation = _currentPiece?.Rotation ?? 0,
            HeldPiece = HeldPiece,
            CanHold = CanHold,
            Bag = _factory.SnapshotQueue(),
            IsGameOver = State == GameState.GameOver,
        };
    }

    /// <summary>
    /// Restaurează o partidă salvată. Dimensiunea puțului trebuie să coincidă.
    /// </summary>
    public void RestoreSnapshot(GameSnapshot snapshot)
    {
        if (snapshot.BoardWidth != Board.Width || snapshot.BoardHeight != Board.VisibleHeight)
        {
            throw new ArgumentException("Dimensiunea tablei din salvare nu corespunde motorului.");
        }

        Board.ImportCells(snapshot.Cells);
        Score.Restore(snapshot.Score, snapshot.Level, snapshot.TotalLines, snapshot.StartLevel);
        _factory.RestoreQueue(snapshot.Bag);
        HeldPiece = snapshot.HeldPiece;
        CanHold = snapshot.CanHold;
        _gravityAccumulator = 0;
        ResetPieceInputFlags();
        ClearLineClearState();

        if (snapshot.CurrentType is { } type)
        {
            var piece = new Pentomino(type, snapshot.CurrentX, snapshot.CurrentY);
            for (var i = 0; i < snapshot.CurrentRotation % 4; i++)
            {
                piece.RotateClockwise();
            }

            _currentPiece = piece;
        }
        else
        {
            _currentPiece = null;
        }

        SetState(snapshot.IsGameOver ? GameState.GameOver : GameState.Playing);
    }

    /// <summary>Pune partida pe pauză.</summary>
    public void Pause()
    {
        if (State == GameState.Playing)
        {
            SetState(GameState.Paused);
        }
    }

    /// <summary>Reia partida din pauză.</summary>
    public void Resume()
    {
        if (State == GameState.Paused)
        {
            SetState(GameState.Playing);
        }
    }

    /// <summary>Comută între Playing și Paused.</summary>
    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            Pause();
        }
        else if (State == GameState.Paused)
        {
            Resume();
        }
    }

    /// <summary>
    /// Avansul timpului: animația de clear, apoi gravitația (doar Playing).
    /// </summary>
    public void Update(double elapsedMs)
    {
        if (State != GameState.Playing)
        {
            return;
        }

        if (IsClearingLines)
        {
            _lineClearRemainingMs -= elapsedMs;
            if (_lineClearRemainingMs <= 0)
            {
                CompleteLineClear();
            }

            return;
        }

        if (_currentPiece is null)
        {
            return;
        }

        _gravityAccumulator += elapsedMs;
        while (State == GameState.Playing && !IsClearingLines && _gravityAccumulator >= Score.DropIntervalMs)
        {
            _gravityAccumulator -= Score.DropIntervalMs;
            if (!TryMove(0, 1))
            {
                LockCurrentPiece();
                break;
            }
        }
    }

    /// <summary>Mută piesa o celulă la stânga, dacă este posibil.</summary>
    public bool MoveLeft()
    {
        if (!IsPlaying || !TryMove(-1, 0))
        {
            return false;
        }

        _arrowUsedThisPiece = true;
        return true;
    }

    /// <summary>Mută piesa o celulă la dreapta, dacă este posibil.</summary>
    public bool MoveRight()
    {
        if (!IsPlaying || !TryMove(1, 0))
        {
            return false;
        }

        _arrowUsedThisPiece = true;
        return true;
    }

    /// <summary>Rotește în sens orar, cu wall kick dacă e nevoie.</summary>
    public bool RotateClockwise() => IsPlaying && TryRotate(clockwise: true);

    /// <summary>Rotește în sens antiorar, cu wall kick dacă e nevoie.</summary>
    public bool RotateCounterClockwise() => IsPlaying && TryRotate(clockwise: false);

    /// <summary>
    /// Soft drop: o celulă în jos. Marchează săgeata (bonus +1 la plasare, fără Spațiu).
    /// </summary>
    public void SoftDrop()
    {
        if (!IsPlaying || _currentPiece is null)
        {
            return;
        }

        if (TryMove(0, 1))
        {
            _arrowUsedThisPiece = true;
            _gravityAccumulator = 0;
        }
        else
        {
            LockCurrentPiece();
        }
    }

    /// <summary>
    /// Hard drop: coboară până la aterizare, apoi fixează cu bonus Spațiu (+2).
    /// </summary>
    public void HardDrop()
    {
        if (!IsPlaying || _currentPiece is null)
        {
            return;
        }

        var fromY = _currentPiece.Y;
        var landing = GetDropPosition(_currentPiece);
        var cells = landing.Y - fromY;
        _currentPiece.Move(0, cells);
        _hardDropThisLock = true;
        LockCurrentPiece();
    }

    /// <summary>
    /// Înlocuiește piesa curentă (tutorial Demo): tip, coloană și rotații date.
    /// </summary>
    public bool DemoSpawnPiece(PentominoType type, int x, int rotations = 0)
    {
        if (State != GameState.Playing)
        {
            return false;
        }

        if (IsClearingLines)
        {
            CompleteLineClear();
        }

        var piece = new Pentomino(type, x, 0);
        for (var i = 0; i < rotations % 4; i++)
        {
            piece.RotateClockwise();
        }

        if (!Board.IsValidPosition(piece))
        {
            return false;
        }

        _currentPiece = piece;
        _gravityAccumulator = 0;
        ResetPieceInputFlags();
        return true;
    }

    /// <summary>
    /// Hold: reține piesa curentă și aduce piesa reținută sau următoarea din sac.
    /// </summary>
    public void Hold()
    {
        if (!IsPlaying || _currentPiece is null || !CanHold)
        {
            return;
        }

        var currentType = _currentPiece.Type;
        var candidate = HeldPiece is null
            ? _factory.Create(_factory.GetNext(), Board.Width)
            : _factory.Create(HeldPiece.Value, Board.Width);

        if (!Board.IsValidPosition(candidate))
        {
            return;
        }

        HeldPiece = currentType;
        _currentPiece = candidate;
        CanHold = false;
        _gravityAccumulator = 0;
        ResetPieceInputFlags();
    }

    /// <summary>
    /// Poziția de aterizare a piesei; nu modifică piesa și nu scrie în puț.
    /// </summary>
    public Pentomino GetDropPosition(Pentomino piece)
    {
        var clone = piece.Clone();
        while (true)
        {
            clone.Move(0, 1);
            if (!Board.IsValidPosition(clone))
            {
                clone.Move(0, -1);
                return clone;
            }
        }
    }

    private bool IsPlaying => State == GameState.Playing && _currentPiece is not null;

    private bool TryMove(int dx, int dy)
    {
        if (_currentPiece is null)
        {
            return false;
        }

        var clone = _currentPiece.Clone();
        clone.Move(dx, dy);
        if (!Board.IsValidPosition(clone))
        {
            return false;
        }

        _currentPiece.Move(dx, dy);
        return true;
    }

    private bool TryRotate(bool clockwise)
    {
        if (_currentPiece is null)
        {
            return false;
        }

        var clone = _currentPiece.Clone();
        if (clockwise)
        {
            clone.RotateClockwise();
        }
        else
        {
            clone.RotateCounterClockwise();
        }

        if (Board.IsValidPosition(clone))
        {
            ApplyRotation(clockwise, 0, 0);
            return true;
        }

        foreach (var (dx, dy) in WallKicks)
        {
            var kicked = clone.Clone();
            kicked.Move(dx, dy);
            if (Board.IsValidPosition(kicked))
            {
                ApplyRotation(clockwise, dx, dy);
                return true;
            }
        }

        return false;
    }

    private void ApplyRotation(bool clockwise, int dx, int dy)
    {
        if (_currentPiece is null)
        {
            return;
        }

        if (clockwise)
        {
            _currentPiece.RotateClockwise();
        }
        else
        {
            _currentPiece.RotateCounterClockwise();
        }

        if (dx != 0 || dy != 0)
        {
            _currentPiece.Move(dx, dy);
        }
    }

    private void LockCurrentPiece()
    {
        if (_currentPiece is null)
        {
            return;
        }

        // SFX înainte de scrierea pe tablă — se aude puțin mai devreme.
        PieceLocking?.Invoke();

        Board.LockPiece(_currentPiece);
        Score.AddPiecePlaced();
        if (_hardDropThisLock)
        {
            Score.AddHardDrop();
        }
        else if (_arrowUsedThisPiece)
        {
            Score.AddArrowBonus();
        }

        ResetPieceInputFlags();
        PieceLocked?.Invoke();
        _currentPiece = null;
        _gravityAccumulator = 0;

        var fullRows = Board.FindFullRows();
        if (fullRows.Count > 0)
        {
            _clearingRows = fullRows;
            _lineClearRemainingMs = GameConstants.LineClearFlashMs;
            return;
        }

        CanHold = true;
        SpawnNextPiece();
    }

    private void ResetPieceInputFlags()
    {
        _arrowUsedThisPiece = false;
        _hardDropThisLock = false;
    }

    private void CompleteLineClear()
    {
        var rows = _clearingRows;
        ClearLineClearState();
        if (rows.Count == 0)
        {
            return;
        }

        Board.ClearRows(rows);
        var scoredLines = Math.Min(rows.Count, 5);
        Score.AddLineClear(scoredLines);
        LinesCleared?.Invoke(scoredLines);
        CanHold = true;
        SpawnNextPiece();
    }

    private void ClearLineClearState()
    {
        _clearingRows = Array.Empty<int>();
        _lineClearRemainingMs = 0;
    }

    private void SpawnNextPiece()
    {
        var next = _factory.Create(_factory.GetNext(), Board.Width);
        if (!Board.IsValidPosition(next))
        {
            _currentPiece = next;
            SetState(GameState.GameOver);
            GameOver?.Invoke();
            return;
        }

        _currentPiece = next;
        _gravityAccumulator = 0;
        ResetPieceInputFlags();
    }

    private void SetState(GameState state)
    {
        if (State == state)
        {
            return;
        }

        State = state;
        StateChanged?.Invoke();
    }
}
