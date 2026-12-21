namespace PentisGame.Core;

/// <summary>
/// Construiește forme temporare pe golurile din puț (nu pentomino din sac).
/// </summary>
public static class AutoHelpFiller
{
    /// <summary>
    /// Găsește un run de celule libere pe cel mai jos rând incomplet.
    /// Nu scrie pe tablă — apelantul animează și apoi blochează.
    /// </summary>
    public static bool TryFindFillCells(
        Board board,
        int maxCells,
        out IReadOnlyList<(int X, int Y)> cells)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxCells, 1);
        cells = Array.Empty<(int X, int Y)>();

        var firstVisible = GameConstants.HiddenRows;
        for (var y = board.TotalRows - 1; y >= firstVisible; y--)
        {
            if (IsRowFull(board, y))
            {
                continue;
            }

            if (TryFindBestRunOnRow(board, y, maxCells, out cells))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Găsește și blochează imediat (util în teste).
    /// </summary>
    public static bool TryPlaceFillPiece(Board board, int colorId, int maxCells)
    {
        if (!TryFindFillCells(board, maxCells, out var cells))
        {
            return false;
        }

        board.LockCells(cells, colorId);
        return true;
    }

    private static bool TryFindBestRunOnRow(
        Board board,
        int y,
        int maxCells,
        out IReadOnlyList<(int X, int Y)> cells)
    {
        cells = Array.Empty<(int X, int Y)>();
        var emptyCount = 0;
        for (var x = 0; x < board.Width; x++)
        {
            if (board.IsCellFree(x, y))
            {
                emptyCount++;
            }
        }

        if (emptyCount == 0)
        {
            return false;
        }

        var preferredLen = Math.Min(emptyCount, maxCells);
        var bestStart = -1;
        var bestLen = 0;
        var xPos = 0;
        while (xPos < board.Width)
        {
            if (!board.IsCellFree(xPos, y))
            {
                xPos++;
                continue;
            }

            var start = xPos;
            while (xPos < board.Width && board.IsCellFree(xPos, y))
            {
                xPos++;
            }

            var runLen = xPos - start;
            var take = Math.Min(runLen, preferredLen);
            if (take > bestLen || (take == bestLen && take == emptyCount))
            {
                bestStart = start;
                bestLen = take;
            }

            if (runLen >= emptyCount && emptyCount <= maxCells)
            {
                bestStart = start;
                bestLen = emptyCount;
                break;
            }
        }

        if (bestStart < 0 || bestLen <= 0)
        {
            return false;
        }

        var list = new List<(int X, int Y)>(bestLen);
        for (var i = 0; i < bestLen; i++)
        {
            list.Add((bestStart + i, y));
        }

        cells = list;
        return true;
    }

    private static bool IsRowFull(Board board, int y)
    {
        for (var x = 0; x < board.Width; x++)
        {
            if (board.IsCellFree(x, y))
            {
                return false;
            }
        }

        return true;
    }
}
