namespace PentisGame.Core;

/// <summary>
/// Puțul de joc: lățime și înălțime configurabile, plus rânduri ascunse.
/// </summary>
public sealed class Board
{
    private readonly int[,] _cells;
    private readonly int[,] _pieceIds;
    private int _nextPieceId = 1;

    /// <summary>
    /// Creează un puț cu dimensiunile implicite din <see cref="GameConstants"/>.
    /// </summary>
    public Board()
        : this(GameConstants.BoardWidth, GameConstants.BoardHeight)
    {
    }

    /// <summary>
    /// Creează un puț cu dimensiunile date (clampate în intervalul permis).
    /// </summary>
    public Board(int width, int height)
    {
        Width = Math.Clamp(width, GameConstants.BoardWidth, GameConstants.MaxBoardWidth);
        VisibleHeight = Math.Clamp(height, GameConstants.BoardHeight, GameConstants.MaxBoardHeight);
        var rows = VisibleHeight + GameConstants.HiddenRows;
        _cells = new int[rows, Width];
        _pieceIds = new int[rows, Width];
    }

    /// <summary>Numărul de coloane.</summary>
    public int Width { get; }

    /// <summary>Numărul de rânduri vizibile.</summary>
    public int VisibleHeight { get; }

    /// <summary>Numărul total de rânduri, inclusiv cele ascunse.</summary>
    public int TotalRows => VisibleHeight + GameConstants.HiddenRows;

    /// <summary>Adevărat dacă (x, y) este în interiorul grilei.</summary>
    public bool IsInside(int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < TotalRows;

    /// <summary>Celula este în interior și liberă (valoarea 0).</summary>
    public bool IsCellFree(int x, int y) =>
        IsInside(x, y) && _cells[y, x] == PentominoCatalog.EmptyCell;

    /// <summary>
    /// Poziția este validă când toate celulele ocupate stau în puț și pe locuri libere.
    /// </summary>
    public bool IsValidPosition(Pentomino piece)
    {
        foreach (var (x, y) in piece.GetCells())
        {
            if (!IsCellFree(x, y))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Scrie identificatorul piesei în celulele ocupate. Se apelează doar pentru o poziție validă.
    /// </summary>
    public void LockPiece(Pentomino piece)
    {
        var colorId = PentominoCatalog.GetColorId(piece.Type);
        var pieceId = _nextPieceId++;
        foreach (var (x, y) in piece.GetCells())
        {
            _cells[y, x] = colorId;
            _pieceIds[y, x] = pieceId;
        }
    }

    /// <summary>
    /// Scrie o formă arbitrară (ex. Ajutor) în celule libere. Nu validează din nou.
    /// </summary>
    public void LockCells(IReadOnlyList<(int X, int Y)> cells, int colorId)
    {
        if (cells.Count == 0)
        {
            return;
        }

        var pieceId = _nextPieceId++;
        foreach (var (x, y) in cells)
        {
            _cells[y, x] = colorId;
            _pieceIds[y, x] = pieceId;
        }
    }

    /// <summary>Valoarea din grilă, pentru desenare și teste.</summary>
    public int GetCell(int x, int y) => _cells[y, x];

    /// <summary>Scrie o valoare în grilă. Folosit de teste pentru aranjamente controlate.</summary>
    internal void SetCell(int x, int y, int value) =>
        SetCell(x, y, value, value == PentominoCatalog.EmptyCell ? 0 : _nextPieceId++);

    /// <summary>Scrie culoare + id piesă (același id = aceeași figură rigidă).</summary>
    internal void SetCell(int x, int y, int value, int pieceId)
    {
        _cells[y, x] = value;
        _pieceIds[y, x] = value == PentominoCatalog.EmptyCell ? 0 : pieceId;
        if (pieceId >= _nextPieceId)
        {
            _nextPieceId = pieceId + 1;
        }
    }

    /// <summary>Exportă toate celulele, pe rânduri (row-major).</summary>
    public int[] ExportCells()
    {
        var result = new int[TotalRows * Width];
        for (var y = 0; y < TotalRows; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                result[y * Width + x] = _cells[y, x];
            }
        }

        return result;
    }

    /// <summary>Importă celulele exportate cu <see cref="ExportCells"/>.</summary>
    public void ImportCells(int[] cells)
    {
        if (cells.Length != TotalRows * Width)
        {
            throw new ArgumentException("Dimensiunea buffer-ului nu corespunde puțului.", nameof(cells));
        }

        for (var y = 0; y < TotalRows; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                _cells[y, x] = cells[y * Width + x];
                _pieceIds[y, x] = 0;
            }
        }

        RebuildPieceIdsFromColors();
    }

    /// <summary>Toate celulele redevin libere.</summary>
    public void Clear()
    {
        Array.Clear(_cells);
        Array.Clear(_pieceIds);
        _nextPieceId = 1;
    }

    /// <summary>Indicii rândurilor în care toate celulele sunt ocupate.</summary>
    public IReadOnlyList<int> FindFullRows()
    {
        var rows = new List<int>();
        for (var row = 0; row < TotalRows; row++)
        {
            var full = true;
            for (var col = 0; col < Width; col++)
            {
                if (_cells[row, col] == PentominoCatalog.EmptyCell)
                {
                    full = false;
                    break;
                }
            }

            if (full)
            {
                rows.Add(row);
            }
        }

        return rows;
    }

    /// <summary>
    /// Șterge rândurile primite, coboară pe rânduri, apoi lasă fiecare figură
    /// (acelasi lock) să cadă integral cât încape în goluri — o singură trecere.
    /// </summary>
    public void ClearRows(IReadOnlyList<int> rows)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var toClear = new HashSet<int>(rows);
        var nextCells = new int[TotalRows, Width];
        var nextIds = new int[TotalRows, Width];
        var writeRow = TotalRows - 1;

        for (var readRow = TotalRows - 1; readRow >= 0; readRow--)
        {
            if (toClear.Contains(readRow))
            {
                continue;
            }

            for (var col = 0; col < Width; col++)
            {
                nextCells[writeRow, col] = _cells[readRow, col];
                nextIds[writeRow, col] = _pieceIds[readRow, col];
            }

            writeRow--;
        }

        Array.Copy(nextCells, _cells, nextCells.Length);
        Array.Copy(nextIds, _pieceIds, nextIds.Length);

        SettleFloatingPieces();
    }

