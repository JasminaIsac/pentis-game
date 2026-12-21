using PentisGame.Core;

namespace PentisGame.UI.Rendering;

/// <summary>
/// Desenează puțul, piesele fixate, piesa curentă și animația de clear.
/// </summary>
public sealed class BoardRenderer : IDisposable
{
    private readonly Dictionary<int, SolidBrush> _pieceBrushes = new();
    private readonly Dictionary<int, SolidBrush> _dimmedBrushes = new();
    private readonly SolidBrush _boardBrush;
    private readonly SolidBrush _fadeBrush;
    private readonly Pen _gridPen;
    private readonly Pen _cellBorderPen;
    private bool _disposed;

    /// <summary>
    /// Creează renderer-ul pentru tema dată.
    /// </summary>
    public BoardRenderer(Theme theme)
    {
        _boardBrush = new SolidBrush(theme.BoardBackground);
        _fadeBrush = new SolidBrush(Color.White);
        _gridPen = new Pen(theme.Grid);
        _cellBorderPen = new Pen(theme.CellBorder);

        for (var id = 1; id <= 12; id++)
        {
            AddPieceBrush(theme, id);
        }

        AddPieceBrush(theme, GameConstants.AutoHelpColorId);
    }

    private void AddPieceBrush(Theme theme, int id)
    {
        var color = theme.GetPieceColor(id);
        _pieceBrushes[id] = new SolidBrush(color);
        _dimmedBrushes[id] = new SolidBrush(Color.FromArgb(110, color.R, color.G, color.B));
    }

