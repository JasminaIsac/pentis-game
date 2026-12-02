namespace PentisGame.Core;

/// <summary>
/// Umple puțul la începutul partidei în funcție de nivelul de greutate:
/// piesele cad de jos în sus (ca un hard drop), aleatoriu pe orizontală,
/// preferabil lipite de cele deja așezate.
/// </summary>
public static class StartingBoardSeeder
{
    /// <summary>
    /// Numărul de piese pre-așezate: crește cu nivelul și cu aria tablei
    /// (față de tabla de referință 10×20), ca greutatea să fie comparabilă.
    /// </summary>
    public static int PieceCountForLevel(
        int difficultyLevel,
        int boardWidth = GameConstants.BoardWidth,
        int boardHeight = GameConstants.BoardHeight)
    {
        var level = Math.Clamp(difficultyLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        var baseCount = level - 1;
        if (baseCount <= 0)
        {
            return 0;
        }

        var width = Math.Clamp(boardWidth, GameConstants.BoardWidth, GameConstants.MaxBoardWidth);
        var height = Math.Clamp(boardHeight, GameConstants.BoardHeight, GameConstants.MaxBoardHeight);
        var refArea = GameConstants.BoardWidth * GameConstants.BoardHeight;
        var area = width * height;
        var scaled = baseCount * (area / (double)refArea);
        return Math.Max(1, (int)Math.Round(scaled));
    }

    /// <summary>
    /// Scrie piesele de start în puț. Nu acordă scor; liniile complete accidentale se curăță.
    /// </summary>
    public static void Seed(Board board, int difficultyLevel, Random random)
    {
        var count = PieceCountForLevel(difficultyLevel, board.Width, board.VisibleHeight);
        if (count <= 0)
        {
            return;
        }

        var occupied = new HashSet<(int X, int Y)>();
        var types = Enum.GetValues<PentominoType>();
        Shuffle(types, random);

        // Nu urcăm în zona de spawn.
        var spawnSafeMinY = GameConstants.HiddenRows + 4;

        for (var i = 0; i < count; i++)
        {
            var placed = false;
            for (var t = 0; t < types.Length && !placed; t++)
            {
                placed = TryPlacePieceBottomUp(
                    board,
                    types[(i + t) % types.Length],
                    occupied,
                    spawnSafeMinY,
                    preferAdjacent: i > 0,
                    random);
            }
        }

        board.ClearFullLines();
    }

    private static bool TryPlacePieceBottomUp(
        Board board,
        PentominoType type,
        HashSet<(int X, int Y)> occupied,
        int spawnSafeMinY,
        bool preferAdjacent,
        Random random)
    {
        var size = PentominoCatalog.GetSize(type);
        var maxX = Math.Max(0, board.Width - size);
        var all = new List<(Pentomino Piece, int BottomY)>();

        for (var rotation = 0; rotation < 4; rotation++)
        {
            for (var x = 0; x <= maxX; x++)
            {
                var dropped = DropToRest(board, type, x, rotation);
                if (dropped is null)
                {
                    continue;
                }

                var cells = dropped.GetCells();
                if (cells.Any(c => c.Y < spawnSafeMinY) || WouldFillAnyRow(board, dropped))
                {
                    continue;
                }

                var bottomY = cells.Max(c => c.Y);
                all.Add((dropped, bottomY));
            }
        }

        if (all.Count == 0)
        {
            return false;
        }

        IEnumerable<(Pentomino Piece, int BottomY)> pool = all;
        if (preferAdjacent)
        {
            var adjacent = all
                .Where(c => IsAdjacentToOccupied(c.Piece.GetCells(), occupied))
                .ToList();
            if (adjacent.Count > 0)
            {
                pool = adjacent;
            }
        }

        // Preferă piesele cât mai jos (BottomY mare).
        var maxBottom = pool.Max(c => c.BottomY);
        var bottomMost = pool.Where(c => c.BottomY >= maxBottom - 1).ToList();
        var pick = bottomMost[random.Next(bottomMost.Count)];

        board.LockPiece(pick.Piece);
        foreach (var cell in pick.Piece.GetCells())
        {
            occupied.Add(cell);
        }

        return true;
    }

    /// <summary>
    /// Plasează piesa cât mai sus e nevoie, apoi o coboară până se sprijină pe podea / pe alte piese.
    /// </summary>
    private static Pentomino? DropToRest(Board board, PentominoType type, int x, int rotations)
    {
        var piece = new Pentomino(type, x, 0);
        for (var r = 0; r < rotations; r++)
        {
            piece.RotateClockwise();
        }

        // Caută primul Y de unde piesa e validă, apoi coboară.
        var foundStart = false;
        for (var y = 0; y < board.TotalRows; y++)
        {
            var probe = piece.Clone();
            probe.Move(0, y - probe.Y);
            if (!board.IsValidPosition(probe))
            {
                continue;
            }

            piece = probe;
            foundStart = true;
            break;
        }

        if (!foundStart)
        {
            return null;
        }

        while (true)
        {
            var next = piece.Clone();
            next.Move(0, 1);
            if (!board.IsValidPosition(next))
            {
                break;
            }

            piece = next;
        }

        return piece;
    }

    private static bool IsAdjacentToOccupied(
        IReadOnlyList<(int X, int Y)> cells,
        HashSet<(int X, int Y)> occupied)
    {
        foreach (var (x, y) in cells)
        {
            if (occupied.Contains((x - 1, y)) ||
                occupied.Contains((x + 1, y)) ||
                occupied.Contains((x, y - 1)) ||
                occupied.Contains((x, y + 1)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool WouldFillAnyRow(Board board, Pentomino piece)
    {
        var touchedRows = new HashSet<int>();
        foreach (var (_, y) in piece.GetCells())
        {
            touchedRows.Add(y);
        }

        foreach (var row in touchedRows)
        {
            var empty = 0;
            for (var col = 0; col < board.Width; col++)
            {
                if (board.IsCellFree(col, row))
                {
                    empty++;
                }
            }

            var covered = 0;
            foreach (var (_, y) in piece.GetCells())
            {
                if (y == row)
                {
                    covered++;
                }
            }

            if (empty > 0 && empty == covered)
            {
                return true;
            }
        }

        return false;
    }

    private static void Shuffle<T>(T[] values, Random random)
    {
        for (var i = values.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
