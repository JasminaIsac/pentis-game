namespace PentisGame.Core;

/// <summary>
/// Umple puțul la începutul partidei până la un procent din <em>înălțimea</em> vizibilă.
/// 50% pe o tablă 10×20 ≈ jumătatea de jos a tablei; pe 16×32 tot ~50% din înălțime.
/// </summary>
public static class StartingBoardSeeder
{
    /// <summary>
    /// Câte rânduri de la bază trebuie acoperite: <paramref name="fillPercent"/> din înălțimea vizibilă.
    /// </summary>
    public static int TargetFillRows(
        int fillPercent,
        int boardHeight = GameConstants.BoardHeight)
    {
        var percent = ClampFillPercent(fillPercent);
        if (percent <= 0)
        {
            return 0;
        }

        var height = Math.Clamp(boardHeight, GameConstants.BoardHeight, GameConstants.MaxBoardHeight);
        return Math.Max(1, (int)Math.Round(height * (percent / 100.0)));
    }

    /// <summary>
    /// Toleranța pe înălțime (± câteva procente din tabla vizibilă).
    /// </summary>
    public static int FillHeightTolerance(int boardHeight = GameConstants.BoardHeight)
    {
        var height = Math.Clamp(boardHeight, GameConstants.BoardHeight, GameConstants.MaxBoardHeight);
        return Math.Max(1, (int)Math.Round(height * 0.05));
    }

    /// <summary>
    /// Înălțimea curentă a grămezii, măsurată de la baza tablei (în rânduri).
    /// </summary>
    public static int MeasureFillHeight(Board board)
    {
        var bottom = board.TotalRows - 1;
        var top = bottom + 1;
        var found = false;
        for (var y = 0; y <= bottom; y++)
        {
            for (var x = 0; x < board.Width; x++)
            {
                if (board.GetCell(x, y) != PentominoCatalog.EmptyCell)
                {
                    top = y;
                    found = true;
                    break;
                }
            }

            if (found)
            {
                break;
            }
        }

        return found ? bottom - top + 1 : 0;
    }

    /// <summary>
    /// Scrie piese de jos în sus până când înălțimea grămezii e ~procentul cerut (± toleranță).
    /// </summary>
    public static void Seed(Board board, int fillPercent, Random random)
    {
        var targetRows = TargetFillRows(fillPercent, board.VisibleHeight);
        if (targetRows <= 0)
        {
            return;
        }

        var tolerance = FillHeightTolerance(board.VisibleHeight);
        var maxHeight = targetRows + tolerance;
        var minAcceptable = Math.Max(1, targetRows - tolerance);

        // Cel mai înalt Y permis (Y mic = spre sus): baza − maxHeight + 1.
        var bottom = board.TotalRows - 1;
        var minAllowedY = bottom - maxHeight + 1;
        var spawnSafeMinY = GameConstants.HiddenRows + 4;
        minAllowedY = Math.Max(minAllowedY, spawnSafeMinY);

        var occupied = new HashSet<(int X, int Y)>();
        var types = Enum.GetValues<PentominoType>();
        Shuffle(types, random);

        var maxAttempts = Math.Max(60, targetRows * board.Width);
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (MeasureFillHeight(board) >= minAcceptable)
            {
                break;
            }

            var placed = false;
            for (var t = 0; t < types.Length && !placed; t++)
            {
                placed = TryPlacePieceBottomUp(
                    board,
                    types[(attempt + t) % types.Length],
                    occupied,
                    minAllowedY,
                    preferAdjacent: occupied.Count > 0,
                    random);
            }

            if (!placed)
            {
                break;
            }
        }

        board.ClearFullLines();
    }

    /// <summary>Normalizează procentul la una din valorile permise (0–75).</summary>
    public static int ClampFillPercent(int fillPercent)
    {
        if (fillPercent <= 0)
        {
            return 0;
        }

        var best = GameConstants.BoardFillPercentOptions[0];
        var bestDistance = int.MaxValue;
        foreach (var option in GameConstants.BoardFillPercentOptions)
        {
            var distance = Math.Abs(option - fillPercent);
            if (distance < bestDistance)
            {
                best = option;
                bestDistance = distance;
            }
        }

        return Math.Min(best, GameConstants.MaxBoardFillPercent);
    }

    private static bool TryPlacePieceBottomUp(
        Board board,
        PentominoType type,
        HashSet<(int X, int Y)> occupied,
        int minAllowedY,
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
                if (cells.Any(c => c.Y < minAllowedY) || WouldFillAnyRow(board, dropped))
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

    private static Pentomino? DropToRest(Board board, PentominoType type, int x, int rotations)
    {
        var piece = new Pentomino(type, x, 0);
        for (var r = 0; r < rotations; r++)
        {
            piece.RotateClockwise();
        }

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