    /// <summary>
    /// Găsește și elimină liniile complete. Întoarce numărul de linii.
    /// </summary>
    public int ClearFullLines()
    {
        var cleared = 0;
        var fullRows = FindFullRows();
        while (fullRows.Count > 0)
        {
            ClearRows(fullRows);
            cleared += fullRows.Count;
            fullRows = FindFullRows();
        }

        return cleared;
    }

    private void RebuildPieceIdsFromColors()
    {
        Array.Clear(_pieceIds);
        _nextPieceId = 1;
        var visited = new bool[TotalRows, Width];

        for (var y = 0; y < TotalRows; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (visited[y, x] || _cells[y, x] == PentominoCatalog.EmptyCell)
                {
                    continue;
                }

                var color = _cells[y, x];
                var id = _nextPieceId++;
                Flood(x, y, color, id, visited);
            }
        }
    }

    private void Flood(int startX, int startY, int color, int id, bool[,] visited)
    {
        var stack = new Stack<(int X, int Y)>();
        stack.Push((startX, startY));
        visited[startY, startX] = true;

        while (stack.Count > 0)
        {
            var (cx, cy) = stack.Pop();
            _pieceIds[cy, cx] = id;

            Try(cx + 1, cy);
            Try(cx - 1, cy);
            Try(cx, cy + 1);
            Try(cx, cy - 1);

            void Try(int nx, int ny)
            {
                if (!IsInside(nx, ny) || visited[ny, nx] || _cells[ny, nx] != color)
                {
                    return;
                }

                visited[ny, nx] = true;
                stack.Push((nx, ny));
            }
        }
    }

    /// <summary>
    /// Fiecare piesă (același pieceId) cade ca un tot, cât permite spațiul.
    /// </summary>
    private void SettleFloatingPieces()
    {
        var pieces = FindPiecesById();
        pieces.Sort((a, b) => b.MaxY.CompareTo(a.MaxY));

        foreach (var piece in pieces)
        {
            DropPiece(piece);
        }
    }

    private readonly record struct Cell(int X, int Y, int Color, int PieceId);

    private sealed class PieceGroup
    {
        public List<Cell> Cells { get; } = [];
        public int MaxY { get; set; }
    }

    private List<PieceGroup> FindPiecesById()
    {
        var visited = new bool[TotalRows, Width];
        var result = new List<PieceGroup>();

        for (var y = 0; y < TotalRows; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (visited[y, x] || _cells[y, x] == PentominoCatalog.EmptyCell)
                {
                    continue;
                }

                var pieceId = _pieceIds[y, x];
                var group = new PieceGroup();
                var stack = new Stack<(int X, int Y)>();
                stack.Push((x, y));
                visited[y, x] = true;

                while (stack.Count > 0)
                {
                    var (cx, cy) = stack.Pop();
                    group.Cells.Add(new Cell(cx, cy, _cells[cy, cx], pieceId));
                    if (cy > group.MaxY)
                    {
                        group.MaxY = cy;
                    }

                    Try(cx + 1, cy);
                    Try(cx - 1, cy);
                    Try(cx, cy + 1);
                    Try(cx, cy - 1);

                    void Try(int nx, int ny)
                    {
                        if (!IsInside(nx, ny) || visited[ny, nx] || _cells[ny, nx] == PentominoCatalog.EmptyCell)
                        {
                            return;
                        }

                        if (pieceId != 0)
                        {
                            if (_pieceIds[ny, nx] != pieceId)
                            {
                                return;
                            }
                        }
                        else if (_cells[ny, nx] != _cells[cy, cx])
                        {
                            return;
                        }

                        visited[ny, nx] = true;
                        stack.Push((nx, ny));
                    }
                }

                result.Add(group);
            }
        }

        return result;
    }

    private void DropPiece(PieceGroup piece)
    {
        if (piece.Cells.Count == 0)
        {
            return;
        }

        var self = new HashSet<(int X, int Y)>(piece.Cells.Count);
        foreach (var cell in piece.Cells)
        {
            self.Add((cell.X, cell.Y));
        }

        var drop = 0;
        var limit = TotalRows;
        while (drop < limit && CanShift(piece.Cells, self, drop + 1))
        {
            drop++;
        }

        if (drop == 0)
        {
            return;
        }

        foreach (var cell in piece.Cells)
        {
            _cells[cell.Y, cell.X] = PentominoCatalog.EmptyCell;
            _pieceIds[cell.Y, cell.X] = 0;
        }

        foreach (var cell in piece.Cells)
        {
            _cells[cell.Y + drop, cell.X] = cell.Color;
            _pieceIds[cell.Y + drop, cell.X] = cell.PieceId;
        }
    }

    private bool CanShift(List<Cell> cells, HashSet<(int X, int Y)> self, int dy)
    {
        foreach (var cell in cells)
        {
            var nx = cell.X;
            var ny = cell.Y + dy;
            if (!IsInside(nx, ny))
            {
                return false;
            }

            if (self.Contains((nx, ny)))
            {
                continue;
            }

            if (_cells[ny, nx] != PentominoCatalog.EmptyCell)
            {
                return false;
            }
        }

        return true;
    }
}
