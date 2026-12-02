namespace PentisGame.Core;

/// <summary>
/// Puțul de joc: lățime și înălțime configurabile, plus rânduri ascunse.
/// </summary>
public sealed class Board
{
    private readonly int[,] _cells;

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
        _cells = new int[VisibleHeight + GameConstants.HiddenRows, Width];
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
        foreach (var (x, y) in piece.GetCells())
        {
            _cells[y, x] = colorId;
        }
    }

    /// <summary>Valoarea din grilă, pentru desenare și teste.</summary>
    public int GetCell(int x, int y) => _cells[y, x];

    /// <summary>Scrie o valoare în grilă. Folosit de teste pentru aranjamente controlate.</summary>
    internal void SetCell(int x, int y, int value) => _cells[y, x] = value;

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
            }
        }
    }

    /// <summary>Toate celulele redevin libere.</summary>
    public void Clear() => Array.Clear(_cells);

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
    /// Șterge rândurile primite și coboară conținutul de deasupra, păstrând ordinea.
    /// </summary>
    public void ClearRows(IReadOnlyList<int> rows)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var toClear = new HashSet<int>(rows);
        var next = new int[TotalRows, Width];
        var writeRow = TotalRows - 1;

        for (var readRow = TotalRows - 1; readRow >= 0; readRow--)
        {
            if (toClear.Contains(readRow))
            {
                continue;
            }

            for (var col = 0; col < Width; col++)
            {
                next[writeRow, col] = _cells[readRow, col];
            }

            writeRow--;
        }

        Array.Copy(next, _cells, next.Length);
    }

    /// <summary>
    /// Găsește și elimină liniile complete. Întoarce numărul de linii.
    /// </summary>
    public int ClearFullLines()
    {
        var fullRows = FindFullRows();
        ClearRows(fullRows);
        return fullRows.Count;
    }
}