    /// <summary>Actualizează culorile de atmosferă (fundal / grilă) fără alocare nouă.</summary>
    public void ApplyAtmosphere(LevelAtmosphere atmosphere)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _boardBrush.Color = atmosphere.Board;
        _gridPen.Color = atmosphere.Grid;
    }

    /// <summary>
    /// Desenează puțul în <paramref name="area"/> (doar rândurile vizibile).
    /// </summary>
    public void Draw(Graphics g, GameEngine engine, Rectangle area)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        g.FillRectangle(_boardBrush, area);

        var width = engine.Board.Width;
        var height = engine.Board.VisibleHeight;
        var cellW = area.Width / (float)width;
        var cellH = area.Height / (float)height;

        for (var row = 0; row <= height; row++)
        {
            var y = area.Top + row * cellH;
            g.DrawLine(_gridPen, area.Left, y, area.Right, y);
        }

        for (var col = 0; col <= width; col++)
        {
            var x = area.Left + col * cellW;
            g.DrawLine(_gridPen, x, area.Top, x, area.Bottom);
        }

        var clearing = engine.IsClearingLines
            ? new HashSet<int>(engine.ClearingRows)
            : null;
        var progress = engine.LineClearProgress;

        for (var boardRow = GameConstants.HiddenRows; boardRow < engine.Board.TotalRows; boardRow++)
        {
            var visibleRow = boardRow - GameConstants.HiddenRows;
            var isClearingRow = clearing is not null && clearing.Contains(boardRow);

            for (var col = 0; col < width; col++)
            {
                var value = engine.Board.GetCell(col, boardRow);
                if (value == PentominoCatalog.EmptyCell)
                {
                    continue;
                }

                if (isClearingRow)
                {
                    DrawClearingCell(g, area, col, visibleRow, value, cellW, cellH, progress);
                }
                else
                {
                    DrawCell(g, area, col, visibleRow, value, cellW, cellH);
                }
            }
        }

        if (engine.IsAutoHelpFalling)
        {
            DrawAutoHelpFalling(g, engine, area, cellW, cellH);
        }

        if (engine.CurrentPiece is { } piece &&
            engine.State != GameState.Menu &&
            !engine.IsClearingLines &&
            !engine.IsAutoHelpFalling)
        {
            var colorId = PentominoCatalog.GetColorId(piece.Type);
            foreach (var (x, y) in piece.GetCells())
            {
                if (y < GameConstants.HiddenRows)
                {
                    continue;
                }

                DrawCell(g, area, x, y - GameConstants.HiddenRows, colorId, cellW, cellH);
            }
        }
    }

    private void DrawAutoHelpFalling(
        Graphics g,
        GameEngine engine,
        Rectangle area,
        float cellW,
        float cellH)
    {
        var cells = engine.AutoHelpFallingCells;
        if (cells.Count == 0)
        {
            return;
        }

        var targetY = cells.Max(c => c.Y);
        var startY = Math.Max(GameConstants.HiddenRows - 1, targetY - 10);
        var t = EaseIn(engine.AutoHelpFallProgress);
        var currentY = startY + (targetY - startY) * t;
        var offsetRows = currentY - targetY;

        // Umbra pe poziția finală, ca să se vadă unde aterizează.
        foreach (var (x, y) in cells)
        {
            if (y < GameConstants.HiddenRows)
            {
                continue;
            }

            DrawGhostCell(g, area, x, y - GameConstants.HiddenRows, cellW, cellH);
        }

        foreach (var (x, y) in cells)
        {
            var drawY = y + offsetRows;
            if (drawY + 1 < GameConstants.HiddenRows)
            {
                continue;
            }

            DrawFallingCell(
                g,
                area,
                x,
                drawY - GameConstants.HiddenRows,
                GameConstants.AutoHelpColorId,
                cellW,
                cellH);
        }
    }

    private void DrawGhostCell(Graphics g, Rectangle area, int col, int visibleRow, float cellW, float cellH)
    {
        if (!_pieceBrushes.TryGetValue(GameConstants.AutoHelpColorId, out var brush))
        {
            return;
        }

        var rect = new Rectangle(
            area.Left + (int)(col * cellW),
            area.Top + (int)(visibleRow * cellH),
            Math.Max(1, (int)cellW),
            Math.Max(1, (int)cellH));

        using var ghost = new SolidBrush(Color.FromArgb(55, brush.Color.R, brush.Color.G, brush.Color.B));
        using var border = new Pen(Color.FromArgb(90, brush.Color.R, brush.Color.G, brush.Color.B));
        g.FillRectangle(ghost, rect);
        g.DrawRectangle(border, rect);
    }

    private void DrawFallingCell(
        Graphics g,
        Rectangle area,
        int col,
        float visibleRow,
        int colorId,
        float cellW,
        float cellH)
    {
        if (!_pieceBrushes.TryGetValue(colorId, out var brush))
        {
            return;
        }

        var rect = new Rectangle(
            area.Left + (int)(col * cellW),
            area.Top + (int)(visibleRow * cellH),
            Math.Max(1, (int)cellW),
            Math.Max(1, (int)cellH));

        g.FillRectangle(brush, rect);
        g.DrawRectangle(_cellBorderPen, rect);
    }

    /// <summary>
    /// Desenează o piesă miniatură centrată în casetă (NEXT / HOLD).
    /// </summary>
    public void DrawPreview(Graphics g, Rectangle box, PentominoType? type, bool dimmed = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (type is null)
        {
            return;
        }

        var shape = PentominoCatalog.GetShape(type.Value);
        var size = shape.GetLength(0);
        var mini = Math.Max(10, Math.Min(box.Width, box.Height) / (size + 1));

        var occupied = new List<(int Col, int Row)>();
        for (var row = 0; row < size; row++)
        {
            for (var col = 0; col < size; col++)
            {
                if (shape[row, col] != 0)
                {
                    occupied.Add((col, row));
                }
            }
        }

        var minCol = occupied.Min(c => c.Col);
        var maxCol = occupied.Max(c => c.Col);
        var minRow = occupied.Min(c => c.Row);
        var maxRow = occupied.Max(c => c.Row);
        var pieceWidth = (maxCol - minCol + 1) * mini;
        var pieceHeight = (maxRow - minRow + 1) * mini;
        var originX = box.Left + (box.Width - pieceWidth) / 2;
        var originY = box.Top + (box.Height - pieceHeight) / 2;

        var colorId = PentominoCatalog.GetColorId(type.Value);
        var brushes = dimmed ? _dimmedBrushes : _pieceBrushes;
        if (!brushes.TryGetValue(colorId, out var brush))
        {
            return;
        }

        foreach (var (col, row) in occupied)
        {
            var rect = new Rectangle(
                originX + (col - minCol) * mini,
                originY + (row - minRow) * mini,
                mini,
                mini);
            g.FillRectangle(brush, rect);
            g.DrawRectangle(_cellBorderPen, rect);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _boardBrush.Dispose();
        _fadeBrush.Dispose();
        _gridPen.Dispose();
        _cellBorderPen.Dispose();
        foreach (var brush in _pieceBrushes.Values)
        {
            brush.Dispose();
        }

        foreach (var brush in _dimmedBrushes.Values)
        {
            brush.Dispose();
        }

        _disposed = true;
    }

    private void DrawClearingCell(
        Graphics g,
        Rectangle area,
        int col,
        int visibleRow,
        int colorId,
        float cellW,
        float cellH,
        float progress)
    {
        // 0–45%: flash spre alb; 45–100%: colaps vertical + dispariție.
        var flashEnd = 0.45f;
        float shrink;
        float alpha;
        Color fill;

        if (!_pieceBrushes.TryGetValue(colorId, out var baseBrush))
        {
            return;
        }

        var baseColor = baseBrush.Color;
        if (progress <= flashEnd)
        {
            var t = progress / flashEnd;
            fill = LerpColor(baseColor, Color.White, EaseOut(t));
            shrink = 1f;
            alpha = 1f;
        }
        else
        {
            var t = (progress - flashEnd) / (1f - flashEnd);
            var eased = EaseIn(t);
            fill = Color.White;
            shrink = 1f - eased;
            alpha = 1f - eased;
        }

        var fullH = Math.Max(1, (int)cellH);
        var h = Math.Max(1, (int)(fullH * Math.Max(0.08f, shrink)));
        var fullW = Math.Max(1, (int)cellW);
        var x = area.Left + (int)(col * cellW);
        var y = area.Top + (int)(visibleRow * cellH) + (fullH - h) / 2;
        var rect = new Rectangle(x, y, fullW, h);

        _fadeBrush.Color = Color.FromArgb((int)(alpha * 255), fill.R, fill.G, fill.B);
        g.FillRectangle(_fadeBrush, rect);

        if (alpha > 0.35f)
        {
            var borderAlpha = (int)(alpha * 200);
            using var border = new Pen(Color.FromArgb(borderAlpha, 255, 255, 255));
            g.DrawRectangle(border, rect);
        }
    }

    private void DrawCell(
        Graphics g,
        Rectangle area,
        int col,
        int visibleRow,
        int colorId,
        float cellW,
        float cellH)
    {
        if (!_pieceBrushes.TryGetValue(colorId, out var brush))
        {
            return;
        }

        var rect = new Rectangle(
            area.Left + (int)(col * cellW),
            area.Top + (int)(visibleRow * cellH),
            Math.Max(1, (int)cellW),
            Math.Max(1, (int)cellH));

        g.FillRectangle(brush, rect);
        g.DrawRectangle(_cellBorderPen, rect);
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    private static float EaseIn(float t) => t * t;

    private static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}
